using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Search;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Diginsight.SmartDocs.Web.Shared.Search;
using Diginsight.SmartDocs.Web.Shared.Services;
using Microsoft.Data.Sqlite;
using static MetadataRegressionChecks;

internal static class SearchIndexChecks
{
    public static async Task RunAsync()
    {
        string check = Path.GetFullPath(".search-checks-" + Guid.NewGuid().ToString("N"));
        string source = Path.Combine(check, "source"), output = Path.Combine(check, "output");
        string renders = Path.Combine(check, "renders"), other = Path.Combine(check, "other");
        string db = Path.Combine(output, "index.sqlite");
        var settings = new SearchBuildSettings("docs", "/", ["/private"], ["extras"]);
        var warnings = new List<string>();
        var renderer = new MarkdigMarkdownRenderer();
        const string endpoint = "06.00-reference/02-http-endpoints.md";
        var files = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["metadata.yml"] = "schema: smartdocs-metadata/v1\nrepository: {id: RepositoryIdentitySentinel}",
            ["index.md"] = "# Welcome\n\nRootLandmark",
            ["guide.md"] = "# Needle\n\nArticleOnly",
            ["guide/index.md"] = "# Separate landing\n\nLandingOnly",
            ["private.md"] = "# Different owner\n\nRootCollision",
            ["private/index.md"] = "# Shadowed\n\nExcludedSentinel",
            ["solo/metadata.yml"] = "schema: smartdocs-metadata/v1\nlabel: Single topic",
            ["collapsed/metadata.yml"] = "schema: smartdocs-metadata/v1\nlabel: Folder label",
            ["collapsed/entry.md"] = "CollapsedNoHeading",
            ["solo/one.md"] = """
                ---
                title: Authored title
                description: InvisibleFrontMatter
                ---
                # Authored title

                IntroOnly. An image ![PortraitOnly](raw-storage-key.jpg).

                ## Needle

                - ListOnly with `.NET` and `C#` and `Build_Index`. Run `dotnet build`.
                - An école and a fishing net; not all technical tokens are English.
                - Пример чай.

                ## Repeated

                Five words.

                ## Repeated

                DuplicateOnly.

                ### A renamed heading {#durable-id}

                #### DeeperOnly

                ```cs
                SampleCodeOnly();
                ```

                <!-- CommentSecret -->
                <script>const ScriptSecret = '<h2 id="fake">';</script>
                <style>.StyleSecret{display:none}</style>

                ```mermaid
                graph TD; MermaidSecret-->B
                ```

                ## Another section {#same-authored-id}

                AmbiguousOne

                ## Yet another {#same-authored-id}

                AmbiguousTwo
                """,
            ["naked.md"] = "A passage without headings can still find BodyOnly. A fishing net and C language.",
            ["bom.md"] = "\uFEFF---\ntitle: BOM document\nprivate-note: InvisibleFrontMatter\n---\n# DifferentVisibleHeading\n\n## Target\n\nBomBodyOnly",
            ["order.md"] = "Unrelated words. Alpha then beta in order; beta alpha side by side.",
            ["draft.md"] = "---\ndraft: true\n---\n# ExcludedSentinel",
            ["draft/index.md"] = "# Valid unambiguous landing\n\nDraftCollisionLanding",
            ["hidden/metadata.yml"] = "schema: smartdocs-metadata/v1\nhidden: true",
            ["hidden/x/README.md"] = "# ExcludedSentinel",
            ["unpublished/index.md"] = "---\npublish: false\n---\n# ExcludedSentinel",
            ["assets/chapter/a.md"] = "# ExcludedSentinel",
            ["extras/any.md"] = "# ExcludedSentinel",
            ["src/a.md"] = "# ExcludedSentinel",
            ["sample/obj/a.md"] = "# ExcludedSentinel",
            [".internal/x.md"] = "# ExcludedSentinel",
            ["_smartdocs/search/x.md"] = "# ExcludedSentinel",
            [".smartdocs/render/x.md"] = "# ExcludedSentinel",
            ["notes.changelog.md"] = "# ExcludedSentinel",
            ["notes.changelog/index.md"] = "# Visible sidecar sibling\n\nSidecarCollisionLanding",
            ["unsupported.qmd"] = "# ExcludedSentinel",
        };
        files[endpoint] = await File.ReadAllTextAsync(RealEndpoint());
        for (int i = 0; i < 23; i++)
            files[$"rank/{i:D2}.md"] = $"# Commonword {i}\n\nRankCorpus\n\n" +
                string.Concat(Enumerable.Range(0, i == 0 ? 40 : 2).Select(n => $"## Part {n}\n\nRankCorpus"));

        try
        {
            foreach ((string key, string markdown) in files)
            {
                string path = Path.Combine(source, key);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                await File.WriteAllTextAsync(path, markdown);
            }
            var inventory = SearchIndexBuilder.EnumerateFiles(source, settings, default).ToArray();
            Assert(!inventory.Contains("private/index.md") && !inventory.Contains("assets/chapter/a.md") &&
                inventory.Contains("hidden/metadata.yml"), "Traversal respects space/asset boundaries and retains visibility evidence.");
            SearchArtifact artifact = await SearchIndexBuilder.BuildAsync(source, inventory.Reverse(), settings, output, warnings.Add, default);
            Assert(warnings.Any(w => w.Contains(".qmd", StringComparison.Ordinal)), "Unresolvable Quarto sources are reported.");
            Assert(settings.Fingerprint != (settings with { Mounts = [] }).Fingerprint &&
                settings.Fingerprint == (settings with { Mounts = ["/PRIVATE/"], AssetFolders = ["Extras", "extras"] }).Fingerprint,
                "The fingerprint binds the effective competing mounts/exclusions, not enumeration order or casing.");
            Match("ArticleOnly", "guide", null);
            Match("RootLandmark", "", null);
            Match("LandingOnly", "guide/index", null);
            Match("DraftCollisionLanding", "draft/index", null);
            Match("SidecarCollisionLanding", "notes.changelog/index", null);
            Match("RootCollision", "private.md", null);
            Match("BodyOnly", "naked", null);
            Match("BomBodyOnly", "bom", "target");
            Match("DifferentVisibleHeading", "bom", null);
            Assert(Match("CollapsedNoHeading", "collapsed/entry", null).Title == "Folder label",
                "An untitled article in a collapsed folder uses its actual navigation label.");
            Match("PortraitOnly", "solo/one", null);
            Match("ListOnly", "solo/one", "needle");
            Match("Build_Ind", "solo/one", "needle");
            Match("écol", "solo/one", "needle");
            Match("ecole", "solo/one", "needle");
            Match("ЧАЙ", "solo/one", "needle");
            Match("DuplicateOnly", "solo/one", "repeated-1");
            Match("SampleCodeOnly", "solo/one", "durable-id");
            Match("DeeperOnly", "solo/one", "durable-id");
            var nav = Match("\"flattened article index\"", endpoint[..^3], "navigation");
            Assert(nav.Excerpt.Contains("flattened article index"), "The real endpoint article returns the matching table, not its opening text.");
            Assert(Match("\".NET and C#\"", "solo/one", "needle").Excerpt.Contains(".NET"), "Technical spellings inside a phrase remain readable.");
            Assert(Match("\"dotnet build\"", "solo/one", "needle").Excerpt.Contains("dotnet build"), "Do not rewrite a literal CLI command as a platform name.");
            Assert(Query("C#").All(h => h.Route != "naked") && Query(".NET").All(h => h.Route != "naked"),
                "Technical terms do not collapse into a single letter or an arbitrary net.");
            Assert(Query("ListOnly absentword").Length == 0 &&
                Query("Needle").First() is { Title: "Needle", Tier: 0 } && Query("Needle").Any(h => h is { Heading: "Needle", Tier: 1 }) &&
                Match("AmbiguousOne", "solo/one", "durable-id").Breadcrumb == "Single topic",
                "Require all tokens; exact title/heading tiers, unique sections and navigation breadcrumbs are honored.");
            Assert(Query("\"alpha beta\"").Length == 0 && Query("\"beta alpha\"").Length == 1 &&
                Query("alpha beta").Length == 1, "Phrase positions differ from ordinary AND.");
            foreach (string text in new[] { "ExcludedSentinel", "InvisibleFrontMatter", "ScriptSecret", "StyleSecret", "CommentSecret",
                "MermaidSecret", "RepositoryIdentitySentinel", "raw-storage-key" })
                Assert(Query(text).Length == 0, $"Non-reader material must have no postings: {text}");
            foreach (string text in new[] { "", "?", "\"\"", "a b c d e f g h i", new string('a', 129) })
                Assert(!SearchExpression.TryParse(text, out _), "Reject empty, punctuation-only and over-budget queries.");
            Assert(SearchExpression.TryParse("alpha OR beta:*", out var safe) && safe.Match.Contains("\"or\"") &&
                Query("alpha OR beta:*").Length == 0, "User input is not an FTS expression.");
            var groups = Query("RankCorpus").GroupBy(h => h.Route).ToArray();
            Assert(groups.Length == 20 && groups.All(g => g.Count() <= 2 && g.Select(h => h.Anchor).Distinct().Count() == g.Count()),
                "An article with forty matching sections cannot crowd other articles off the first page.");
            Assert(SearchExpression.TryParse("RankCorpus", out var pagedExpression), "Paging fixture parses.");
            var firstPage = SearchIndexReader.Query(db, pagedExpression!, default, limit: SearchResults.Limit + 1);
            var firstArticles = firstPage.GroupBy(h => h.Route).ToArray();
            SearchHit boundary = firstArticles[SearchResults.Limit - 1].First();
            var continuation = new SearchContinuation(boundary.Tier, boundary.Rank, "docs", "fixture");
            var remaining = SearchIndexReader.Query(db, pagedExpression!, default, continuation, "docs", SearchResults.Limit + 1);
            var pagedRoutes = firstArticles.Take(SearchResults.Limit).Select(g => g.Key)
                .Concat(remaining.Select(h => h.Route).Distinct()).ToArray();
            Assert(firstArticles.Length == 21 && remaining.Select(h => h.Route).Distinct().Count() == 3 &&
                pagedRoutes.Length == 23 && pagedRoutes.Distinct().Count() == 23,
                "Later pages return every matching article beyond twenty, without repeating articles or splitting their passages.");
            var exhaustive = SearchIndexReader.Query(db, pagedExpression!, default, limit: 100).GroupBy(h => h.Route).ToArray();
            Assert(pagedRoutes.SequenceEqual(exhaustive.Select(g => g.Key)), "Pagination preserves exhaustive relevance order.");
            SearchHit third = exhaustive[2].First();
            var exactlyTwenty = SearchIndexReader.Query(db, pagedExpression!, default,
                new(third.Tier, third.Rank, "docs", "fixture"), "docs", SearchResults.Limit + 1);
            Assert(exactlyTwenty.Select(h => h.Route).Distinct().Count() == 20,
                "Exactly twenty remaining articles do not advertise a nonexistent next page.");

            using (var conn = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = db, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()))
            {
                conn.Open();
                using var read = conn.CreateCommand();
                read.CommandText = "SELECT a.route,s.anchor FROM articles a JOIN sections s USING(articleId)";
                using var rows = read.ExecuteReader();
                var html = new Dictionary<string, string>();
                while (rows.Read())
                {
                    string route = rows.GetString(0);
                    string key = PageLoader.Candidates(route).First(files.ContainsKey);
                    Assert(!key.StartsWith("private/") && !files[key].Contains("ExcludedSentinel"),
                        "Every canonical route resolves to a source in its own visible partition.");
                    if (rows.IsDBNull(1)) continue;
                    if (!html.TryGetValue(key, out string? markup))
                        html[key] = markup = renderer.Render(files[key], RenderedArtifacts.ContentDirOf(key)).Html;
                    string anchor = WebUtility.HtmlEncode(rows.GetString(1));
                    Assert(Regex.Matches(markup, Regex.Escape("id=\"" + anchor + "\"")).Count == 1,
                        "Every emitted fragment exists exactly once in the actual rendered HTML.");
                }
            }
            byte[] raw = await File.ReadAllBytesAsync(db);
            Assert(!Encoding.UTF8.GetString(raw).Contains("ExcludedSentinel") &&
                !Encoding.UTF8.GetString(raw).Contains("RepositoryIdentitySentinel") &&
                !Encoding.UTF8.GetString(raw).Contains("raw-storage-key.jpg"), "Hidden bodies, policy values and asset coordinates never enter the distributed file.");
            byte[] encoded = await File.ReadAllBytesAsync(Path.Combine(output, "index.sqlite.gz"));
            using var gunzip = new GZipStream(new MemoryStream(encoded), CompressionMode.Decompress);
            using var decoded = new MemoryStream();
            await gunzip.CopyToAsync(decoded);
            Assert(artifact.Sha256 == Convert.ToHexStringLower(SHA256.HashData(raw)) && decoded.ToArray().SequenceEqual(raw) &&
                raw.LongLength == artifact.DecodedBytes && encoded.LongLength == artifact.EncodedBytes, "The artifact describes the raw digest and actual gzip representation.");
            Assert(JsonSerializer.Serialize(artifact).Contains("\"configHash\""), "Publisher metadata uses camelCase.");

            await RenderedArtifactGenerator.GenerateAsync(source, ["solo/one.md", "naked.md", "guide.md"], "/", renders, 20, renderer);
            // The stored source proof for naked.md no longer matches; its new body must be parsed.
            await File.AppendAllTextAsync(Path.Combine(source, "naked.md"), "\n\nChangedAfterRender");
            SearchArtifact cached = await SearchIndexBuilder.BuildWithRendersAsync(source, files.Keys, settings, other, warnings.Add, default, renders);
            SearchArtifact uncached = await SearchIndexBuilder.BuildAsync(source, files.Keys.Reverse(), settings, output, warnings.Add, default);
            byte[] cachedGzip = await File.ReadAllBytesAsync(Path.Combine(other, "index.sqlite.gz"));
            byte[] uncachedGzip = await File.ReadAllBytesAsync(Path.Combine(output, "index.sqlite.gz"));
            Assert(cached == uncached && cached.Sha256 != artifact.Sha256 && Query("ChangedAfterRender").Length == 1 &&
                cachedGzip.SequenceEqual(uncachedGzip),
                "Verified, stale, below-threshold and absent render artifacts give the same deterministic file as cold extraction.");
            SearchArtifact mounted = await SearchIndexBuilder.BuildAsync(source, ["index.md"], new("private", "/private", ["/private"], []), other, warnings.Add, default);
            Assert(mounted.Articles == 1 && SearchExpression.TryParse("RootLandmark", out var expr) &&
                SearchIndexReader.Query(Path.Combine(other, "index.sqlite"), expr, default).Single().Route == "index",
                "A prefix landing never advertises the short route that a root-space sibling .md might own.");
            bool rejected = false;
            try { SearchIndexReader.Verify(db, 0, 0, default); } catch (InvalidDataException) { rejected = true; }
            Assert(rejected, "A valid SQLite file with incorrect manifest counts must be rejected.");
            await FrequentQueryParityAsync(check);
            await NavigationOrderRankingAsync(check);
            Console.WriteLine("PASS: search corpus, section anchors, portable FTS ranking, deterministic generation and source proof.");
        }
        finally
        {
            if (Directory.Exists(check)) Directory.Delete(check, recursive: true);
        }

        SearchHit[] Query(string text) => SearchExpression.TryParse(text, out var expr)
            ? SearchIndexReader.Query(db, expr, default) : throw new InvalidOperationException("Unexpectedly invalid fixture query: " + text);
        SearchHit Match(string text, string route, string? anchor)
        {
            var hit = Query(text).FirstOrDefault(h => h.Route == route && h.Anchor == anchor);
            return hit ?? throw new InvalidOperationException($"Expected '{text}' to find '{route}#{anchor}'.");
        }
    }

    private static async Task FrequentQueryParityAsync(string check)
    {
        string root = Directory.CreateDirectory(Path.Combine(check, "frequent")).FullName;
        string output = Path.Combine(check, "frequent-out"), db = Path.Combine(output, "index.sqlite");
        var settings = new SearchBuildSettings("dense", "/", [], []);
        for (int i = 0; i < 25; i++)
        {
            var text = new StringBuilder(i == 0 ? "# Common Heading\n" : $"# Module {i}\n");
            // Unequal passage counts, tied scores, a title outranking an exact heading and prefix variants.
            for (int j = 0; j < (i == 0 ? 420 : 160); j++)
                text.Append("\n## Common Heading\n\nController ").Append(j % 9 == 0 ? "controller controller" : "setup").Append('\n');
            await File.WriteAllTextAsync(Path.Combine(root, $"m{i:D2}.md"), text.ToString());
        }
        await File.WriteAllTextAsync(Path.Combine(root, "prefix.md"), "# ControllerSuffix ControllerSuffix ControllerSuffix\n\nControllerSuffix");
        await SearchIndexBuilder.BuildAsync(root, SearchIndexBuilder.EnumerateFiles(root, settings, default), settings, output, _ => { }, default);
        var cases = new Dictionary<SearchExpression, SearchHit[]>();
        foreach (string input in new[] { "common heading", "\"common heading\"", "controller", "\"controller\"", "contr" })
        {
            if (!SearchExpression.TryParse(input, out var expression)) throw new InvalidOperationException("Invalid fixture expression.");
            cases.Add(expression, SearchIndexReader.Query(db, expression, default, limit: SearchResults.Limit + 1));
        }
        Assert(cases.First().Value.First() is { Title: "Common Heading", Tier: 0 } &&
            cases.Values.All(h => h.Select(r => r.Route).Distinct().Count() == 21), "Common hits include one lookahead article for paging.");
        using (var mutable = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = db, Pooling = false }.ToString()))
        {
            mutable.Open();
            using var cmd = mutable.CreateCommand();
            foreach (var (expression, hits) in cases)
            {
                cmd.CommandText = "SELECT count(*) FROM rankedTerms WHERE expression=$match AND exact=$exact";
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("$match", expression.Match);
                cmd.Parameters.AddWithValue("$exact", expression.Exact);
                Assert(Convert.ToInt32(cmd.ExecuteScalar()) == hits.Length, "Both forms have complete rankings, never a truncated posting list.");
            }
            foreach (var (expression, expected) in cases)
            {
                cmd.CommandText = "DELETE FROM rankedTerms WHERE expression=$match AND exact=$exact AND position>$last";
                cmd.Parameters.Clear();
                cmd.Parameters.AddWithValue("$match", expression.Match);
                cmd.Parameters.AddWithValue("$exact", expression.Exact);
                cmd.Parameters.AddWithValue("$last", expected.GroupBy(h => h.Route).Take(SearchResults.Limit).Sum(g => g.Count()));
                cmd.ExecuteNonQuery();
                Assert(expected.SequenceEqual(SearchIndexReader.Query(db, expression, default, limit: SearchResults.Limit + 1)),
                    "Older top-twenty precomputed rankings cannot hide the lookahead article.");
            }
            cmd.CommandText = "DELETE FROM rankedTerms";
            cmd.Parameters.Clear();
            cmd.Parameters.Clear();
            cmd.ExecuteNonQuery();
        }
        foreach (var (expression, expected) in cases)
            Assert(expected.SequenceEqual(SearchIndexReader.Query(db, expression, default, limit: SearchResults.Limit + 1)),
                "Precomputed and exhaustive results are identical, including ordering, scores, links and matching snippets.");
    }

    private static async Task NavigationOrderRankingAsync(string check)
    {
        string root = Directory.CreateDirectory(Path.Combine(check, "nav")).FullName;
        string output = Path.Combine(check, "nav-out"), db = Path.Combine(output, "index.sqlite");
        var settings = new SearchBuildSettings("nav", "/", [], []);
        var files = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["index.md"] = "# Home\n\n" + string.Concat(Enumerable.Repeat("Filler words describe nothing in particular. ", 60)) + "Gadget.",
            // Folder order metadata, not the alphabetical name, places b-intro before a-late.
            ["b-intro/metadata.yml"] = "schema: smartdocs-metadata/v1\norder: 1",
            ["b-intro/index.md"] = "# Landing\n\nLanding page.",
            ["b-intro/overview.md"] = "# Overview\n\nThe Widget toolkit connects every Widget device.",
            ["a-late/metadata.yml"] = "schema: smartdocs-metadata/v1\norder: 2",
            ["a-late/zz-copy.md"] = "# Overview\n\nThe Widget toolkit connects every Widget device.",
            ["a-late/zz-gadget.md"] = "# Notes\n\nGadget gadget gadget gadget.",
            ["a-late/zz-titled.md"] = "# Widget catalog\n\nA list.",
        };
        for (int i = 0; i < 40; i++) files[$"a-late/f{i:D2}.md"] = $"# Filler {i}\n\nNothing relevant.";
        foreach ((string key, string markdown) in files)
        {
            string path = Path.Combine(root, key);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, markdown);
        }
        await SearchIndexBuilder.BuildAsync(root, SearchIndexBuilder.EnumerateFiles(root, settings, default), settings, output, _ => { }, default);

        var titles = new List<string>();
        using (var conn = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = db, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString()))
        {
            conn.Open();
            using var read = conn.CreateCommand();
            read.CommandText = "SELECT title FROM articles ORDER BY navOrder";
            using var rows = read.ExecuteReader();
            while (rows.Read()) titles.Add(rows.GetString(0));
        }
        string[] menu = ["Home", "Landing", "Overview", .. Enumerable.Range(0, 40).Select(i => $"Filler {i}"), "Overview", "Notes", "Widget catalog"];
        Assert(titles.SequenceEqual(menu), "Search stores the menu's depth-first order: folder order metadata, then each folder's index first.");

        string[] Routes(string text) => SearchExpression.TryParse(text, out var expr)
            ? SearchIndexReader.Query(db, expr, default).Select(h => h.Route).Distinct().ToArray()
            : throw new InvalidOperationException("Unexpectedly invalid fixture query: " + text);
        Assert(Routes("Widget").SequenceEqual(["a-late/zz-titled", "b-intro/overview", "a-late/zz-copy"]),
            "A title containing every term outranks body matches; equal matches follow the menu, not the route.");
        Assert(Routes("Gadget").SequenceEqual(["a-late/zz-gadget", ""]),
            "The menu boost is bounded: an early weak mention never outranks a much stronger later match.");
    }

    private static string RealEndpoint()
    {
        foreach (string start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
        {
            for (DirectoryInfo? d = new(start); d is not null; d = d.Parent)
            {
                string path = Path.Combine(d.FullName, "src", "docs", "06.00-reference", "02-http-endpoints.md");
                if (File.Exists(path)) return path;
            }
        }
        throw new FileNotFoundException("The real HTTP-endpoints search fixture was not found.");
    }
}
