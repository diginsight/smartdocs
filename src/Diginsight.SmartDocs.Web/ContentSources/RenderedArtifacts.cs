using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Endpoints;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Microsoft.Extensions.Logging.Abstractions;

namespace Diginsight.SmartDocs.Web.ContentSources;

/// <summary>
/// Optional source capability: read a stored rendering of an article. A source that does not
/// implement it is read the way it always was, from the Markdown. Keys are the source's own keys.
/// </summary>
public interface IRenderedArtifactReader
{
    /// <summary>
    /// False when this source cannot hold renderings for <paramref name="contentKey"/>, for instance a
    /// wrapper over a space whose store has no such capability; the key is then read as it always was,
    /// without asking. The default is true.
    /// </summary>
    bool SupportsArtifacts(string contentKey) => true;

    /// <summary>
    /// Reads the stored rendering of <paramref name="contentKey"/> made by <paramref name="pipelineId"/>.
    /// With an ETag, answers <see cref="ContentValidationResult.Unchanged"/> when it still matches.
    /// Missing when there is none.
    /// </summary>
    Task<ContentValidationResult> ReadArtifactAsync(
        string contentKey, string pipelineId, string? ifNoneMatchETag, CancellationToken ct = default);
}

/// <summary>
/// Optional source capability: store a rendering of an article. Never required: a source without it
/// simply renders on demand.
/// </summary>
public interface IRenderedArtifactWriter
{
    /// <summary>False when renderings of <paramref name="contentKey"/> cannot be stored here. The default is true.</summary>
    bool SupportsArtifacts(string contentKey) => true;

    /// <summary>
    /// Stores <paramref name="artifact"/>. With no <paramref name="replaceETag"/> the write only
    /// succeeds when nothing is stored yet, so a publisher's artifact is never overwritten; with one,
    /// it replaces exactly that version. Returns false when the condition did not hold or the store
    /// refused the write.
    /// </summary>
    Task<bool> TryWriteArtifactAsync(
        string contentKey, string pipelineId, byte[] artifact, string? replaceETag, CancellationToken ct = default);
}

/// <summary>The identity and provenance of a stored rendering.</summary>
public sealed record RenderedArtifactHeader(
    string Schema,
    string Pipeline,
    string Key,
    string ContentDir,
    long SourceLength,
    string SourceMd5,
    ArticleHead Head);

/// <summary>A parsed stored rendering: its header, its page, and the exact bytes the page serves as.</summary>
public sealed record RenderedArtifact(
    RenderedArtifactHeader Header,
    RenderedPage Page,
    byte[] ResponseBytes,
    string ResponseETag);

/// <summary>
/// The stored-rendering format, <c>smartdocs-render/v1</c>: one JSON header line, a line feed, then
/// the article's response body byte for byte. Serving that body unchanged keeps the response and
/// its entity tag identical to a rendering made on demand.
/// </summary>
public static class RenderedArtifacts
{
    public const string Extension = ".render";
    public const string Schema = "smartdocs-render/v1";

    /// <summary>Upper bound on a stored rendering a reader will accept.</summary>
    public const int MaxBytes = 32 * 1024 * 1024;

    private static readonly Regex PipelineIdRx = new("^[A-Za-z0-9][A-Za-z0-9._-]{0,63}$", RegexOptions.Compiled);

    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(RenderedArtifacts))) ?? NullLogger.Instance;

    public static bool IsValidPipelineId(string? pipelineId) =>
        pipelineId is not null && PipelineIdRx.IsMatch(pipelineId);

    /// <summary>
    /// The container-relative name of the rendering of <paramref name="sourceKey"/>, or null for a key
    /// or pipeline id that cannot name one. Renderings live under <see cref="StorageLayout.RenderRoot"/>
    /// of <paramref name="layout"/>, by default the current one.
    /// </summary>
    public static string? PathFor(string sourceKey, string pipelineId, StorageLayout? layout = null)
    {
        if (!IsValidPipelineId(pipelineId) || !ContentKeyGuard.IsSafe(sourceKey))
        {
            return null;
        }

        string key = sourceKey.Replace('\\', '/').Trim('/');
        return key.Length == 0 ? null : $"{(layout ?? StorageLayout.Current).RenderRoot}/{pipelineId}/{key}{Extension}";
    }

    public static string ContentDirOf(string contentKey) =>
        contentKey.Contains('/') ? contentKey[..contentKey.LastIndexOf('/')] : string.Empty;

    public static string Md5Of(byte[] bytes) => Convert.ToBase64String(MD5.HashData(bytes));

    public static byte[] Build(RenderedArtifactHeader header, byte[] responseBytes)
    {
        byte[] head = JsonSerializer.SerializeToUtf8Bytes(header);
        byte[] result = new byte[head.Length + 1 + responseBytes.Length];
        head.CopyTo(result, 0);
        result[head.Length] = (byte)'\n';
        responseBytes.CopyTo(result, head.Length + 1);
        return result;
    }

    /// <summary>Parses a stored rendering, or returns null when it is malformed in any way.</summary>
    public static RenderedArtifact? TryParse(byte[] bytes)
    {
        int separator = Array.IndexOf(bytes, (byte)'\n');
        if (separator <= 0 || separator == bytes.Length - 1)
        {
            return null;
        }

        try
        {
            RenderedArtifactHeader? header =
                JsonSerializer.Deserialize<RenderedArtifactHeader>(bytes.AsSpan(0, separator));
            byte[] body = bytes[(separator + 1)..];
            RenderedPage? page = JsonSerializer.Deserialize<RenderedPage>(body);
            return header is { Schema: not null, Pipeline: not null, Key: not null, ContentDir: not null, Head: not null }
                   && page is { Html: not null, Title: not null, Toc: not null }
                ? new RenderedArtifact(header, page, body, HttpValidators.Tag(body))
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>True when the rendering is of this key, by this pipeline, as it would be rendered here.</summary>
    public static bool Matches(RenderedArtifact artifact, string pipelineId, string contentKey) =>
        string.Equals(artifact.Header.Schema, Schema, StringComparison.Ordinal) &&
        string.Equals(artifact.Header.Pipeline, pipelineId, StringComparison.Ordinal) &&
        string.Equals(artifact.Header.Key, contentKey, StringComparison.Ordinal) &&
        string.Equals(artifact.Header.ContentDir, ContentDirOf(contentKey), StringComparison.Ordinal);

    /// <summary>Renders Markdown bytes into everything an article response needs, as every host does.</summary>
    public static async Task<RenderedArticle> RenderAsync(
        IMarkdownRenderer renderer, string contentKey, byte[] sourceBytes, CancellationToken ct = default,
        DocumentTelemetry.Retrieval? retrieval = null)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey });

        retrieval?.Stage("render");
        string leadingText = await FrontMatter.ReadHeadAsync(new MemoryStream(sourceBytes, writable: false), ct);
        ArticleHead head = FrontMatter.ParseHead(leadingText);
        RenderedPage page = renderer.Render(Encoding.UTF8.GetString(sourceBytes), ContentDirOf(contentKey));
        retrieval?.Stage("serialize");
        byte[] responseBytes = JsonSerializer.SerializeToUtf8Bytes(page);
        activity?.SetOutput(new { sourceLength = sourceBytes.Length, responseLength = responseBytes.Length });
        return new RenderedArticle(head, page, responseBytes, HttpValidators.Tag(responseBytes));
    }

    /// <summary>The stored form of a rendering, ready to write.</summary>
    public static byte[] BuildFor(
        RenderedArticle article, string pipelineId, string contentKey, byte[] sourceBytes) =>
        Build(
            new RenderedArtifactHeader(
                Schema, pipelineId, contentKey, ContentDirOf(contentKey),
                sourceBytes.LongLength, Md5Of(sourceBytes), article.Head),
            article.ResponseBytes);
}

/// <summary>An article rendered for delivery.</summary>
public sealed record RenderedArticle(ArticleHead Head, RenderedPage Page, byte[] ResponseBytes, string ResponseETag);
