using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Sites;

namespace Diginsight.SmartDocs.Web.Navigation;

/// <summary>Fingerprints navigation metadata within one space without exposing its contents to clients.</summary>
public sealed class VisibleMetadataFingerprint(
    IContentLister content,
    ContentMetadataProvider metadata,
    SpaceRegistry spaces,
    SiteOptions site,
    MetadataInvalidationTracker invalidations,
    ContentFreshnessOptions freshness,
    TimeProvider clock,
    ILogger<VisibleMetadataFingerprint> logger,
    BlobRevisionCoordinator? revisions = null)
{
    private readonly HashSet<string> assetFolders =
        new(NavRules.AssetFolderNames.Concat(site.AssetFolders), StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, Entry> entries = new(StringComparer.OrdinalIgnoreCase);
    // At most one successful comparison point per configured space, even during a new traversal.
    private readonly ConcurrentDictionary<string, (long Generation, string? Release, Fingerprint Result)> verified =
        new(StringComparer.OrdinalIgnoreCase);

    private TimeSpan MaxAge => freshness.Access < freshness.Structure ? freshness.Access : freshness.Structure;

    internal long GenerationFor(SpaceOptions space) =>
        space.IsRootMounted
            ? invalidations.GenerationForRootSpace(path =>
                spaces.TryResolve(path, out SpaceOptions owner, out _) && ReferenceEquals(owner, space))
            : invalidations.Generation(space.NormalizedRouteBase.Trim('/'));

    internal MetadataBaseline BaselineFor(SpaceOptions space, out bool needsReconciliation)
    {
        long generation = GenerationFor(space);
        if (!verified.TryGetValue(space.Id, out var previous) || previous.Release != revisions?.CurrentManifest(space.Id))
        {
            needsReconciliation = true;
            return new MetadataBaseline(null, generation);
        }

        needsReconciliation = previous.Generation != generation ||
            clock.GetElapsedTime(previous.Result.CompletedAt) >= MaxAge;
        return new MetadataBaseline(previous.Result.Value, previous.Generation);
    }

    public async Task<string> ForSpaceAsync(SpaceOptions space, CancellationToken ct = default) =>
        (await ReadAsync(space, ct)).Value;

    public async Task<string> VerifiedForSpaceAsync(SpaceOptions space, CancellationToken ct = default)
    {
        Fingerprint result = await ReadAsync(space, ct);
        return result.Cacheable ? result.Value :
            throw new InvalidOperationException($"Navigation metadata for space '{space.Id}' could not be verified.");
    }

    private async Task<Fingerprint> ReadAsync(SpaceOptions space, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId = space.Id });

        string root = space.NormalizedRouteBase.Trim('/');
        var capture = revisions is null ? null : await revisions.CaptureAsync(root, ct);
        string? release = capture?.Snapshots.GetValueOrDefault(space.Id)?.ManifestSha256;
        while (true)
        {
            ct.ThrowIfCancellationRequested();
            long generation = GenerationFor(space);
            Entry entry = entries.AddOrUpdate(space.Id,
                _ => NewEntry(),
                (_, previous) => previous.Release == release && (previous.Generation > generation ||
                    (previous.Generation == generation &&
                        (!previous.Value.IsValueCreated || !previous.Value.Value.IsCompleted ||
                         (previous.Value.Value.IsCompletedSuccessfully &&
                          clock.GetElapsedTime(previous.Value.Value.Result.CompletedAt) < MaxAge))))
                    ? previous : NewEntry());

            Fingerprint result;
            try
            {
                result = await entry.Value.Value.WaitAsync(ct);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                Remove(space.Id, entry);
                throw;
            }

            if (entry.Generation != GenerationFor(space))
            {
                Remove(space.Id, entry);
                continue;
            }

            if (!result.Cacheable)
            {
                Remove(space.Id, entry);
            }
            else
            {
                verified.AddOrUpdate(space.Id, (entry.Generation, entry.Release, result),
                    (_, prior) => prior.Generation > entry.Generation ||
                        (prior.Generation == entry.Generation && prior.Result.CompletedAt >= result.CompletedAt)
                        ? prior : (entry.Generation, entry.Release, result));
            }
            return result;

            Entry NewEntry() => new(generation, release, new Lazy<Task<Fingerprint>>(() =>
                capture is null ? ComputeAsync(space, root, default) :
                    revisions!.RunPinnedAsync(capture, token => ComputeAsync(space, root, token), CancellationToken.None)));
        }
    }

    private async Task<Fingerprint> ComputeAsync(SpaceOptions space, string root, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId = space.Id, root });

        bool cacheable = true;
        var records = new List<string>();
        Add(root, await metadata.GetForSpaceAsync(space.Id, ct));
        var pending = new Queue<string>();
        var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        pending.Enqueue(root);

        while (pending.TryDequeue(out string? folder))
        {
            if (!visited.Add(folder))
            {
                continue;
            }

            IReadOnlyList<ChildEntry> children = await content.ListChildrenAsync(folder, ct);
            foreach (ChildEntry child in children)
            {
                if (child.IsFolder)
                {
                    if (!NavRules.IsExcludedName(child.Name) && !assetFolders.Contains(child.Name) &&
                        spaces.TryResolve(child.Path, out SpaceOptions owner, out _) &&
                        string.Equals(owner.Id, space.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        pending.Enqueue(child.Path);
                    }
                }
                else if (folder != root && MetadataFiles.IsCanonicalKey(child.Name))
                {
                    Add(child.Path, await metadata.GetForMetadataKeyAsync(child.Path, ct));
                }
            }
        }

        records.Sort(StringComparer.Ordinal);
        string value = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\n', records))));
        activity?.SetOutput(new { cacheable, folderCount = visited.Count, metadataCount = records.Count });
        return new Fingerprint(value, cacheable, clock.GetTimestamp());

        void Add(string path, MetadataOutcome outcome)
        {
            cacheable &= outcome.Status != MetadataStatus.Unreadable;
            records.Add($"{path.Length}:{path}|{outcome.Status}|{outcome.Fingerprint}|{outcome.Document?.Access?.Fingerprint}");
        }
    }

    private void Remove(string spaceId, Entry entry) =>
        ((ICollection<KeyValuePair<string, Entry>>)entries).Remove(new(spaceId, entry));

    private sealed record Fingerprint(string Value, bool Cacheable, long CompletedAt);

    private sealed class Entry(long generation, string? release, Lazy<Task<Fingerprint>> value)
    {
        public long Generation { get; } = generation;
        public string? Release { get; } = release;
        public Lazy<Task<Fingerprint>> Value { get; } = value;
    }
}
