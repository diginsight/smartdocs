using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Blobs.Specialized;
using Diginsight.SmartCache;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Navigation;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Search;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using static MetadataRegressionChecks;

/// <summary>Replay the publisher's actual bytes and deletion set, not a second implementation of its format.</summary>
internal static class BlobReleaseReplicaChecks
{
    private sealed record Packet(Dictionary<string, string> Markers, Dictionary<string, string[]> Stages,
        Dictionary<string, byte[]> Files, string[] Collected);

    public static async Task RunAsync(string packetPath)
    {
        var packet = JsonSerializer.Deserialize<Packet>(await File.ReadAllBytesAsync(packetPath), JsonSerializerOptions.Web)
            ?? throw new InvalidDataException("Missing release fixture.");
        string[] stages = ["original", "baseline", "interrupted", "rendered", "edited", "revoked"];
        var names = stages.SelectMany(s => packet.Stages[s]).ToArray();
        Assert(names.Length == packet.Files.Count && names.ToHashSet().SetEquals(packet.Files.Keys) &&
            names.All(n => !n.StartsWith('/') && !n.Contains('\\') && n != StorageLayout.Current.MarkerBlob &&
                ContentKeyGuard.IsSafe(n.StartsWith(".smartdocs/", StringComparison.Ordinal) ? n[".smartdocs/".Length..] : n)) &&
            packet.Collected.All(n => packet.Files.ContainsKey(n) && n.StartsWith(".smartdocs/", StringComparison.Ordinal)),
            "Only safe fixture objects can be staged or collected.");
        var publications = packet.Markers.ToDictionary(p => p.Key, p =>
            JsonSerializer.Deserialize<BlobPublication>(p.Value, JsonSerializerOptions.Web) ?? throw new InvalidDataException("Empty pointer."));
        var baseline = publications["baseline"];
        var rendered = publications["rendered"];
        var edited = publications["edited"];
        Assert(baseline.Schema == 2 && baseline.RenderRevision is null && rendered.ContentRevision == baseline.ContentRevision &&
            rendered.RenderRevision == rendered.Revision && edited.PreviousRevision == rendered.Revision &&
            edited.ContentRevision != baseline.ContentRevision && edited.RenderRevision is null &&
            publications["rollback"].Revision == rendered.Revision && packet.Stages["interrupted"].Length == 200,
            "Expected an interrupted render-only update, edit and rollback.");

        string connection = BlobReplicaChecks.EmulatorConnection();
        var service = new BlobServiceClient(connection);
        string prefix = $"paired-{Guid.NewGuid():N}";
        var docs = service.GetBlobContainerClient(prefix);
        var control = service.GetBlobContainerClient(prefix + "-control");
        var marker = docs.GetBlobClient(StorageLayout.Current.MarkerBlob);
        async Task UploadAsync(IEnumerable<string> paths)
        {
            await Parallel.ForEachAsync(paths, new ParallelOptions { MaxDegreeOfParallelism = 8 }, async (name, ct) =>
                await docs.GetBlobClient(name).UploadAsync(BinaryData.FromBytes(packet.Files[name]), overwrite: false, ct));
        }
        async Task StageAsync(string stage)
        {
            string seal = StorageLayout.ReleaseManifest(publications[stage].Revision);
            await UploadAsync(packet.Stages[stage].Where(n => n != seal));
            await UploadAsync([seal]);
        }
        async Task UnderLeaseAsync(string current, Func<Task> work, string? activate = null)
        {
            var lease = marker.GetBlobLeaseClient();
            await lease.AcquireAsync(TimeSpan.FromSeconds(60));
            try
            {
                var before = (await marker.DownloadContentAsync()).Value;
                Assert(before.Content.ToString() == packet.Markers[current], "Expected the original active pointer under lease.");
                await work();
                var unchanged = (await marker.DownloadContentAsync()).Value;
                Assert(before.Details.ETag == unchanged.Details.ETag, "Staging and collection leave the active ETag untouched.");
                if (activate is null) return;
                await lease.RenewAsync();
                var put = await marker.UploadAsync(BinaryData.FromString(packet.Markers[activate]), new BlobUploadOptions
                {
                    Conditions = new BlobRequestConditions { LeaseId = lease.LeaseId, IfMatch = before.Details.ETag },
                });
                var (pointer, etag, _) = await BlobPublication.ReadAsync(docs, null, null, null, default);
                Assert(put.Value.ETag == etag && pointer.State == "ready" && pointer.Revision == publications[activate].Revision &&
                    pointer.Release is { SpaceId: "a", RouteBase: "/test" } && pointer.ManifestSha256 == publications[activate].ManifestSha256,
                    $"Conditional activation/readback of {activate}.");
            }
            finally { await lease.ReleaseAsync(); }
        }

        await docs.CreateAsync();
        bool createdControl = false;
        try
        {
            await control.CreateAsync();
            createdControl = true;
            await control.GetBlobClient("metadata.yml").UploadAsync(BinaryData.FromString("schema: smartdocs-metadata/v1\naccess: {}"));
            await control.GetBlobClient("start.md").UploadAsync(BinaryData.FromString("---\ntitle: Control handbook\n---\n# Control handbook"));
            await control.GetBlobClient(marker.Name).UploadAsync(BinaryData.FromString(packet.Markers["original"]));
            await UploadAsync(packet.Stages["original"]);
            await marker.UploadAsync(BinaryData.FromString(packet.Markers["original"]));
            await using var a = new Replica(connection, docs.Name, control.Name);
            await using var b = new Replica(connection, docs.Name, control.Name);
            Replica[] both = [a, b];
            await Task.WhenAll(both.Select(r => r.RestartAsync()));
            await a.MeasureNavigationAsync("schema-1");
            // Schema 1 returns Retry-After when the initial SQLite fill takes more than 200 ms.
            // Establish a ready baseline before the first publication. Never retry a sample.
            await Task.WhenAll(both.Select(r => r.WaitForLegacySearchAsync(publications["original"].Revision)));
            await SampleAsync(both, publications["original"], "original");
            await UnderLeaseAsync("original", () => StageAsync("baseline"), "baseline");
            foreach (var replica in both) replica.Reads.Reset();
            await a.MeasureNavigationAsync("schema-2 baseline");
            await SampleAsync(both, baseline, "before");
            await UnderLeaseAsync("baseline", async () =>
            {
                await Task.WhenAll(UploadAsync(packet.Stages["interrupted"]), SampleAsync(both, baseline, "first batch"));
                await b.RestartAsync();
                await CheckDeniedAsync(b, revoked: false);
            });
            await SampleAsync(both, baseline, "interrupted after cold restart");
            await SampleAsync(both, baseline, "paused retry and switch", next: rendered, publish: () => UnderLeaseAsync("baseline", async () =>
            {
                string[] renders = packet.Stages["rendered"].Where(n => n.StartsWith(".smartdocs/renders/", StringComparison.Ordinal)).ToArray();
                Assert(renders.Length == 236 && packet.Stages["rendered"].All(n => !n.StartsWith(".smartdocs/content/", StringComparison.Ordinal)),
                    "Render-only retry uploads 236 renderings without rewriting content.");
                await UploadAsync(renders.Take(200));
                await Task.Delay(TimeSpan.FromSeconds(3));
                string seal = StorageLayout.ReleaseManifest(rendered.Revision);
                await UploadAsync(packet.Stages["rendered"].Except(renders.Take(200)).Where(n => n != seal));
                await UploadAsync([seal]);
                await Task.Delay(TimeSpan.FromSeconds(1));
            }, "rendered"));
            foreach (var replica in both)
            {
                Assert(replica.Reads.WriteBacks == 0, "On-demand rendering never schedules immutable write-back.");
                await CheckTotalsAsync(replica, 2);
                await CheckDeniedAsync(replica, revoked: false);
                foreach (string name in StorageLayout.ReservedFolders)
                {
                    using var hidden = await replica.Reader.GetAsync($"/_content/test/{name}/revision.json");
                    Assert(hidden.StatusCode == HttpStatusCode.NotFound, "Reserved namespace must be hidden: " + name);
                }
            }
            await SampleAsync(both, rendered, "after");

            await a.SwitchDuringFillAsync(async () =>
            {
                await UnderLeaseAsync("rendered", () => StageAsync("edited"), "edited");
                await SampleAsync(both, edited, "edit", updated: true);
            });
            foreach (var replica in both)
            {
                await CheckTotalsAsync(replica, 3);
                using var deleted = await replica.Reader.GetAsync("/_content/test/assets/item128.png");
                Assert(deleted.StatusCode == HttpStatusCode.NotFound &&
                    (await replica.Reader.GetStringAsync("/_content/test/nested/extra.md")).Contains("New page"),
                    "Edit adds and deletes only in the new inventory.");
            }

            await UnderLeaseAsync("edited", async () =>
            {
                var preview = new Dictionary<string, ETag>();
                long bytes = 0;
                await foreach (var item in docs.GetBlobsAsync(BlobTraits.None, BlobStates.None, null, default))
                {
                    bytes += item.Properties.ContentLength ?? 0;
                    if (packet.Collected.Contains(item.Name)) preview.Add(item.Name, item.Properties.ETag!.Value);
                }
                Assert(preview.Count == packet.Collected.Length && preview.ContainsKey(StorageLayout.ReleaseManifest(baseline.Revision)) &&
                    !preview.Keys.Any(n => n.StartsWith(StorageLayout.ContentRoot(baseline.ContentRevision!), StringComparison.Ordinal)),
                    "Collection drops the old seal without dropping the previous release's shared content.");
                Console.WriteLine($"Collection preview: {preview.Count} objects; emulator bytes before collection={bytes}.");
                foreach (string name in packet.Collected)
                    await docs.GetBlobClient(name).DeleteAsync(conditions: new BlobRequestConditions { IfMatch = preview[name] });
            });
            await SampleAsync(both, edited, "post-collection", updated: true);
            await UnderLeaseAsync("edited", () => Task.CompletedTask, "rollback");
            await b.RestartAsync();
            string page = await b.Reader.GetStringAsync("/_page/test/article");
            string renderKey = packet.Stages["rendered"].Single(n => n.EndsWith("/article.md.render", StringComparison.Ordinal));
            Assert(page.Contains("Original handbook") && b.Reads.Count(renderKey) == 1 &&
                b.Reads.Count(StorageLayout.ContentRoot(baseline.ContentRevision!) + "article.md") == 0,
                "The cold replica uses the retained rendering without reading the source article.");
            await SampleAsync(both, rendered, "rollback");
            foreach (var replica in both)
            {
                await CheckTotalsAsync(replica, 2);
                Assert(await replica.Reader.GetStringAsync("/_content/test/assets/item128.png") == "image128", "Rollback restores removed bytes.");
            }
            await UnderLeaseAsync("rollback", () => StageAsync("revoked"), "revoked");
            foreach (var replica in both) await CheckDeniedAsync(replica, revoked: true);
            await b.RestartAsync();
            await CheckDeniedAsync(b, revoked: true);
            Console.WriteLine("PASS: paired releases, two replicas, paused/interrupted uploads, cold restart, pinned fill, guarded collection, rollback and revocation.");
        }
        finally
        {
            if (createdControl) await control.DeleteAsync();
            await docs.DeleteAsync();
        }
    }

    private static async Task SampleAsync(Replica[] hosts, BlobPublication expected, string phase, bool updated = false,
        BlobPublication? next = null, Func<Task>? publish = null)
    {
        string title = updated ? "Updated handbook" : "Original handbook";
        string paragraph = updated ? "Updated atlasword paragraph." : "Original atlasword paragraph.";
        (string Route, string Text)[] probes = [
            ("/", "Protected space"), ("/test", title), ("/control", "Control handbook"),
            ("/_page/test/article", paragraph), ("/_content/test/article.md", paragraph),
            ("/_content/test/logo.png", updated ? "updated-image" : "original-image"),
            ("/_nav/index", title), ("/_nav/children?prefix=test", title),
            ("/_search/manifest?space=a", "\"server\""), ("/_search/query", title)
        ];
        var samples = new List<Task>();
        var last = new long[hosts.Length * probes.Length];
        TimeSpan longest = TimeSpan.Zero;
        // Dispatch independently of the server's thread pool. Measure actual starts per route,
        // including the gaps across staging, the pause, the conditional PUT and its readback.
        void Round(BlobPublication required, BlobPublication? switchingTo = null)
        {
            int i = 0;
            foreach (var replica in hosts)
            foreach (var probe in probes)
            {
                long now = Stopwatch.GetTimestamp();
                if (last[i] != 0 && Stopwatch.GetElapsedTime(last[i], now) > longest)
                    longest = Stopwatch.GetElapsedTime(last[i], now);
                last[i++] = now;
                samples.Add(ProbeAsync(replica.Reader, probe.Route, probe.Text, required, switchingTo));
            }
        }
        Task? writing = null;
        if (publish is null) Round(expected);
        else
        {
            ArgumentNullException.ThrowIfNull(next);
            await Task.Factory.StartNew(() =>
            {
                var clock = Stopwatch.StartNew();
                int after = 0;
                for (int i = 0; after < 3; i++)
                {
                    int wait = (int)(i * 600 - clock.ElapsedMilliseconds);
                    if (wait > 0) Thread.Sleep(wait);
                    if (i == 3) writing = Task.Run(publish);
                    if (writing is { IsFaulted: true } or { IsCanceled: true }) break;
                    if (writing is { IsCompleted: true })
                    {
                        Round(next);
                        after++;
                    }
                    else Round(expected, writing is null ? null : next);
                }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }
        await Task.WhenAll(samples.Append(writing ?? Task.CompletedTask));
        Assert(longest < TimeSpan.FromSeconds(1), $"{phase}: sampling gap {longest.TotalMilliseconds:F1} ms exceeded one second.");
        string transition = next is null ? "" : $" -> {next.Revision}, max gap={longest.TotalMilliseconds:F1} ms";
        Console.WriteLine($"PASS: {phase}: {samples.Count} HTTP 200 samples, revision={expected.Revision}{transition}, article={title}.");

        async Task ProbeAsync(HttpClient client, string route, string text, BlobPublication required, BlobPublication? switchingTo)
        {
            using var response = await SendAsync(client, route);
            string body = await response.Content.ReadAsStringAsync();
            string? seal = response.Headers.TryGetValues("Fixture-Manifest", out var values) ? values.Single() : null;
            var observed = switchingTo is not null && seal == switchingTo.ManifestSha256 ? switchingTo : required;
            Assert(response.StatusCode == HttpStatusCode.OK && seal == observed.ManifestSha256 && body.Contains(text),
                $"{phase} {new Uri(client.BaseAddress!, route)}: expected '{text}' on {observed.Revision}; got {(int)response.StatusCode}, seal={seal}: {body[..Math.Min(body.Length, 300)]}");
            if (route.StartsWith("/_search/manifest", StringComparison.Ordinal))
                Assert(JsonSerializer.Deserialize<SearchManifestResponse>(body, JsonSerializerOptions.Web)?.Revision == observed.Revision,
                    "The search manifest belongs to the request's observed release.");
            if (route == "/_search/query")
            {
                var result = JsonSerializer.Deserialize<SearchQueryResponse>(body, JsonSerializerOptions.Web);
                Assert(result is { Complete: true, Articles: [{ SpaceId: "a", Href: "/test/article" } hit] } &&
                    hit.Matches.Any(match => match.Excerpt.Contains(paragraph)), "Search title, excerpt and route must agree.");
            }
            if (route == "/_nav/index")
                Assert(body.Contains("Control handbook") && body.Contains("test/nested/extra") == updated, "Navigation follows the same release.");
        }
    }

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, string route) => route == "/_search/query"
        ? client.PostAsJsonAsync(route, new SearchQueryRequest("space", "a", "atlasword")) : client.GetAsync(route);

    private static async Task CheckTotalsAsync(Replica replica, int count)
    {
        await replica.Host.Services.GetRequiredService<FolderMetricsIndex>().DiscoverAsync("");
        var totals = await replica.Reader.GetFromJsonAsync<FolderArticleStats>("/_nav/total");
        Assert(totals.Count == count && totals.Coverage == Coverage.Complete,
            $"Published navigation totals: expected {count} complete articles, got {totals}.");
    }

    private static async Task CheckDeniedAsync(Replica replica, bool revoked)
    {
        using var anonymous = replica.Client();
        using var unassigned = replica.Client();
        using var signin = await unassigned.GetAsync("/_fixture/unassigned");
        signin.EnsureSuccessStatusCode();
        if (revoked) await CheckTotalsAsync(replica, 1);
        HttpClient[] clients = revoked ? [replica.Reader, unassigned, anonymous] : [unassigned, anonymous];
        foreach (var client in clients)
        {
            foreach (string route in new[] { "/test", "/_page/test/article", "/_content/test/article.md", "/_content/test/logo.png",
                "/_search/manifest?space=a", "/_search/query", "/", "/_nav/index", "/_nav/children?prefix=test", "/_nav/total", "/control" })
            {
                using var response = await SendAsync(client, route);
                string body = await response.Content.ReadAsStringAsync();
                bool allowed = route switch
                {
                    "/test" or "/_page/test/article" => response.StatusCode ==
                        (client == anonymous ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden),
                    "/" or "/_nav/index" or "/control" => response.StatusCode == HttpStatusCode.OK && body.Contains("Control"),
                    "/_nav/children?prefix=test" => response.StatusCode == HttpStatusCode.OK &&
                        JsonSerializer.Deserialize<NavLevelResponse>(body, JsonSerializerOptions.Web) is { Children.Count: 0, Folders.Count: 0 },
                    "/_nav/total" => response.StatusCode == HttpStatusCode.NoContent && !revoked ||
                        response.StatusCode == HttpStatusCode.OK && JsonSerializer.Deserialize<FolderArticleStats>(body, JsonSerializerOptions.Web).Count == 1,
                    _ => response.StatusCode == HttpStatusCode.NotFound,
                };
                Assert(allowed && !body.Contains("Protected space") && !body.Contains("atlasword") &&
                    !body.Contains("Original") && !body.Contains("Updated") && !body.Contains("-image") && !body.Contains("test/"),
                    $"Denied {route} returned {(int)response.StatusCode}: {body[..Math.Min(body.Length, 300)]}");
            }
        }
    }

    private sealed class Replica(string connection, string name, string control) : IAsyncDisposable
    {
        private readonly TaskCompletionSource started = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource resume = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private WebApplication? app;
        private HttpClient? reader;
        public WebApplication Host => app ?? throw new InvalidOperationException("Replica not started.");
        public HttpClient Reader => reader ?? throw new InvalidOperationException("Reader not signed in.");
        public BlobReplicaChecks.ReadCounter Reads { get; } = new();
        public HttpClient Client() => new(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(Host.Urls.Single()) };

        private async Task<IResult> HeldReadAsync(ISmartCache cache, IContentSource content, ReaderAccess access, CancellationToken ct)
        {
            if (!await access.IsPathVisibleAsync("test/article.md", ct)) return Results.NotFound();
            string body = await cache.GetAsync(new ContentPathCacheKey("held", "test/article.md"), async token =>
            {
                started.TrySetResult();
                await resume.Task.WaitAsync(TimeSpan.FromSeconds(45), token);
                var file = await content.GetAsync("test/article.md", token) ?? throw new IOException("Lost pinned article.");
                return Encoding.UTF8.GetString(file.Bytes);
            }, cancellationToken: ct);
            return Results.Text(body);
        }

        public async Task SwitchDuringFillAsync(Func<Task> activate)
        {
            var old = Reader.GetStringAsync("/_fixture/fill");
            try
            {
                Task first = await Task.WhenAny(started.Task, old).WaitAsync(TimeSpan.FromSeconds(10));
                await first;
                Assert(first == started.Task, "The initial request must block inside its cache fill.");
                await activate();
            }
            finally { resume.TrySetResult(); }
            Assert((await old).Contains("Original handbook") && (await Reader.GetStringAsync("/_fixture/fill")).Contains("Updated handbook"),
                "An old request finishes on its own tree and cannot fill the new cache key.");
        }

        public async Task RestartAsync()
        {
            await DisposeAsync();
            Reads.Reset();
            app = await BlobReplicaChecks.StartAsync(0, connection, name, Reads, control,
                host => host.MapGet("/_fixture/fill", HeldReadAsync));
            reader = Client();
            using var signin = await reader.GetAsync("/_fixture/signin");
            Assert(signin.StatusCode == HttpStatusCode.Redirect, "Cookie sign-in on the restarted replica.");
        }
        public async Task WaitForLegacySearchAsync(string revision)
        {
            for (int attempt = 1; ; attempt++)
            {
                using var response = await Reader.GetAsync("/_search/manifest?space=a");
                if (response.StatusCode != HttpStatusCode.ServiceUnavailable || attempt == 3 ||
                    response.Headers.RetryAfter?.Delta is not { } delay)
                {
                    var manifest = await response.EnsureSuccessStatusCode().Content.ReadFromJsonAsync<SearchManifestResponse>();
                    Assert(manifest?.Revision == revision, "Schema-1 search must be ready before publication.");
                    return;
                }
                Console.WriteLine($"Schema-1 cold search before publication: HTTP 503, retrying in {delay.TotalSeconds}s.");
                await Task.Delay(delay);
            }
        }
        public async Task MeasureNavigationAsync(string phase)
        {
            foreach (string condition in new[] { "cold", "warm" })
            {
                int before = Reads.MarkerReads + Reads.ContentReads;
                long start = Stopwatch.GetTimestamp();
                string index = await Reader.GetStringAsync("/_nav/index");
                Assert(index.Contains("Original handbook") && index.Contains("Control handbook"), "Measured both visible spaces.");
                Console.WriteLine($"{phase} {condition} navigation: {Stopwatch.GetElapsedTime(start).TotalMilliseconds:F1} ms, {Reads.MarkerReads + Reads.ContentReads - before} Blob GETs.");
            }
        }
        public async ValueTask DisposeAsync()
        {
            reader?.Dispose();
            reader = null;
            if (app is not null)
            {
                await app.StopAsync();
                await app.DisposeAsync();
                app = null;
            }
        }
    }
}
