using System.Text.Json;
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
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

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
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            // Not republished yet: the legacy marker, if any, still decides. Its absence is reported as before.
        }

        return await ReadLayoutAsync(container, StorageLayout.Legacy,
            layout == StorageLayout.Legacy ? etag : null, layout == StorageLayout.Legacy ? previous : null, ct);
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
            BlobPublication? value = response.Value.Content.ToObjectFromJson<BlobPublication>(JsonOptions);
            if (value is null || value.Schema != 1 || !Guid.TryParseExact(value.Revision, "N", out _) ||
                (value.PreviousRevision is not null && !Guid.TryParseExact(value.PreviousRevision, "N", out _)) ||
                value.State is not ("ready" or "publishing") || value.Paths is null ||
                value.Paths.Length > Navigation.ContentChangeNotifier.MaxTargetedPaths ||
                value.Paths.Any(path => path is null || !ContentKeyGuard.IsSafe(path)))
            {
                throw new JsonException("Invalid Blob publication marker.");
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
