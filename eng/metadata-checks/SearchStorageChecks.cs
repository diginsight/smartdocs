using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Azure.Core.Pipeline;
using Azure.Storage.Blobs;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Navigation;
using Diginsight.SmartDocs.Web.Search;
using Diginsight.SmartDocs.Web.Shared.Rendering;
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
                await CheckReleasesAsync(transport, blob, requests, revisions, store, space, artifact,
                    await File.ReadAllBytesAsync(Path.Combine(source, "setup.md")));
            }
            finally { foreach (var reader in readers) reader?.Dispose(); }
        }
        finally { requests.HttpContext = null; }
        Console.WriteLine("PASS: Azure SDK ready checks, coalesced search loads, corrupt/oversized bindings, drained generations, recovery and legacy layout fallback.");
    }

    private static async Task CheckReleasesAsync(BlobFixture transport, BlobContentSource blob, HttpContextAccessor requests,
        BlobRevisionCoordinator revisions, SearchIndexStore store, SpaceOptions space, SearchArtifact artifact, byte[] markdown)
    {
        const string key = "setup.md";
        const string mounted = "blob/setup.md";
        string marker = StorageLayout.Current.MarkerBlob;
        string generation = Guid.NewGuid().ToString("N");
        string source = StorageLayout.ContentRoot(generation) + key;
        var renderer = new MarkdigMarkdownRenderer();
        string pipeline = renderer.PipelineId ?? throw new InvalidOperationException("The fixture needs a versioned renderer.");
        var article = await RenderedArtifacts.RenderAsync(renderer, mounted, markdown);
        byte[] rendered = RenderedArtifacts.BuildFor(article, pipeline, mounted, markdown);
        transport.Put(source, markdown);
        transport.Put("obsolete.md", "old root"u8.ToArray());
        static BlobRelease.Entry Entry(string name, byte[] bytes) =>
            new(name, bytes.Length, RenderedArtifacts.Md5Of(bytes), BlobRelease.Digest(bytes));
        static string Hash(IEnumerable<BlobRelease.Entry> entries) => BlobRelease.Digest(Encoding.UTF8.GetBytes(
            string.Concat(entries.Select(e => FormattableString.Invariant($"{e.Path}\t{e.Length}\t{e.Md5}\t{e.Sha256}\n")))));
        static async Task Reject<T>(Func<Task> read, string scenario) where T : Exception
        {
            try { await read(); }
            catch (T) { return; }
            throw new InvalidOperationException("Accepted " + scenario);
        }

        string Publish(Action<JsonObject>? manifestChange = null, Action<JsonObject>? pointerChange = null,
            Action<JsonObject>? searchChange = null, string[]? paths = null, byte[]? rendering = null)
        {
            string revision = Guid.NewGuid().ToString("N");
            string? renderRevision = rendering is null ? null : revision;
            var sources = (paths ?? [key]).Select(path => Entry(path, markdown)).ToArray();
            BlobRelease.Entry[] renders = rendering is null ? [] : [Entry(key, rendering)];
            if (rendering is not null)
                transport.Put(RenderedArtifacts.PathFor(key, pipeline, StorageLayout.WithRenders(revision))!, rendering);
            string contentSha256 = Hash(sources);
            var binding = JsonSerializer.SerializeToNode(new { revision, contentSha256, artifact }, Json)!.AsObject();
            searchChange?.Invoke(binding);
            byte[] search = JsonSerializer.SerializeToUtf8Bytes(binding);
            transport.Put($"{StorageLayout.Current.SearchPrefix}/revisions/{revision}/manifest.json", search);
            var manifest = JsonSerializer.SerializeToNode(new
            {
                schema = 2, spaceId = space.Id, revision, contentRevision = generation, renderRevision, routeBase = "/blob",
                pipeline = rendering is null ? null : pipeline, minSourceBytes = 0,
                startupSha256 = BlobRelease.StartupDigest(null), contentSha256, renderSha256 = Hash(renders), sources, renders,
                searchSha256 = artifact.Sha256, searchManifestSha256 = BlobRelease.Digest(search),
            }, Json)!.AsObject();
            manifestChange?.Invoke(manifest);
            byte[] seal = JsonSerializer.SerializeToUtf8Bytes(manifest);
            transport.Put(StorageLayout.ReleaseManifest(revision), seal);
            var pointer = JsonSerializer.SerializeToNode(new
            {
                schema = 2, revision, state = "ready", paths = Array.Empty<string>(), publisher = "fixture",
                contentRevision = generation, renderRevision, manifestSha256 = BlobRelease.Digest(seal),
                previousRevision = (string?)null, previousManifestSha256 = (string?)null,
            }, Json)!.AsObject();
            pointerChange?.Invoke(pointer);
            transport.Put(marker, JsonSerializer.SerializeToUtf8Bytes(pointer));
            requests.HttpContext = new DefaultHttpContext();
            return revision;
        }

        string baseline = Publish();
        using var held = await store.OpenAsync(space, default);
        var file = await blob.GetAsync(key);
        Assert(held?.Revision == baseline && file is not null && file.Bytes.SequenceEqual(markdown) &&
            (await blob.GetIfChangedAsync(key, file.ETag)).NotModified && await blob.GetAsync("obsolete.md") is null &&
            (await blob.ListChildrenAsync("")).Select(x => x.Path).SequenceEqual([key]) &&
            (await blob.ReadArtifactAsync(key, pipeline, null)).Content is null &&
            !await blob.TryWriteArtifactAsync(key, pipeline, rendered, null),
            "A release without stored renders reads only inventoried sources, never the live root or a runtime write-back.");

        Task Verify() => revisions.ReadyRevisionAsync(space, default);
        foreach (string[] names in new string[][] { [key, key], ["Setup.md", key], [key, "a.md"], ["a//x.md"],
            ["../x.md"], [".smartdocs/x.md"], ["x/_smartdocs/x.md"], [".render/x.md"], ["%2e/x.md"], ["x\\y.md"] })
        {
            Publish(paths: names);
            await Reject<BlobPublicationUnavailableException>(Verify, "invalid inventory " + string.Join(", ", names));
        }
        foreach (Action<JsonObject> change in new Action<JsonObject>[] {
            m => m["spaceId"] = "other", m => m["routeBase"] = "/other", m => m["routeBase"] = "/blob/sub",
            m => m["startupSha256"] = new string('a', 64), m => m["contentSha256"] = new string('b', 64),
            m => m["revision"] = generation, m => m.Remove("searchSha256"), m => m["schema"] = 3,
            m => m["sources"]![0]!["length"] = -1, m => m["unknown"] = true })
        {
            Publish(manifestChange: change);
            await Reject<BlobPublicationUnavailableException>(Verify, "a mismatched or incomplete release");
        }
        foreach (Action<JsonObject> change in new Action<JsonObject>[] {
            p => p["schema"] = 3, p => p["revision"] = new string('A', 32), p => p["state"] = "publishing",
            p => p["renderRevision"] = generation, p => p["previousRevision"] = generation,
            p => p["manifestSha256"] = new string('b', 64), p => p.Remove("renderRevision") })
        {
            Publish(pointerChange: change);
            await Reject<BlobPublicationUnavailableException>(Verify, "a malformed release pointer");
        }
        Publish(pointerChange: p => p["schema"] = 1);
        await Reject<JsonException>(() => BlobPublication.ReadAsync(blob.Container, null, null, null, default),
            "a schema-1 marker containing immutable bindings on a cold reader");
        Publish();
        string json = Encoding.UTF8.GetString(transport.Files[marker].Bytes);
        transport.Put(marker, Encoding.UTF8.GetBytes("{\"schema\":1," + json[1..]));
        await Reject<BlobPublicationUnavailableException>(Verify, "a duplicate pointer property");
        transport.Delete(StorageLayout.ReleaseManifest(Publish()));
        await Reject<BlobPublicationUnavailableException>(Verify, "a missing active seal despite a legacy marker");
        transport.Delete(marker);
        await Reject<JsonException>(() => BlobPublication.ReadAsync(blob.Container, null, null, null, default),
            "a cold fallback to a stale legacy marker after migration");

        Publish(searchChange: s => s["revision"] = generation);
        using var wrongRevision = await store.OpenAsync(space, default);
        Publish(searchChange: s => s["contentSha256"] = new string('a', 64));
        using var wrongSources = await store.OpenAsync(space, default);
        Publish(manifestChange: m => m["searchManifestSha256"] = new string('b', 64));
        using var wrongDigest = await store.OpenAsync(space, default);
        Assert(wrongRevision is null && wrongSources is null && wrongDigest is null,
            "A search object alone cannot stand in for a verified release binding.");

        string ready = Publish(rendering: rendered);
        string name = RenderedArtifacts.PathFor(key, pipeline, StorageLayout.WithRenders(ready))!;
        using var recovered = await store.OpenAsync(space, default);
        Assert(recovered?.Revision == ready && (await blob.ReadArtifactAsync(key, pipeline, null)).Content
            is { } stored && stored.Bytes.SequenceEqual(rendered) &&
            (await blob.ReadArtifactAsync(key, pipeline, stored.ETag)).NotModified &&
            (await blob.ReadArtifactAsync(key, "other", null)).Content is null, "A verified render generation is usable.");
        transport.Delete(name);
        Assert((await blob.ReadArtifactAsync(key, pipeline, null)).Content is null, "Missing rendering falls back to source.");
        transport.Put(name, [0]);
        await Reject<InvalidDataException>(() => blob.ReadArtifactAsync(key, pipeline, null), "corrupt rendering");
        Publish(rendering: RenderedArtifacts.BuildFor(article, pipeline, mounted, "wrong source"u8.ToArray()));
        await Reject<InvalidDataException>(() => blob.ReadArtifactAsync(key, pipeline, null), "wrong render source");
        transport.Put(source, "bad"u8.ToArray());
        await Reject<BlobPublicationUnavailableException>(() => blob.ReadHeadAsync(key), "corrupt article head");
        transport.Delete(source);
        await Reject<BlobPublicationUnavailableException>(() => blob.GetAsync(key), "missing article");
        transport.Put(marker, JsonSerializer.SerializeToUtf8Bytes(new BlobPublication(1, generation, null, "ready", [], "fixture"), Json));
        requests.HttpContext = new DefaultHttpContext();
        await Reject<BlobPublicationUnavailableException>(Verify, "an in-place downgrade");
        Console.WriteLine("PASS: immutable pointer, seal, inventory, search, rendering, conditional reads and downgrade refusals.");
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
            if (request.RequestUri.Query.Contains("comp=list", StringComparison.Ordinal))
            {
                string prefix = Files.Keys.Any(key => key.StartsWith(".smartdocs/releases/", StringComparison.Ordinal))
                    ? "<BlobPrefix><Name>.smartdocs/releases/</Name></BlobPrefix>" : "";
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent($"<EnumerationResults><Blobs>{prefix}</Blobs><NextMarker/></EnumerationResults>",
                        Encoding.UTF8, "application/xml")
                });
            }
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
