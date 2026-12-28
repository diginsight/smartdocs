using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;

namespace Diginsight.SmartDocs.Web.ContentSources;

/// <summary>
/// Reads content from the storage account container over HTTPS using a managed/CLI identity.
/// Used in production; the browser never sees storage credentials.
/// </summary>
public sealed class BlobContentSource : IContentSource, IConditionalContentSource, IContentLister,
    IRenderedArtifactReader, IRenderedArtifactWriter
{
    // After a refused write, further writes are skipped for a while instead of repeating a request
    // that cannot succeed until a role is granted.
    private static readonly TimeSpan WriteDeniedBackoff = TimeSpan.FromMinutes(10);
    private long writeDeniedUntilTicks;

    internal BlobContainerClient Container => _container;
    private readonly BlobContainerClient _container;
    private readonly ILogger<BlobContentSource> logger;
    // Bound once by the coordinator. The singleton never holds a request's active generation.
    internal Func<CancellationToken, Task<BlobRevisionCoordinator.Snapshot>>? Resolve { get; set; }
    internal string? StartupSha256 { get; init; }

    private async Task<BlobRevisionCoordinator.Snapshot?> SnapshotAsync(CancellationToken ct) =>
        Resolve is { } resolve ? await resolve(ct) : null;

    public BlobContentSource(BlobContainerClient container, ILogger<BlobContentSource> logger)
    {
        _container = container;
        this.logger = logger;
    }

    public BlobContentSource(string accountUri, string containerName, ILogger<BlobContentSource> logger)
    {
        this.logger = logger;
        using var activity = Observability.ActivitySource.StartMethodActivity(this.logger, () => new { containerName });

        var account = new Uri(accountUri.TrimEnd('/') + "/");
        var containerUri = new Uri(account, containerName);
        // Excluded: a VS sign-in from a different tenant fails hard instead of falling back,
        // and once DefaultAzureCredential latches onto it every subsequent call keeps failing.
        var credential = new DefaultAzureCredential(new DefaultAzureCredentialOptions { ExcludeVisualStudioCredential = true });
        _container = new BlobContainerClient(containerUri, credential);
    }

    public async Task<ContentResult?> GetAsync(string contentKey, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey });
        ContentValidationResult result = await DownloadAsync(contentKey, null, ct);
        activity?.SetOutput(new
        {
            found = result.Content is not null,
            contentType = result.Content?.ContentType,
            length = result.Content?.Bytes.Length ?? 0,
        });
        return result.Content;
    }

    public async Task<ContentValidationResult> GetIfChangedAsync(
        string contentKey, string etag, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey });
        ContentValidationResult result = await DownloadAsync(contentKey, etag, ct);
        activity?.SetOutput(new { result.NotModified, found = result.NotModified || result.Content is not null });
        return result;
    }

    private async Task<ContentValidationResult> DownloadAsync(
        string contentKey, string? etag, CancellationToken ct)
    {
        if (!ContentKeyGuard.IsSafe(contentKey)) return ContentValidationResult.Missing;
        if ((await SnapshotAsync(ct))?.Release is { } release)
            return await DownloadSourceAsync(release, contentKey, etag, ct);
        if (!TryGetBlob(contentKey, out BlobClient? blob))
        {
            return ContentValidationResult.Missing;
        }

        return await DownloadAsync(blob, etag, ct);
    }

    internal async Task<ContentValidationResult> DownloadSourceAsync(
        BlobRelease release, string key, string? etag, CancellationToken ct)
    {
        if (!release.Sources.TryGetValue(key, out var entry)) return ContentValidationResult.Missing;
        var result = await DownloadAsync(_container.GetBlobClient(release.ContentRoot + entry.Path), etag, ct);
        if (!result.NotModified && (result.Content is not { } file || file.Bytes.LongLength != entry.Length ||
            BlobRelease.Digest(file.Bytes) != entry.Sha256))
            throw new BlobPublicationUnavailableException("Missing or corrupt immutable content.");
        return result;
    }

    private static async Task<ContentValidationResult> DownloadAsync(
        BlobClient blob, string? etag, CancellationToken ct)
    {
        Response<BlobDownloadResult> response;
        try
        {
            var options = new BlobDownloadOptions
            {
                Conditions = etag is null ? null : new BlobRequestConditions { IfNoneMatch = new ETag(etag) },
            };
            response = await blob.DownloadContentAsync(options, ct);
            if (response.GetRawResponse().Status == 304)
            {
                return ContentValidationResult.Unchanged;
            }
        }
        catch (RequestFailedException ex) when (ex.Status == 304)
        {
            return ContentValidationResult.Unchanged;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return ContentValidationResult.Missing;
        }

        byte[] bytes = response.Value.Content.ToArray();
        string contentType = string.IsNullOrEmpty(response.Value.Details.ContentType)
            ? "text/plain; charset=utf-8"
            : response.Value.Details.ContentType;
        var result = new ContentResult(bytes, contentType, response.Value.Details.ETag.ToString());
        return ContentValidationResult.Changed(result);
    }

    public async Task<ContentValidationResult> ReadArtifactAsync(
        string contentKey, string pipelineId, string? ifNoneMatchETag, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey, pipelineId });

        var snapshot = await SnapshotAsync(ct);
        var release = snapshot?.Release;
        if (release is not null && (release.Pipeline != pipelineId || !release.Renders.ContainsKey(contentKey)))
            return ContentValidationResult.Missing;
        string? name = RenderedArtifacts.PathFor(contentKey, pipelineId, release?.Layout ?? snapshot?.Layout);
        if (name is null)
        {
            return ContentValidationResult.Missing;
        }

        ContentValidationResult result = await DownloadAsync(_container.GetBlobClient(name), ifNoneMatchETag, ct);
        if (release is not null && result.Content is { } file)
        {
            var render = release.Renders[contentKey];
            var source = release.Sources[contentKey];
            string mounted = (release.RouteBase.Trim('/') + "/" + contentKey).TrimStart('/');
            if (file.Bytes.LongLength != render.Length || BlobRelease.Digest(file.Bytes) != render.Sha256 ||
                RenderedArtifacts.TryParse(file.Bytes) is not { } parsed ||
                !RenderedArtifacts.Matches(parsed, pipelineId, mounted) ||
                parsed.Header.SourceLength != source.Length || parsed.Header.SourceMd5 != source.Md5)
                throw new InvalidDataException("Stored rendering does not match the sealed source.");
        }
        activity?.SetOutput(new { result.NotModified, found = result.NotModified || result.Content is not null });
        return result;
    }

    public async Task<bool> TryWriteArtifactAsync(
        string contentKey, string pipelineId, byte[] artifact, string? replaceETag, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey, pipelineId });

        var snapshot = await SnapshotAsync(ct);
        if (snapshot?.Release is not null) return false;
        string? name = RenderedArtifacts.PathFor(contentKey, pipelineId, snapshot?.Layout);
        if (name is null || Environment.TickCount64 < Interlocked.Read(ref writeDeniedUntilTicks))
        {
            return false;
        }

        var options = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = "application/octet-stream" },
            Conditions = replaceETag is null
                ? new BlobRequestConditions { IfNoneMatch = ETag.All }
                : new BlobRequestConditions { IfMatch = new ETag(replaceETag) },
        };
        try
        {
            await _container.GetBlobClient(name).UploadAsync(BinaryData.FromBytes(artifact), options, ct);
            return true;
        }
        catch (RequestFailedException ex) when (ex.Status is 409 or 412)
        {
            // Already stored, or replaced since it was read: another writer got there first.
            return false;
        }
        catch (RequestFailedException ex) when (ex.Status == 403)
        {
            Interlocked.Exchange(ref writeDeniedUntilTicks, Environment.TickCount64 + (long)WriteDeniedBackoff.TotalMilliseconds);
            logger.LogWarning(
                "Writing rendered articles to container '{Container}' was refused ({Code}); further writes are skipped for {Minutes} minutes. Grant the host identity 'Storage Blob Data Contributor' or disable Site:Prerender:WriteBack.",
                _container.Name,
                ex.ErrorCode,
                WriteDeniedBackoff.TotalMinutes);
            return false;
        }
    }

    public async Task<IReadOnlyList<ChildEntry>> ListChildrenAsync(string prefix, CancellationToken ct = default) =>
        (await ListChildrenCoreAsync(prefix, null, ct)).Items;

    public Task<ChildListing> ListForLookaheadAsync(
        string prefix, Func<ChildEntry, LookaheadEvidence> classify, CancellationToken ct = default) =>
        ListChildrenCoreAsync(prefix, new FolderLookahead(classify), ct);

    private async Task<ChildListing> ListChildrenCoreAsync(string prefix, FolderLookahead? probe, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { prefix });

        string p = (prefix ?? string.Empty).Replace('\\', '/').TrimStart('/');
        if (!ContentKeyGuard.IsSafe(p))
        {
            return new([], Complete: true);
        }

        if (p.Length > 0 && !p.EndsWith('/'))
        {
            p += "/";
        }

        var items = new List<ChildEntry>();
        if ((await SnapshotAsync(ct))?.Release is { } release)
        {
            var folders = new HashSet<string>(StringComparer.Ordinal);
            foreach (BlobRelease.Entry entry in release.OrderedSources)
            {
                string path = entry.Path;
                if (!path.StartsWith(p, StringComparison.Ordinal)) continue;
                int slash = path.IndexOf('/', p.Length);
                string childPath = slash == -1 ? path : path[..slash];
                if (slash != -1 && !folders.Add(childPath)) continue;
                var child = new ChildEntry(childPath[p.Length..], slash != -1, childPath);
                items.Add(child);
                if (probe?.Observe(child) == true) return new(items, Complete: false);
            }
            return new(items, Complete: true);
        }
        await foreach (BlobHierarchyItem item in _container.GetBlobsByHierarchyAsync(
                           BlobTraits.None, BlobStates.None, delimiter: "/", prefix: p, cancellationToken: ct))
        {
            string entry = item.IsPrefix ? item.Prefix : item.Blob.Name;
            if (StorageLayout.IsReservedPath(entry))
            {
                continue;
            }
            string full = item.IsPrefix ? entry.TrimEnd('/') : entry;
            var child = new ChildEntry(full[(full.LastIndexOf('/') + 1)..], item.IsPrefix, full);
            items.Add(child);
            if (probe?.Observe(child) == true)
            {
                activity?.SetOutput(new { count = items.Count, complete = false });
                return new(items, Complete: false);
            }
        }

        activity?.SetOutput(new { count = items.Count });
        return new(items, Complete: true);
    }

    public async Task<string?> ReadHeadAsync(string key, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { key });

        if ((await SnapshotAsync(ct))?.Release is { } release)
        {
            var result = await DownloadSourceAsync(release, key, null, ct);
            if (result.Content is null) return null;
            using var stream = new MemoryStream(result.Content.Bytes, writable: false);
            return await FrontMatter.ReadHeadAsync(stream, ct);
        }
        if (!TryGetBlob(key, out BlobClient? blob))
        {
            return null;
        }

        try
        {
            // Ranged read: pull only the head of the blob, enough for the frontmatter block.
            Response<BlobDownloadStreamingResult> resp =
                await blob.DownloadStreamingAsync(new BlobDownloadOptions { Range = new HttpRange(0, 64 * 1024) }, ct);
            await using Stream s = resp.Value.Content;
            string? head = await FrontMatter.ReadHeadAsync(s, ct);
            activity?.SetOutput(new { found = head is not null, length = head?.Length ?? 0 });
            return head;
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
        catch (RequestFailedException ex) when (ex.Status == 416)
        {
            // A ranged read of a zero-length blob is rejected as an invalid range: the blob exists
            // and has no header. Any other failure propagates, so a transient error is never
            // mistaken for a deleted article and cached as one.
            return string.Empty;
        }
    }

    /// <summary>
    /// The blob a key names in this container, or false for a key the SDK could resolve elsewhere:
    /// it collapses dot segments when it builds the blob URI, so <c>../other/x.md</c> would address
    /// the container <c>other</c>. Keys are refused by <see cref="ContentKeyGuard"/> first, and the
    /// resulting client must still name this container.
    /// </summary>
    private bool TryGetBlob(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out BlobClient? blob)
    {
        blob = null;
        if (!ContentKeyGuard.IsSafe(key))
        {
            return false;
        }

        BlobClient candidate = _container.GetBlobClient(key);
        if (!string.Equals(candidate.BlobContainerName, _container.Name, StringComparison.Ordinal))
        {
            logger.LogWarning("Refused content key '{Key}': it resolves outside container '{Container}'.", key, _container.Name);
            return false;
        }

        blob = candidate;
        return true;
    }
}
