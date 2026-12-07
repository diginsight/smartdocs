using System.Diagnostics;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Shared.Sites;
using OpenTelemetry.Trace;

namespace Diginsight.SmartDocs.Web;

public sealed class DocumentTelemetry : IDisposable
{
    public const string SourceName = "Diginsight.SmartDocs.Documents";
    public const string ActivityName = "Smartdocs.Document.Retrieve";
    private const string ObservationProperty = "smartdocs.document.observation";
    private static readonly ActivitySource Source = new(SourceName);
    private readonly SpaceRegistry spaces;
    private readonly IHttpContextAccessor http;
    private readonly ActivityListener? cacheListener;

    public DocumentTelemetry(SpaceRegistry spaces, IHttpContextAccessor http, bool enabled)
    {
        this.spaces = spaces;
        this.http = http;
        if (!enabled) return;

        cacheListener = new ActivityListener
        {
            ShouldListenTo = static source => source.Name == "Diginsight.SmartCache",
            Sample = static (ref ActivityCreationOptions<ActivityContext> options) =>
                IsCacheLookup(options.Name) && Activity.Current?.GetCustomProperty(ObservationProperty) is Retrieval
                    ? ActivitySamplingResult.PropagationData : ActivitySamplingResult.None,
            SampleUsingParentId = static (ref ActivityCreationOptions<string> options) =>
                IsCacheLookup(options.Name) && Activity.Current?.GetCustomProperty(ObservationProperty) is Retrieval
                    ? ActivitySamplingResult.PropagationData : ActivitySamplingResult.None,
            ActivityStarted = static activity =>
            {
                if (IsCacheLookup(activity.OperationName) &&
                    activity.Parent?.GetCustomProperty(ObservationProperty) is Retrieval retrieval)
                {
                    activity.SetCustomProperty(ObservationProperty, retrieval);
                }
            },
            ActivityStopped = static activity =>
            {
                if (activity.GetCustomProperty(ObservationProperty) is not Retrieval retrieval) return;
                if (activity.GetTagItem("cache.coalesced") is 1)
                    retrieval.CacheMiss("coalesced");
                else if (activity.GetTagItem("cache.hit") is 0 || activity.GetTagItem("cache.disabled") is 1)
                    retrieval.CacheMiss("origin");
                else if (activity.GetTagItem("cache.hit") is 1)
                    retrieval.CacheHit();
            }
        };
        ActivitySource.AddActivityListener(cacheListener);
    }

    public Retrieval? Start(string contentKey)
    {
        if (cacheListener is null || !Source.HasListeners() ||
            http.HttpContext is not { } context || !HttpMethods.IsGet(context.Request.Method) ||
            !ContentKeyGuard.IsSafe(contentKey) ||
            !spaces.TryResolve(contentKey, out SpaceOptions space, out _))
            return null;

        Activity? activity = Source.StartActivity(ActivityName);
        if (activity is null) return null;
        activity.SetTag("smartdocs.operation", "document.retrieve");
        activity.SetTag("smartdocs.schema_version", "1");
        activity.SetTag("smartdocs.content_key", contentKey);
        activity.SetTag("smartdocs.space_id", space.Id);
        var retrieval = new Retrieval(activity);
        activity.SetCustomProperty(ObservationProperty, retrieval);
        return retrieval;
    }

    public void Dispose() => cacheListener?.Dispose();
    private static bool IsCacheLookup(string name) => name is "GetAsync" or "SmartCache.GetAsync";

    public sealed class Retrieval(Activity activity) : IDisposable
    {
        private bool hit;
        private bool miss;
        private string tier = "unknown";
        private string outcome = "error";
        private string stage = "unknown";
        private bool failed;

        public void CacheHit()
        {
            hit = true;
            if (!miss) tier = "memory";
        }

        public void CacheMiss(string cacheTier = "origin")
        {
            miss = true;
            if (tier != "coalesced") tier = cacheTier;
        }

        public void Stage(string failureStage) => stage = failureStage;
        public void Artifact(string artifactOutcome) =>
            activity.SetTag("smartdocs.artifact_outcome", artifactOutcome);

        public void Complete(bool exists) => outcome = exists ? "success" : "not_found";
        public void Cancel() => outcome = "cancelled";

        public void Fail(Exception exception)
        {
            failed = true;
            string code = stage switch
            {
                "source_read" => "SOURCE_READ_FAILED",
                "render" => "RENDER_FAILED",
                "serialize" => "SERIALIZE_FAILED",
                _ => "DOCUMENT_RETRIEVAL_FAILED"
            };
            string description = stage switch
            {
                "source_read" => exception is Azure.RequestFailedException azure
                    ? $"Source read failed (HTTP {azure.Status})."
                    : "Source read or validation failed.",
                "render" => "Markdown rendering failed.",
                "serialize" => "Rendered response serialization failed.",
                _ => "Document retrieval failed."
            };
            activity.SetStatus(ActivityStatusCode.Error);
            activity.SetTag("smartdocs.failure_stage", stage);
            activity.SetTag("smartdocs.failure_code", code);
            activity.SetTag("smartdocs.failure_description", TruncateDescription(description));
        }

        public static string TruncateDescription(string description)
        {
            string singleLine = description.Replace('\r', ' ').Replace('\n', ' ');
            return singleLine.Length <= 50 ? singleLine : singleLine[..47] + "...";
        }

        public void Dispose()
        {
            activity.SetTag("smartdocs.cache_outcome", miss ? "miss" : hit ? "hit" : "unknown");
            activity.SetTag("smartdocs.cache_tier", tier);
            activity.SetTag("smartdocs.outcome", outcome);
            if (!failed && outcome == "success") activity.SetStatus(ActivityStatusCode.Ok);
            activity.Dispose();
        }
    }
}

public sealed class DocumentSampler(Sampler fallback) : Sampler
{
    public override SamplingResult ShouldSample(in SamplingParameters samplingParameters)
    {
        if (samplingParameters.Name == DocumentTelemetry.ActivityName)
            return new SamplingResult(SamplingDecision.RecordAndSample);

        // Retaining the canonical span must not promote all its descendants to fully sampled traces.
        for (Activity? parent = Activity.Current; parent is not null; parent = parent.Parent)
        {
            if (parent.Source.Name != DocumentTelemetry.SourceName) continue;
            var original = new SamplingParameters(parent.Parent?.Context ?? default,
                samplingParameters.TraceId, samplingParameters.Name, samplingParameters.Kind,
                samplingParameters.Tags, samplingParameters.Links);
            return fallback.ShouldSample(original);
        }
        return fallback.ShouldSample(samplingParameters);
    }
}
