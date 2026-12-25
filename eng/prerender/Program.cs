using System.Text.Json;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Search;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Microsoft.Data.Sqlite;

// Renders staged Markdown into stored renderings (smartdocs-render/v1) for the publisher to upload:
//   Prerender pipeline
//   Prerender generate --source <root> --list <names-file> --out <dir> [--route-base /mount] [--min-source-bytes N]
//   Prerender search --source <root> --list <names-file> --out <dir> --settings <settings.json> [--render-dir <dir>]
try
{
    var renderer = new MarkdigMarkdownRenderer();

    if (args is ["pipeline"])
    {
        Console.WriteLine(renderer.PipelineId);
        return 0;
    }

    if (args.Length > 0 && args[0] is "generate" or "search")
    {
        var options = new Dictionary<string, string>(StringComparer.Ordinal);
        for (int i = 1; i < args.Length; i += 2)
        {
            if (!args[i].StartsWith("--", StringComparison.Ordinal) || i + 1 >= args.Length) return Usage();
            options[args[i]] = args[i + 1];
        }

        if (!options.TryGetValue("--source", out string? source) ||
            !options.TryGetValue("--list", out string? list) ||
            !options.TryGetValue("--out", out string? output))
        {
            return Usage();
        }

        if (args[0] == "search")
        {
            if (!options.TryGetValue("--settings", out string? settingsPath)) return Usage();
            await using var settingsFile = File.OpenRead(settingsPath);
            SearchBuildSettings settings = await JsonSerializer.DeserializeAsync<SearchBuildSettings>(settingsFile)
                ?? throw new InvalidDataException("Empty search settings.");
            SearchArtifact artifact = await SearchIndexBuilder.BuildWithRendersAsync(source, File.ReadLines(list)
                    .Where(line => !string.IsNullOrWhiteSpace(line)), settings, output,
                message => Console.Error.WriteLine("WARN: " + message), CancellationToken.None, options.GetValueOrDefault("--render-dir"));
            await using var manifest = File.Create(Path.Combine(output, "artifact.json"));
            await JsonSerializer.SerializeAsync(manifest, artifact);
            Console.WriteLine($"Search index: {artifact.Articles} article(s), {artifact.Sections} passage(s), {artifact.EncodedBytes} compressed bytes.");
            return 0;
        }

        long min = 0;
        if (options.TryGetValue("--min-source-bytes", out string? minText) &&
            (!long.TryParse(minText, out min) || min < 0))
        {
            Console.Error.WriteLine("--min-source-bytes must be a non-negative integer.");
            return 2;
        }

        string[] names = (await File.ReadAllLinesAsync(list))
            .Select(static line => line.Trim())
            .Where(static line => line.Length > 0)
            .ToArray();
        Directory.CreateDirectory(output);
        ArtifactGeneration result = await RenderedArtifactGenerator.GenerateAsync(
            source, names, options.GetValueOrDefault("--route-base"), output, min, renderer);
        await RenderedArtifactGenerator.WriteIndexAsync(Path.Combine(output, "generated.json"), result);
        foreach (string failure in result.Failed) Console.Error.WriteLine($"WARN: not rendered: {failure}");
        Console.WriteLine(
            $"Pipeline {result.PipelineId}: {result.Generated.Count} rendering(s), " +
            $"{result.BelowThreshold.Count} below the size threshold, {result.Failed.Count} failed.");
        return 0;
    }

    return Usage();
}
catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or InvalidOperationException or JsonException or SqliteException)
{
    Console.Error.WriteLine($"Prerender failed: {ex.Message}");
    return 1;
}

static int Usage()
{
    Console.Error.WriteLine(
        "Usage: Prerender pipeline | generate --source <root> --list <names-file> --out <dir> [--route-base /mount] [--min-source-bytes N]" +
        " | search --source <root> --list <names-file> --out <dir> --settings <settings.json> [--render-dir <dir>]");
    return 2;
}
