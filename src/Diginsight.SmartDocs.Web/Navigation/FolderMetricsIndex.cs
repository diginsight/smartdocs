using System.Collections.Concurrent;
using System.Text.Json;
using Diginsight.Diagnostics;
using System.Text.Json.Serialization;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.Extensions.Logging;

namespace Diginsight.SmartDocs.Web.Navigation;

/// <summary>
/// Server-authoritative projection of per-folder derived metrics (today: recursive article count and
/// newest-article date), maintained by invalidation + refold rather than by delta accumulation.
/// <para>
/// <b>Invalidate</b> is synchronous, lock-free and O(depth) — it only stamps the changed folder and
/// its ancestors. <b>Drain</b> is debounced, non-reentrant, and processes the dirty set
/// <em>deepest-first</em> so every fold sees settled children. A fold reads its children's cells
/// (no I/O) and re-lists only the folder that actually changed, so the drain's cost is proportional
/// to the number of directly changed folders — not to the size of the subtree.
/// </para>
/// <para>
/// Every value carries a <see cref="Coverage"/>. A fold that cannot observe every descendant yields
/// a <see cref="Coverage.Partial"/> lower bound, and a lower bound may never replace a
/// <see cref="Coverage.Complete"/> value — which is what stops a partially loaded or partially
/// scanned tree from ever displaying a wrong total.
/// </para>
/// <para>
/// Next to the root cell the index keeps a <em>root-own</em> cell: the root-mounted space's articles
/// outside every mount, folded in the same pass. A prefixed space's totals are already the cell of its
/// mount folder, so a reader who sees only some spaces gets a site total by adding up the cells of the
/// spaces they see, plus the root-own cell.
/// </para>
/// </summary>
public sealed class FolderMetricsIndex(
   IServiceProvider services,
   SpaceRegistry spaces,
   ILogger<FolderMetricsIndex> logger,
   IConfiguration? configuration = null,
   BlobRevisionCoordinator? revisions = null) : IDisposable
{
   internal bool WarmupEnabled { get; } = configuration?.GetValue("Site:NavigationWarmupEnabled", true) ?? true;

   private static readonly TimeSpan DebounceWindow = TimeSpan.FromMilliseconds(400);

   // Bumped whenever the snapshot's shape changes; a snapshot in another format is ignored.
   private const int SnapshotFormat = 2;

   // Replaced as a whole, never mutated, so a reader sees one fold's value.
   private volatile RootOwnValue _rootOwn = new(0, null, Coverage.None);
    private readonly ConcurrentDictionary<string, Cell> _cells = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _drainGate = new(1, 1);
    private readonly object _timerGate = new();

    private long _stamp;
    private Timer? _timer;
    private INavBuilder? _nav;

    private INavBuilder Nav => _nav ??= services.GetRequiredService<INavBuilder>();

    /// <summary>Raised after a drain with the prefixes whose value actually changed (never the whole dirty set).</summary>
    public event Func<IReadOnlyList<string>, Task>? Changed;

    /// <summary>Monotonic index version; bumps on every drain that changed something.</summary>
    public long Version { get; private set; }

    /// <summary>
    /// Issues the next stamp. Monotonic by construction, but reads back as epoch milliseconds so it
    /// stays diagnosable in logs; it degrades to <c>prev + 1</c> only on ties and backward clock steps.
    /// </summary>
    public long NextStamp()
    {
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        while (true)
        {
            long prev = Interlocked.Read(ref _stamp);
            long next = now > prev ? now : prev + 1;
            if (Interlocked.CompareExchange(ref _stamp, next, prev) == prev)
            {
                return next;
            }
        }
    }

    /// <summary>Current value for a folder, or null when the folder is not tracked yet.</summary>
    public FolderMetrics? TryGet(string prefix)
    {
        prefix = Normalize(prefix);
        if (!_cells.TryGetValue(prefix, out Cell? c)) return null;
        string? version = null;
        if (revisions?.TryImmutableVersion(prefix, out version) == false) return null;
        if (version is not null)
            return c.Published is { } published && published.Version == version ? published.Metrics : null;
        return c.Published is null && c.Coverage != Coverage.None ? new FolderMetrics(c.Count, c.Latest, c.Coverage) : null;
    }

    /// <summary>
    /// The root-mounted space's own articles, outside every mount, or null while nothing is known. It is
    /// part of the root cell's value; a reader who doesn't see everything adds it to the cells of the
    /// mounted spaces they see.
    /// </summary>
    public FolderMetrics? TryGetRootOwn()
    {
        string? version = null;
        if (revisions?.TryImmutableVersion("", out version) == false) return null;
        RootOwnValue? value = _rootOwn;
        if (version is not null)
            value = _cells.TryGetValue("", out var root) && root.Published is { } published &&
                published.Version == version ? published.Own : null;
        else if (_cells.TryGetValue("", out var cell) && cell.Published is not null) return null;
        return value is { Coverage: not Coverage.None } own ? new FolderMetrics(own.Count, own.Latest, own.Coverage) : null;
    }

    /// <summary>Snapshot of every tracked folder — used by the diagnostics endpoint.</summary>
    public IReadOnlyDictionary<string, FolderCellView> Dump() =>
        _cells.ToDictionary(
            kv => kv.Key,
            kv => new FolderCellView(kv.Value.Count, kv.Value.Latest, kv.Value.Coverage,
                kv.Value.Invalidated, kv.Value.Settled, kv.Value.SettledAtUtc, kv.Value.Discovered),
            StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Marks <paramref name="prefix"/> and every ancestor up to the root as needing a refold.
    /// Synchronous, lock-free, no I/O — safe to call from a request path or a file-watcher callback.
    /// With warmup disabled, discards derived metrics instead of scheduling a rebuild.
    /// </summary>
    public void Invalidate(string prefix)
    {
        if (!WarmupEnabled)
        {
            ForgetMetrics();
            return;
        }

        long stamp = NextStamp();
        string p = Normalize(prefix);

        while (true)
        {
            Cell cell = _cells.GetOrAdd(p, static _ => new Cell());
            cell.Discovered = true;          // an explicit request to refold, whether or not the crawl got here
            InterlockedMax(ref cell.Invalidated, stamp);

            if (p.Length == 0)
            {
                break;
            }

            p = ParentOf(p);
        }

        ScheduleDrain();
    }

    /// <summary>Marks every tracked folder dirty, or discards metrics when warmup is disabled.</summary>
    public void InvalidateAll()
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        if (!WarmupEnabled)
        {
            ForgetMetrics();
            return;
        }

        long stamp = NextStamp();
        foreach (Cell cell in _cells.Values)
        {
            InterlockedMax(ref cell.Invalidated, stamp);
        }

        ScheduleDrain();
    }

    private void ForgetMetrics()
    {
        _cells.Clear();
        _rootOwn = new(0, null, Coverage.None);
        Version = NextStamp();
    }

    // Stamps the strict ancestors of a prefix (not the prefix itself).
    private void StampAncestors(string prefix, long stamp)
    {
        string p = prefix;
        while (p.Length > 0)
        {
            p = ParentOf(p);
            InterlockedMax(ref _cells.GetOrAdd(p, static _ => new Cell()).Invalidated, stamp);
        }
    }

    /// <summary>Queues a debounced drain. Coalesces any number of invalidations into one pass.</summary>
    public void ScheduleDrain()
    {
        if (!WarmupEnabled) return;
        lock (_timerGate)
        {
            if (_timer is null)
            {
                using var flow = ExecutionContext.IsFlowSuppressed() ? default : ExecutionContext.SuppressFlow();
                _timer = new Timer(static state => _ = ((FolderMetricsIndex)state!).DrainAsync(), this, Timeout.Infinite, Timeout.Infinite);
            }
            _timer.Change(DebounceWindow, Timeout.InfiniteTimeSpan);
        }
    }

    /// <summary>
    /// Folds every dirty folder, deepest-first, then publishes the prefixes whose value changed.
    /// Non-reentrant: a concurrent call waits, and anything that arrives mid-drain is picked up by
    /// the trailing re-schedule.
    /// </summary>
    public async Task<IReadOnlyList<string>> DrainAsync(CancellationToken ct = default)
    {
        if (revisions is null) return await DrainAsync(null, ct);
        try
        {
            var capture = await revisions.CaptureAsync("", ct);
            return await revisions.RunPinnedAsync(capture, token => DrainAsync(null, token), ct);
        }
        catch (BlobPublicationUnavailableException ex)
        {
            logger.LogWarning(ex, "Skipping folder metrics until publication can be verified");
            return [];
        }
    }

    private async Task<IReadOnlyList<string>> DrainAsync(Dictionary<string, DiscoveredLevel>? levels, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        await _drainGate.WaitAsync(ct);
        try
        {
            List<string> dirty = _cells
                .Where(kv => IsFoldable(kv.Value))
                .Select(kv => kv.Key)
                .OrderByDescending(Depth)                     // deepest-first ⇒ children settle before parents
                .ToList();

            if (dirty.Count == 0)
            {
                activity?.SetOutput(new { changedCount = 0 });
                return Array.Empty<string>();
            }

            var changed = new List<string>();
            foreach (string prefix in dirty)
            {
                if (!_cells.TryGetValue(prefix, out Cell? cell))
                {
                    continue;                                 // pruned since the pass began
                }

                long observed = Interlocked.Read(ref cell.Invalidated);   // capture BEFORE

                IReadOnlyList<NavChild> level = levels is not null && levels.TryGetValue(prefix, out var discovered) &&
                    discovered.Version == CachedDynamicNavBuilder.Version
                    ? discovered.Children : await Nav.GetChildrenAsync(prefix, ct);
                (int count, DateTimeOffset? latest, Coverage coverage, RootOwnValue? own) = Fold(prefix, level);

                string? version = revisions?.ImmutableVersion(prefix);
                bool switched = cell.Published?.Version != version;
                bool ownMoved = own is not null && (switched || Supersedes(own.Coverage, _rootOwn.Coverage) && _rootOwn != own);
                if (switched || Supersedes(coverage, cell.Coverage) &&
                    (ownMoved || cell.Count != count || cell.Latest != latest || cell.Coverage != coverage))
                {
                    if (ownMoved)
                    {
                        _rootOwn = own!;
                    }
                    cell.Count = count;
                    cell.Latest = latest;
                    cell.Coverage = coverage;
                    cell.Published = version is null ? null :
                        new PublishedMetrics(version, new FolderMetrics(count, latest, coverage), own);
                    changed.Add(prefix);

                    // Our value moved, so every ancestor's is now suspect. Deepest-first ordering
                    // means they are folded later in this same pass, so one pass still converges;
                    // an ancestor that already settled in an earlier drain is picked up by the
                    // trailing re-schedule. Without this a node and its parent can disagree.
                    StampAncestors(prefix, NextStamp());
                }

                // Settle only on a fold that observed everything. An incomplete fold (a child cell
                // not discovered yet, or itself still partial) stays dirty so the trailing
                // re-schedule refolds it once its children have settled — otherwise a node folded
                // mid-scan would keep a lower bound forever.
                if (coverage == Coverage.Complete && Interlocked.Read(ref cell.Invalidated) == observed)
                {
                    cell.Settled = observed;
                    cell.SettledAtUtc = DateTimeOffset.UtcNow;
                }
            }

            if (changed.Count > 0)
            {
                Version = NextStamp();
                if (Changed is { } handler)
                {
                    await handler(changed);
                }
            }

            if (_cells.Values.Any(IsFoldable))
            {
                ScheduleDrain();      // arrived mid-drain → next pass
            }

            logger.LogDebug("Drain folded {Dirty} folders, {Changed} changed", dirty.Count, changed.Count);
            activity?.SetOutput(new { dirtyCount = dirty.Count, changedCount = changed.Count });
            return changed;
        }
        finally
        {
            _drainGate.Release();
        }
    }

    /// <summary>
    /// Registers every section prefix under <paramref name="root"/> so the drain has something to
    /// fold, marking each newly discovered folder dirty. Costs one level listing per folder — this
    /// is the expensive scan, and it runs in the background. Returns the prefixes it reached.
    /// </summary>
    public async Task<IReadOnlyCollection<string>> DiscoverAsync(
        string root,
        CancellationToken ct = default,
        Func<CancellationToken, Task>? beforeLevel = null)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { root });

        if (revisions is null) return await DiscoverPinnedAsync(root, ct, beforeLevel);
        var capture = await revisions.CaptureAsync("", ct);
        return await revisions.RunPinnedAsync(capture, token => DiscoverPinnedAsync(root, token, beforeLevel), ct);
    }

    private async Task<IReadOnlyCollection<string>> DiscoverPinnedAsync(string root, CancellationToken ct,
        Func<CancellationToken, Task>? beforeLevel)
    {
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var levels = new Dictionary<string, DiscoveredLevel>(StringComparer.OrdinalIgnoreCase);
        await WalkAsync(Normalize(root), NextStamp(), visited, levels, ct, beforeLevel);
        await DrainAsync(levels, ct);
        return visited;
    }

    /// <summary>
    /// Drops cells whose folder no longer exists, so a deleted branch does not linger in the index
    /// or the snapshot. Only safe to call with the reachable set from a completed full discovery.
    /// </summary>
    public int PruneUnreachable(IReadOnlyCollection<string> reachable)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { reachableCount = reachable.Count });

        var keep = new HashSet<string>(reachable, StringComparer.OrdinalIgnoreCase) { string.Empty };
        int removed = 0;
        foreach (string prefix in _cells.Keys.Where(k => !keep.Contains(k)).ToArray())
        {
            if (_cells.TryRemove(prefix, out _))
            {
                removed++;
            }
        }

        if (removed > 0)
        {
            logger.LogInformation("Pruned {Count} stale nav metric cells", removed);
        }

        activity?.SetOutput(removed);
        return removed;
    }

    private async Task WalkAsync(
        string prefix,
        long stamp,
        HashSet<string> visited,
        Dictionary<string, DiscoveredLevel> levels,
        CancellationToken ct,
        Func<CancellationToken, Task>? beforeLevel)
    {
        if (!visited.Add(prefix)) { return; }

        // Only newly discovered folders are marked dirty. Re-walking a branch that is already
        // tracked must not re-dirty it, or the startup scan would keep invalidating what the
        // concurrent drain has just settled.
        if (_cells.TryAdd(prefix, new Cell { Invalidated = stamp, Discovered = true }))
        {
            ScheduleDrain();
        }
        else if (_cells.TryGetValue(prefix, out Cell? known))
        {
            // A cell seeded from the snapshot becomes foldable once the crawl reaches it: folding it
            // earlier would build its level ahead of the crawl, which is how the first drain used to
            // build every other space's menus before discovering them.
            if (known.Published?.Version != revisions?.ImmutableVersion(prefix))
                InterlockedMax(ref known.Invalidated, stamp);
            if (!known.Discovered)
            {
                known.Discovered = true;
                if (IsFoldable(known)) ScheduleDrain();
            }
        }

        if (beforeLevel is not null)
        {
            await beforeLevel(ct);
        }

        long version = CachedDynamicNavBuilder.Version;
        var level = await Nav.GetChildrenAsync(prefix, ct);
        levels.Add(prefix, new DiscoveredLevel(version, level));
        foreach (NavChild child in level)
        {
            if (child.IsSection && child.Prefix is not null)
            {
                await WalkAsync(Normalize(child.Prefix), stamp, visited, levels, ct, beforeLevel);
            }
        }
    }

    /// <summary>
    /// Recomputes one folder from its direct children: section children contribute their own cell
    /// (no I/O), article leaves contribute 1. Only this folder's level is listed.
    /// </summary>
    private (int Count, DateTimeOffset? Latest, Coverage Coverage, RootOwnValue? Own) Fold(string prefix, IReadOnlyList<NavChild> level)
    {
        int count = 0;
        DateTimeOffset? latest = null;
        bool allKnown = true;
        bool anyContribution = false;

        // At the root, the children that aren't a space's mount are the root-mounted space's own.
        int ownCount = 0;
        DateTimeOffset? ownLatest = null;
        bool ownAllKnown = true;
        bool ownAnyContribution = false;

        foreach (NavChild child in level)
        {
            if (child.IsSection && child.Prefix is not null)
            {
                string childPrefix = Normalize(child.Prefix);
                bool isOwn = prefix.Length == 0 && spaces.MountedAt(childPrefix) is null;
                if (!_cells.TryGetValue(childPrefix, out Cell? sub))
                {
                    // A section nothing registered — a folder created after the crawl. Registering it
                    // lets the next pass fold it; left unregistered, this fold would stay a lower bound
                    // and the drain would re-arm on it indefinitely.
                    _cells.TryAdd(childPrefix, new Cell { Invalidated = NextStamp(), Discovered = true });
                    allKnown = false;
                    ownAllKnown &= !isOwn;
                    continue;
                }

                if (sub.Coverage == Coverage.None || sub.Published?.Version != revisions?.ImmutableVersion(childPrefix))
                {
                    allKnown = false;         // unknown child contributes NOTHING (not zero)
                    ownAllKnown &= !isOwn;
                    continue;
                }

                if (sub.Coverage == Coverage.Partial)
                {
                    allKnown = false;
                    ownAllKnown &= !isOwn;
                }

                count += sub.Count;
                latest = Newer(latest, sub.Latest);
                anyContribution = true;
                if (isOwn)
                {
                    ownCount += sub.Count;
                    ownLatest = Newer(ownLatest, sub.Latest);
                    ownAnyContribution = true;
                }
            }
            else if (!string.IsNullOrEmpty(child.Route))
            {
                count++;
                latest = Newer(latest, child.Date);
                anyContribution = true;
                if (prefix.Length == 0)
                {
                    ownCount++;
                    ownLatest = Newer(ownLatest, child.Date);
                    ownAnyContribution = true;
                }
            }
        }

        Coverage coverage = allKnown ? Coverage.Complete
            : anyContribution ? Coverage.Partial
            : Coverage.None;

        RootOwnValue? own = prefix.Length > 0 ? null
            : new RootOwnValue(
                ownCount,
                ownLatest,
                ownAllKnown ? Coverage.Complete : ownAnyContribution ? Coverage.Partial : Coverage.None);

        return (count, latest, coverage, own);
    }

    // Complete outranks Partial outranks None: a lower bound may never replace a true total.
    private static bool Supersedes(Coverage incoming, Coverage current) => incoming >= current;

    // Dirty, and not a snapshot-seeded folder still waiting for the crawl: such a cell keeps showing its
    // last-known value, without being refolded, until the crawl reaches it or an invalidation names it.
    private static bool IsFoldable(Cell cell) =>
        cell.Discovered && Interlocked.Read(ref cell.Invalidated) > Interlocked.Read(ref cell.Settled);

    private static DateTimeOffset? Newer(DateTimeOffset? a, DateTimeOffset? b) =>
        b is { } y && (a is not { } x || y > x) ? b : a;

    private static void InterlockedMax(ref long target, long value)
    {
        while (true)
        {
            long prev = Interlocked.Read(ref target);
            if (prev >= value || Interlocked.CompareExchange(ref target, value, prev) == prev)
            {
                return;
            }
        }
    }

    private static int Depth(string prefix) =>
        prefix.Length == 0 ? 0 : prefix.Count(c => c == '/') + 1;

    private static string ParentOf(string prefix)
    {
        int cut = prefix.LastIndexOf('/');
        return cut < 0 ? string.Empty : prefix[..cut];
    }

    private static string Normalize(string? prefix) =>
        (prefix ?? string.Empty).Replace('\\', '/').Trim('/');

    // ---- persistence ------------------------------------------------------------------------

    /// <summary>
    /// Writes the whole index to a single JSON artifact. One file, not one per folder: restart needs
    /// a single read, and no derived value is ever written into an authored content file.
    /// </summary>
    public async Task SaveSnapshotAsync(string path, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        try
        {
            var cells = _cells
                .Where(kv => kv.Value.Coverage != Coverage.None)
                .ToDictionary(kv => kv.Key, kv => new SnapshotEntry(kv.Value.Count, kv.Value.Latest, kv.Value.Coverage));
            RootOwnValue own = _rootOwn;
            var payload = new SnapshotFile(
                SnapshotFormat,
                cells,
                own.Coverage == Coverage.None ? null : new SnapshotEntry(own.Count, own.Latest, own.Coverage));

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string tmp = path + ".tmp";
            await File.WriteAllTextAsync(tmp, JsonSerializer.Serialize(payload), ct);
            File.Move(tmp, path, overwrite: true);
            activity?.SetOutput(new { saved = true, cellCount = cells.Count });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Nav metrics snapshot save failed");
            activity?.SetOutput(new { saved = false });
        }
    }

    /// <summary>
    /// Seeds the index from a previous run so a restart shows the last known counts immediately
    /// instead of climbing from nothing. Every seeded cell is left <em>dirty</em>, so a restart is
    /// simply a global invalidation over a warm seed — not a separate code path. A seeded folder keeps
    /// its last-known value, without being refolded, until this run's crawl reaches it: folding it
    /// earlier would build its level ahead of the crawl. The site root is the exception, because its
    /// level is the first one built, so the total can follow each branch as the crawl settles it.
    /// </summary>
    public async Task<int> LoadSnapshotAsync(string path, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        try
        {
            if (!File.Exists(path))
            {
                activity?.SetOutput(0);
                return 0;
            }

            SnapshotFile? payload = JsonSerializer.Deserialize<SnapshotFile>(
                await File.ReadAllTextAsync(path, ct));
            if (payload is null || payload.Format != SnapshotFormat || payload.Cells is null)
            {
                logger.LogInformation(
                    "Nav metrics snapshot ignored: it is in format {Found}, this build reads format {Expected}. The crawl rebuilds it.",
                    payload?.Format ?? 0,
                    SnapshotFormat);
                activity?.SetOutput(0);
                return 0;
            }

            long stamp = NextStamp();
            foreach ((string prefix, SnapshotEntry entry) in payload.Cells)
            {
                Cell cell = _cells.GetOrAdd(prefix, static _ => new Cell());
                cell.Count = entry.Count;
                cell.Latest = entry.Latest;
                cell.Coverage = entry.Coverage;
                cell.Invalidated = stamp;
                cell.Settled = 0;
                cell.Discovered = prefix.Length == 0;
            }

            if (payload.RootOwn is { } rootOwn)
            {
                _rootOwn = new RootOwnValue(rootOwn.Count, rootOwn.Latest, rootOwn.Coverage);
            }

            logger.LogInformation("Nav metrics seeded from snapshot: {Count} folders", payload.Cells.Count);
            activity?.SetOutput(payload.Cells.Count);
            return payload.Cells.Count;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Nav metrics snapshot load failed");
            activity?.SetOutput(0);
            return 0;
        }
    }

    public void Dispose()
    {
        _timer?.Dispose();
        _drainGate.Dispose();
    }

    private sealed class Cell
    {
        public volatile PublishedMetrics? Published;
        public int Count;
        public DateTimeOffset? Latest;
        public Coverage Coverage = Coverage.None;
        public long Invalidated;
        public long Settled;
        public DateTimeOffset? SettledAtUtc;

        // False only for a cell seeded from the snapshot that this run's crawl hasn't reached yet. Any
        // other cell — created by the crawl, by an invalidation, or as an ancestor of either — is a
        // folder this run already knows exists.
        public volatile bool Discovered = true;
    }

    private sealed record PublishedMetrics(string Version, FolderMetrics Metrics, RootOwnValue? Own);
    private sealed record SnapshotEntry(int Count, DateTimeOffset? Latest, Coverage Coverage);
    private sealed record DiscoveredLevel(long Version, IReadOnlyList<NavChild> Children);

    // The "$format" key can't be mistaken for a folder: an older snapshot, a bare map of folders, has no
    // such key and reads as format 0.
    private sealed record SnapshotFile(
        [property: JsonPropertyName("$format")] int Format,
        [property: JsonPropertyName("cells")] Dictionary<string, SnapshotEntry>? Cells,
        [property: JsonPropertyName("rootOwn")] SnapshotEntry? RootOwn);

    private sealed record RootOwnValue(int Count, DateTimeOffset? Latest, Coverage Coverage);
}

/// <summary>A folder's current derived metrics as served to the navigation builder.</summary>
public readonly record struct FolderMetrics(int Count, DateTimeOffset? Latest, Coverage Coverage);

/// <summary>Diagnostic view of one cell, including its provenance stamps.</summary>
public sealed record FolderCellView(
    int Count,
    DateTimeOffset? Latest,
    Coverage Coverage,
    long Invalidated,
    long Settled,
    DateTimeOffset? SettledAtUtc,
    bool Discovered)
{
    public bool IsDirty => Invalidated > Settled;
}
