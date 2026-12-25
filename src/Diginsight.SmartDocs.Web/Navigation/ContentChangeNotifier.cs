using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Caching;

namespace Diginsight.SmartDocs.Web.Navigation;

/// <summary>
/// Applies one content change notification: evicts the changed branches from every cache on every
/// node, refreshes the affected folder aggregates for connected readers, and queues a rebuild of the
/// dropped menu levels. The publish endpoint and the local file watcher both call it, so a change
/// reaches the cache the same way whichever side detected it.
/// </summary>
public sealed class ContentChangeNotifier(
    CachedDynamicNavBuilder nav,
    NavChangePublisher publisher,
    INavigationWarmupQueue warmup,
    ILogger<ContentChangeNotifier> logger)
{
    /// <summary>Above this many paths one whole flush costs less than matching every rule.</summary>
    public const int MaxTargetedPaths = 1000;

    /// <summary>
    /// Notifies a change to <paramref name="paths"/>. No paths, an empty path, or more than
    /// <see cref="MaxTargetedPaths"/> paths flush everything. Returns the paths applied, or an empty
    /// list for a whole flush.
    /// </summary>
    public async Task<IReadOnlyList<string>> NotifyAsync(IEnumerable<string>? paths)
    {
        string[] changed = (paths ?? [])
            .Select(ContentPathCacheKey.Normalize)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        using var activity = Observability.ActivitySource.StartMethodActivity(
            logger, () => new { pathCount = changed.Length });

        if (changed.Length == 0 || changed.Length > MaxTargetedPaths || changed.Any(static p => p.Length == 0))
        {
            nav.Invalidate();
            await publisher.PublishChangeAsync(string.Empty);
            activity?.SetOutput(new { scope = "all" });
            return [];
        }

        nav.Invalidate(changed);
        foreach (string path in changed)
        {
            await publisher.PublishChangeAsync(path);
            warmup.SuggestChangedParent(path);
        }

        activity?.SetOutput(new { scope = "paths", count = changed.Length });
        return changed;
    }
}
