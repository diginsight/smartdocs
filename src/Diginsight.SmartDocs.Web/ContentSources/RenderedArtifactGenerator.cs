using System.Text.Json;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Microsoft.Extensions.Logging.Abstractions;

namespace Diginsight.SmartDocs.Web.ContentSources;

/// <summary>One stored rendering produced for a source article.</summary>
/// <param name="Name">Container-relative name of the article, with forward slashes.</param>
/// <param name="Artifact">Container-relative name of its stored rendering.</param>
/// <param name="SourceMd5">Base64 MD5 of the article's bytes, as storage reports it.</param>
/// <param name="SourceLength">Length of the article in bytes.</param>
public sealed record GeneratedArtifact(string Name, string Artifact, string SourceMd5, long SourceLength);

/// <summary>The outcome of generating stored renderings for a set of articles.</summary>
public sealed record ArtifactGeneration(
    string PipelineId,
    IReadOnlyList<GeneratedArtifact> Generated,
    IReadOnlyList<string> BelowThreshold,
    IReadOnlyList<string> Failed);

/// <summary>
/// Renders articles ahead of time into the stored-rendering layout a reader loads, so a publisher can
/// upload them next to the sources. It renders through <see cref="RenderedArtifacts"/>, the same code
/// a host runs on demand, which keeps a stored rendering byte-identical to a rendered one.
/// </summary>
public static class RenderedArtifactGenerator
{
    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(RenderedArtifactGenerator))) ?? NullLogger.Instance;
    /// <summary>
    /// Renders <paramref name="names"/> under <paramref name="sourceRoot"/> into
    /// <c>.smartdocs/render/&lt;pipeline&gt;/…</c> beneath <paramref name="outputRoot"/>.
    /// </summary>
    /// <param name="routeBase">The space's mount, such as <c>/learn</c>; empty or <c>/</c> when it is root-mounted.
    /// Rendered links depend on it, so a stored rendering belongs to one mount.</param>
    /// <param name="minSourceBytes">Articles smaller than this are left to be rendered on demand.</param>
    public static async Task<ArtifactGeneration> GenerateAsync(
        string sourceRoot,
        IEnumerable<string> names,
        string? routeBase,
        string outputRoot,
        long minSourceBytes,
        IMarkdownRenderer renderer,
        CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(
            logger, () => new { sourceRoot, routeBase, outputRoot, minSourceBytes });

        string pipelineId = renderer.PipelineId
            ?? throw new InvalidOperationException("The renderer does not support stored renderings.");
        if (!RenderedArtifacts.IsValidPipelineId(pipelineId))
        {
            throw new InvalidOperationException($"Pipeline id '{pipelineId}' cannot name a folder.");
        }

        string mount = (routeBase ?? string.Empty).Replace('\\', '/').Trim('/');
        string root = Path.GetFullPath(sourceRoot);
        var generated = new List<GeneratedArtifact>();
        var below = new List<string>();
        var failed = new List<string>();
        object gate = new();

        await Parallel.ForEachAsync(
            names.Where(IsArticle).Distinct(StringComparer.Ordinal),
            new ParallelOptions { CancellationToken = ct, MaxDegreeOfParallelism = Environment.ProcessorCount },
            async (name, token) =>
            {
                string normalized = name.Replace('\\', '/').Trim('/');
                string? artifactName = RenderedArtifacts.PathFor(normalized, pipelineId);
                string full = Path.GetFullPath(Path.Combine(root, normalized.Replace('/', Path.DirectorySeparatorChar)));
                if (artifactName is null || !full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                {
                    lock (gate) failed.Add(normalized);
                    return;
                }

                try
                {
                    byte[] source = await File.ReadAllBytesAsync(full, token);
                    if (source.LongLength < minSourceBytes)
                    {
                        lock (gate) below.Add(normalized);
                        return;
                    }

                    string mountedKey = mount.Length == 0 ? normalized : mount + "/" + normalized;
                    RenderedArticle article = await RenderedArtifacts.RenderAsync(renderer, mountedKey, source, token);
                    byte[] artifact = RenderedArtifacts.BuildFor(article, pipelineId, mountedKey, source);

                    string target = Path.Combine(
                        Path.GetFullPath(outputRoot), artifactName.Replace('/', Path.DirectorySeparatorChar));
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    await File.WriteAllBytesAsync(target, artifact, token);
                    lock (gate)
                    {
                        generated.Add(new GeneratedArtifact(
                            normalized, artifactName, RenderedArtifacts.Md5Of(source), source.LongLength));
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // An article that cannot be rendered fails the same way on demand; it is reported
                    // and left without a stored rendering rather than blocking the rest.
                    lock (gate) failed.Add($"{normalized}: {ex.GetType().Name}: {ex.Message}");
                }
            });

        activity?.SetOutput(new
        {
            pipelineId,
            generated = generated.Count,
            belowThreshold = below.Count,
            failed = failed.Count,
        });
        return new ArtifactGeneration(
            pipelineId,
            generated.OrderBy(static g => g.Name, StringComparer.Ordinal).ToList(),
            below.Order(StringComparer.Ordinal).ToList(),
            failed.Order(StringComparer.Ordinal).ToList());
    }

    /// <summary>Writes the index a publisher reads: one entry per generated rendering.</summary>
    public static async Task WriteIndexAsync(string path, ArtifactGeneration generation, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(
            logger, () => new { path, generation.PipelineId });

        await using FileStream stream = File.Create(path);
        await JsonSerializer.SerializeAsync(
            stream,
            new
            {
                pipeline = generation.PipelineId,
                artifacts = generation.Generated.Select(static g => new
                {
                    name = g.Name,
                    artifact = g.Artifact,
                    sourceMd5 = g.SourceMd5,
                    sourceLength = g.SourceLength,
                }),
                belowThreshold = generation.BelowThreshold,
                failed = generation.Failed,
            },
            new JsonSerializerOptions { WriteIndented = true },
            ct);
    }

    private static bool IsArticle(string name) =>
        name.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ||
        name.EndsWith(".qmd", StringComparison.OrdinalIgnoreCase);
}
