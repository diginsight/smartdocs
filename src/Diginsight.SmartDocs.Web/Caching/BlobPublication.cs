using System.Text.Json;
using System.Text.Json.Serialization;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.ContentSources;
using Microsoft.Extensions.Logging.Abstractions;

namespace Diginsight.SmartDocs.Web.Caching;

/// <summary>Durable publication boundary, written by publishers, never by reader hosts.</summary>
public sealed record BlobPublication(
    int Schema, string Revision, string? PreviousRevision, string State, string[] Paths, string Publisher)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ContentRevision { get; init; }
    public string? RenderRevision { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? ManifestSha256 { get; init; }
    public string? PreviousManifestSha256 { get; init; }
    [JsonIgnore]
    internal BlobRelease? Release { get; init; }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        AllowDuplicateProperties = false,
        NumberHandling = JsonNumberHandling.Strict,
    };

    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(BlobPublication))) ?? NullLogger.Instance;

    /// <summary>
    /// Reads the marker of the current layout, or of the legacy layout when the container has not been
    /// republished since. A publisher creates the current marker before it changes any content, so
    /// whenever it exists it decides. The layout returned is the one every reserved object of this
    /// revision is read from. <paramref name="etag"/> and <paramref name="previous"/> are only reused
    /// for the same <paramref name="layout"/>.
    /// </summary>
    public static async Task<(BlobPublication Publication, ETag ETag, StorageLayout Layout)> ReadAsync(
        BlobContainerClient container, StorageLayout? layout, ETag? etag, BlobPublication? previous, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(
            logger, () => new { containerName = container.Name, layout = layout?.Name });

        try
        {
            return await ReadLayoutAsync(container, StorageLayout.Current,
                layout == StorageLayout.Current ? etag : null, layout == StorageLayout.Current ? previous : null, ct);
        }
        catch (RequestFailedException ex) when (ex.Status == 404 && previous?.Schema != 2)
        {
            // Not republished yet: the legacy marker, if any, still decides. Its absence is reported as before.
        }

        var legacy = await ReadLayoutAsync(container, StorageLayout.Legacy,
            layout == StorageLayout.Legacy ? etag : null, layout == StorageLayout.Legacy ? previous : null, ct);
        // A cold host must not serve an obsolete legacy policy if a migrated pointer disappears.
        await foreach (var item in container.GetBlobsByHierarchyAsync(BlobTraits.None, BlobStates.None, delimiter: "/", prefix: StorageLayout.Root + "/",
            cancellationToken: ct))
            if (item.Prefix is ".smartdocs/releases/" or ".smartdocs/content/" or ".smartdocs/renders/")
                throw new JsonException("Missing immutable publication pointer.");
        return legacy;
    }

    private static async Task<(BlobPublication Publication, ETag ETag, StorageLayout Layout)> ReadLayoutAsync(
        BlobContainerClient container, StorageLayout layout, ETag? etag, BlobPublication? previous, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(
            logger, () => new { containerName = container.Name, layout = layout.Name });

        try
        {
            var options = new BlobDownloadOptions
            {
                Conditions = etag is { } tag ? new BlobRequestConditions { IfNoneMatch = tag } : null,
            };
            Response<BlobDownloadResult> response =
                await container.GetBlobClient(layout.MarkerBlob).DownloadContentAsync(options, ct);
            if (response.GetRawResponse().Status == 304 && previous is not null && etag is not null)
            {
                activity?.SetOutput(new { notModified = true });
                return (previous, etag.Value, layout);
            }
            using JsonDocument json = JsonDocument.Parse(response.Value.Content.ToMemory());
            var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (json.RootElement.ValueKind != JsonValueKind.Object ||
                json.RootElement.EnumerateObject().Any(p => !keys.Add(p.Name)))
                throw new JsonException("Invalid or duplicate publication property.");
            BlobPublication? value = json.RootElement.Deserialize<BlobPublication>(JsonOptions);
            if (value is null || value.Schema is not (1 or 2) || !Guid.TryParseExact(value.Revision, "N", out _) ||
                value.Schema == 1 && (value.ContentRevision is not null || value.RenderRevision is not null ||
                    value.ManifestSha256 is not null || value.PreviousManifestSha256 is not null) ||
                (value.PreviousRevision is not null && !Guid.TryParseExact(value.PreviousRevision, "N", out _)) ||
                value.State is not ("ready" or "publishing") || value.Paths is null ||
                value.Paths.Length > Navigation.ContentChangeNotifier.MaxTargetedPaths ||
                value.Paths.Any(path => path is null || !ContentKeyGuard.IsSafe(path)))
            {
                throw new JsonException("Invalid Blob publication marker.");
            }
            if (value.Schema == 2)
            {
                if (layout != StorageLayout.Current || value.State != "ready" || value.Paths.Length != 0 || keys.Count != 10 ||
                    json.RootElement.EnumerateObject().Any(p => p.Name is not ("schema" or "revision" or "previousRevision" or
                        "state" or "paths" or "publisher" or "contentRevision" or "renderRevision" or "manifestSha256" or "previousManifestSha256")) ||
                    string.IsNullOrWhiteSpace(value.Publisher) || !BlobRelease.IsId(value.Revision) ||
                    !BlobRelease.IsId(value.ContentRevision) || !BlobRelease.IsDigest(value.ManifestSha256) ||
                    (value.PreviousRevision is null ? value.PreviousManifestSha256 is not null :
                        !BlobRelease.IsId(value.PreviousRevision) || value.PreviousRevision == value.Revision ||
                        !BlobRelease.IsDigest(value.PreviousManifestSha256)) ||
                    value.RenderRevision is not null && !BlobRelease.IsId(value.RenderRevision))
                    throw new JsonException("Invalid immutable release pointer.");
                try
                {
                    value = value with { Release = await BlobRelease.ReadAsync(container, value, ct) };
                }
                catch (RequestFailedException ex) when (ex.Status == 404)
                {
                    // Only a missing pointer, never a missing active manifest, permits legacy lookup.
                    throw new JsonException("Missing active release manifest.", ex);
                }
            }
            activity?.SetOutput(new { notModified = false, value.Revision, value.State, pathCount = value.Paths.Length });
            return (value, response.Value.Details.ETag, layout);
        }
        catch (RequestFailedException ex) when (ex.Status == 304 && previous is not null && etag is not null)
        {
            activity?.SetOutput(new { notModified = true });
            return (previous, etag.Value, layout);
        }
    }
}

public sealed class BlobPublicationUnavailableException(string message, Exception? inner = null)
    : IOException(message, inner);
