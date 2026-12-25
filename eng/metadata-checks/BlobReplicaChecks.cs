using System.Collections.Concurrent;
using System.Net;
using System.Security.Claims;
using Azure.Core;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using Diginsight.Components;
using Diginsight.SmartCache;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Endpoints;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Navigation;
using Diginsight.SmartDocs.Web.Rendering;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

internal static class BlobReplicaChecks
{
    private const string Policy = """
        schema: smartdocs-metadata/v1
        access:
          requires: [Read]
          permissions: {Read: Read documentation}
          roles: {Reader: [Read]}
        """;
    private const string RevokedPolicy = """
        schema: smartdocs-metadata/v1
        access:
          requires: [Read]
          permissions: {Read: Read documentation}
          roles: {Reader: []}
        """;

    public static async Task RunAsync(Action<bool, string> assert, bool serve)
    {
        string connection = Environment.GetEnvironmentVariable("SMARTDOCS_TEST_BLOB_CONNECTION")
            ?? "UseDevelopmentStorage=true";
        var storage = new BlobServiceClient(connection);
        if (!storage.Uri.IsLoopback)
            throw new InvalidOperationException("Replica checks only write to a loopback Blob emulator.");
        BlobContainerClient container = storage.GetBlobContainerClient("replica-check-" + Guid.NewGuid().ToString("N"));
        await container.CreateAsync();
        WebApplication? a = null;
        WebApplication? b = null;
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        string revision = Guid.NewGuid().ToString("N");
        async Task MarkerAsync(string state, string[] paths, string? previous = null) =>
            await container.GetBlobClient(StorageLayout.Current.MarkerBlob).UploadAsync(
                BinaryData.FromObjectAsJson(new BlobPublication(1, revision, previous, state, paths, "local-fixture")),
                overwrite: true);
        async Task ResetAsync()
        {
            string previous = revision;
            revision = Guid.NewGuid().ToString("N");
            await MarkerAsync("publishing", [], previous);
            await PutAsync("article.md", "# Article before edit");
            await PutAsync("other.md", "# Unchanged article");
            await PutAsync("metadata.yml", Policy);
            await MarkerAsync("ready", [], previous);
        }
        async Task PutAsync(string key, string text) =>
            await container.GetBlobClient(key).UploadAsync(BinaryData.FromString(text), overwrite: true);
        async Task PublishAsync(string key, string text)
        {
            string previous = revision;
            revision = Guid.NewGuid().ToString("N");
            await MarkerAsync("publishing", [key], previous);
            await PutAsync(key, text);
            await MarkerAsync("ready", [key], previous);
            // Only A receives the ordinary push. B has no Service Bus companion and misses it.
            a!.Services.GetRequiredService<ISmartCache>().Invalidate(new ContentPathInvalidationRule("test/" + key));
        }

        try
        {
            await ResetAsync();
            var source = new BlobContentSource(container,
                Microsoft.Extensions.Logging.Abstractions.NullLogger<BlobContentSource>.Instance);
            ContentResult original = (await source.GetAsync("article.md"))!;
            assert((await source.GetIfChangedAsync("article.md", original.ETag)).NotModified,
                "Blob conditional source read accepts the SDK's bodyless 304 response");
            var readsA = new ReadCounter();
            var readsB = new ReadCounter();
            a = await StartAsync(5283, connection, container.Name, readsA);
            b = await StartAsync(5284, connection, container.Name, readsB);
            var recoveries = new ConcurrentQueue<ContentPathInvalidationRule>();
            b.Services.GetRequiredService<BlobRevisionCoordinator>().Changed += recoveries.Enqueue;
            a.MapPost("/_fixture/edit", async () => { await PublishAsync("article.md", "# Article after edit"); return Results.Ok(); });
            a.MapPost("/_fixture/revoke", async () => { await PublishAsync("metadata.yml", RevokedPolicy); return Results.Ok(); });
            a.MapPost("/_fixture/reset", async () => { await ResetAsync(); return Results.Ok(); });
            a.MapPost("/_fixture/pending", async () =>
            {
                string previous = revision;
                revision = Guid.NewGuid().ToString("N");
                await MarkerAsync("publishing", [], previous);
                return Results.Ok();
            });
            a.MapPost("/_fixture/stop", () => { stopped.TrySetResult(); return Results.Ok(); });

            using var clientA = new HttpClient(new HttpClientHandler { CookieContainer = new() }) { BaseAddress = new("http://127.0.0.1:5283") };
            using var clientB = new HttpClient(new HttpClientHandler { CookieContainer = new() }) { BaseAddress = new("http://127.0.0.1:5284") };
            foreach (HttpClient client in new[] { clientA, clientB })
            {
                await client.GetAsync("/_fixture/signin");
                using HttpResponseMessage response = await client.GetAsync("/_page/test/article");
                assert(response.StatusCode == HttpStatusCode.OK, "Blob replica initially allows the signed-in reader");
                assert((await response.Content.ReadAsStringAsync()).Contains("Article before edit"), "Blob replica warms the original article");
            }
            await clientB.GetAsync("/_page/test/other");
            assert(recoveries.IsEmpty, "cold publication initialization does not schedule duplicate rediscovery");
            using HttpResponseMessage warm = await clientB.GetAsync("/_page/test/article");
            string oldTag = warm.Headers.ETag!.ToString();
            readsB.Reset();
            using (var conditional = new HttpRequestMessage(HttpMethod.Get, "/_page/test/article"))
            {
                conditional.Headers.TryAddWithoutValidation("If-None-Match", oldTag);
                using HttpResponseMessage result = await clientB.SendAsync(conditional);
                assert(result.StatusCode == HttpStatusCode.NotModified, "unchanged Blob article returns 304");
                assert(readsB.ContentReads == 0 && readsB.MarkerReads == 1,
                    "warm request reads only one conditional revision marker, no article or policy");
            }

            await PublishAsync("article.md", "# Article after edit");
            readsB.Reset();
            using (var conditional = new HttpRequestMessage(HttpMethod.Get, "/_page/test/article"))
            {
                conditional.Headers.TryAddWithoutValidation("If-None-Match", oldTag);
                using HttpResponseMessage result = await clientB.SendAsync(conditional);
                assert(result.StatusCode == HttpStatusCode.OK &&
                    (await result.Content.ReadAsStringAsync()).Contains("Article after edit"),
                    "replica B misses the push but serves the edit, not a stale 304");
                assert(readsB.Count("article.md") == 1 && readsB.Count("metadata.yml") == 0,
                    "targeted recovery rereads the changed article once and retains the policy");
            }
            readsB.Reset();
            await clientB.GetAsync("/_page/test/other");
            assert(readsB.ContentReads == 0, "targeted publication preserves an unrelated warm article");
            assert((await clientA.GetStringAsync("/_page/test/article")).Contains("Article after edit"),
                "notified replica A also serves the edit");

            await PublishAsync("metadata.yml", RevokedPolicy);
            foreach (HttpClient client in new[] { clientA, clientB })
            {
                using var conditional = new HttpRequestMessage(HttpMethod.Get, "/_page/test/article");
                conditional.Headers.TryAddWithoutValidation("If-None-Match", "*");
                using HttpResponseMessage denied = await client.SendAsync(conditional);
                assert(denied.StatusCode == HttpStatusCode.Forbidden, "revocation denies the same cookie before conditional article response");
                assert((await client.GetAsync("/_content/test/article.md")).StatusCode == HttpStatusCode.NotFound,
                    "revocation also denies raw content");
            }

            // B skips two successive publications. The last change set alone cannot describe the gap.
            await PublishAsync("article.md", "# Article after skipped revisions");
            await PublishAsync("metadata.yml", Policy);
            assert((await clientB.GetStringAsync("/_page/test/article")).Contains("Article after skipped revisions"),
                "revision chain gap recovers the complete space");
            assert(recoveries.Last().Paths.SetEquals(["test"]) &&
                recoveries.Last().ChangedPaths.SetEquals([string.Empty]),
                "chain gap evicts the affected space and requests full projection rediscovery");
            string prior = revision;
            revision = Guid.NewGuid().ToString("N");
            await MarkerAsync("publishing", [], prior);
            assert((await clientB.GetAsync("/_page/test/article")).StatusCode == HttpStatusCode.ServiceUnavailable,
                "incomplete publication blocks a resident article");
            await MarkerAsync("ready", [], prior);
            assert((await clientB.GetAsync("/_page/test/article")).StatusCode == HttpStatusCode.OK,
                "completed publication recovers without restart");
            await container.GetBlobClient(StorageLayout.Current.MarkerBlob).DeleteAsync();
            assert((await clientB.GetAsync("/_page/test/article")).StatusCode == HttpStatusCode.ServiceUnavailable,
                "missing durable marker never falls back to a cached grant");
            await PutAsync(StorageLayout.Current.MarkerBlob, "{");
            assert((await clientB.GetAsync("/_page/test/article")).StatusCode == HttpStatusCode.ServiceUnavailable,
                "malformed durable marker never falls back to stale content");
            await ResetAsync();
            assert((await clientB.GetAsync($"/_content/test/{StorageLayout.Current.MarkerBlob}")).StatusCode == HttpStatusCode.NotFound,
                "publication control blob is not served as raw content");

            // An old in-flight value may finish after a revision has changed; it must not escape.
            var cacheB = b.Services.GetRequiredService<ISmartCache>();
            var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            int fills = 0;
            Task<string> racing = cacheB.GetAsync(new ContentPathCacheKey("race-test", "test/race.md"), async _ =>
            {
                if (Interlocked.Increment(ref fills) == 1) { started.TrySetResult(); await release.Task; return "old"; }
                return "new";
            });
            await started.Task;
            await PublishAsync("race.md", "# New race value");
            await b.Services.GetRequiredService<BlobRevisionCoordinator>().VerifyAsync("test/race.md", default);
            release.TrySetResult();
            assert(await racing == "new", "late fill from an old publication cannot repopulate the current revision");

            Console.WriteLine("PASS: two Blob-backed replicas; missed push edit, revocation, revision gaps, fail-closed markers, and fill race.");
            if (serve)
            {
                await ResetAsync();
                Console.WriteLine("Visible validation ready: http://127.0.0.1:5283 and http://127.0.0.1:5284");
                await stopped.Task;
            }
        }
        finally
        {
            if (a is not null) { await a.StopAsync(); await a.DisposeAsync(); }
            if (b is not null) { await b.StopAsync(); await b.DisposeAsync(); }
            await container.DeleteAsync();
        }
    }

    private static async Task<WebApplication> StartAsync(int port, string connection, string containerName, ReadCounter reads)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development", Args = [] });
        builder.WebHost.UseUrls($"http://127.0.0.1:{port}");
        builder.Logging.ClearProviders();
        builder.Logging.AddConsole().SetMinimumLevel(LogLevel.Warning);
        IServiceCollection services = builder.Services;
        services.AddHttpContextAccessor();
        services.AddAuthentication("fixture").AddCookie("fixture", options =>
        {
            options.Cookie.Name = "replica-fixture-" + port;
            options.SlidingExpiration = false;
        });
        services.AddSingleton(new SignInConfiguration(true));
        var space = new SpaceOptions
        {
            Id = "test", RouteBase = "/test", Source = "Blob", AccessFileRequired = true,
            Blob = new() { AccountUri = "http://127.0.0.1:10000/devstoreaccount1", ContainerName = containerName },
        };
        var site = new SiteOptions { Spaces = [space] };
        services.AddSingleton(site);
        services.AddSingleton<IOptions<SiteOptions>>(Options.Create(site));
        services.AddSingleton(new SpaceRegistry(site.Spaces));
        var blobOptions = new BlobClientOptions();
        blobOptions.AddPolicy(reads, HttpPipelinePosition.PerCall);
        var physical = new BlobContentSource(new BlobContainerClient(connection, containerName, blobOptions),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<BlobContentSource>.Instance);
        services.AddSingleton(new SpaceContentRegistry([new(space, physical, physical)]));
        services.AddSingleton(TimeProvider.System);
        services.AddSmartCache(builder.Configuration, builder.Environment);
        services.AddParallelService(builder.Configuration);
        SmartCacheCoordination.Register(services);
        services.AddSingleton(new ContentFreshnessOptions());
        services.AddSingleton<IMetadataDocumentParser, MetadataParser>();
        services.AddSingleton<ContentMetadataProvider>();
        services.AddSingleton<SpaceMountedContentSource>();
        services.AddSingleton<IMarkdownRenderer, MarkdigMarkdownRenderer>();
        services.AddSingleton(sp => new CachedContentSource(
            sp.GetRequiredService<SpaceMountedContentSource>(), sp.GetRequiredService<SpaceMountedContentSource>(),
            sp.GetRequiredService<ISmartCache>(), sp.GetRequiredService<MetadataInvalidationTracker>(),
            sp.GetRequiredService<ContentFreshnessOptions>(), sp.GetRequiredService<ContentMetadataProvider>(),
            sp.GetRequiredService<IMarkdownRenderer>(), sp.GetRequiredService<ILogger<CachedContentSource>>()));
        services.AddSingleton<IContentSource>(sp => sp.GetRequiredService<CachedContentSource>());
        services.AddSingleton<IContentLister>(sp => sp.GetRequiredService<CachedContentSource>());
        services.AddSingleton<AccessFileProvider>();
        services.AddSingleton(sp => new AccessRequirementResolver(sp.GetRequiredService<SpaceRegistry>(),
            sp.GetRequiredService<AccessFileProvider>(), site.Authorization, sp.GetRequiredService<ILogger<AccessRequirementResolver>>()));
        services.AddSingleton<SpaceVisibilityEvaluator>();
        services.AddSingleton<INavBuilder, EmptyNav>();
        services.AddSingleton<FolderMetricsIndex>();
        services.AddSingleton<FolderRecordProvider>();
        services.AddSingleton<ReaderCountComposer>();
        services.AddScoped<ReaderAccess>();
        services.AddSingleton<RenderedPageProvider>();
        services.AddScoped<IRenderedPageResolver, AuthorizingRenderedPageResolver>();
        WebApplication app = builder.Build();
        app.UseAuthentication();
        app.Use(async (http, next) =>
        {
            await http.RequestServices.GetRequiredService<ReaderAccess>().InitializeAsync(http);
            try { await next(http); }
            catch (BlobPublicationUnavailableException)
            {
                http.Response.StatusCode = 503;
                http.Response.Headers.CacheControl = "private, no-store";
                await http.Response.WriteAsync("Content publication is temporarily unavailable.");
            }
        });
        app.MapContentEndpoints();
        app.MapGet("/_fixture/signin", async (HttpContext http) =>
        {
            await http.SignInAsync("fixture", new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(RoleSet.RolesClaimType, "Reader")], "fixture")),
                new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30) });
            return Results.Redirect("/");
        });
        app.MapGet("/", () => Results.Content("""
            <!doctype html><html lang="en"><meta charset="utf-8"><title>Blob replica validation</title>
            <style>body{font:20px system-ui;margin:3rem;max-width:65rem}button,a{margin:1rem;padding:.5rem}pre{white-space:pre-wrap}</style>
            <h1>Blob replica validation</h1><p id="replica"></p>
            <a href="/_fixture/signin">Sign in as fixture Reader</a>
            <button onclick="read()">Read article</button><div id="result">Not loaded</div>
            <script>
            document.querySelector('#replica').textContent = 'Replica ' + location.port + ' — no Service Bus companion';
            async function read() {
              const response = await fetch('/_page/test/article', {cache:'no-store'});
              const text = await response.text();
              document.querySelector('#result').textContent = 'HTTP ' + response.status + '\n' + text;
            }
            read();
            </script></html>
            """, "text/html"));
        await app.StartAsync();
        return app;
    }

    private sealed class EmptyNav : INavBuilder
    {
        public Task<IReadOnlyList<NavChild>> GetChildrenAsync(string prefix, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<NavChild>>([]);
        public Task<IReadOnlyList<NavLeaf>> GetIndexAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<NavLeaf>>([]);
    }

    private sealed class ReadCounter : HttpPipelineSynchronousPolicy
    {
        private readonly ConcurrentDictionary<string, int> counts = new();
        public override void OnSendingRequest(HttpMessage message)
        {
            if (message.Request.Method != RequestMethod.Get) return;
            string key = message.Request.Uri.ToUri().AbsolutePath.Split('/', 4).Last();
            counts.AddOrUpdate(key, 1, (_, value) => value + 1);
        }
        public int MarkerReads => Count(StorageLayout.Current.MarkerBlob);
        public int ContentReads => counts.Where(pair => pair.Key != StorageLayout.Current.MarkerBlob).Sum(pair => pair.Value);
        public int Count(string key) => counts.GetValueOrDefault(key);
        public void Reset() => counts.Clear();
    }
}
