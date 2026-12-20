using System.Security.Cryptography;
using Diginsight.Diagnostics;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.Logging;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;

namespace Diginsight.SmartDocs.Web.ContentSources;

/// <summary>
/// Reads content from the local repo clone. Used on the developer machine so the app renders
/// straight from source with no storage credentials.
/// </summary>
public sealed class FileSystemContentSource : IContentSource, IContentLister,
    IRenderedArtifactReader, IRenderedArtifactWriter
{
    private static readonly FileExtensionContentTypeProvider ContentTypes = new();
    private readonly string _root;
    private readonly ILogger<FileSystemContentSource> logger;
    private readonly bool skipReparsePoints;

    public FileSystemContentSource(string rootPath, ILogger<FileSystemContentSource> logger, bool skipReparsePoints = false)
    {
        _root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(rootPath));
        this.logger = logger;
        this.skipReparsePoints = skipReparsePoints;
    }

    public async Task<ContentResult?> GetAsync(string contentKey, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey });

        string relative = contentKey.Replace('\\', '/').TrimStart('/');
        string full = Path.GetFullPath(Path.Combine(_root, relative));

        // Path-traversal guard: never serve outside the configured root (OWASP A01/A05).
        string boundary = _root + Path.DirectorySeparatorChar;
        if (!full.Equals(_root, StringComparison.OrdinalIgnoreCase) &&
            !full.StartsWith(boundary, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        if ((skipReparsePoints && !Desktop.DesktopViewer.IsReadable(_root, full)) || IsMetadataFileAlias(relative, full))
        {
            return null;
        }

        byte[] bytes;
        try
        {
            bytes = await File.ReadAllBytesAsync(full, ct);
        }
        catch (FileNotFoundException)
        {
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
        string contentType = ContentTypes.TryGetContentType(full, out string? mime) && mime is not null
            ? mime
            : "text/plain; charset=utf-8";
        string etag = "\"" + Convert.ToHexString(SHA1.HashData(bytes)) + "\"";
        var result = new ContentResult(bytes, contentType, etag);
        activity?.SetOutput(new { contentType, length = bytes.Length });
        return result;
    }

    public async Task<ContentValidationResult> ReadArtifactAsync(
        string contentKey, string pipelineId, string? ifNoneMatchETag, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey, pipelineId });

        if (ArtifactFile(contentKey, pipelineId) is not { } full)
        {
            return ContentValidationResult.Missing;
        }

        byte[] bytes;
        try
        {
            bytes = await File.ReadAllBytesAsync(full, ct);
        }
        catch (FileNotFoundException)
        {
            return ContentValidationResult.Missing;
        }
        catch (DirectoryNotFoundException)
        {
            return ContentValidationResult.Missing;
        }

        string etag = "\"" + Convert.ToHexString(SHA1.HashData(bytes)) + "\"";
        activity?.SetOutput(new { length = bytes.Length });
        return string.Equals(etag, ifNoneMatchETag, StringComparison.Ordinal)
            ? ContentValidationResult.Unchanged
            : ContentValidationResult.Changed(new ContentResult(bytes, "application/octet-stream", etag));
    }

    public async Task<bool> TryWriteArtifactAsync(
        string contentKey, string pipelineId, byte[] artifact, string? replaceETag, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey, pipelineId });

        if (ArtifactFile(contentKey, pipelineId) is not { } full)
        {
            return false;
        }

        string temp = full + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            if (replaceETag is not null)
            {
                if (!File.Exists(full) ||
                    !string.Equals("\"" + Convert.ToHexString(SHA1.HashData(await File.ReadAllBytesAsync(full, ct))) + "\"",
                        replaceETag, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            await File.WriteAllBytesAsync(temp, artifact, ct);
            File.Move(temp, full, overwrite: replaceETag is not null);
            return true;
        }
        catch (IOException)
        {
            // An artifact is already stored, or the file is in use: a create-only write yields.
            return false;
        }
        catch (UnauthorizedAccessException ex)
        {
            logger.LogWarning(ex, "Writing a rendered article under '{Root}' was refused.", _root);
            return false;
        }
        finally
        {
            File.Delete(temp);
        }
    }

    /// <summary>The file a rendering is stored in, or null for a key that cannot name one inside the root.</summary>
    private string? ArtifactFile(string contentKey, string pipelineId)
    {
        if (RenderedArtifacts.PathFor(contentKey, pipelineId) is not { } name)
        {
            return null;
        }

        string full = Path.GetFullPath(Path.Combine(_root, name.Replace('/', Path.DirectorySeparatorChar)));
        return full.StartsWith(_root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? full : null;
    }

    public Task<IReadOnlyList<ChildEntry>> ListChildrenAsync(string prefix, CancellationToken ct = default) =>
        Task.FromResult(ListChildrenCore(prefix, null, ct).Items);

    public Task<ChildListing> ListForLookaheadAsync(
        string prefix, Func<ChildEntry, LookaheadEvidence> classify, CancellationToken ct = default) =>
        Task.FromResult(ListChildrenCore(prefix, new FolderLookahead(classify), ct));

    private ChildListing ListChildrenCore(string prefix, FolderLookahead? probe, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { prefix });

        string rel = (prefix ?? string.Empty).Replace('\\', '/').Trim('/');
        string dir = string.IsNullOrEmpty(rel) ? _root : Path.GetFullPath(Path.Combine(_root, rel));

        string boundary = _root + Path.DirectorySeparatorChar;
        if (!dir.Equals(_root, StringComparison.OrdinalIgnoreCase) &&
            !dir.StartsWith(boundary, StringComparison.OrdinalIgnoreCase))
        {
            return new([], Complete: true);
        }

        var items = new List<ChildEntry>();
        if ((!skipReparsePoints || Desktop.DesktopViewer.IsReadable(_root, dir)) && Directory.Exists(dir))
        {
            string basePrefix = string.IsNullOrEmpty(rel) ? string.Empty : rel + "/";
            foreach (string d in Directory.EnumerateDirectories(dir))
            {
                ct.ThrowIfCancellationRequested();
                string name = Path.GetFileName(d);
                if (StorageLayout.IsReservedSegment(name) || (skipReparsePoints && !Desktop.DesktopViewer.IsReadable(_root, d)))
                {
                    continue;
                }

                items.Add(new ChildEntry(name, true, basePrefix + name));
                probe?.Observe(items[^1]);
            }

            foreach (string f in Directory.EnumerateFiles(dir))
            {
                ct.ThrowIfCancellationRequested();
                if (skipReparsePoints && !Desktop.DesktopViewer.IsReadable(_root, f))
                    continue;
                string name = Path.GetFileName(f);
                var child = new ChildEntry(name, false, basePrefix + name);
                items.Add(child);
                if (probe?.Observe(child) == true)
                {
                    activity?.SetOutput(new { count = items.Count, complete = false });
                    return new(items, Complete: false);
                }
            }
        }

        activity?.SetOutput(new { count = items.Count });
        return new(items, Complete: true);
    }

    public async Task<string?> ReadHeadAsync(string key, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { key });

        string rel = (key ?? string.Empty).Replace('\\', '/').TrimStart('/');
        string full = Path.GetFullPath(Path.Combine(_root, rel));

        string boundary = _root + Path.DirectorySeparatorChar;
        if (!full.StartsWith(boundary, StringComparison.OrdinalIgnoreCase) || !File.Exists(full)
            || (skipReparsePoints && !Desktop.DesktopViewer.IsReadable(_root, full)) || IsMetadataFileAlias(rel, full))
        {
            return null;
        }

        await using FileStream fs = File.OpenRead(full);
        string? head = await FrontMatter.ReadHeadAsync(fs, ct);
        activity?.SetOutput(new { found = head is not null, length = head?.Length ?? 0 });
        return head;
    }

    /// <summary>
    /// Blocks a filesystem alias that resolves to a metadata carrier while allowing the provider's
    /// direct, canonical lookup of the carrier.
    /// </summary>
    private static bool IsMetadataFileAlias(string requested, string full)
    {
        if (MetadataFiles.IsCarrierKey(requested))
        {
            return false;
        }

        if (MetadataFiles.IsCarrierKey(Path.GetFileName(full)))
        {
            return true;
        }

        try
        {
            FileSystemInfo? target = new FileInfo(full).ResolveLinkTarget(returnFinalTarget: true);
            return target is not null && MetadataFiles.IsCarrierKey(target.Name);
        }
        catch (FileNotFoundException)
        {
            return false;
        }
        catch (DirectoryNotFoundException)
        {
            return false;
        }
    }
}
