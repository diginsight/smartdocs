using System.Diagnostics;
using System.Text.Json;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Shared.Rendering;

namespace Diginsight.SmartDocs.Web.Rendering;

/// <summary>
/// Renders a small built-in document once, in the background, when the process starts, so the one-time
/// cost of preparing the Markdown pipeline and the JSON serializers is not paid by the first reader.
/// Enabled by <c>Site:Rendering:WarmupOnStart</c>.
/// </summary>
public sealed class RenderingWarmupService(
    IMarkdownRenderer renderer,
    IHostApplicationLifetime lifetime,
    ILogger<RenderingWarmupService> logger) : BackgroundService
{
    private const string Sample = """
        ---
        title: Warm-up
        ---

        # Warm-up

        Text with `code`, a [link](../other.md), an image ![alt](pic.png) and a table.

        | A | B |
        |---|---|
        | 1 | 2 |

        ```mermaid
        graph TD; A-->B;
        ```
        """;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        var started = new TaskCompletionSource();
        using (lifetime.ApplicationStarted.Register(started.SetResult))
        {
            await started.Task.WaitAsync(stoppingToken);
        }

        try
        {
            await Task.Run(
                () =>
                {
                    long begin = Stopwatch.GetTimestamp();
                    RenderedPage page = renderer.Render(Sample, "warmup");
                    _ = JsonSerializer.Deserialize<RenderedPage>(JsonSerializer.SerializeToUtf8Bytes(page));
                    logger.LogInformation(
                        "Rendering warm-up finished in {Milliseconds:F0} ms", Stopwatch.GetElapsedTime(begin).TotalMilliseconds);
                },
                stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        catch (Exception ex)
        {
            // A warm-up is an optimization; an unhandled exception here would stop the host.
            logger.LogWarning(ex, "Rendering warm-up failed; the first reader pays the pipeline set-up instead");
        }
    }
}
