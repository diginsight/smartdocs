using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Navigation;
using Diginsight.SmartDocs.Web.Search;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using static MetadataRegressionChecks;

internal static class SearchStorageChecks
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static async Task RunAsync(IServiceProvider host, string root)
    {
        // Exercise the real Azure SDK (including conditional reads), without credentials or a storage account.
        var transport = new BlobFixture();
        using var httpClient = new HttpClient(transport);
        var clientOptions = new BlobClientOptions { Transport = new HttpClientTransport(httpClient) };
        clientOptions.Retry.MaxRetries = 0;
        var blob = new BlobContentSource(new BlobContainerClient(new Uri("https://fixture.invalid/docs"), clientOptions),
            NullLogger<BlobContentSource>.Instance);
        var space = new SpaceOptions { Id = "blob", RouteBase = "/blob", Source = "Blob",
            Blob = new() { ContainerName = "docs", AccountUri = "https://fixture.invalid" } };
        var spaces = new SpaceRegistry([space]);
        var content = new SpaceContentRegistry([new(space, blob, blob)]);
        var requests = new HttpContextAccessor();
        var revisions = new BlobRevisionCoordinator(content, spaces, requests, NullLogger<BlobRevisionCoordinator>.Instance);
        var site = new SiteOptions { Search = new() { Enabled = true, MaxIndexBytes = 1024 * 1024, CacheBudgetBytes = 4 * 1024 * 1024 } };
        await using var store = new SearchIndexStore(Options.Create(site), spaces, content, new MetadataInvalidationTracker(),
            revisions, host.GetRequiredService<IWebHostEnvironment>(), host.GetRequiredService<IHostApplicationLifetime>(),
            TimeProvider.System, NullLogger<SearchIndexStore>.Instance, new FileSystemWatchState());
        var settings = new SearchBuildSettings("blob", "/blob", ["/blob"], []);
        string source = Directory.CreateDirectory(Path.Combine(root, "source")).FullName;
        File.WriteAllText(Path.Combine(source, "setup.md"), "# Mount\n\n## Configure\n\nRead this passage.");
        string output = Directory.CreateDirectory(Path.Combine(root, "built")).FullName;
        var artifact = await SearchIndexBuilder.BuildAsync(source, ["setup.md"], settings, output,
            m => throw new InvalidOperationException(m), default);
        string objectName = $"{StorageLayout.Current.SearchPrefix}/objects/{artifact.Sha256}.sqlite.gz";
        transport.Put(objectName, await File.ReadAllBytesAsync(Path.Combine(output, "index.sqlite.gz")));
        string Publish(SearchArtifact value, string state = "ready", StorageLayout? layout = null)
        {
            layout ??= StorageLayout.Current;
            string revision = Guid.NewGuid().ToString("N");
            transport.Put(layout.MarkerBlob, JsonSerializer.SerializeToUtf8Bytes(
                new BlobPublication(1, revision, null, state, [], "fixture"), Json));
            transport.Put($"{layout.SearchPrefix}/revisions/{revision}/manifest.json",
                JsonSerializer.SerializeToUtf8Bytes(new { revision, artifact = value }, Json));
            requests.HttpContext = new DefaultHttpContext();
            return revision;
        }
        async Task<SearchIndexLease?> Open() => await store.OpenAsync(space, default);
        try
        {
            string good = Publish(artifact);
            var readers = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Open()));
            try
            {
                using var held = await Open();
                Assert(held?.Revision == good && transport.Reads[StorageLayout.Current.MarkerBlob] == 1 && transport.Reads[objectName] == 1,
                    "Racing loads share one object, with one ready marker per request.");
                string pinned = held!.DatabasePath;
                Publish(artifact with { ConfigHash = "wrong" });
                using var invalid = await Open();
                Assert(invalid is null && !store.IsCurrent(space, good) && File.Exists(pinned) && transport.Reads[objectName] == 1,
                    "Wrong configuration retires the old generation without downloading or deleting open bytes.");
                Publish(artifact with { DecodedBytes = site.Search.MaxIndexBytes + 1 });
                using var oversized = await Open();
                Assert(oversized is null && transport.Reads[objectName] == 1, "An oversized manifest is refused before download.");
                Publish(artifact with { SpaceId = "elsewhere" });
                using var wrongScope = await Open();
                Assert(wrongScope is null, "An artifact bound to another space is not served.");
                Publish(artifact with { Articles = 0 });
                using var wrongCounts = await Open();
                Assert(wrongCounts is null, "A correct digest cannot make incorrect manifest counts trustworthy.");
                var gzip = transport.Files[objectName].Bytes;
                transport.Put(objectName, gzip[..^2]);
                Publish(artifact);
                using var truncated = await Open();
                Assert(truncated is null, "A corrupt/truncated object cannot activate.");
                transport.Put(objectName, gzip);
                var next = Publish(artifact);
                using var recovered = await Open();
                Assert(recovered?.Revision == next, "An interrupted generation recovers from the next verified revision.");
                Publish(artifact, "publishing");
                try { using var unexpected = await Open(); throw new InvalidOperationException("Incomplete marker accepted."); }
                catch (BlobPublicationUnavailableException) { }
                Assert(!store.IsCurrent(space, next), "An incomplete publication cannot use the previously active object.");

                // A container not republished since the .smartdocs/ layout is still served from its legacy layout.
                transport.Delete(StorageLayout.Current.MarkerBlob);
                string legacyObject = $"{StorageLayout.Legacy.SearchPrefix}/objects/{artifact.Sha256}.sqlite.gz";
                transport.Put(legacyObject, gzip);
                int currentReads = transport.Reads[objectName];
                string legacy = Publish(artifact, layout: StorageLayout.Legacy);
                using var legacyLease = await Open();
                Assert(legacyLease?.Revision == legacy &&
                       transport.Reads[legacyObject] == 1 && transport.Reads[objectName] == currentReads,
                    "A legacy-only container serves its revision from the legacy marker and search objects.");
                // Once a publisher creates the current marker it decides, even while legacy blobs remain.
                Publish(artifact, "publishing");
                try { using var unexpected = await Open(); throw new InvalidOperationException("Legacy marker outranked the current one."); }
                catch (BlobPublicationUnavailableException) { }
                string migrated = Publish(artifact);
                using var migratedLease = await Open();
                Assert(migratedLease?.Revision == migrated &&
                       transport.Reads[objectName] == currentReads + 1 && transport.Reads[legacyObject] == 1,
                    "After migration every reserved object is read from .smartdocs/ only.");
            }
            finally { foreach (var reader in readers) reader?.Dispose(); }
        }
        finally { requests.HttpContext = null; }
        Console.WriteLine("PASS: Azure SDK ready checks, coalesced search loads, corrupt/oversized bindings, drained generations, recovery and legacy layout fallback.");
    }

    private sealed class BlobFixture : HttpMessageHandler
    {
        public ConcurrentDictionary<string, (byte[] Bytes, string ETag)> Files { get; } = new();
        public ConcurrentDictionary<string, int> Reads { get; } = new();
        public void Put(string name, byte[] bytes) => Files[name] = (bytes, $"\"{Guid.NewGuid():N}\"");
        public void Delete(string name) => Files.TryRemove(name, out _);
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (request.Method != HttpMethod.Get || request.RequestUri!.Host != "fixture.invalid")
                throw new InvalidOperationException("Search host must only read its fixture container.");
            string name = request.RequestUri.AbsolutePath["/docs/".Length..];
            Reads.AddOrUpdate(name, 1, (_, n) => n + 1);
            if (!Files.TryGetValue(name, out var file)) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
            if (request.Headers.IfNoneMatch.Any(x => x.Tag == file.ETag))
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotModified));
            var response = new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(file.Bytes) };
            response.Headers.ETag = EntityTagHeaderValue.Parse(file.ETag);
            response.Headers.TryAddWithoutValidation("x-ms-blob-type", "BlockBlob");
            response.Content.Headers.ContentLength = file.Bytes.Length;
            response.Content.Headers.LastModified = DateTimeOffset.UtcNow;
            return Task.FromResult(response);
        }
    }
}
