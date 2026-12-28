using System.Collections.Frozen;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Storage.Blobs;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Metadata;

namespace Diginsight.SmartDocs.Web.Caching;

/// <summary>The sealed inventory is the only namespace visible to an immutable reader.</summary>
internal sealed class BlobRelease
{
    internal sealed record Entry(string Path, long Length, string Md5, string Sha256);
    private sealed record Manifest(int Schema, string SpaceId, string Revision, string ContentRevision,
        string? RenderRevision, string RouteBase, string? Pipeline, long MinSourceBytes, string StartupSha256,
        string ContentSha256, string RenderSha256, Entry[] Sources, Entry[] Renders,
        string? SearchSha256, string? SearchManifestSha256);

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    private const int MaxManifestBytes = 16 * 1024 * 1024;
    private readonly Manifest manifest;
    public string SpaceId => manifest.SpaceId;
    public string RouteBase => manifest.RouteBase;
    public string Revision => manifest.Revision;
    public string StartupSha256 => manifest.StartupSha256;
    public string ContentSha256 => manifest.ContentSha256;
    public string? SearchSha256 => manifest.SearchSha256;
    public string? SearchManifestSha256 => manifest.SearchManifestSha256;
    public string? Pipeline => manifest.Pipeline;
    public string ContentRoot => StorageLayout.ContentRoot(manifest.ContentRevision);
    public StorageLayout Layout { get; }
    public FrozenDictionary<string, Entry> Sources { get; }
    public IReadOnlyList<Entry> OrderedSources => manifest.Sources;
    public FrozenDictionary<string, Entry> Renders { get; }

    private BlobRelease(Manifest data, BlobPublication pointer)
    {
        if (data.Schema != 2 || string.IsNullOrWhiteSpace(data.SpaceId) ||
            data.Revision != pointer.Revision || data.ContentRevision != pointer.ContentRevision ||
            data.RenderRevision != pointer.RenderRevision || !IsDigest(data.StartupSha256) ||
            !data.RouteBase.StartsWith('/') || data.RouteBase.Contains('\\') || !ContentKeyGuard.IsSafe(data.RouteBase) ||
            data.RouteBase.Length > 851 || data.RouteBase.AsSpan(1).Contains('/') || data.RouteBase.Any(char.IsControl) ||
            data.RouteBase.TrimEnd(' ', '.') != data.RouteBase || data.MinSourceBytes < 0 ||
            (data.RenderRevision is null ? data.Pipeline is not null || data.MinSourceBytes != 0 || data.Renders.Length != 0
                : data.Pipeline is null || !RenderedArtifacts.IsValidPipelineId(data.Pipeline) || data.Pipeline.Any(char.IsControl)) ||
            (data.SearchSha256 is null ? data.SearchManifestSha256 is not null
                : !IsDigest(data.SearchSha256) || !IsDigest(data.SearchManifestSha256)))
            throw new JsonException("Release manifest does not match its publication.");

        manifest = data;
        Layout = data.RenderRevision is null ? StorageLayout.Current : StorageLayout.WithRenders(data.RenderRevision);
        Sources = Inventory(data.Sources, data.ContentSha256);
        Renders = Inventory(data.Renders, data.RenderSha256);
        if (!Sources.Keys.Any(IsArticle) ||
            Renders.Values.Any(r => r.Length is <= 0 or > RenderedArtifacts.MaxBytes || !Sources.ContainsKey(r.Path)) ||
            Sources.Values.Any(s => Renders.ContainsKey(s.Path) !=
                (data.RenderRevision is not null && IsArticle(s.Path) && s.Length >= data.MinSourceBytes)))
            throw new JsonException("Incomplete release inventory.");
    }

    private static bool IsArticle(string key) => key.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ||
        key.EndsWith(".qmd", StringComparison.OrdinalIgnoreCase);

    public static bool IsId(string? value) => value is { Length: 32 } && value.All(char.IsAsciiHexDigitLower);
    public static bool IsDigest(string? value) => value is { Length: 64 } && value.All(char.IsAsciiHexDigitLower);
    public static string Digest(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
    public static string StartupDigest(SpacePresentation? space) =>
        Digest(JsonSerializer.SerializeToUtf8Bytes(space, JsonSerializerOptions.Web));

    private static FrozenDictionary<string, Entry> Inventory(Entry[] entries, string expected)
    {
        if (entries.Length > 50000) throw new JsonException("Oversized release inventory.");
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        string? previous = null;
        Span<byte> md5 = stackalloc byte[16];
        foreach (Entry entry in entries)
        {
            if (entry is null || string.IsNullOrEmpty(entry.Path) || entry.Path.Length > 850 ||
                entry.Path.Contains('\\') || entry.Path.Trim('/') != entry.Path || entry.Path.Any(char.IsControl) ||
                !ContentKeyGuard.IsSafe(entry.Path) || entry.Path.Split('/').Any(s => s.TrimEnd(' ', '.') != s) ||
                !seen.Add(entry.Path) || string.CompareOrdinal(previous, entry.Path) >= 0 ||
                entry.Length is < 0 or > int.MaxValue || !IsDigest(entry.Sha256) ||
                !Convert.TryFromBase64String(entry.Md5, md5, out int count) || count != 16 ||
                Convert.ToBase64String(md5) != entry.Md5)
                throw new JsonException("Invalid or unsorted release inventory entry.");
            previous = entry.Path;
            hash.AppendData(Encoding.UTF8.GetBytes(FormattableString.Invariant(
                $"{entry.Path}\t{entry.Length}\t{entry.Md5}\t{entry.Sha256}\n")));
        }
        if (Convert.ToHexStringLower(hash.GetHashAndReset()) != expected)
            throw new JsonException("Release inventory digest mismatch.");
        return entries.ToFrozenDictionary(e => e.Path, StringComparer.Ordinal);
    }

    public static async Task<BlobRelease> ReadAsync(BlobContainerClient container, BlobPublication pointer, CancellationToken ct)
    {
        var response = await container.GetBlobClient(StorageLayout.ReleaseManifest(pointer.Revision))
            .DownloadStreamingAsync(cancellationToken: ct);
        await using Stream input = response.Value.Content;
        long length = response.Value.Details.ContentLength;
        if (length is <= 0 or > MaxManifestBytes) throw new JsonException("Invalid release manifest length.");
        byte[] bytes = new byte[length];
        await input.ReadExactlyAsync(bytes, ct);
        if (Digest(bytes) != pointer.ManifestSha256) throw new JsonException("Release manifest digest mismatch.");
        return new BlobRelease(JsonSerializer.Deserialize<Manifest>(bytes, Json)
            ?? throw new JsonException("Missing release manifest."), pointer);
    }
}
