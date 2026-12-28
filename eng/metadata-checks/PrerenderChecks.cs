using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Diginsight.SmartCache;
using Diginsight.SmartCache.Externalization;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Rendering;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.Extensions.Logging.Abstractions;
using static MetadataRegressionChecks;

/// <summary>Stored renderings: format, key guard, providers, generator, options and the read path.</summary>
internal static class PrerenderChecks
{
    private const string Small = "---\ntitle: Small\n---\n\n# Small\n\nSee [other](other.md).\n";

    // sha256 of the serialized page for GoldenMarkdown. It pins what a pipeline version produces: if this
    // fails, rendering changed, so raise MarkdigMarkdownRenderer.PipelineVersion and re-pin the value.
    private const string GoldenMarkdown =
        "---\ntitle: Golden\n---\n\n# Golden\n\nText with `code`, a [link](../x.md), ![alt](p.png).\n\n| A | B |\n|---|---|\n| 1 | 2 |\n";
    private const string GoldenSha256 = "0CE6233278891A1BCFBD2C7673F4F60E3B58C1E599196C0D9B171EACCF3D2293";

    public static async Task RunAsync()
    {
        OptionsAndPolicy();
        FormatAndKeys();
        RelativeHtmlImages();
        await PipelineIsPinnedAsync();
        await FlagOffKeepsTheReadPathAsync();
        await HitNeedsNoSourceReadAsync();
        await MissRendersAndWritesBackAsync();
        await WriteBackIsConservativeAsync();
        await UnusableArtifactsAreReplacedAsync();
        await ReadErrorsFallBackAsync();
        await ArtifactsRevalidateAsync();
        await NavigationHeadPromotesThroughArtifactAsync();
        await FileSystemProviderAsync();
        await WarmupAsync();
        await GeneratorAsync();
        Console.WriteLine("PASS: rendered-artifact format, read path, write-back, providers and generator regression checks.");
    }

    private static void OptionsAndPolicy()
    {
        Throws<InvalidOperationException>(() => new SitePrerenderOptions { MinSourceBytes = -1 }.Validate("Site:Prerender"),
            "A negative site threshold is rejected at start-up.");
        Throws<InvalidOperationException>(() => new SpacePrerenderOptions { MinSourceBytes = -5 }.Validate("Site:Spaces:x:Prerender"),
            "A negative space threshold is rejected at start-up.");
        new SpacePrerenderOptions().Validate("Site:Spaces:x:Prerender");

        var defaults = new SiteOptions();
        Assert(!defaults.Prerender.Enabled && !defaults.Prerender.WriteBack && defaults.Prerender.MinSourceBytes == 0 &&
               !defaults.Rendering.WarmupOnStart, "Every prerender flag is off unless configured.");

        var docs = new SpaceOptions { Id = "docs", RouteBase = "/docs", Title = "Docs", Source = "FileSystem" };
        var other = new SpaceOptions { Id = "other", RouteBase = "/other", Title = "Other", Source = "FileSystem" };
        var spaces = new SpaceRegistry([docs, other]);

        var site = new SiteOptions();
        Assert(!new PrerenderPolicy(site, spaces).For("docs/a.md").Read, "Off by default for every space.");

        site.Prerender = new SitePrerenderOptions { Enabled = true, WriteBack = true, MinSourceBytes = 100 };
        PrerenderSettings inherited = new PrerenderPolicy(site, spaces).For("docs/a.md");
        Assert(inherited is { Read: true, WriteBack: true, MinSourceBytes: 100 }, "A space inherits the site's settings.");
        Assert(!new PrerenderPolicy(site, spaces).For("nowhere/a.md").Read, "A key no space claims is never prerendered.");

        docs.Prerender = new SpacePrerenderOptions { WriteBack = false, MinSourceBytes = 7 };
        PrerenderSettings overridden = new PrerenderPolicy(site, spaces).For("docs/a.md");
        Assert(overridden is { Read: true, WriteBack: false, MinSourceBytes: 7 }, "A space overrides single keys and inherits the rest.");
        Assert(new PrerenderPolicy(site, spaces).For("other/a.md") is { Read: true, WriteBack: true, MinSourceBytes: 100 },
            "Another space is unaffected by the override.");

        docs.Prerender = new SpacePrerenderOptions { Enabled = false };
        Assert(!new PrerenderPolicy(site, spaces).For("docs/a.md").Read, "A space can opt out of a site that enabled it.");

        docs.Prerender = new SpacePrerenderOptions { Enabled = true };
        site.Prerender = new SitePrerenderOptions { Enabled = false, WriteBack = true };
        Assert(new PrerenderPolicy(site, spaces).For("docs/a.md").Read, "A space can opt in on a site that did not enable it.");
        Assert(!new PrerenderPolicy(site, spaces).For("other/a.md").Read, "Opting in one space leaves the others off.");
    }

    private static void FormatAndKeys()
    {
        Assert(RenderedArtifacts.IsValidPipelineId("p1-markdig-1.2.3") && !RenderedArtifacts.IsValidPipelineId("../x") &&
               !RenderedArtifacts.IsValidPipelineId("") && !RenderedArtifacts.IsValidPipelineId(null) &&
               !RenderedArtifacts.IsValidPipelineId("a/b") && !RenderedArtifacts.IsValidPipelineId(".hidden"),
            "A pipeline id must be usable as a single folder name.");
        Assert(RenderedArtifacts.PathFor("sub/a.md", "p1") == ".smartdocs/render/p1/sub/a.md.render" &&
               RenderedArtifacts.PathFor("sub/a.md", "p1", StorageLayout.Legacy) == ".render/p1/sub/a.md.render", "Stored renderings mirror source paths.");
        Assert(RenderedArtifacts.PathFor("../a.md", "p1") is null && RenderedArtifacts.PathFor(".render/p1/a.md", "p1") is null &&
               RenderedArtifacts.PathFor(".smartdocs/render/p1/a.md", "p1") is null &&
               RenderedArtifacts.PathFor("a.md", "../p1") is null && RenderedArtifacts.PathFor("", "p1") is null,
            "Keys that could escape or address the reserved folder have no stored rendering.");

        foreach (string key in new[]
        {
            ".render/p1/a.md.render", "docs/.render/p1/a.md.render", "docs/.RENDER/x.md", ".render./x.md", ".render /x.md",
            "docs/_smartdocs/x.md", ".smartdocs/revision.json", ".smartdocs/render/p1/a.md.render", "docs/.smartdocs/x.md",
            ".SMARTDOCS/x.md", ".smartdocs./x.md", ".smartdocs /x.md", "_smartdocs/search/v1/x.md",
        })
        {
            Assert(!ContentKeyGuard.IsSafe(key), $"The reserved folders are never content: {key}");
        }
        Assert(ContentKeyGuard.IsSafe("docs/rendering/a.md") && ContentKeyGuard.IsSafe("docs/.render-notes/a.md") &&
               ContentKeyGuard.IsSafe("docs/smartdocs/a.md") && ContentKeyGuard.IsSafe("docs/.smartdocs-notes/a.md"),
            "Ordinary names stay readable.");

        var header = new RenderedArtifactHeader(
            RenderedArtifacts.Schema, "p1", "docs/a.md", "docs", 12, "AAAA", new ArticleHead("T", false, "A", null));
        byte[] body = JsonSerializer.SerializeToUtf8Bytes(new RenderedPage("<p>x</p>", "T", [], 1));
        byte[] stored = RenderedArtifacts.Build(header, body);
        RenderedArtifact? parsed = RenderedArtifacts.TryParse(stored);
        Assert(parsed is not null && parsed.ResponseBytes.SequenceEqual(body) && parsed.Header.Key == "docs/a.md" &&
               parsed.Header.Head.Title == "T", "A stored rendering parses back to its header and the exact body.");
        Assert(RenderedArtifacts.Matches(parsed!, "p1", "docs/a.md") && !RenderedArtifacts.Matches(parsed!, "p2", "docs/a.md") &&
               !RenderedArtifacts.Matches(parsed!, "p1", "docs/b.md") && !RenderedArtifacts.Matches(parsed!, "p1", "other/a.md"),
            "A rendering is only usable for its own key, mount and pipeline.");
        Assert(RenderedArtifacts.TryParse([]) is null && RenderedArtifacts.TryParse("no newline"u8.ToArray()) is null &&
               RenderedArtifacts.TryParse("{}\n"u8.ToArray()) is null && RenderedArtifacts.TryParse("{}\nnot json"u8.ToArray()) is null &&
               RenderedArtifacts.TryParse(stored[..(stored.Length / 2)]) is null && RenderedArtifacts.TryParse("\n{}"u8.ToArray()) is null,
            "Malformed stored renderings are rejected, never thrown.");
    }

    private static void RelativeHtmlImages()
    {
        var renderer = new MarkdigMarkdownRenderer();
        const string folder = "manual/01-guides/topic";
        string html = renderer.Render("""
            <a href="../assets/front.png"><img src="../assets/front.png" width="720" alt="Front"></a><br>

            <figure>
              <a href="/other"><IMG alt="An example with src='text'" data-src="lazy" SRC='assets/a.svg?v=1&amp;b=2#view'></a>
            </figure>

            ![Other](../assets/front.png)
            """, folder).Html;
        const string image = "/_content/manual/01-guides/assets/front.png";
        Assert(html.Contains($"<a href=\"{image}\"><img src=\"{image}\" width=\"720\" alt=\"Front\"></a>") &&
               html.Contains($"<img src=\"{image}\" alt=\"Other\""),
            "Linked HTML and Markdown images share the source directory and mount, including the full-size link.");
        Assert(html.Contains("""<a href="/other"><IMG alt="An example with src='text'" data-src="lazy" SRC='/_content/manual/01-guides/topic/assets/a.svg?v=1&amp;b=2#view'>"""),
            "Block HTML keeps other attributes, link targets, query strings and SVG fragments.");

        string untouched = """
            <div>
            <img src="/logo.svg"><img src="//example.org/p.png"><img src="https://example.org/p.png"><img src="data:image/png;base64,AA==">
            <!-- <img src="hidden.png"> -->
            <script>const example = '<img src="sample.png">';</script>
            <a href="other.md">Other page</a>
            </div>
            """;
        Assert(renderer.Render(untouched, folder).Html.Trim() == untouched.ReplaceLineEndings("\n") &&
               !renderer.Render("`<img src=\"sample.png\">`", folder).Html.Contains("/_content/"),
            "Only relative image URLs in actual tags are rewritten, not examples or other links.");
    }

    private static async Task PipelineIsPinnedAsync()
    {
        var renderer = new MarkdigMarkdownRenderer();
        Assert(renderer.PipelineId is { } id && id.StartsWith($"p{MarkdigMarkdownRenderer.PipelineVersion}-markdig-", StringComparison.Ordinal) &&
               RenderedArtifacts.IsValidPipelineId(id), "The pipeline id carries the pipeline version and the renderer version.");

        RenderedArticle first = await RenderedArtifacts.RenderAsync(renderer, "docs/golden.md", Encoding.UTF8.GetBytes(GoldenMarkdown));
        RenderedArticle second = await RenderedArtifacts.RenderAsync(renderer, "docs/golden.md", Encoding.UTF8.GetBytes(GoldenMarkdown));
        Assert(first.ResponseBytes.SequenceEqual(second.ResponseBytes) && first.ResponseETag == second.ResponseETag,
            "Rendering is deterministic.");
        string hash = Convert.ToHexString(SHA256.HashData(first.ResponseBytes));
        Assert(hash == GoldenSha256, $"Rendering changed. Raise MarkdigMarkdownRenderer.PipelineVersion, then pin {hash}.");
    }

    private static async Task FlagOffKeepsTheReadPathAsync()
    {
        Rig baseline = Rig.Create(policy: false);
        CachedContentSource.CachedArticleRecord reference = await baseline.Cached.GetArticleRecordAsync("docs/a.md");
        await baseline.Cached.GetArticleRecordAsync("docs/a.md");

        foreach (Rig off in new[]
        {
            Rig.Create(new SitePrerenderOptions { Enabled = false, WriteBack = true }),
            Rig.Create(new SitePrerenderOptions { Enabled = false }, new SpacePrerenderOptions { WriteBack = true }),
        })
        {
            off.Store.Artifacts[off.PathOf("a.md")] = await off.BuildArtifactAsync("docs/a.md");
            CachedContentSource.CachedArticleRecord record = await off.Cached.GetArticleRecordAsync("docs/a.md");
            await off.Cached.GetArticleRecordAsync("docs/a.md");
            Assert(off.Store.ArtifactReads.Count == 0 && off.Store.ArtifactWrites.Count == 0 && off.Scheduler.Pending == 0,
                "With prerendering off no stored rendering is requested, even when one exists, and nothing is written.");
            Assert(off.Store.SourceReads.SequenceEqual(baseline.Store.SourceReads) && off.Store.SourceChecks.Count == 0,
                "With prerendering off the source is read exactly as without the feature.");
            Assert(record.Content is not null && record.ArtifactETag is null && record.ResponseETag == reference.ResponseETag &&
                   record.ResponseBytes!.SequenceEqual(reference.ResponseBytes!), "With prerendering off the record is the usual one.");
        }
    }

    private static async Task HitNeedsNoSourceReadAsync()
    {
        Rig plain = Rig.Create(policy: false);
        CachedContentSource.CachedArticleRecord reference = await plain.Cached.GetArticleRecordAsync("docs/a.md");

        Rig rig = Rig.Create(new SitePrerenderOptions { Enabled = true, WriteBack = true });
        rig.Store.Artifacts[rig.PathOf("a.md")] = await rig.BuildArtifactAsync("docs/a.md");
        CachedContentSource.CachedArticleRecord hit = await rig.Cached.GetArticleRecordAsync("docs/a.md");
        Assert(rig.Store.SourceReads.Count == 0 && rig.Store.SourceChecks.Count == 0 && rig.Store.ArtifactReads.Count == 1,
            "A stored rendering is served with one read and no source read.");
        Assert(hit.Exists && hit.Content is null && hit.ArtifactETag is not null && hit.HasFullRepresentation(),
            "The record is backed by the stored rendering.");
        Assert(hit.ResponseETag == reference.ResponseETag && hit.ResponseBytes!.SequenceEqual(reference.ResponseBytes!) &&
               hit.Head.Title == reference.Head.Title && hit.Page!.Html == reference.Page!.Html,
            "A stored rendering is byte-identical to rendering on demand, entity tag included.");

        await rig.Cached.GetArticleRecordAsync("docs/a.md");
        Assert(rig.Store.ArtifactReads.Count == 1 && rig.Scheduler.Pending == 0, "A warm entry reads nothing and writes nothing.");

        ContentResult? raw = await rig.Cached.GetAsync("docs/a.md");
        Assert(raw is not null && raw.Bytes.SequenceEqual(Encoding.UTF8.GetBytes(Small)) && rig.Store.SourceReads.Count == 1,
            "Raw delivery of a prerendered article still serves the source, read on demand.");

        Rig absent = Rig.Create(new SitePrerenderOptions { Enabled = true });
        Assert(await absent.Cached.GetArticleRecordAsync("docs/missing.md") is { Exists: false } &&
               absent.Store.ArtifactReads.Count == 1 && absent.Store.SourceReads.Count == 1,
            "A missing article is still reported missing when prerendering is on.");
    }

    private static async Task MissRendersAndWritesBackAsync()
    {
        Rig noWrite = Rig.Create(new SitePrerenderOptions { Enabled = true });
        CachedContentSource.CachedArticleRecord served = await noWrite.Cached.GetArticleRecordAsync("docs/a.md");
        Assert(served.Content is not null && noWrite.Store.ArtifactReads.Count == 1 && noWrite.Store.SourceReads.Count == 1 &&
               noWrite.Scheduler.Pending == 0 && noWrite.Store.ArtifactWrites.Count == 0,
            "A missing stored rendering falls back to the source and, without write-back, writes nothing.");

        Rig rig = Rig.Create(new SitePrerenderOptions { Enabled = true, WriteBack = true });
        CachedContentSource.CachedArticleRecord record = await rig.Cached.GetArticleRecordAsync("docs/a.md");
        Assert(record.Content is not null && rig.Store.Artifacts.Count == 0 && rig.Scheduler.Pending == 1,
            "Write-back is queued behind the response, not performed in it.");
        await rig.Scheduler.RunAsync();
        Assert(rig.Store.Artifacts.TryGetValue(rig.PathOf("a.md"), out byte[]? stored) &&
               RenderedArtifacts.TryParse(stored) is { } parsed &&
               RenderedArtifacts.Matches(parsed, rig.PipelineId, "docs/a.md") &&
               parsed.ResponseBytes.SequenceEqual(record.ResponseBytes!) && parsed.ResponseETag == record.ResponseETag &&
               parsed.Header.SourceMd5 == RenderedArtifacts.Md5Of(Encoding.UTF8.GetBytes(Small)),
            "The stored rendering is the one just served, bound to the source it came from.");
        Assert(rig.Store.ArtifactWrites.Single().ReplaceETag is null, "A missing rendering is stored create-only.");

        Rig next = Rig.Create(new SitePrerenderOptions { Enabled = true, WriteBack = true }, store: rig.Store);
        next.Store.SourceReads.Clear();
        await next.Cached.GetArticleRecordAsync("docs/a.md");
        Assert(next.Store.SourceReads.Count == 0 && next.Scheduler.Pending == 0,
            "A later cold start, with a new cache, loads the stored rendering and reads no source.");
    }

    private static async Task WriteBackIsConservativeAsync()
    {
        var options = new SitePrerenderOptions { Enabled = true, WriteBack = true };

        Rig changed = Rig.Create(options);
        await changed.Cached.GetArticleRecordAsync("docs/a.md");
        changed.Store.Files["a.md"] = Small + "\nEdited.\n";
        await changed.Scheduler.RunAsync();
        Assert(changed.Store.Artifacts.Count == 0, "A rendering is not stored once its source has changed.");

        Rig invalidated = Rig.Create(options);
        await invalidated.Cached.GetArticleRecordAsync("docs/a.md");
        invalidated.Tracker.Invalidate(new ContentPathInvalidationRule("docs/a.md"));
        await invalidated.Scheduler.RunAsync();
        Assert(invalidated.Store.Artifacts.Count == 0, "A rendering is not stored after an invalidation for its path.");

        Rig raced = Rig.Create(options);
        await raced.Cached.GetArticleRecordAsync("docs/a.md");
        byte[] publisher = await raced.BuildArtifactAsync("docs/a.md");
        raced.Store.Artifacts[raced.PathOf("a.md")] = publisher;
        await raced.Scheduler.RunAsync();
        Assert(raced.Store.Artifacts[raced.PathOf("a.md")].SequenceEqual(publisher),
            "A publisher's rendering stored in the meantime is never overwritten.");

        string big = Small + new string('x', 6000);
        Rig sized = Rig.Create(new SitePrerenderOptions { Enabled = true, WriteBack = true, MinSourceBytes = 5000 });
        sized.Store.Files["big.md"] = big;
        await sized.Cached.GetArticleRecordAsync("docs/a.md");
        Assert(sized.Scheduler.Pending == 0, "An article below the threshold is not stored.");
        await sized.Cached.GetArticleRecordAsync("docs/big.md");
        Assert(sized.Scheduler.Pending == 1, "An article at or above the threshold is stored.");

        Rig refused = Rig.Create(options);
        refused.Store.RefuseWrites = true;
        CachedContentSource.CachedArticleRecord record = await refused.Cached.GetArticleRecordAsync("docs/a.md");
        await refused.Scheduler.RunAsync();
        Assert(record.Content is not null && refused.Store.Artifacts.Count == 0, "A refused write never affects the response.");

        Rig noScheduler = Rig.Create(options, scheduler: false);
        Assert((await noScheduler.Cached.GetArticleRecordAsync("docs/a.md")).Content is not null &&
               noScheduler.Store.ArtifactWrites.Count == 0, "Without a write-back queue the article is simply served.");

        Rig modest = Rig.Create(options, readOnlyStore: true);
        Assert((await modest.Cached.GetArticleRecordAsync("docs/a.md")).Content is not null && modest.Scheduler.Pending == 0 &&
               modest.Store.ArtifactReads.Count == 0 && modest.Store.SourceReads.SequenceEqual(["a.md"]),
            "A source without the capability is read exactly as it always was, with no stored-rendering request.");
    }

    private static async Task UnusableArtifactsAreReplacedAsync()
    {
        var options = new SitePrerenderOptions { Enabled = true, WriteBack = true };
        Rig plain = Rig.Create(policy: false);
        CachedContentSource.CachedArticleRecord reference = await plain.Cached.GetArticleRecordAsync("docs/a.md");

        var damaged = new Dictionary<string, Func<Rig, Task<byte[]>>>
        {
            ["garbage"] = _ => Task.FromResult("not a rendering"u8.ToArray()),
            ["wrong mount"] = rig => rig.BuildArtifactAsync("other/a.md"),
            ["wrong pipeline"] = async rig => RenderedArtifacts.Build(
                RenderedArtifacts.TryParse(await rig.BuildArtifactAsync("docs/a.md"))!.Header with { Pipeline = "p0-old" },
                RenderedArtifacts.TryParse(await rig.BuildArtifactAsync("docs/a.md"))!.ResponseBytes),
        };

        foreach ((string name, Func<Rig, Task<byte[]>> make) in damaged)
        {
            Rig rig = Rig.Create(options);
            byte[] bad = await make(rig);
            rig.Store.Artifacts[rig.PathOf("a.md")] = bad;
            CachedContentSource.CachedArticleRecord record = await rig.Cached.GetArticleRecordAsync("docs/a.md");
            Assert(record.Content is not null && record.ResponseETag == reference.ResponseETag,
                $"An unusable stored rendering ({name}) falls back to the source.");
            await rig.Scheduler.RunAsync();
            Assert(rig.Store.ArtifactWrites.Single().ReplaceETag is not null &&
                   RenderedArtifacts.TryParse(rig.Store.Artifacts[rig.PathOf("a.md")]) is { } fixedUp &&
                   RenderedArtifacts.Matches(fixedUp, rig.PipelineId, "docs/a.md"),
                $"An unusable stored rendering ({name}) is replaced, conditionally on the version that was rejected.");
        }

        Rig lost = Rig.Create(options);
        lost.Store.Artifacts[lost.PathOf("a.md")] = "not a rendering"u8.ToArray();
        await lost.Cached.GetArticleRecordAsync("docs/a.md");
        byte[] newer = await lost.BuildArtifactAsync("docs/a.md");
        lost.Store.Artifacts[lost.PathOf("a.md")] = newer;
        await lost.Scheduler.RunAsync();
        Assert(lost.Store.Artifacts[lost.PathOf("a.md")].SequenceEqual(newer),
            "A replacement made after another writer's is rejected.");
    }

    private static async Task ReadErrorsFallBackAsync()
    {
        Rig rig = Rig.Create(new SitePrerenderOptions { Enabled = true, WriteBack = true });
        rig.Store.FailArtifactReads = true;
        CachedContentSource.CachedArticleRecord record = await rig.Cached.GetArticleRecordAsync("docs/a.md");
        Assert(record.Content is not null && rig.Store.SourceReads.Count == 1, "A failed read of a rendering falls back to the source.");
        Assert(rig.Scheduler.Pending == 0, "A failed read says nothing about a rendering, so nothing is written back.");
    }

    private static async Task ArtifactsRevalidateAsync()
    {
        Rig rig = Rig.Create(new SitePrerenderOptions { Enabled = true });
        rig.Store.Artifacts[rig.PathOf("a.md")] = await rig.BuildArtifactAsync("docs/a.md");
        CachedContentSource.CachedArticleRecord first = await rig.Cached.GetArticleRecordAsync("docs/a.md");

        rig.Tracker.Invalidate(new ContentPathInvalidationRule("docs/a.md"));
        CachedContentSource.CachedArticleRecord same = await rig.Cached.GetArticleRecordAsync("docs/a.md");
        Assert(rig.Store.ArtifactReads.Count == 2 && rig.Store.ArtifactReads[1] == first.ArtifactETag &&
               same.ResponseETag == first.ResponseETag && rig.Store.SourceReads.Count == 0,
            "An invalidated stored rendering is revalidated with its version, and an unchanged one costs no body and no source read.");

        rig.Store.Files["a.md"] = "---\ntitle: Republished\n---\n\n# Republished\n";
        rig.Store.Artifacts[rig.PathOf("a.md")] = await rig.BuildArtifactAsync("docs/a.md");
        rig.Tracker.Invalidate(new ContentPathInvalidationRule("docs/a.md"));
        CachedContentSource.CachedArticleRecord changed = await rig.Cached.GetArticleRecordAsync("docs/a.md");
        Assert(changed.Head.Title == "Republished" && changed.ResponseETag != first.ResponseETag && rig.Store.SourceReads.Count == 0,
            "A republished rendering replaces the held one after the invalidation.");

        rig.Store.Artifacts.Clear();
        rig.Tracker.Invalidate(new ContentPathInvalidationRule("docs/a.md"));
        CachedContentSource.CachedArticleRecord fallback = await rig.Cached.GetArticleRecordAsync("docs/a.md");
        Assert(fallback.Content is not null && fallback.Head.Title == "Republished",
            "A rendering removed by the publisher falls back to the source on the next revalidation.");
    }

    private static async Task NavigationHeadPromotesThroughArtifactAsync()
    {
        Rig rig = Rig.Create(new SitePrerenderOptions { Enabled = true });
        rig.Store.Artifacts[rig.PathOf("a.md")] = await rig.BuildArtifactAsync("docs/a.md");
        ArticleHead head = await rig.Cached.ReadArticleHeadAsync("docs/a.md");
        Assert(head.Title == "Small" && rig.Store.ArtifactReads.Count == 0, "A menu read of an article reads only its head.");
        CachedContentSource.CachedArticleRecord page = await rig.Cached.GetArticleRecordAsync("docs/a.md");
        Assert(page.HasFullRepresentation() && rig.Store.ArtifactReads.Count == 1 && rig.Store.SourceReads.Count == 0,
            "Opening the page after the menu promotes the entry from the stored rendering, without reading the source.");
        await rig.Cached.ReadArticleHeadAsync("docs/a.md");
        Assert((await rig.Cached.GetArticleRecordAsync("docs/a.md")).HasFullRepresentation(), "A later menu read keeps the page representation.");
    }

    private static async Task FileSystemProviderAsync()
    {
        string root = Path.Combine(Path.GetTempPath(), "smartdocs-render-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "sub"));
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "a.md"), Small);
            var source = new FileSystemContentSource(root, NullLogger<FileSystemContentSource>.Instance);
            byte[] artifact = "artifact-1"u8.ToArray();

            Assert(await source.ReadArtifactAsync("a.md", "p1", null) is { Content: null, NotModified: false }, "No rendering reads as missing.");
            Assert(await source.TryWriteArtifactAsync("a.md", "p1", artifact, null), "A rendering is stored create-only.");
            Assert(!await source.TryWriteArtifactAsync("a.md", "p1", "other"u8.ToArray(), null), "A create-only write never overwrites.");
            ContentValidationResult read = await source.ReadArtifactAsync("a.md", "p1", null);
            Assert(read.Content!.Bytes.SequenceEqual(artifact) && File.Exists(Path.Combine(root, ".smartdocs", "render", "p1", "a.md.render")),
                "The rendering lives under the reserved root folder, mirroring the source path.");
            Assert((await source.ReadArtifactAsync("a.md", "p1", read.Content.ETag)).NotModified, "A matching version reads as unchanged.");
            Assert(!await source.TryWriteArtifactAsync("a.md", "p1", "x"u8.ToArray(), "\"WRONG\""), "A replacement of another version is rejected.");
            Assert(await source.TryWriteArtifactAsync("a.md", "p1", "artifact-2"u8.ToArray(), read.Content.ETag), "The held version is replaced.");
            Assert(!await source.TryWriteArtifactAsync("sub/none.md", "p1", "x"u8.ToArray(), "\"E\""), "A replacement needs something to replace.");
            Assert(await source.TryWriteArtifactAsync("sub/b.md", "p1", artifact, null) &&
                   File.Exists(Path.Combine(root, ".smartdocs", "render", "p1", "sub", "b.md.render")), "Nested folders are created.");
            Assert(!Directory.EnumerateFiles(root, "*.tmp", SearchOption.AllDirectories).Any(), "No temporary file is left behind.");

            foreach (string key in new[] { "../a.md", "sub/../../a.md", ".render/p1/a.md", "sub/.render/x.md", ".smartdocs/render/p1/a.md", "sub/.smartdocs/x.md" })
            {
                Assert(await source.ReadArtifactAsync(key, "p1", null) is { Content: null } &&
                       !await source.TryWriteArtifactAsync(key, "p1", artifact, null), $"Unsafe key {key} has no rendering.");
            }
            Assert(await source.ReadArtifactAsync("a.md", "../p1", null) is { Content: null } &&
                   !await source.TryWriteArtifactAsync("a.md", "../p1", artifact, null), "An unsafe pipeline id has no rendering.");

            Assert((await source.ListChildrenAsync("")).All(static c => !StorageLayout.IsReservedSegment(c.Name)) &&
                   (await source.ListChildrenAsync("")).Any(static c => c.Name == "a.md"), "Listings do not show the reserved folder.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static async Task WarmupAsync()
    {
        var ok = new RecordingRenderer();
        using (var service = new RenderingWarmupService(ok, new StartedLifetime(), NullLogger<RenderingWarmupService>.Instance))
        {
            await service.StartAsync(CancellationToken.None);
            await service.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(30));
            await service.StopAsync(CancellationToken.None);
        }

        Assert(ok.Renders == 1 && ok.LastMarkdown!.Contains("```mermaid", StringComparison.Ordinal) &&
               ok.LastMarkdown.Contains("| A | B |", StringComparison.Ordinal),
            "The warm-up renders one sample with a table and a fenced diagram.");

        var failing = new RecordingRenderer { Fail = true };
        using (var service = new RenderingWarmupService(failing, new StartedLifetime(), NullLogger<RenderingWarmupService>.Instance))
        {
            await service.StartAsync(CancellationToken.None);
            await service.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(30));
            Assert(service.ExecuteTask.IsCompletedSuccessfully && failing.Renders == 1,
                "A failing warm-up is swallowed, so it can never stop the host.");
            await service.StopAsync(CancellationToken.None);
        }

        var neverStarted = new RecordingRenderer();
        using (var service = new RenderingWarmupService(neverStarted, new StartedLifetime(started: false), NullLogger<RenderingWarmupService>.Instance))
        {
            await service.StartAsync(CancellationToken.None);
            await service.StopAsync(CancellationToken.None);
        }

        Assert(neverStarted.Renders == 0, "The warm-up waits for the host to have started and stops cleanly if it never does.");
    }

    private sealed class RecordingRenderer : IMarkdownRenderer
    {
        public int Renders { get; private set; }
        public bool Fail { get; init; }
        public string? LastMarkdown { get; private set; }

        public RenderedPage Render(string markdown, string contentDir)
        {
            Renders++;
            LastMarkdown = markdown;
            return Fail ? throw new InvalidOperationException("fixture failure") : new RenderedPage("<p>x</p>", "T", [], 1);
        }
    }

    private sealed class StartedLifetime(bool started = true) : Microsoft.Extensions.Hosting.IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted { get; } = started ? new CancellationToken(true) : CancellationToken.None;
        public CancellationToken ApplicationStopping => CancellationToken.None;
        public CancellationToken ApplicationStopped => CancellationToken.None;
        public void StopApplication() { }
    }

    private static async Task GeneratorAsync()
    {
        string root = Path.Combine(Path.GetTempPath(), "smartdocs-gen-" + Guid.NewGuid().ToString("N"));
        string output = Path.Combine(root, "out");
        Directory.CreateDirectory(Path.Combine(root, "src", "sub"));
        try
        {
            string src = Path.Combine(root, "src");
            string big = Small + new string('y', 3000);
            await File.WriteAllTextAsync(Path.Combine(src, "a.md"), Small);
            await File.WriteAllTextAsync(Path.Combine(src, "sub", "big.md"), big);
            await File.WriteAllTextAsync(Path.Combine(src, "notes.txt"), "not an article");

            var renderer = new MarkdigMarkdownRenderer();
            ArtifactGeneration result = await RenderedArtifactGenerator.GenerateAsync(
                src, ["a.md", "sub/big.md", "notes.txt", "missing.md"], "/docs", output, 1000, renderer);
            Assert(result.Generated.Select(static g => g.Name).SequenceEqual(["sub/big.md"]) &&
                   result.BelowThreshold.SequenceEqual(["a.md"]) && result.Failed.Count == 1 && result.Failed[0].StartsWith("missing.md"),
                "Articles below the threshold are left to render on demand; other files are ignored; an unreadable article is reported.");

            string stored = Path.Combine(output, ".smartdocs", "render", result.PipelineId, "sub", "big.md.render");
            byte[] bytes = await File.ReadAllBytesAsync(stored);
            RenderedArticle direct = await RenderedArtifacts.RenderAsync(renderer, "docs/sub/big.md", Encoding.UTF8.GetBytes(big));
            Assert(bytes.SequenceEqual(RenderedArtifacts.BuildFor(direct, result.PipelineId, "docs/sub/big.md", Encoding.UTF8.GetBytes(big))),
                "The generator writes exactly what a host would store, for the mounted key.");
            Assert(result.Generated[0].SourceMd5 == Convert.ToBase64String(MD5.HashData(Encoding.UTF8.GetBytes(big))) &&
                   result.Generated[0].Artifact == $".smartdocs/render/{result.PipelineId}/sub/big.md.render", "The index carries the source's MD5 and the artifact name.");

            ArtifactGeneration all = await RenderedArtifactGenerator.GenerateAsync(src, ["a.md", "sub/big.md"], null, output, 0, renderer);
            Assert(all.Generated.Count == 2 && all.BelowThreshold.Count == 0, "A zero threshold renders every article.");
            RenderedArtifact rootMounted = RenderedArtifacts.TryParse(
                await File.ReadAllBytesAsync(Path.Combine(output, ".smartdocs", "render", all.PipelineId, "a.md.render")))!;
            Assert(rootMounted.Header.Key == "a.md" && rootMounted.Header.ContentDir.Length == 0, "A root-mounted space renders under its own keys.");

            string index = Path.Combine(root, "generated.json");
            await RenderedArtifactGenerator.WriteIndexAsync(index, all);
            using JsonDocument json = JsonDocument.Parse(await File.ReadAllBytesAsync(index));
            Assert(json.RootElement.GetProperty("pipeline").GetString() == all.PipelineId &&
                   json.RootElement.GetProperty("artifacts").GetArrayLength() == 2, "The index lists every rendering.");

            // The generated tree, placed beside the sources, is what a reader loads for the same mount.
            await RenderedArtifactGenerator.GenerateAsync(src, ["a.md"], "/docs", src, 0, renderer);
            var fs = new FileSystemContentSource(src, NullLogger<FileSystemContentSource>.Instance);
            var space = new SpaceOptions
            {
                Id = "docs", RouteBase = "/docs", Title = "Docs", Source = "FileSystem",
                Prerender = new SpacePrerenderOptions { Enabled = true },
            };
            var spaces = new SpaceRegistry([space]);
            var mounted = new SpaceMountedContentSource(
                spaces, new SpaceContentRegistry([new(space, fs, fs)]), NullLogger<SpaceMountedContentSource>.Instance);
            var cached = new CachedContentSource(
                mounted, mounted, new Cache(), new MetadataInvalidationTracker(), new ContentFreshnessOptions(),
                new ContentMetadataProvider(
                    new SpaceContentRegistry([new(space, fs, fs)]), spaces, new Cache(), new MetadataInvalidationTracker(),
                    new MetadataParser(), new ContentFreshnessOptions(), NullLogger<ContentMetadataProvider>.Instance),
                renderer, NullLogger<CachedContentSource>.Instance, new PrerenderPolicy(new SiteOptions(), spaces));
            CachedContentSource.CachedArticleRecord record = await cached.GetArticleRecordAsync("docs/a.md");
            Assert(record.Content is null && record.ArtifactETag is not null && record.Head.Title == "Small",
                "A host over a file system served a generated rendering without reading the Markdown.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static void Throws<T>(Action action, string message) where T : Exception
    {
        try
        {
            action();
        }
        catch (T)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    private sealed class Rig
    {
        public required Store Store { get; init; }
        public required Scheduler Scheduler { get; init; }
        public required MetadataInvalidationTracker Tracker { get; init; }
        public required CachedContentSource Cached { get; init; }
        public required MarkdigMarkdownRenderer Renderer { get; init; }
        public string PipelineId => Renderer.PipelineId!;
        public string PathOf(string inner) => RenderedArtifacts.PathFor(inner, PipelineId)!;

        public async Task<byte[]> BuildArtifactAsync(string mountedKey)
        {
            string inner = mountedKey[(mountedKey.IndexOf('/') + 1)..];
            byte[] source = Encoding.UTF8.GetBytes(Store.Files[inner]);
            RenderedArticle article = await RenderedArtifacts.RenderAsync(Renderer, mountedKey, source);
            return RenderedArtifacts.BuildFor(article, PipelineId, mountedKey, source);
        }

        public static Rig Create(
            SitePrerenderOptions? site = null,
            SpacePrerenderOptions? space = null,
            bool policy = true,
            bool scheduler = true,
            bool readOnlyStore = false,
            Store? store = null)
        {
            var options = new SpaceOptions
            {
                Id = "docs", RouteBase = "/docs", Title = "Docs", Source = "FileSystem", Prerender = space,
            };
            var siteOptions = new SiteOptions { Prerender = site ?? new SitePrerenderOptions() };
            var spaces = new SpaceRegistry([options]);
            Store physical = store ?? (readOnlyStore ? new Store() : new CapableStore());
            if (store is null)
            {
                physical.Files["a.md"] = Small;
            }

            var registry = new SpaceContentRegistry([new(options, physical, physical)]);
            var mounted = new SpaceMountedContentSource(spaces, registry, NullLogger<SpaceMountedContentSource>.Instance);
            var tracker = new MetadataInvalidationTracker();
            var queue = new Scheduler();
            var renderer = new MarkdigMarkdownRenderer();
            var freshness = new ContentFreshnessOptions();
            var cached = new CachedContentSource(
                mounted, mounted, new Cache(), tracker, freshness,
                new ContentMetadataProvider(registry, spaces, new Cache(), tracker, new MetadataParser(), freshness,
                    NullLogger<ContentMetadataProvider>.Instance),
                renderer, NullLogger<CachedContentSource>.Instance,
                policy ? new PrerenderPolicy(siteOptions, spaces) : null,
                scheduler ? queue : null);
            return new Rig { Store = physical, Scheduler = queue, Tracker = tracker, Cached = cached, Renderer = renderer };
        }
    }

    private sealed class Scheduler : IArtifactWriteBackScheduler
    {
        private readonly List<Func<CancellationToken, Task>> work = [];
        public int Pending => work.Count;
        public bool TryEnqueue(Func<CancellationToken, Task> item)
        {
            work.Add(item);
            return true;
        }

        public async Task RunAsync()
        {
            Func<CancellationToken, Task>[] items = work.ToArray();
            work.Clear();
            foreach (Func<CancellationToken, Task> item in items) await item(CancellationToken.None);
        }
    }

    private sealed record Write(string Path, string? ReplaceETag);

    private class Store : IContentSource, IContentLister, IConditionalContentSource
    {
        public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal);
        public Dictionary<string, byte[]> Artifacts { get; } = new(StringComparer.Ordinal);
        public List<string> SourceReads { get; } = [];
        public List<string> SourceChecks { get; } = [];
        public List<string?> ArtifactReads { get; } = [];
        public List<Write> ArtifactWrites { get; } = [];
        public bool FailArtifactReads { get; set; }
        public bool RefuseWrites { get; set; }

        public Task<ContentResult?> GetAsync(string contentKey, CancellationToken ct = default)
        {
            SourceReads.Add(contentKey);
            return Task.FromResult(Current(contentKey));
        }

        public Task<ContentValidationResult> GetIfChangedAsync(string contentKey, string etag, CancellationToken ct = default)
        {
            SourceChecks.Add(contentKey);
            ContentResult? current = Current(contentKey);
            return Task.FromResult(current is null ? ContentValidationResult.Missing
                : current.ETag == etag ? ContentValidationResult.Unchanged : ContentValidationResult.Changed(current));
        }

        public Task<IReadOnlyList<ChildEntry>> ListChildrenAsync(string prefix, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ChildEntry>>(Files.Keys.Select(static k => new ChildEntry(k, false, k)).ToArray());

        public Task<string?> ReadHeadAsync(string key, CancellationToken ct = default) =>
            Task.FromResult(Files.TryGetValue(key, out string? text) ? text : null);

        private ContentResult? Current(string key) => Files.TryGetValue(key, out string? text)
            ? new ContentResult(Encoding.UTF8.GetBytes(text), "text/markdown", ETagOf(Encoding.UTF8.GetBytes(text))) : null;

        public static string ETagOf(byte[] bytes) => "\"" + Convert.ToHexString(SHA1.HashData(bytes)) + "\"";
    }

    // A store with the optional capabilities. A plain Store is a source without any.
    private sealed class CapableStore : Store, IRenderedArtifactReader, IRenderedArtifactWriter
    {
        public Task<ContentValidationResult> ReadArtifactAsync(
            string contentKey, string pipelineId, string? ifNoneMatchETag, CancellationToken ct = default)
        {
            ArtifactReads.Add(ifNoneMatchETag);
            if (FailArtifactReads) throw new IOException("Fixture unavailable.");
            if (!Artifacts.TryGetValue(RenderedArtifacts.PathFor(contentKey, pipelineId)!, out byte[]? bytes))
                return Task.FromResult(ContentValidationResult.Missing);
            string etag = ETagOf(bytes);
            return Task.FromResult(etag == ifNoneMatchETag
                ? ContentValidationResult.Unchanged
                : ContentValidationResult.Changed(new ContentResult(bytes, "application/octet-stream", etag)));
        }

        public Task<bool> TryWriteArtifactAsync(
            string contentKey, string pipelineId, byte[] artifact, string? replaceETag, CancellationToken ct = default)
        {
            string path = RenderedArtifacts.PathFor(contentKey, pipelineId)!;
            ArtifactWrites.Add(new Write(path, replaceETag));
            if (RefuseWrites) return Task.FromResult(false);
            bool exists = Artifacts.TryGetValue(path, out byte[]? held);
            if (replaceETag is null ? exists : !exists || ETagOf(held!) != replaceETag) return Task.FromResult(false);
            Artifacts[path] = artifact;
            return Task.FromResult(true);
        }
    }

    internal sealed class Cache : ISmartCache
    {
        private readonly Dictionary<object, object> entries = [];
        public async Task<T> GetAsync<T>(object key, Func<CancellationToken, Task<T>> fetchAsync,
            SmartCacheOperationOptions? operationOptions = null, Type? callerType = null,
            CancellationToken cancellationToken = default)
        {
            if (operationOptions?.MaxAge != TimeSpan.Zero && entries.TryGetValue(key, out object? cached))
                return (T)cached;
            T value = await fetchAsync(cancellationToken);
            entries[key] = value!;
            return value;
        }
        public bool TryGetDirectFromMemory(object key, [NotNullWhen(true)] out Type? type, out object? value)
        {
            bool found = entries.TryGetValue(key, out value);
            type = value?.GetType();
            return found;
        }
        public void Invalidate(IInvalidationRule rule) => entries.Clear();
        public void Invalidate(InvalidationDescriptor descriptor) => entries.Clear();
        public void AddExternalMiss(CacheMissDescriptor descriptor) => throw new NotSupportedException();
    }
}
