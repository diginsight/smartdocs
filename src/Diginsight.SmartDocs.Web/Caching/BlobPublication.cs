using System.Text.Json;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Diginsight.SmartDocs.Web.ContentSources;

namespace Diginsight.SmartDocs.Web.Caching;

/// <summary>Durable publication boundary, written by publishers, never by reader hosts.</summary>
public sealed record BlobPublication(
    int Schema, string Revision, string? PreviousRevision, string State, string[] Paths, string Publisher)
{
    public const string BlobName = "_smartdocs/revision.json";
    public const string ReservedFolder = "_smartdocs";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public static async Task<(BlobPublication Publication, ETag ETag)> ReadAsync(
        BlobContainerClient container, ETag? etag, BlobPublication? previous, CancellationToken ct)
    {
        try
        {
            var options = new BlobDownloadOptions
            {
                Conditions = etag is { } tag ? new BlobRequestConditions { IfNoneMatch = tag } : null,
            };
            Response<BlobDownloadResult> response = await container.GetBlobClient(BlobName).DownloadContentAsync(options, ct);
            if (response.GetRawResponse().Status == 304 && previous is not null && etag is not null)
            {
                return (previous, etag.Value);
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
            return (value, response.Value.Details.ETag);
        }
        catch (RequestFailedException ex) when (ex.Status == 304 && previous is not null && etag is not null)
        {
            return (previous, etag.Value);
        }
    }
}

public sealed class BlobPublicationUnavailableException(string message, Exception? inner = null)
    : IOException(message, inner);
