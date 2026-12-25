using System.Collections.Concurrent;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Sites;

namespace Diginsight.SmartDocs.Web.ContentSources;

/// <summary>
/// Presents every configured space as one path namespace: each prefixed space is mounted under its
/// route-base segment (<c>apidevice/…</c>), and a root-mounted space, if any, owns everything else.
/// <para>
/// Each space keeps its own physical source (file system or blob container). Only the keys are
/// joined. Every layer above this one — the SmartCache entries, the navigation levels, the folder
/// metrics, the invalidation rules and the hub pushes — is addressed by content path, so a key that
/// carries its space's segment is unique across the site, and none of those layers needs a separate
/// space dimension.
/// </para>
/// </summary>
public sealed class SpaceMountedContentSource : IContentSource, IConditionalContentSource, IContentLister,
    IRenderedArtifactReader, IRenderedArtifactWriter
{
    private readonly SpaceRegistry registry;
    private readonly IReadOnlyDictionary<string, SpaceContentAccess> bySpaceId;
    private readonly ILogger<SpaceMountedContentSource> logger;
    private readonly ConcurrentDictionary<string, byte> warnedRetiredFiles = new(StringComparer.Ordinal);

    public SpaceMountedContentSource(
        SpaceRegistry registry, SpaceContentRegistry spaces, ILogger<SpaceMountedContentSource> logger)
    {
        this.registry = registry;
        bySpaceId = spaces.All.ToDictionary(static a => a.Space.Id, StringComparer.OrdinalIgnoreCase);
        this.logger = logger;
    }

    public Task<ContentResult?> GetAsync(string contentKey, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey });

        // Metadata is read internally from the physical source, never delivered as raw content.
        if (MetadataFiles.IsCarrierKey(contentKey))
        {
            return Task.FromResult<ContentResult?>(null);
        }

        return TryMap(contentKey, out SpaceContentAccess? access, out string inner)
            ? access.Source.GetAsync(inner, ct)
            : Task.FromResult<ContentResult?>(null);
    }

    public async Task<ContentValidationResult> GetIfChangedAsync(
        string contentKey, string etag, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey });

        if (MetadataFiles.IsCarrierKey(contentKey) ||
            !TryMap(contentKey, out SpaceContentAccess? access, out string inner))
        {
            return ContentValidationResult.Missing;
        }

        ContentValidationResult result;
        if (access.Source is IConditionalContentSource conditional)
        {
            result = await conditional.GetIfChangedAsync(inner, etag, ct);
        }
        else
        {
            ContentResult? current = await access.Source.GetAsync(inner, ct);
            result = current is null
                ? ContentValidationResult.Missing
                : string.Equals(current.ETag, etag, StringComparison.Ordinal)
                    ? ContentValidationResult.Unchanged
                    : ContentValidationResult.Changed(current);
        }

        activity?.SetOutput(new { result.NotModified, found = result.NotModified || result.Content is not null });
        return result;
    }

    /// <summary>
    /// Stored renderings are a capability of the space's physical source: a source without it answers
    /// "none", and the article is read and rendered as usual. Metadata carriers have no rendering.
    /// </summary>
    public bool SupportsArtifacts(string contentKey) =>
        !MetadataFiles.IsCarrierKey(contentKey) &&
        TryMap(contentKey, out SpaceContentAccess? access, out _) &&
        access.Source is IRenderedArtifactReader and IRenderedArtifactWriter;

    public Task<ContentValidationResult> ReadArtifactAsync(
        string contentKey, string pipelineId, string? ifNoneMatchETag, CancellationToken ct = default) =>
        !MetadataFiles.IsCarrierKey(contentKey) &&
        TryMap(contentKey, out SpaceContentAccess? access, out string inner) &&
        access.Source is IRenderedArtifactReader reader
            ? reader.ReadArtifactAsync(inner, pipelineId, ifNoneMatchETag, ct)
            : Task.FromResult(ContentValidationResult.Missing);

    public Task<bool> TryWriteArtifactAsync(
        string contentKey, string pipelineId, byte[] artifact, string? replaceETag, CancellationToken ct = default) =>
        !MetadataFiles.IsCarrierKey(contentKey) &&
        TryMap(contentKey, out SpaceContentAccess? access, out string inner) &&
        access.Source is IRenderedArtifactWriter writer
            ? writer.TryWriteArtifactAsync(inner, pipelineId, artifact, replaceETag, ct)
            : Task.FromResult(false);

    public async Task<IReadOnlyList<ChildEntry>> ListChildrenAsync(string prefix, CancellationToken ct = default) =>
        (await ListChildrenCoreAsync(prefix, null, ct)).Items;

    public Task<ChildListing> ListForLookaheadAsync(
        string prefix, Func<ChildEntry, LookaheadEvidence> classify, CancellationToken ct = default) =>
        ListChildrenCoreAsync(prefix, classify, ct);

    private async Task<ChildListing> ListChildrenCoreAsync(
        string prefix, Func<ChildEntry, LookaheadEvidence>? classify, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { prefix });

        string rel = Normalize(prefix);
        if (rel.Length == 0)
        {
            return new(await ListSiteRootAsync(ct), Complete: true);
        }

        if (!TryMap(rel, out SpaceContentAccess? access, out string inner))
        {
            return new([], Complete: true);
        }

        string mount = Segment(access.Space);
        ChildListing listing = classify is null
            ? new(await access.Lister.ListChildrenAsync(inner, ct) ?? [], Complete: true)
            : await access.Lister.ListForLookaheadAsync(inner,
                child => MetadataFiles.IsRetiredKey(child.Name) ? LookaheadEvidence.None : classify(Map(child)), ct);
        IReadOnlyList<ChildEntry> children = WithoutPrivateCarriers(access.Space, listing.Items);
        return new(access.Space.IsRootMounted ? children : children.Select(Map).ToList(), listing.Complete);

        ChildEntry Map(ChildEntry child) => access.Space.IsRootMounted
            ? child
            : child with { Path = mount + "/" + child.Path.Replace('\\', '/').TrimStart('/') };
    }

    public Task<string?> ReadHeadAsync(string key, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { key });

        if (MetadataFiles.IsCarrierKey(key))
        {
            return Task.FromResult<string?>(null);
        }

        return TryMap(key, out SpaceContentAccess? access, out string inner)
            ? access.Lister.ReadHeadAsync(inner, ct)
            : Task.FromResult<string?>(null);
    }

    /// <summary>
    /// The site root: one folder per prefixed space, plus the root-mounted space's own top level.
    /// A root-space entry that shares its name with a mount is hidden — the mount reserves the segment.
    /// </summary>
    private async Task<IReadOnlyList<ChildEntry>> ListSiteRootAsync(CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        var items = new List<ChildEntry>();

        if (registry.Root is { } root && bySpaceId.TryGetValue(root.Id, out SpaceContentAccess? rootAccess))
        {
            IReadOnlyList<ChildEntry> own = WithoutPrivateCarriers(root, await rootAccess.Lister.ListChildrenAsync(string.Empty, ct) ?? []);
            items.AddRange(own.Where(c => registry.MountedAt(c.Name) is null));
        }

        foreach (SpaceOptions space in registry.Prefixed)
        {
            string mount = Segment(space);
            items.Add(new ChildEntry(mount, true, mount));
        }

        activity?.SetOutput(new { count = items.Count });
        return items;
    }

    /// <summary>
    /// Excludes retired carriers and reports their presence once per path, never serving their bytes.
    /// </summary>
    private IReadOnlyList<ChildEntry> WithoutPrivateCarriers(SpaceOptions space, IReadOnlyList<ChildEntry> children)
    {
        List<ChildEntry>? kept = null;
        for (int i = 0; i < children.Count; i++)
        {
            ChildEntry child = children[i];
            if (!MetadataFiles.IsRetiredKey(child.Name))
            {
                kept?.Add(child);
                continue;
            }

            kept ??= children.Take(i).ToList();
            string inner = Normalize(child.Path);
            if (warnedRetiredFiles.TryAdd($"{space.Id}/{inner}".ToLowerInvariant(), 0))
            {
                logger.LogWarning(
                    "Space '{SpaceId}' has retired metadata '{FileName}' at '{Path}'. Convert it to versioned metadata.yml; it is not read or served.",
                    space.Id,
                    child.Name,
                    inner);
            }
        }

        return kept ?? children;
    }

    private bool TryMap(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out SpaceContentAccess? access, out string inner)
    {
        // A key with a dot, empty or encoded segment could be resolved by a store into another space
        // than the one its first segment names, which is the space the access check placed it in.
        if (ContentKeyGuard.IsSafe(key)
            && registry.TryResolve(Normalize(key), out SpaceOptions space, out inner)
            && bySpaceId.TryGetValue(space.Id, out access))
        {
            return true;
        }

        access = null;
        inner = string.Empty;
        return false;
    }

    private static string Segment(SpaceOptions space) => space.NormalizedRouteBase.Trim('/');

    private static string Normalize(string? path) => (path ?? string.Empty).Replace('\\', '/').Trim('/');
}
