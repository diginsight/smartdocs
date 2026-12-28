using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using Diginsight.SmartCache;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Endpoints;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Navigation;
using Diginsight.SmartDocs.Web.Search;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Search;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using static MetadataRegressionChecks;

internal static class SearchHostChecks
{
    public static async Task RunAsync()
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory("smartdocs-search-check-");
        try { await CheckAsync(root.FullName); }
        finally { root.Delete(true); }
    }

    private static async Task CheckAsync(string root)
    {
        const string publicPolicy = "schema: smartdocs-metadata/v1\naccess: {}";
        static string Policy(string role) => "schema: smartdocs-metadata/v1\naccess:\n  permissions: {Read: Read}\n" +
            $"  roles: {{{role}: [Read]}}\n  requires: [Read]";
        var site = new SiteOptions { Search = new() { Enabled = true, ClientEnabled = true } };
        SpaceOptions Space(string id, string policy, bool immutable = true)
        {
            string folder = Directory.CreateDirectory(Path.Combine(root, id)).FullName;
            File.WriteAllText(Path.Combine(folder, "metadata.yml"), policy);
            File.WriteAllText(Path.Combine(folder, "start.md"), $"# {id} manual\n\n## Ports\n\nCommissioning {id}needle.");
            if (id is "open" or "alpha" or "beta")
                for (int i = 0; i < 12; i++)
                    File.WriteAllText(Path.Combine(folder, $"page-{i:D2}.md"), $"# Pagingfixture\n\nEntry {i}.");
            var space = new SpaceOptions { Id = id, RouteBase = "/" + id, Source = "FileSystem",
                FileSystem = new() { RootPath = folder }, Search = new() { ImmutableFileSystem = immutable } };
            site.Spaces.Add(space);
            return space;
        }
        SpaceOptions open = Space("open", publicPolicy);
        Space("alpha", Policy("Blue"));
        SpaceOptions beta = Space("beta", Policy("Green"));
        SpaceOptions cold = Space("cold", Policy("Blue"), immutable: false);
        var registry = new SpaceRegistry(site.Spaces);
        var physical = new SpaceContentRegistry(site.Spaces.Select(s =>
        {
            var source = new FileSystemContentSource(s.FileSystem.RootPath, NullLogger<FileSystemContentSource>.Instance);
            return new SpaceContentAccess(s, source, source);
        }));
        var b = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = root, EnvironmentName = "Development",
            ApplicationName = typeof(SearchEndpoints).Assembly.GetName().Name });
        b.WebHost.UseStaticWebAssets();
        b.Configuration["ReloadStaticAssetsAtRuntime"] = "false";
        b.WebHost.UseUrls("http://127.0.0.1:0");
        b.Logging.ClearProviders();
        b.Services.AddSearch();
        b.Services.AddSingleton<SearchIndexStore>();
        b.Services.AddSingleton<ObservedSearchIndexStore>();
        b.Services.Replace(ServiceDescriptor.Singleton<ISearchIndexStore>(
            services => services.GetRequiredService<ObservedSearchIndexStore>()));
        b.Services.AddHttpContextAccessor();
        b.Services.AddSingleton(TimeProvider.System);
        b.Services.AddSingleton(site);
        b.Services.AddSingleton(Options.Create(site));
        b.Services.AddSingleton(site.Authorization);
        b.Services.AddSingleton(registry);
        b.Services.AddSingleton(physical);
        b.Services.AddSingleton<MetadataInvalidationTracker>();
        b.Services.AddSingleton<ISmartCache>(new MetadataProviderChecks.Cache());
        b.Services.AddSingleton<ContentFreshnessOptions>();
        b.Services.AddSingleton<IMetadataDocumentParser, MetadataParser>();
        b.Services.AddSingleton<ContentMetadataProvider>();
        b.Services.AddSingleton<AccessFileProvider>();
        b.Services.AddSingleton<AccessRequirementResolver>();
        b.Services.AddSingleton<SpaceVisibilityEvaluator>();
        b.Services.AddSingleton<BlobRevisionCoordinator>();
        b.Services.AddSingleton<FolderMetricsIndex>();
        b.Services.AddSingleton<IContentLister>(physical.Get(open.Id).Lister);
        b.Services.AddSingleton<INavBuilder>(new NavigationRegressionChecks.Navigation());
        b.Services.AddSingleton<FolderRecordProvider>();
        b.Services.AddSingleton<ReaderCountComposer>();
        var author = Diginsight.SmartDocs.Web.Desktop.DesktopViewer.FromArgs(["--desktop", root]);
        b.Services.AddScoped<IReaderRoleSource>(sp =>
            sp.GetRequiredService<IHttpContextAccessor>().HttpContext!.Request.Headers.ContainsKey("Fixture-All")
                ? author : new PrincipalRoleSource());
        b.Services.AddScoped<ReaderAccess>();
        await using var app = b.Build();
        string fixtureKey = Guid.NewGuid().ToString("N");
        app.UseSearch();
        app.Use(async (context, next) =>
        {
            if (context.Request.Headers["Fixture-Key"] != fixtureKey) { context.Response.StatusCode = 404; return; }
            if (context.Request.Headers["Fixture-Role"].FirstOrDefault() is { } role)
                context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role)], "fixture"));
            await context.RequestServices.GetRequiredService<ReaderAccess>().InitializeAsync(context);
            await next(context);
        });
        app.MapSearch();
        await app.StartAsync();
        using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
        client.DefaultRequestHeaders.Add("Fixture-Key", fixtureKey);
        client.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip");
        var tracker = app.Services.GetRequiredService<MetadataInvalidationTracker>();
        var observed = app.Services.GetRequiredService<ObservedSearchIndexStore>();
        Task<HttpResponseMessage> Query(string? id, string text, SearchContinuation? after = null) => client.PostAsJsonAsync("/_search/query",
            new SearchQueryRequest(id is null ? "all-visible" : "space", id, text, after));
        static async Task<T> Json<T>(HttpResponseMessage res) =>
            (await res.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<T>()) ?? throw new IOException("Missing response.");
        async Task<HttpResponseMessage> Ready(string id)
        {
            for (int i = 0; ; i++)
            {
                var res = await client.GetAsync("/_search/manifest?space=" + id);
                if (res.StatusCode != HttpStatusCode.ServiceUnavailable || i == 19) return res;
                res.Dispose();
                await Task.Delay(100);
            }
        }
        void Role(string? name)
        {
            client.DefaultRequestHeaders.Remove("Fixture-Role");
            if (name is not null) client.DefaultRequestHeaders.Add("Fixture-Role", name);
        }
        var m = await Ready("open");
        SearchManifestResponse local = await Json<SearchManifestResponse>(m);
        Assert(local.Mode == "local" && local.IndexUrl is not null && m.Headers.CacheControl?.Private == true,
            "Small public file offered only after generation is verified.");
        client.DefaultRequestHeaders.AcceptEncoding.Clear();
        var identity = await Json<SearchManifestResponse>(await Ready("open"));
        Assert(identity.Mode == "server" && identity.IndexUrl is null &&
            (await client.GetAsync(local.IndexUrl)).StatusCode == HttpStatusCode.NotFound,
            "A client without negotiated compression cannot exceed the cold budget by replaying the local URL.");
        client.DefaultRequestHeaders.AcceptEncoding.ParseAdd("gzip");
        using var revalidate = new HttpRequestMessage(HttpMethod.Get, "/_search/manifest?space=open");
        revalidate.Headers.IfNoneMatch.Add(m.Headers.ETag!);
        Assert((await client.SendAsync(revalidate)).StatusCode == HttpStatusCode.NotModified, "Authorized manifest revalidates.");
        var bytes = await client.GetAsync(local.IndexUrl);
        using (var zipped = new GZipStream(await bytes.Content.ReadAsStreamAsync(), CompressionMode.Decompress))
        {
            Assert(bytes.Content.Headers.ContentEncoding.Contains("gzip") && bytes.Content.Headers.ContentLength == local.EncodedBytes &&
                Convert.ToHexStringLower(await SHA256.HashDataAsync(zipped)) == local.Sha256, "Served bytes match the guarded manifest.");
        }
        var guest = await Json<SearchQueryResponse>(await Query(null, "commissioning"));
        Assert(guest.Complete && guest.Articles.Select(a => a.SpaceId).SequenceEqual(["open"]) &&
            guest.Articles[0].Matches[0].Href == "/open/start#ports", "Anonymous federation reveals only the matching public section.");
        observed.AssertAccess(["open"], ["open"]);
        client.DefaultRequestHeaders.Add("Fixture-All", "yes");
        foreach (string id in new[] { "alpha", "beta" })
            Assert(await Json<SearchManifestResponse>(await Ready(id)) is { Mode: "server", IndexUrl: null },
                "Author mode permits search but doesn't make a restricted index public.");
        var all = await Json<SearchQueryResponse>(await Query(null, "commissioning"));
        Assert(all.Articles.Select(a => a.SpaceId).ToHashSet().SetEquals(["open", "alpha", "beta"]),
            "Author search includes both role-restricted spaces and the public space.");
        observed.AssertAccess(["open", "alpha", "beta", "cold"], ["open", "alpha", "beta"]);
        client.DefaultRequestHeaders.Remove("Fixture-All");
        foreach (var (role, allowed, denied) in new[] { ("Blue", "alpha", "beta"), ("Green", "beta", "alpha") })
        {
            Role(role);
            var privateManifest = await Json<SearchManifestResponse>(await Ready(allowed));
            Assert(privateManifest.Mode == "server" && privateManifest.IndexUrl is null, "Private spaces never offer a file.");
            var results = await Json<SearchQueryResponse>(await Query(null, "commissioning"));
            Assert(results.Complete == (role == "Green") && results.Articles.Select(a => a.SpaceId).ToHashSet().SetEquals(["open", allowed]),
                "A reader sees only their role's space, plus public. Only authorized unready spaces affect completeness.");
            observed.AssertAccess(role == "Blue" ? ["open", allowed, "cold"] : ["open", allowed], ["open", allowed]);
            var missing = await Query("missing", "commissioning");
            var hidden = await Query(denied, "commissioning");
            Assert(hidden.StatusCode == HttpStatusCode.NotFound && hidden.StatusCode == missing.StatusCode &&
                await hidden.Content.ReadAsStringAsync() == await missing.Content.ReadAsStringAsync() &&
                hidden.Headers.CacheControl?.NoStore == true && hidden.Headers.ETag is null, "Hidden and unknown responses are identical.");
            foreach (string path in new[] { "/_search/manifest?space=" + denied,
                $"/_search/index/{denied}/{privateManifest.Revision}/{local.Sha256}" })
            {
                using var forbidden = new HttpRequestMessage(HttpMethod.Get, path);
                forbidden.Headers.TryAddWithoutValidation("If-None-Match", "*");
                using var response = await client.SendAsync(forbidden);
                Assert(response.StatusCode == HttpStatusCode.NotFound && response.Headers.ETag is null &&
                    response.Headers.CacheControl?.NoStore == true,
                    "Forbidden manifest and index requests cannot disclose validators or download bytes.");
            }
            observed.AssertAccess([], []);
        }
        var pageOne = await Json<SearchQueryResponse>(await Query(null, "pagingfixture"));
        Assert(pageOne.Complete && pageOne.Articles.Length == 20 && pageOne.Continuation is not null,
            "Federated search advertises a continuation when authorized matches exceed one page.");
        observed.AssertAccess(["open", "beta"], ["open", "beta"]);
        var pageTwo = await Json<SearchQueryResponse>(await Query(null, "pagingfixture", pageOne.Continuation));
        var allPages = pageOne.Articles.Concat(pageTwo.Articles).ToArray();
        Assert(pageTwo.Complete && pageTwo.Articles.Length == 4 && pageTwo.Continuation is null &&
            allPages.Select(a => a.Href).Distinct().Count() == 24 &&
            allPages.Select(a => a.SpaceId).ToHashSet().SetEquals(["open", "beta"]),
            "Federated continuations preserve tied ranks across spaces without duplicates, omissions or forbidden hits.");
        observed.AssertAccess(["open", "beta"], ["open", "beta"]);
        Assert((await Query(null, "commissioning", pageOne.Continuation)).StatusCode == HttpStatusCode.Conflict,
            "A continuation is bound to the original search expression.");
        observed.AssertAccess(["open", "beta"], ["open", "beta"]);
        Assert((await Query(null, "pagingfixture", pageOne.Continuation! with { Rank = 0 })).StatusCode == HttpStatusCode.BadRequest,
            "Invalid continuation positions are rejected before opening any index.");
        observed.AssertAccess([], []);
        await Task.Delay(TimeSpan.FromSeconds(5)); // Refill the production token bucket before independent lifecycle checks.
        Role("Blue");
        var unavailable = await Query(cold.Id, "commissioning");
        Assert(unavailable.StatusCode == HttpStatusCode.ServiceUnavailable && unavailable.Headers.RetryAfter is not null,
            "A visible unverified space is not an empty search.");
        observed.AssertAccess(["cold"], []);
        Role(null);
        Assert((await Query(null, "pagingfixture", pageOne.Continuation)).StatusCode == HttpStatusCode.Conflict,
            "A continuation from a different reader cannot append to the old authorized result set.");
        observed.AssertAccess(["open"], ["open"]);
        var signedOut = await Json<SearchQueryResponse>(await Query(null, "commissioning"));
        Assert(signedOut.Complete && signedOut.Articles.Select(a => a.SpaceId).SequenceEqual(["open"]),
            "Signing out cannot reuse another reader's warm private indexes or results.");
        observed.AssertAccess(["open"], ["open"]);
        File.WriteAllText(Path.Combine(open.FileSystem.RootPath, "metadata.yml"), Policy("Green"));
        tracker.Invalidate(new("open/metadata.yml"));
        using var oldFile = new HttpRequestMessage(HttpMethod.Get, local.IndexUrl);
        oldFile.Headers.TryAddWithoutValidation("If-None-Match", "*");
        var revoked = await client.SendAsync(oldFile);
        Assert(revoked.StatusCode == HttpStatusCode.NotFound && revoked.Headers.ETag is null &&
            (await Query(null, "commissioning")).StatusCode == HttpStatusCode.NoContent, "Revoked guest gets neither bytes, 304 nor hidden counts.");
        observed.AssertAccess([], []);
        Role("Green");
        Assert(await Json<SearchManifestResponse>(await Ready("open")) is { Mode: "server", IndexUrl: null },
            "After rebuilding, the newly private space only offers server search.");
        Assert((await client.GetAsync(local.IndexUrl)).StatusCode == HttpStatusCode.NotFound, "A permitted private reader cannot reuse a public download.");
        string article = Path.Combine(open.FileSystem.RootPath, "start.md");
        File.Move(article, Path.Combine(open.FileSystem.RootPath, "moved.md"));
        File.WriteAllText(Path.Combine(open.FileSystem.RootPath, "moved.md"), "# New\n\n## Safety\n\nreplacementword");
        tracker.Invalidate(new ContentPathInvalidationRule(["open/start.md", "open/moved.md"]));
        await Ready("open");
        Assert((await Query(null, "pagingfixture", pageOne.Continuation)).StatusCode == HttpStatusCode.Conflict,
            "A changed content generation cannot reuse the old continuation.");
        observed.AssertAccess(["open", "beta"], ["open", "beta"]);
        var moved = await Json<SearchQueryResponse>(await Query("open", "replacementword"));
        Assert(moved.Articles.Single().Matches.Single().Href == "/open/moved#safety" &&
            (await Json<SearchQueryResponse>(await Query("open", "openneedle"))).Articles.Length == 0,
            "Rename and body-only changes retire the prior content and anchor.");
        File.WriteAllText(Path.Combine(open.FileSystem.RootPath, "moved.md"), "---\npublish: false\n---\n# Draft\n\nreplacementword");
        string added = Path.Combine(open.FileSystem.RootPath, "new.md");
        File.WriteAllText(added, "# New arrival\n\naddedword");
        tracker.Invalidate(new ContentPathInvalidationRule(["open/moved.md", "open/new.md"]));
        await Ready("open");
        Assert((await Json<SearchQueryResponse>(await Query("open", "replacementword"))).Articles.Length == 0 &&
            (await Json<SearchQueryResponse>(await Query("open", "addedword"))).Articles.Single().Href == "/open/new",
            "A newly unpublished article disappears from a warm space; a new visible article appears.");
        File.Delete(added);
        tracker.Invalidate(new("open/new.md"));
        await Ready("open");
        Assert((await Json<SearchQueryResponse>(await Query("open", "addedword"))).Articles.Length == 0,
            "A deleted article cannot survive in a previous generation.");
        Assert((await Query("open", new string('z', 129))).StatusCode == HttpStatusCode.BadRequest, "Oversized queries are rejected.");
        observed.AssertAccess(["open"], ["open"]);
        File.WriteAllText(Path.Combine(beta.FileSystem.RootPath, "metadata.yml"), "schema: unsupported\naccess: {}");
        tracker.Invalidate(new("beta/metadata.yml"));
        Assert((await Query("beta", "commissioning")).StatusCode == HttpStatusCode.NotFound,
            "An invalid access policy denies a reader who could previously search the cached space.");
        observed.AssertAccess([], []);
        var unresolved = await Json<SearchQueryResponse>(await Query(null, "commissioning"));
        Assert(unresolved.Complete && unresolved.Articles.Length == 0,
            "An unresolvable policy contributes neither matches nor a partial-results signal.");
        observed.AssertAccess(["open"], ["open"]);
        var spec = await client.GetStringAsync("/_search/openapi/search.json");
        Assert(spec.Contains("/_search/query") && spec.Contains("/_search/index/"), "Search OpenAPI documents the implemented API.");
        bool limited = false;
        for (int i = 0; i < 41 && !limited; i++)
        {
            using var response = await client.GetAsync("/_search/manifest?space=missing");
            limited = response.StatusCode == HttpStatusCode.TooManyRequests && response.Headers.RetryAfter is not null &&
                response.Headers.CacheControl?.NoStore == true && response.Headers.ETag is null;
        }
        Assert(limited, "Burst traffic is throttled with a private retryable response.");
        await SearchStorageChecks.RunAsync(app.Services, root);
        await app.StopAsync();
        Console.WriteLine("PASS: authorization precedes index opens and queries for anonymous/disjoint readers, forbidden requests, sign-out and invalid policies.");
        Console.WriteLine("PASS: guarded search HTTP, two disjoint readers, revocation, generation updates, federation and OpenAPI.");
    }

    private sealed class ObservedSearchIndexStore(SearchIndexStore inner) : ISearchIndexStore
    {
        private readonly ConcurrentQueue<string> opened = new();
        private readonly ConcurrentQueue<string> queried = new();

        public Task<SearchIndexLease?> OpenAsync(SpaceOptions space, CancellationToken ct)
        {
            opened.Enqueue(space.Id);
            return inner.OpenAsync(space, ct);
        }

        public Task<SearchHit[]> QueryAsync(SearchIndexLease lease, SearchExpression expression, CancellationToken ct, SearchContinuation? after = null)
        {
            queried.Enqueue(lease.Space.Id);
            return inner.QueryAsync(lease, expression, ct, after);
        }

        public string? FileStamp(SpaceOptions space) => inner.FileStamp(space);
        public bool IsCurrent(SpaceOptions space, string revision) => inner.IsCurrent(space, revision);

        public void AssertAccess(string[] expectedOpened, string[] expectedQueried)
        {
            Assert(opened.ToHashSet(StringComparer.Ordinal).SetEquals(expectedOpened),
                $"Only authorized indexes may be opened. Expected [{string.Join(", ", expectedOpened)}]; observed [{string.Join(", ", opened)}].");
            Assert(queried.ToHashSet(StringComparer.Ordinal).SetEquals(expectedQueried),
                $"Only authorized indexes may be queried, before ranking and merging. Expected [{string.Join(", ", expectedQueried)}]; observed [{string.Join(", ", queried)}].");
            opened.Clear();
            queried.Clear();
        }
    }
}
