using System.Collections.Concurrent;
using Diginsight.Diagnostics;
using Diginsight.SmartCache;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Sites;

namespace Diginsight.SmartDocs.Web.Metadata;

/// <summary>Reads and caches one strictly versioned metadata snapshot per mounted directory.</summary>
public sealed class ContentMetadataProvider(
    SpaceContentRegistry content,
    SpaceRegistry spaces,
    ISmartCache cache,
    MetadataInvalidationTracker invalidations,
    IMetadataDocumentParser parser,
    ContentFreshnessOptions freshness,
    ILogger<ContentMetadataProvider> logger)
{
    public const string CanonicalCacheKind = "metadata-v3";

    private readonly string origin = Guid.NewGuid().ToString("N");
    private readonly ConcurrentDictionary<string, string> reported = new(StringComparer.OrdinalIgnoreCase);

    public Task<MetadataOutcome> GetForSpaceAsync(string spaceId, CancellationToken ct = default) =>
        GetAsync(content.Get(spaceId), string.Empty, ct);

    public Task<MetadataOutcome> GetForMetadataKeyAsync(string key, CancellationToken ct = default)
    {
        string normalized = ContentPathCacheKey.Normalize(key);
        if (!ContentKeyGuard.IsSafe(key) || !MetadataFiles.IsCanonicalKey(normalized) ||
            !spaces.TryResolve(normalized, out SpaceOptions space, out string inner) ||
            !content.TryGet(space.Id, out SpaceContentAccess access))
        {
            return Task.FromResult(MetadataOutcome.Invalid("The metadata path does not resolve to a content scope."));
        }

        return GetAsync(access, Parent(inner), ct);
    }

    /// <summary>Marks active fills on invalidated branches before their cache entries are removed.</summary>
    public void Invalidate(IEnumerable<string> paths)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        invalidations.Invalidate(new ContentPathInvalidationRule(paths));
    }

    private async Task<MetadataOutcome> GetAsync(SpaceContentAccess access, string folder, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(
            logger, () => new { spaceId = access.Space.Id, folder });

        bool root = folder.Length == 0;
        string innerKey = root ? MetadataParser.FileName : folder + "/" + MetadataParser.FileName;
        string mount = access.Space.NormalizedRouteBase.Trim('/');
        string mountedKey = mount.Length == 0 ? innerKey : mount + "/" + innerKey;
        var key = new ContentPathCacheKey(CanonicalCacheKind, mountedKey);
        bool forceOrigin = false;

        try
        {
            while (true)
            {
                var options = new SmartCacheOperationOptions
                {
                    CoalesceRacingCacheMisses = true,
                    MaxAge = forceOrigin ? TimeSpan.Zero : root ? freshness.Access : freshness.Structure,
                };
                MetadataSnapshotEnvelope envelope = await cache.GetAsync(
                    key,
                    async innerCt =>
                    {
                        long started = invalidations.Generation(mountedKey);
                        long observed = freshness.Clock.GetUtcNow().UtcTicks;
                        MetadataOutcome outcome = await ReadAsync(access, folder, innerCt);
                        return MetadataSnapshotEnvelope.From(outcome, origin, started) with { ObservedUtcTicks = observed };
                    },
                    options,
                    callerType: typeof(ContentMetadataProvider),
                    cancellationToken: ct);
                long current = invalidations.Generation(mountedKey);
                if ((envelope.Origin == origin && envelope.Generation != current) ||
                    (envelope.Origin != origin && current != 0))
                {
                    forceOrigin = true;
                    continue;
                }

                LevelInputDeadline.Observe(envelope.ObservedUtcTicks, root ? freshness.Access : freshness.Structure);
                MetadataOutcome result = envelope.ToOutcome();
                Report(mountedKey, result, null);
                activity?.SetOutput(new { result.Status });
                return result;
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException and not OperationCanceledException)
        {
            MetadataOutcome result = MetadataOutcome.Unreadable($"{ex.GetType().Name}: {ex.Message}");
            LevelInputDeadline.Observe(0, TimeSpan.Zero);
            Report(mountedKey, result, ex);
            activity?.SetOutput(new { result.Status });
            return result;
        }
    }

    private async Task<MetadataOutcome> ReadAsync(SpaceContentAccess access, string folder, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(
            logger, () => new { spaceId = access.Space.Id, folder });

        bool root = folder.Length == 0;
        string canonicalKey = root ? MetadataParser.FileName : folder + "/" + MetadataParser.FileName;
        ContentResult? canonical = await access.Source.GetAsync(canonicalKey, ct);
        MetadataOutcome result = canonical is null ? MetadataOutcome.Missing : parser.Parse(canonical.Bytes, root);
        if (canonical is null)
        {
            IReadOnlyList<ChildEntry> children = await access.Lister.ListChildrenAsync(folder, ct);
            bool misnamed = children.Any(child => !child.IsFolder &&
                (MetadataFiles.IsCanonicalKey(child.Name) ||
                 MetadataFiles.IsRetiredKey(child.Name)));
            if (misnamed)
            {
                return MetadataOutcome.Invalid("Metadata uses a retired or noncanonical filename. Convert it to versioned metadata.yml.");
            }
        }

        return result;
    }

    private void Report(string key, MetadataOutcome outcome, Exception? exception)
    {
        string signature = $"{outcome.Status}|{outcome.Fingerprint}|{outcome.Problem}";
        if (reported.TryGetValue(key, out string? previous) && previous == signature)
        {
            return;
        }

        reported[key] = signature;
        if (outcome.Status is MetadataStatus.Invalid or MetadataStatus.Unreadable)
        {
            logger.LogError(exception, "Metadata at '{Key}' is {Status}: {Problem}", key, outcome.Status, outcome.Problem);
        }
    }

    private static string Parent(string key)
    {
        int slash = key.LastIndexOf('/');
        return slash < 0 ? string.Empty : key[..slash];
    }

}
