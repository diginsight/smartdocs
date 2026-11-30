namespace Diginsight.SmartDocs.Web.Caching;

/// <summary>
/// Read tolerances for cached content, used only as a fallback when no change notification arrives.
/// <para>
/// Invalidation is the authoritative signal. Production content lives in Blob Storage, and the
/// publish workflow calls <c>POST /_nav/invalidate</c> with the changed paths after uploading;
/// a local FileSystem space with <c>WatchForChanges</c> raises the same invalidation from a file
/// watcher. Every piece of an article's state (head, source, rendered page, response bytes) lives
/// in one cache entry, so one path invalidation drops it together with the menu levels, cached
/// misses and metadata that depend on it.
/// </para>
/// <para>
/// These values map onto <c>SmartCacheOperationOptions.MaxAge</c>, a tolerance applied when an
/// entry is <em>read</em>, not a time-to-live applied when it is written. They default to 31 days,
/// matching <c>Diginsight:SmartCache:AbsoluteExpiration</c>, so a warm entry is never re-read from
/// the origin merely because time passed. Configure a shorter value only for a deployment that
/// cannot deliver invalidations — for example several replicas without the Service Bus companion.
/// </para>
/// </summary>
public sealed class ContentFreshnessOptions
{
    /// <summary>Default fallback tolerance: the memory cache's absolute expiration.</summary>
    public static readonly TimeSpan DefaultTolerance = TimeSpan.FromDays(31);

    public ContentFreshnessOptions() : this(TimeProvider.System) { }
    public ContentFreshnessOptions(TimeProvider clock) => Clock = clock;
    internal TimeProvider Clock { get; }

    /// <summary>HTTP freshness of unversioned public assets, independent of server read tolerances.</summary>
    public uint PublicAssetMaxAgeSeconds { get; set; } = 300;
    internal string PublicAssetCacheControl => $"public, max-age={PublicAssetMaxAgeSeconds}";

    /// <summary>Tolerance for an article record that was found.</summary>
    public TimeSpan Content { get; set; } = DefaultTolerance;

    /// <summary>
    /// Tolerance for a path that was <em>not</em> found. A publish that adds the path invalidates
    /// the cached miss. When this is shorter than <see cref="Content"/>, a missing record is
    /// re-checked with this tighter bound; when it is equal or longer, that extra lookup is skipped.
    /// </summary>
    public TimeSpan Missing { get; set; } = DefaultTolerance;

    /// <summary>Tolerance for one level of the navigation tree — the children of a single folder.</summary>
    public TimeSpan NavLevel { get; set; } = DefaultTolerance;

    /// <summary>
    /// Tolerance for the raw shape of the content store — a folder's child list, and the head of a
    /// file read for its front matter. Kept at <see cref="NavLevel"/> by default, because a level
    /// derived from a listing cannot be fresher than the listing it was derived from.
    /// </summary>
    public TimeSpan Structure { get; set; } = DefaultTolerance;

    /// <summary>
    /// Tolerance for the flattened index behind menu search and prev/next links. Empty by default,
    /// meaning "inherit <c>Diginsight:SmartCache:MaxAge</c>", because rebuilding it walks every
    /// article — measured at 14 to 16 seconds over 1,133 articles.
    /// </summary>
    public TimeSpan? NavIndex { get; set; }

    /// <summary>
    /// Tolerance for a space-root metadata snapshot, whether or not it contains an access policy.
    /// Roles are captured at sign-in and mapped to spaces through this cached snapshot, so a warm
    /// request reads no policy file. A changed policy file applies when its invalidation arrives.
    /// </summary>
    public TimeSpan Access { get; set; } = DefaultTolerance;
}