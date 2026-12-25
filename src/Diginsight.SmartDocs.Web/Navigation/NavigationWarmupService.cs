using System.Collections.Concurrent;
using System.Threading.Channels;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Shared.Navigation;

namespace Diginsight.SmartDocs.Web.Navigation;

public interface INavigationWarmupQueue
{
    void SuggestChildren(IReadOnlyList<NavChild> children);
    void SuggestChangedParent(string path);
}

public sealed class NavigationWarmupService(
    CachedDynamicNavBuilder nav,
    FolderMetricsIndex metrics,
    NavChangePublisher publisher,
    ForegroundRequestGate foreground,
    IConfiguration configuration,
    IHostApplicationLifetime lifetime,
    TimeProvider clock,
    ILogger<NavigationWarmupService> logger)
    : BackgroundService, INavigationWarmupQueue
{
    private static readonly TimeSpan FirstResponseGrace = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan MaximumForegroundPause = TimeSpan.FromSeconds(2);

    private readonly Channel<WarmupRequest> _requests = Channel.CreateBounded<WarmupRequest>(
        new BoundedChannelOptions(32) { SingleReader = true });
    private readonly ConcurrentDictionary<string, byte> _pending = new(StringComparer.OrdinalIgnoreCase);
    private readonly bool _prefetch = configuration.GetValue<bool>("Site:NavigationPrefetch");

    public void SuggestChildren(IReadOnlyList<NavChild> children)
    {
        if (!_prefetch) return;
        foreach (NavChild child in children)
        {
            if (child.IsSection && child.Prefix is not null) Enqueue(child.Prefix);
        }
    }

    public void SuggestChangedParent(string path)
    {
        string normalized = path.Replace('\\', '/').Trim('/');
        if (normalized.Length == 0) return; // A global change already schedules complete rediscovery.
        int slash = normalized.LastIndexOf('/');
        Enqueue(slash < 0 ? string.Empty : normalized[..slash]);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await WaitForApplicationStartedAsync(stoppingToken);
        if (metrics.WarmupEnabled)
        {
            await foreground.WaitForFirstResponseOrGraceAsync(FirstResponseGrace, stoppingToken);
            logger.LogInformation("Navigation startup warm-up started after the application began listening");

            try
            {
                await RunStartupWarmupAsync(stoppingToken);
                logger.LogInformation("Navigation startup warm-up completed");
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Navigation startup warm-up failed");
            }
        }
        else
        {
            logger.LogInformation("Navigation startup warm-up disabled by configuration; queued navigation warm-up is also disabled");
            return;
        }

        await foreach (WarmupRequest request in _requests.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                using var activity = Observability.ActivitySource.StartMethodActivity(
                    logger, () => new { request.Prefix });

                if (!IsCurrent(request)) continue;
                await foreground.WaitForBackgroundTurnAsync(MaximumForegroundPause, stoppingToken);
                if (IsCurrent(request)) await nav.GetChildrenAsync(request.Prefix, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Queued navigation warm-up failed for {Prefix}", request.Prefix);
            }
            finally
            {
                _pending.TryRemove(request.Prefix, out _);
            }
        }
    }

    private async Task RunStartupWarmupAsync(CancellationToken cancellationToken)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        string snapshotPath = SnapshotPath(configuration);
        if (await metrics.LoadSnapshotAsync(snapshotPath, cancellationToken) > 0)
        {
            await publisher.PublishCountsReadyAsync();
        }

        var reachable = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (NavChild root in await nav.GetChildrenAsync(string.Empty, cancellationToken))
        {
            if (!root.IsSection || root.Prefix is null)
            {
                continue;
            }

            await foreground.WaitForBackgroundTurnAsync(MaximumForegroundPause, cancellationToken);
            reachable.UnionWith(await metrics.DiscoverAsync(
                root.Prefix,
                cancellationToken,
                WaitForForegroundAsync));
            await publisher.PublishCountsReadyAsync();
        }

        metrics.PruneUnreachable(reachable);
        metrics.Invalidate(string.Empty);
        await metrics.DrainAsync(cancellationToken);

        await publisher.PublishCountsReadyAsync();
        await metrics.SaveSnapshotAsync(snapshotPath, cancellationToken);
    }

    private async Task WaitForApplicationStartedAsync(CancellationToken cancellationToken)
    {
        if (lifetime.ApplicationStarted.IsCancellationRequested)
        {
            return;
        }

        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using CancellationTokenRegistration registration =
            lifetime.ApplicationStarted.Register(static state => ((TaskCompletionSource)state!).TrySetResult(), started);
        await started.Task.WaitAsync(cancellationToken);
    }

    private bool IsCurrent(WarmupRequest request) =>
        request.Version == CachedDynamicNavBuilder.Version &&
        clock.GetElapsedTime(request.EnqueuedAt) < TimeSpan.FromSeconds(30) && !nav.IsLevelResident(request.Prefix);

    private void Enqueue(string prefix)
    {
        if (!metrics.WarmupEnabled) return;
        if (_pending.TryAdd(prefix, 0) && !_requests.Writer.TryWrite(
            new WarmupRequest(prefix, clock.GetTimestamp(), CachedDynamicNavBuilder.Version)))
        {
            _pending.TryRemove(prefix, out _);
        }
    }

    private Task WaitForForegroundAsync(CancellationToken cancellationToken) =>
        foreground.WaitForBackgroundTurnAsync(MaximumForegroundPause, cancellationToken);

    private static string SnapshotPath(IConfiguration configuration) =>
        configuration["Site:MetricsSnapshotPath"] is { Length: > 0 } configured
            ? configured
            : Path.Combine(AppContext.BaseDirectory, "nav-metrics-snapshot.json");

    private sealed record WarmupRequest(string Prefix, long EnqueuedAt, long Version);
}
