using System.Diagnostics.Metrics;
using System.Threading.Channels;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Shared.Sites;

namespace Diginsight.SmartDocs.Web.ContentSources;

/// <summary>The prerender behavior in force for one article: what to read, and what to store after rendering.</summary>
public sealed record PrerenderSettings(bool Read, bool WriteBack, long MinSourceBytes)
{
    public static PrerenderSettings Off { get; } = new(false, false, 0);
}

/// <summary>
/// Resolves <c>Site:Prerender</c> and a space's <c>Prerender</c> override into the settings for a content
/// key. A key no space claims, or a space that has not turned prerendering on, gets
/// <see cref="PrerenderSettings.Off"/>, under which the read path is exactly the one without this feature.
/// </summary>
public sealed class PrerenderPolicy(SiteOptions site, SpaceRegistry spaces)
{
    public PrerenderSettings For(string contentKey)
    {
        if (!spaces.TryResolve(contentKey, out SpaceOptions space, out _))
        {
            return PrerenderSettings.Off;
        }

        SpacePrerenderOptions? over = space.Prerender;
        if (!(over?.Enabled ?? site.Prerender.Enabled))
        {
            return PrerenderSettings.Off;
        }

        return new PrerenderSettings(
            true,
            over?.WriteBack ?? site.Prerender.WriteBack,
            over?.MinSourceBytes ?? site.Prerender.MinSourceBytes);
    }
}

/// <summary>Counters for stored renderings, under the meter <c>Diginsight.SmartDocs.Prerender</c>.</summary>
public static class PrerenderDiagnostics
{
    public const string MeterName = "Diginsight.SmartDocs.Prerender";

    private static readonly Meter Meter = new(MeterName);
    private static readonly Counter<long> Reads = Meter.CreateCounter<long>(
        "smartdocs.prerender.reads", description: "Stored-rendering reads by outcome: hit, unchanged, miss, invalid, error.");
    private static readonly Counter<long> Writes = Meter.CreateCounter<long>(
        "smartdocs.prerender.writes", description: "Write-back outcomes: stored, skipped, rejected, dropped, error.");

    public static void Read(string outcome) => Reads.Add(1, new KeyValuePair<string, object?>("outcome", outcome));

    public static void Write(string outcome) => Writes.Add(1, new KeyValuePair<string, object?>("outcome", outcome));
}

/// <summary>Runs write-back work off the request path.</summary>
public interface IArtifactWriteBackScheduler
{
    /// <summary>Queues <paramref name="work"/>; false when it was not accepted, which is never an error.</summary>
    bool TryEnqueue(Func<CancellationToken, Task> work);
}

/// <summary>
/// A bounded background queue for write-back. When the queue is full the work is dropped, not
/// awaited: a stored rendering is an optimization that the next cold read can still make.
/// </summary>
public sealed class ArtifactWriteBackService(ILogger<ArtifactWriteBackService> logger)
    : BackgroundService, IArtifactWriteBackScheduler
{
    private const int Capacity = 256;
    private const int Workers = 2;

    private readonly Channel<Func<CancellationToken, Task>> queue =
        Channel.CreateBounded<Func<CancellationToken, Task>>(
            new BoundedChannelOptions(Capacity) { FullMode = BoundedChannelFullMode.Wait });

    public bool TryEnqueue(Func<CancellationToken, Task> work)
    {
        if (queue.Writer.TryWrite(work))
        {
            return true;
        }

        PrerenderDiagnostics.Write("dropped");
        return false;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken) =>
        Task.WhenAll(Enumerable.Range(0, Workers).Select(_ => RunAsync(stoppingToken)));

    private async Task RunAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (Func<CancellationToken, Task> work in queue.Reader.ReadAllAsync(stoppingToken))
            {
                try
                {
                    using var activity = Observability.ActivitySource.StartMethodActivity(logger);

                    await work(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    PrerenderDiagnostics.Write("error");
                    logger.LogWarning(ex, "A rendered-article write-back failed; the article is unaffected.");
                }
            }
        }
        catch (OperationCanceledException)
        {
        }
    }
}
