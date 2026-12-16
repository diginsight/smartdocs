using System.Collections;
using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Azure.Monitor.OpenTelemetry.Exporter;
using Diginsight.AspNetCore;
using Diginsight.Components;
using Diginsight.Components.Configuration;
using Diginsight.Diagnostics.AspNetCore;
using Diginsight.SmartCache;
using Diginsight.SmartDocs.Web;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OpenTelemetry;
using OpenTelemetry.Trace;
using static MetadataRegressionChecks;

internal static class DocumentTelemetryChecks
{
    public static async Task MeasureAsync()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        await using WebApplication receiver = builder.Build();
        var payloads = new List<string>();
        receiver.Run(async context =>
        {
            Stream body = context.Request.Body;
            using var gzip = context.Request.Headers.ContentEncoding.ToString().Contains("gzip")
                ? new GZipStream(body, CompressionMode.Decompress, leaveOpen: true) : null;
            using var reader = new StreamReader(gzip ?? body, Encoding.UTF8, leaveOpen: true);
            string payload = await reader.ReadToEndAsync(context.RequestAborted);
            lock (payloads) payloads.Add(payload);
            context.Response.StatusCode = 200;
            await context.Response.WriteAsync("{}", context.RequestAborted);
        });
        await receiver.StartAsync();
        try
        {
            string address = receiver.Services.GetRequiredService<IServer>().Features
                .Get<IServerAddressesFeature>()?.Addresses.Single()
                ?? throw new InvalidOperationException("Missing loopback ingestion address.");
            WebApplicationBuilder senderBuilder = WebApplication.CreateBuilder();
            senderBuilder.Logging.ClearProviders();
            senderBuilder.Host.ConfigureAppConfiguration2(NullLoggerFactory.Instance);
            senderBuilder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["OpenTelemetry:EnableTraces"] = "true",
                ["OpenTelemetry:EnableMetrics"] = "false",
                ["OpenTelemetry:TracingSamplingRatio"] = "0",
                ["OpenTelemetry:AzureMonitorConnectionString"] =
                    $"InstrumentationKey=00000000-0000-0000-0000-000000000001;IngestionEndpoint={address}",
            });
            senderBuilder.Services.AddAspNetCoreObservability(
                senderBuilder.Configuration, senderBuilder.Environment, out IOpenTelemetryOptions options);
            senderBuilder.Services.AddHttpObservability(options);
            senderBuilder.Services.AddHttpContextAccessor();
            senderBuilder.Services.Configure<AzureMonitorExporterOptions>(o => o.DisableOfflineStorage = true);
            senderBuilder.Services.AddOpenTelemetry().WithTracing(tracing => tracing
                .AddSource(DocumentTelemetry.SourceName, "Diginsight.SmartCache")
                .SetHttpHeadersSampler(
                    sp => new ParentBasedSampler(new TraceIdRatioBasedSampler(
                        sp.GetRequiredService<IOptions<OpenTelemetryOptions>>().Value.TracingSamplingRatio)),
                    static (_, fallback) => new DocumentSampler(fallback)));
            await using WebApplication senderApp = senderBuilder.Build();
            TracerProvider sender = senderApp.Services.GetRequiredService<TracerProvider>();
            using var baseline = new Rig(enabled: false);
            using var instrumented = new Rig();
            await baseline.Content.GetArticleRecordAsync("docs/a.md");
            await instrumented.Content.GetArticleRecordAsync("docs/a.md");
            for (int i = 0; i < 100; i++)
            {
                await baseline.Content.GetArticleRecordAsync("docs/a.md");
                await instrumented.Content.GetArticleRecordAsync("docs/a.md");
            }
            int expected = 101;
            for (int round = 0; round < 3; round++)
            {
                var first = await MeasureReadsAsync(round % 2 == 0 ? baseline : instrumented);
                var second = await MeasureReadsAsync(round % 2 == 0 ? instrumented : baseline);
                var off = round % 2 == 0 ? first : second;
                var on = round % 2 == 0 ? second : first;
                expected += 1000;
                Assert(sender.ForceFlush(20000), "Azure Monitor exporter flush must succeed against loopback.");
                Console.WriteLine($"Warm-cache round {round + 1}: baseline median/p95={off.Median:F4}/{off.P95:F4} ms; " +
                    $"telemetry median/p95={on.Median:F4}/{on.P95:F4} ms; added median={on.Median - off.Median:F4} ms; " +
                    $"caller allocations={off.Bytes}/{on.Bytes} bytes/read.");
                Assert(on.Median - off.Median <= 0.2, "Warm-hit absolute median overhead must stay below 0.2 ms.");
            }
            instrumented.Store.Error = new IOException("fixture secret");
            await ExpectAsync<IOException>(instrumented.Content.GetArticleRecordAsync("docs/export-error.md"));
            expected++;
            Assert(sender.ForceFlush(20000), "Failure export flush must succeed.");
            string[] received;
            lock (payloads) received = payloads.ToArray();
            var envelopes = new List<JsonElement>();
            foreach (string payload in received)
            {
                if (payload.TrimStart().StartsWith('['))
                {
                    using JsonDocument array = JsonDocument.Parse(payload);
                    envelopes.AddRange(array.RootElement.EnumerateArray().Select(e => e.Clone()));
                }
                else foreach (string line in payload.Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    using JsonDocument document = JsonDocument.Parse(line);
                    envelopes.Add(document.RootElement.Clone());
                }
            }
            JsonElement[] dependencies = envelopes.Where(e =>
                e.GetProperty("data").GetProperty("baseType").GetString() == "RemoteDependencyData").ToArray();
            Console.WriteLine($"EXPORT: expected={expected}, envelopes={envelopes.Count}, dependencies={dependencies.Length}, batches={received.Length}");
            Assert(dependencies.Length == expected, "Every canonical call must survive actual Azure exporter batching/serialization.");
            JsonElement failed = dependencies.Single(e =>
                e.GetProperty("data").GetProperty("baseData").GetProperty("properties")
                    .GetProperty("smartdocs.content_key").GetString() == "docs/export-error.md");
            JsonElement failureData = failed.GetProperty("data").GetProperty("baseData");
            Assert(!failureData.GetProperty("success").GetBoolean() &&
                failureData.GetProperty("properties").GetProperty("smartdocs.failure_code").GetString() == "SOURCE_READ_FAILED",
                "Azure dependency mapping preserves error status and safe failure fields.");
            Console.WriteLine($"PASS: actual Azure Monitor export to isolated loopback, {expected} canonical dependencies, " +
                $"{received.Sum(p => Encoding.UTF8.GetByteCount(p))} decoded bytes; absolute warm-hit budget passes.");
            Console.WriteLine("NOTE: microbenchmarks do not certify the 2% full-reader-request/CPU/throughput budget.");
        }
        finally { await receiver.StopAsync(); }
    }

    private static async Task<(double Median, double P95, long Bytes)> MeasureReadsAsync(Rig rig)
    {
        long[] samples = new long[1000];
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < samples.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            await rig.Content.GetArticleRecordAsync("docs/a.md");
            samples[i] = Stopwatch.GetTimestamp() - start;
        }
        long bytes = (GC.GetAllocatedBytesForCurrentThread() - allocated) / samples.Length;
        Array.Sort(samples);
        return (samples[500] * 1000.0 / Stopwatch.Frequency, samples[950] * 1000.0 / Stopwatch.Frequency, bytes);
    }

    public static async Task RunAsync()
    {
        using (var unavailable = new Rig())
        {
            await unavailable.Content.GetArticleRecordAsync("docs/a.md");
            Assert(unavailable.Store.Reads == 1 && unavailable.Renderer.Calls == 1,
                "Retrieval remains usable when the canonical source has no tracing provider.");
        }
        var exporter = new RecordingExporter();
        using TracerProvider provider = Sdk.CreateTracerProviderBuilder()
            .AddSource(DocumentTelemetry.SourceName)
            .AddSource("Diginsight.SmartCache")
            .SetSampler(new DocumentSampler(new AlwaysOffSampler()))
            .AddProcessor(new SimpleActivityExportProcessor(exporter)).Build();
        using var rig = new Rig();
        Console.WriteLine($"SmartCache assembly: {typeof(ISmartCache).Assembly.GetName().Version}");

        using (var parent = new Activity("unsampled-parent").Start())
        {
            var cold = await rig.Content.GetArticleRecordAsync("docs/a.md");
            var warm = await rig.Content.GetArticleRecordAsync("docs/a.md");
            Assert(cold.ResponseBytes!.SequenceEqual(warm.ResponseBytes!) && rig.Store.Reads == 1 && rig.Renderer.Calls == 1,
                "Telemetry does not add source reads, renders or change response bytes.");
        }
        Activity[] initial = exporter.Snapshot();
        Assert(initial.Length == 2 && initial.All(a => a.Source.Name == DocumentTelemetry.SourceName),
            "Retaining canonical spans does not promote unsampled nested cache spans.");
        Assert(Tag(initial[0], "cache_outcome") == "miss" && Tag(initial[1], "cache_outcome") == "hit",
            "Real SmartCache cold and warm outcomes are observed.");
        Assert(initial.All(a => a.Recorded && Tag(a, "content_key") == "docs/a.md" && Tag(a, "space_id") == "docs-id"),
            "Canonical spans survive an unsampled parent and carry actual mounted identity.");

        rig.Cache.Invalidate(new ContentPathInvalidationRule("docs/a.md"));
        await rig.Content.ReadHeadAsync("docs/a.md");
        await rig.Content.GetArticleRecordAsync("docs/a.md");
        Assert(Tag(exporter.Snapshot()[^1], "cache_outcome") == "miss",
            "A head-only memory entry must promote and is not a full article hit.");

        using var stale = new Rig(shortFreshness: true);
        var originalRecord = await stale.Content.GetArticleRecordAsync("docs/stale.md");
        await Task.Delay(TimeSpan.FromSeconds(2.1));
        var validated = await stale.Content.GetArticleRecordAsync("docs/stale.md");
        Assert(Tag(exporter.Snapshot()[^1], "cache_outcome") == "miss" && stale.Store.Validations == 1 &&
               stale.Renderer.Calls == 1 && originalRecord.ResponseETag == validated.ResponseETag,
            $"Expired full records require conditional origin validation, not a full hit, and preserve unchanged rendering " +
            $"(outcome={Tag(exporter.Snapshot()[^1], "cache_outcome")}, validations={stale.Store.Validations}, reads={stale.Store.Reads}, renders={stale.Renderer.Calls}).");

        using var invalidated = new Rig();
        invalidated.Store.Pause = true;
        Task<CachedContentSource.CachedArticleRecord> raced =
            invalidated.Content.GetArticleRecordAsync("docs/invalidated.md");
        await invalidated.Store.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        invalidated.Invalidations.Invalidate(new ContentPathInvalidationRule("docs/invalidated.md"));
        invalidated.Store.Pause = false;
        invalidated.Store.Release.SetResult();
        await raced;
        Activity[] retries = exporter.Snapshot().Where(a => Tag(a, "content_key") == "docs/invalidated.md").ToArray();
        Assert(retries.Length == 1 && Tag(retries[0], "cache_outcome") == "miss" &&
               invalidated.Store.Reads == 2,
            "An invalidation during the fetch retries inside one canonical miss observation.");

        using var opaque = new Rig(opaqueCache: true);
        await opaque.Content.GetArticleRecordAsync("docs/opaque.md");
        await opaque.Content.GetArticleRecordAsync("docs/opaque.md");
        Assert(Tag(exporter.Snapshot()[^1], "cache_outcome") == "unknown" && opaque.Store.Reads == 1,
            "A cache without outcome signals stays unknown on reuse; absence of factory execution is not hit evidence.");

        rig.Store.Pause = true;
        Task<CachedContentSource.CachedArticleRecord> leader = rig.Content.GetArticleRecordAsync("docs/racing.md");
        await rig.Store.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Task<CachedContentSource.CachedArticleRecord> waiter = rig.Content.GetArticleRecordAsync("docs/racing.md");
        using var cancelled = new CancellationTokenSource();
        Task<CachedContentSource.CachedArticleRecord> cancelledWaiter =
            rig.Content.GetArticleRecordAsync("docs/racing.md", cancelled.Token);
        cancelled.Cancel();
        await ExpectAsync<OperationCanceledException>(cancelledWaiter);
        rig.Store.Release.SetResult();
        await Task.WhenAll(leader, waiter);
        Activity[] racing = exporter.Snapshot().Where(a => Tag(a, "content_key") == "docs/racing.md").ToArray();
        Assert(racing.Length == 3 && racing.Count(a => Tag(a, "outcome") == "success") == 2 &&
               racing.Single(a => Tag(a, "outcome") == "cancelled").Status != ActivityStatusCode.Error,
            "Cancellation is not a render error and does not abort the shared fetch.");
        Assert(racing.All(a => Tag(a, "cache_outcome") == "miss") &&
               racing.Any(a => Tag(a, "cache_tier") == "coalesced"),
            "Coalesced waiters are misses even without running their own factory.");
        rig.Store.Pause = false;

        rig.Store.Error = new IOException("fixture secret\nhttps://credential.example");
        await ExpectAsync<IOException>(rig.Content.GetArticleRecordAsync("docs/read-error.md"));
        AssertFailure(exporter.Snapshot()[^1], "SOURCE_READ_FAILED");
        rig.Store.Error = null;
        rig.Renderer.Error = true;
        await ExpectAsync<InvalidOperationException>(rig.Content.GetArticleRecordAsync("docs/render-error.md"));
        AssertFailure(exporter.Snapshot()[^1], "RENDER_FAILED");
        rig.Renderer.Error = false;
        rig.Renderer.SerializationError = true;
        await ExpectAsync<NotSupportedException>(rig.Content.GetArticleRecordAsync("docs/serialize-error.md"));
        AssertFailure(exporter.Snapshot()[^1], "SERIALIZE_FAILED");
        rig.Renderer.SerializationError = false;

        rig.Store.Missing = true;
        await rig.Content.GetArticleRecordAsync("docs/absent.md");
        Assert(Tag(exporter.Snapshot()[^1], "outcome") == "not_found", "Missing probes are not rendering errors.");
        rig.Store.Missing = false;

        using var artifactRig = new Rig(prerender: true);
        RenderedArticle article = await RenderedArtifacts.RenderAsync(
            artifactRig.Renderer, "docs/artifact.md", Encoding.UTF8.GetBytes("# Article"));
        artifactRig.Store.Artifact = RenderedArtifacts.BuildFor(article, "fixture1", "docs/artifact.md",
            Encoding.UTF8.GetBytes("# Article"));
        await artifactRig.Content.GetArticleRecordAsync("docs/artifact.md");
        Assert(Tag(exporter.Snapshot()[^1], "cache_outcome") == "miss" &&
               Tag(exporter.Snapshot()[^1], "artifact_outcome") == "hit" && artifactRig.Store.Reads == 0,
            "Origin artifact hits are article-cache misses and require no source read.");
        await artifactRig.Content.GetArticleRecordAsync("docs/artifact.md");
        Assert(Tag(exporter.Snapshot()[^1], "cache_outcome") == "hit", "A warm artifact record is a cache hit.");
        artifactRig.Store.ArtifactError = true;
        await artifactRig.Content.GetArticleRecordAsync("docs/fallback.md");
        Assert(Tag(exporter.Snapshot()[^1], "outcome") == "success" &&
               Tag(exporter.Snapshot()[^1], "artifact_outcome") == "error",
            "A recovered artifact failure does not count as failed rendering.");

        using var rootRig = new Rig(root: true);
        await rootRig.Content.GetArticleRecordAsync("a.md");
        Assert(Tag(exporter.Snapshot()[^1], "content_key") == "a.md" &&
               Tag(exporter.Snapshot()[^1], "space_id") == "docs-id", "Root mounts keep real unprefixed keys.");

        int before = exporter.Snapshot().Length;
        rig.Http.HttpContext = null;
        await rig.Content.GetArticleRecordAsync("docs/background.md");
        rig.Http.HttpContext = new DefaultHttpContext();
        rig.Http.HttpContext.Request.Method = "POST";
        await rig.Content.GetArticleRecordAsync("docs/post.md");
        Assert(exporter.Snapshot().Length == before, "Background and non-GET work is not reader retrieval telemetry.");
        using var disabled = new Rig(enabled: false);
        await disabled.Content.GetArticleRecordAsync("docs/a.md");
        Assert(exporter.Snapshot().Length == before, "Disabling telemetry emits no canonical spans.");

        foreach (int length in new[] { 0, 47, 50, 51, 500 })
        {
            string original = new('x', length);
            string result = DocumentTelemetry.Retrieval.TruncateDescription(original);
            Assert(result.Length <= 50 && (length <= 50 ? result == original : result.EndsWith("...")),
                "Description truncation counts ellipsis in the exact 50-character limit.");
        }
        Assert(!DocumentTelemetry.Retrieval.TruncateDescription("a\r\nb").Contains('\n'),
            "Descriptions are single-line.");
        Console.WriteLine("PASS: canonical document telemetry, real-cache hit/miss/promotion/coalescing, failures, retention and disabled paths.");
    }

    private static string Tag(Activity activity, string name) => activity.GetTagItem("smartdocs." + name)?.ToString() ?? "";

    private static void AssertFailure(Activity activity, string code)
    {
        string description = Tag(activity, "failure_description");
        Assert(Tag(activity, "outcome") == "error" && activity.Status == ActivityStatusCode.Error &&
               Tag(activity, "failure_code") == code && description.Length is > 0 and <= 50 &&
               !description.Contains("secret") && !description.Contains("credential"),
            "Errors retain code and safe bounded description without leaking the exception.");
    }

    private static async Task ExpectAsync<T>(Task task) where T : Exception
    {
        try { await task; }
        catch (T) { return; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}.");
    }

    private sealed class RecordingExporter : BaseExporter<Activity>
    {
        private readonly List<Activity> activities = [];
        public Activity[] Snapshot() { lock (activities) return activities.ToArray(); }
        public override ExportResult Export(in Batch<Activity> batch)
        {
            lock (activities) foreach (Activity activity in batch) activities.Add(activity);
            return ExportResult.Success;
        }
    }

    private sealed class Rig : IDisposable
    {
        private readonly IHost host;
        private readonly DocumentTelemetry telemetry;
        public readonly HttpContextAccessor Http = new() { HttpContext = new DefaultHttpContext() };
        public readonly Store Store = new();
        public readonly Renderer Renderer = new();
        public ISmartCache Cache { get; }
        public CachedContentSource Content { get; }
        public MetadataInvalidationTracker Invalidations { get; } = new();

        public Rig(bool enabled = true, bool prerender = false, bool root = false,
            bool opaqueCache = false, bool shortFreshness = false)
        {
            Http.HttpContext!.Request.Method = "GET";
            HostApplicationBuilder builder = Host.CreateApplicationBuilder();
            builder.Logging.ClearProviders();
            builder.Services.AddSmartCache(builder.Configuration, builder.Environment,
                configureOptions: options =>
                {
                    options.MaxAge = TimeSpan.FromHours(1);
                    options.AbsoluteExpiration = TimeSpan.FromHours(2);
                });
            host = builder.Build();
            Cache = opaqueCache ? new PrerenderChecks.Cache() : host.Services.GetRequiredService<ISmartCache>();
            var space = new SpaceOptions { Id = "docs-id", RouteBase = root ? "/" : "/docs", Source = "FileSystem" };
            var spaces = new SpaceRegistry([space]);
            var registry = new SpaceContentRegistry([new(space, Store, Store)]);
            var invalidations = Invalidations;
            var freshness = new ContentFreshnessOptions();
            if (shortFreshness) freshness.Content = TimeSpan.FromSeconds(1);
            telemetry = new DocumentTelemetry(spaces, Http, enabled);
            Content = new CachedContentSource(Store, Store, Cache, invalidations, freshness,
                new ContentMetadataProvider(registry, spaces, Cache, invalidations, new MetadataParser(),
                    freshness, NullLogger<ContentMetadataProvider>.Instance),
                Renderer, NullLogger<CachedContentSource>.Instance,
                new PrerenderPolicy(new SiteOptions { Prerender = new SitePrerenderOptions { Enabled = prerender } }, spaces),
                documents: telemetry);
        }

        public void Dispose() { telemetry.Dispose(); host.Dispose(); }
    }

    private sealed class Store : IContentSource, IContentLister, IRenderedArtifactReader, IConditionalContentSource
    {
        public int Reads, Validations;
        public bool Pause, Missing, ArtifactError;
        public Exception? Error;
        public byte[]? Artifact;
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<ContentResult?> GetAsync(string contentKey, CancellationToken ct = default)
        {
            Reads++;
            if (Pause) { Started.TrySetResult(); await Release.Task.WaitAsync(ct); }
            if (Error is not null) throw Error;
            return Missing ? null : new ContentResult("# Article"u8.ToArray(), "text/markdown", "\"fixture\"");
        }
        public Task<IReadOnlyList<ChildEntry>> ListChildrenAsync(string prefix, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<ChildEntry>>([]);
        public Task<string?> ReadHeadAsync(string key, CancellationToken ct = default) => Task.FromResult<string?>("# Article");
        public async Task<ContentValidationResult> GetIfChangedAsync(string key, string? ifNoneMatchETag,
            CancellationToken ct = default)
        {
            Validations++;
            Assert(ifNoneMatchETag == "\"fixture\"", "Conditional reads carry the held source version.");
            return ContentValidationResult.Changed(await GetAsync(key, ct)
                ?? throw new InvalidOperationException("Conditional fixture content unexpectedly missing."));
        }
        public Task<ContentValidationResult> ReadArtifactAsync(string key, string pipelineId,
            string? ifNoneMatchETag, CancellationToken ct = default)
        {
            if (ArtifactError) throw new IOException("fixture secret");
            return Task.FromResult(Artifact is null ? ContentValidationResult.Missing :
                ContentValidationResult.Changed(new ContentResult(Artifact, "application/octet-stream", "\"artifact\"")));
        }
    }

    private sealed class Renderer : IMarkdownRenderer
    {
        public int Calls;
        public bool Error, SerializationError;
        public string PipelineId => "fixture1";
        public RenderedPage Render(string markdown, string contentDir)
        {
            Calls++;
            if (Error) throw new InvalidOperationException("fixture secret");
            IReadOnlyList<TocEntry> toc = SerializationError ? new BrokenToc() : Array.Empty<TocEntry>();
            return new RenderedPage("<h1>Article</h1>", "Article", toc, 1);
        }
    }

    private sealed class BrokenToc : IReadOnlyList<TocEntry>
    {
        public int Count => 1;
        public TocEntry this[int index] => throw new NotSupportedException("fixture secret");
        public IEnumerator<TocEntry> GetEnumerator() => throw new NotSupportedException("fixture secret");
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
