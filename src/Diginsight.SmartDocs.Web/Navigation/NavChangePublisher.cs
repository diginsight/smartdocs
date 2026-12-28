using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using System.Threading.Channels;

namespace Diginsight.SmartDocs.Web.Navigation;

/// <summary>
/// Bridges <see cref="FolderMetricsIndex"/> to connected clients: when a drain changes a folder's
/// value, the new <em>absolute</em> aggregate (plus its coverage) is pushed over <see cref="NavHub"/>,
/// so sidebar counts and the footer total update live without polling.
/// <para>
/// The debounced drain folds the changed folder's ancestors. Markdown saves also notify readers
/// directly, since an edit need not change any aggregate.
/// </para>
/// </summary>
public sealed class NavChangePublisher(
    FolderMetricsIndex metrics,
    INavBuilder nav,
    FolderRecordProvider folders,
    IHubContext<NavHub> hub,
    ActiveRoleSets activeRoleSets,
    SpaceVisibilityEvaluator evaluator,
    AccessRequirementResolver requirements,
    ReaderCountComposer counts,
    SpaceRegistry spaces,
    VisibleMetadataFingerprint fingerprints,
    ForegroundRequestGate foreground,
    ILogger<NavChangePublisher> logger) : BackgroundService
{
    private static readonly TimeSpan MaximumForegroundPause = TimeSpan.FromSeconds(2);
    private int _wired;
    private readonly SemaphoreSlim _refreshGate = new(1, 1);
    private readonly SemaphoreSlim _deliveryGate = new(1, 1);
    private readonly Channel<bool> _reconcile = Channel.CreateBounded<bool>(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!metrics.WarmupEnabled)
        {
            logger.LogInformation("Navigation background metadata reconciliation disabled by configuration");
            return;
        }

        await foreach (bool _ in _reconcile.Reader.ReadAllAsync(stoppingToken))
        {
            await foreground.WaitForBackgroundTurnAsync(MaximumForegroundPause, stoppingToken);
            await PublishMetadataRefreshAsync(string.Empty, stoppingToken);
        }
    }

    // The root-own value the previous drain left, to tell a change among the root-mounted space's own
    // articles from a change in any other space. Written only by the drain's handler, which never overlaps itself.
    private FolderMetrics? _lastRootOwn;

    // Coalesces whole-site rediscoveries: requests arriving while one runs trigger exactly one more.
    private int _rediscovering;
    private int _rediscoverRequested;

    /// <summary>Subscribes to drain results. Called once at startup; idempotent.</summary>
    public void Wire()
    {
        if (Interlocked.Exchange(ref _wired, 1) == 1)
        {
            return;
        }

        _lastRootOwn = metrics.TryGetRootOwn();
        metrics.Changed += OnMetricsChangedAsync;
    }

    /// <summary>
    /// Records a changed content <paramref name="path"/>: stamps the folder and every ancestor as
    /// needing a refold, then sends visibility-filtered invalidations.
    /// An empty path is a whole-site change, handled by <see cref="RediscoverInBackground"/>.
    /// With warmup disabled, only invalidates metrics and notifies affected readers; no crawl runs.
    /// </summary>
    public async Task PublishChangeAsync(string path)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { path });

        string normalized = (path ?? string.Empty).Replace('\\', '/').Trim('/');
        if (normalized.Length == 0)
        {
            // A whole-site change — the call the publish pipeline makes — may have added or removed
            // folders anywhere. Stamping only the root used to leave every section's count as it was
            // before the publish, still marked complete; now every cell refolds, and the tree is
            // walked again so folders created by the publish get cells of their own.
            metrics.InvalidateAll();
            if (metrics.WarmupEnabled) RediscoverInBackground();
        }
        else
        {
            metrics.Invalidate(FolderOf(normalized));
            // An atomic save reports the temporary file as well as the final name. The
            // temporary path mustn't trigger a lean-mode reload ahead of the article event.
            if (normalized.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)) return;

            if (normalized.EndsWith(".md", StringComparison.OrdinalIgnoreCase) &&
                ContentKeyGuard.IsSafe(normalized) && spaces.TryResolve(normalized, out SpaceOptions space, out _))
            {
                foreach (RoleSet roles in activeRoleSets.Snapshot())
                {
                    try
                    {
                        if (await evaluator.IsSpaceVisibleAsync(space.Id, roles))
                        {
                            await hub.Clients.Group(ActiveRoleSets.GroupOf(roles))
                                .SendAsync(NavHubContract.ArticleChanged, normalized);
                        }
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        logger.LogWarning(ex, "Article change delivery failed for a role set");
                    }
                }

                // Lean mode normally requests a document reload in lieu of a metrics drain.
                // For a Markdown edit that would undo the in-place update and lose the selection.
                return;
            }
        }

        if (!metrics.WarmupEnabled || normalized.Length == 0 || MetadataFiles.IsCarrierKey(normalized))
        {
            await PublishMetadataRefreshAsync(normalized);
        }
    }

    private async Task PublishMetadataRefreshAsync(string path, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { path });

        string? changedSpace = null;
        if (path.Length > 0)
        {
            if (!spaces.TryResolve(path, out SpaceOptions space, out _))
            {
                return;
            }

            changedSpace = space.Id;
        }

        if (changedSpace is not null)
        {
            await PublishTargetedMetadataRefreshAsync(SpaceById(changedSpace), ct);
            return;
        }

        if (!metrics.WarmupEnabled)
        {
            foreach (SpaceOptions space in spaces.All)
            {
                await PublishTargetedMetadataRefreshAsync(space, ct);
            }
            return;
        }

        await _refreshGate.WaitAsync(ct);
        try
        {
            var snapshots = new Dictionary<string, Task<string>>(StringComparer.OrdinalIgnoreCase);
            foreach (RoleSet roles in activeRoleSets.Snapshot())
            {
                try
                {
                    ReaderVisibility visibility = await evaluator.EvaluateAsync(roles, ct);
                    await VerifyVisibleMetadataAsync(visibility, snapshots, ct);
                    await _deliveryGate.WaitAsync(ct);
                    try
                    {
                        ReaderVisibility latest = await evaluator.EvaluateAsync(roles, ct);
                        var current = new Dictionary<string, MetadataBaseline>(StringComparer.OrdinalIgnoreCase);
                        bool retry = false;
                        foreach (string id in latest.VisibleSpaceIds)
                        {
                            SpaceOptions space = SpaceById(id);
                            long generation = fingerprints.GenerationFor(space);
                            MetadataBaseline baseline = fingerprints.BaselineFor(space, out _);
                            if (!snapshots.ContainsKey(id) || baseline.Digest is null || baseline.Generation != generation)
                            {
                                retry = true;
                                break;
                            }
                            current.Add(id, baseline);
                        }

                        if (retry)
                        {
                            ScheduleReconciliation();
                            continue;
                        }

                        bool refresh = activeRoleSets.NeedsRefresh(roles, current, null);
                        if (refresh)
                        {
                            await hub.Clients.Group(ActiveRoleSets.GroupOf(roles)).SendAsync(NavHubContract.RefreshRequired, ct);
                        }
                        activeRoleSets.Refreshed(roles, current, null);
                    }
                    finally
                    {
                        _deliveryGate.Release();
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Metadata refresh publish failed for a role set");
                }
            }
        }
        finally
        {
            _refreshGate.Release();
        }
    }

    private async Task PublishTargetedMetadataRefreshAsync(SpaceOptions space, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId = space.Id });

        await _deliveryGate.WaitAsync(ct);
        try
        {
            foreach (RoleSet roles in activeRoleSets.Snapshot())
            {
                try
                {
                    var current = new Dictionary<string, MetadataBaseline>(StringComparer.OrdinalIgnoreCase);
                    long generation = fingerprints.GenerationFor(space);
                    if (await evaluator.IsSpaceVisibleAsync(space.Id, roles, ct))
                    {
                        current.Add(space.Id, new MetadataBaseline(null, generation));
                    }
                    if (activeRoleSets.NeedsRefresh(roles, current, space.Id))
                    {
                        await hub.Clients.Group(ActiveRoleSets.GroupOf(roles)).SendAsync(NavHubContract.RefreshRequired, ct);
                        activeRoleSets.Refreshed(roles, current, space.Id);
                        ScheduleReconciliation();
                    }
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Targeted metadata refresh publish failed for a role set");
                    ScheduleReconciliation();
                }
            }
        }
        finally
        {
            _deliveryGate.Release();
        }
    }

    private async Task VerifyVisibleMetadataAsync(
        ReaderVisibility visibility, Dictionary<string, Task<string>> snapshots, CancellationToken ct)
    {
        foreach (string id in visibility.VisibleSpaceIds)
        {
            if (!snapshots.TryGetValue(id, out Task<string>? snapshot))
            {
                snapshots[id] = snapshot = fingerprints.VerifiedForSpaceAsync(SpaceById(id), ct);
            }
            await snapshot;
        }
    }

    private SpaceOptions SpaceById(string id) =>
        spaces.ById(id) ?? throw new InvalidOperationException($"Visible space '{id}' is not registered.");

    private void ScheduleReconciliation()
    {
        if (metrics.WarmupEnabled) _reconcile.Writer.TryWrite(true);
    }

    private void RediscoverInBackground()
    {
        // Record the request before claiming the slot, so a rediscovery already running picks it up.
        Interlocked.Exchange(ref _rediscoverRequested, 1);
        if (Interlocked.Exchange(ref _rediscovering, 1) == 1)
        {
            return;
        }

        _ = Task.Run(async () =>
        {
            do
            {
                while (Interlocked.Exchange(ref _rediscoverRequested, 0) == 1)
                {
                    try
                    {
                        await RediscoverAsync();
                    }
                    catch (Exception ex)
                    {
                        logger.LogWarning(ex, "Nav rediscovery after a whole-site invalidation failed");
                    }
                }

                Interlocked.Exchange(ref _rediscovering, 0);
            }
            while (Volatile.Read(ref _rediscoverRequested) == 1 && Interlocked.Exchange(ref _rediscovering, 1) == 0);
        });
    }

    private async Task RediscoverAsync()
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        var reachable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (NavChild root in await nav.GetChildrenAsync(string.Empty))
        {
            if (root.IsSection && root.Prefix is not null)
            {
                reachable.UnionWith(await metrics.DiscoverAsync(root.Prefix));
            }
        }

        // Folders the publish deleted must not linger in the index; the root total then refolds over
        // what is left.
        metrics.PruneUnreachable(reachable);
        metrics.Invalidate(string.Empty);
    }

    private async Task OnMetricsChangedAsync(IReadOnlyList<string> prefixes)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { prefixCount = prefixes.Count });

        try
        {
            var changedPrefixes = new HashSet<string>(prefixes, StringComparer.OrdinalIgnoreCase);
            if (metrics.TryGet(string.Empty) is not null)
            {
                changedPrefixes.Add(string.Empty);
            }

            // The root-mounted space's own articles have no record of their own: their change moves only
            // the root, so it is detected here, and it counts as a visible change for the readers who
            // see that space.
            FolderMetrics? rootOwn = metrics.TryGetRootOwn();
            bool rootOwnMoved = rootOwn != _lastRootOwn;
            _lastRootOwn = rootOwn;

            IReadOnlyList<RoleSet> recipients = activeRoleSets.Snapshot();
            if (recipients.Count == 0 || changedPrefixes.Count == 0) return;
            FolderRecord[] records = await Task.WhenAll(
                changedPrefixes.Select(prefix => folders.GetAsync(prefix)));

            int sent = 0;
            foreach (RoleSet roles in recipients)
            {
                try
                {
                    ReaderVisibility visibility = await evaluator.EvaluateAsync(roles);
                    (FolderRecord[] visible, int visibleChanges) = await RecordsForAsync(visibility, records);

                    // A group gets its composed root only together with a change it can see, so a change in
                    // a hidden space can't be timed from outside.
                    bool seesRootOwn = rootOwnMoved
                        && spaces.Root is { } rootSpace
                        && visibility.Spaces.TryGetValue(rootSpace.Id, out SpaceVisibility? rootVerdict)
                        && rootVerdict.IsVisible;
                    if (visibleChanges == 0 && !seesRootOwn)
                    {
                        continue;
                    }

                    await hub.Clients.Group(ActiveRoleSets.GroupOf(roles)).SendAsync(NavHubContract.MetadataChanged, visible);
                    sent++;
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Nav metadata change publish failed for a role set");
                }
            }

            logger.LogDebug("Pushed {Count} folder records to {Groups} groups", records.Length, sent);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Nav metadata change publish failed");
        }
    }

    /// <summary>Sends every active role set the root section aggregates it may see (called as the startup scan progresses).</summary>
    public async Task PublishCountsReadyAsync()
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        try
        {
            IReadOnlyList<RoleSet> recipients = activeRoleSets.Snapshot();
            if (recipients.Count == 0) return;
            FolderRecord[] records = await BuildRootRecordsAsync();
            foreach (RoleSet roles in recipients)
            {
                try
                {
                    ReaderVisibility visibility = await evaluator.EvaluateAsync(roles);
                    (FolderRecord[] visible, _) = await RecordsForAsync(visibility, records);
                    if (visible.Length > 0)
                    {
                        await hub.Clients.Group(ActiveRoleSets.GroupOf(roles)).SendAsync(NavHubContract.CountsReady, visible);
                    }
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Nav counts-ready publish failed for a role set");
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Nav counts-ready publish failed");
        }
    }

    /// <summary>
    /// Sends the current root aggregates a single just-connected client may see. A browser that connects
    /// after the scan finished would otherwise never learn the counts.
    /// </summary>
    public async Task SendCurrentCountsAsync(IClientProxy caller, RoleSet roles, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        try
        {
            await _deliveryGate.WaitAsync(ct);
            try
            {
                ReaderVisibility visibility = await evaluator.EvaluateAsync(roles, ct);
                var baseline = new Dictionary<string, MetadataBaseline>(StringComparer.OrdinalIgnoreCase);
                bool reconcile = false;
                foreach (string id in visibility.VisibleSpaceIds)
                {
                    baseline.Add(id, fingerprints.BaselineFor(SpaceById(id), out bool stale));
                    reconcile |= stale;
                }

                await caller.SendAsync(NavHubContract.VisibleSpaces, visibility.VisibleSpaceIds.ToArray(), ct);
                reconcile |= activeRoleSets.RememberVisibility(roles, baseline);
                if (reconcile) ScheduleReconciliation();

                var records = new List<FolderRecord>();
                if (metrics.TryGet(string.Empty) is not null)
                {
                    records.Add(counts.ComposeRootRecord(await folders.GetAsync(string.Empty, ct), visibility));
                }
                foreach (string id in visibility.VisibleSpaceIds)
                {
                    string prefix = SpaceById(id).NormalizedRouteBase.Trim('/');
                    if (prefix.Length > 0 && metrics.TryGet(prefix) is not null)
                    {
                        records.Add(await folders.GetAsync(prefix, ct));
                    }
                }
                if (records.Count > 0) await caller.SendAsync(NavHubContract.CountsReady, records.ToArray(), ct);
            }
            finally
            {
                _deliveryGate.Release();
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Nav counts-ready send-on-connect failed");
            throw;
        }
    }

    /// <summary>
    /// The records a reader may see, with the root's counts composed for them, and how many of the
    /// others they see. The site's own record is never hidden; every other record is checked against
    /// its space.
    /// </summary>
    private async Task<(FolderRecord[] Records, int VisibleChanges)> RecordsForAsync(
        ReaderVisibility visibility, IReadOnlyList<FolderRecord> all)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { recordCount = all.Count });

        var visible = new List<FolderRecord>(all.Count);
        int others = 0;
        foreach (FolderRecord record in all)
        {
            if (record.Prefix.Length == 0)
            {
                visible.Add(counts.ComposeRootRecord(record, visibility));
                continue;
            }

            if (visibility.SeesEverything || visibility.IsVisible(await requirements.ForFolderAsync(record.Prefix)))
            {
                visible.Add(record);
                others++;
            }
        }

        activity?.SetOutput(new { visibleCount = visible.Count, others });
        return (visible.ToArray(), others);
    }

    private async Task<FolderRecord[]> BuildRootRecordsAsync(CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        IReadOnlyList<NavChild> roots = await nav.GetChildrenAsync(string.Empty, ct);
        var prefixes = roots
            .Where(static child => child.IsSection && child.Prefix is not null)
            .Select(static child => child.Prefix!)
            .ToList();
        if (metrics.TryGet(string.Empty) is not null)
        {
            prefixes.Insert(0, string.Empty);
        }

        return await Task.WhenAll(prefixes.Select(prefix => folders.GetAsync(prefix, ct)));
    }

    // A change to "a/b/article.md" is a change to folder "a/b"; a change to a folder is itself.
    private static string FolderOf(string path)
    {
        if (path.Length == 0 || !Path.GetFileName(path).Contains('.'))
        {
            return path;
        }

        int cut = path.LastIndexOf('/');
        return cut < 0 ? string.Empty : path[..cut];
    }
}
