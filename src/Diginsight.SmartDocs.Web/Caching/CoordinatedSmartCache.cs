using System.Diagnostics.CodeAnalysis;
using System.Threading.Channels;
using Diginsight.Diagnostics;
using Diginsight.SmartCache;
using Diginsight.SmartCache.Externalization;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace Diginsight.SmartDocs.Web.Caching;

/// <summary>Observes local and companion invalidations before they reach the underlying cache.</summary>
public sealed class CoordinatedSmartCache(
    ISmartCache inner,
    ICacheCompanion companion,
    MetadataInvalidationTracker metadata,
    RemoteContentInvalidations remote,
    ILogger<CoordinatedSmartCache> logger,
    BlobRevisionCoordinator? revisions = null) : ISmartCache
{
    internal bool IsImmutable(string path) => revisions?.ImmutableVersion(path) is not null;

    public async Task<T> GetAsync<T>(
        object key,
        Func<CancellationToken, Task<T>> fetchAsync,
        SmartCacheOperationOptions? operationOptions = null,
        Type? callerType = null,
        CancellationToken cancellationToken = default)
    {
        if (key is not ContentPathCacheKey path || revisions is null)
        {
            return await inner.GetAsync(key, fetchAsync, operationOptions, callerType, cancellationToken);
        }
        while (true)
        {
            var capture = await revisions.CaptureAsync(path.Path, cancellationToken);
            if (capture.Snapshots.Count == 0)
                return await inner.GetAsync(key, fetchAsync, operationOptions, callerType, cancellationToken);
            T value = await inner.GetAsync(path with { PublicationRevision = capture.Version },
                ct => revisions.RunPinnedAsync(capture, fetchAsync, ct), operationOptions, callerType, cancellationToken);
            if (capture.Version == revisions.CurrentVersion(path.Path)) return value;
        }
    }

    public bool TryGetDirectFromMemory(object key, [NotNullWhen(true)] out Type? type, out object? value)
    {
        if (key is ContentPathCacheKey path && revisions is not null)
        {
            if (!revisions.TryCurrentVersion(path.Path, out string? version))
            {
                type = null;
                value = null;
                return false;
            }
            key = path with { PublicationRevision = version };
        }
        return inner.TryGetDirectFromMemory(key, out type, out value);
    }

    public void Invalidate(IInvalidationRule rule)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(
            logger, () => new { ruleType = rule.GetType().Name });

        if (rule is ContentPathInvalidationRule paths)
        {
            metadata.Invalidate(paths);
        }
        inner.Invalidate(rule);
    }

    public void Invalidate(InvalidationDescriptor descriptor)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        bool foreign = !string.Equals(descriptor.Emitter, companion.SelfLocationId, StringComparison.Ordinal);
        if (foreign && descriptor.Rule is ContentPathInvalidationRule paths)
        {
            metadata.Invalidate(paths);
            inner.Invalidate(descriptor);
            if (paths.Kind is null)
            {
                remote.Enqueue(paths);
            }
            return;
        }
        inner.Invalidate(descriptor);
    }

    public void AddExternalMiss(CacheMissDescriptor descriptor) => inner.AddExternalMiss(descriptor);
}

public static class SmartCacheCoordination
{
    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(SmartCacheCoordination))) ?? NullLogger.Instance;

    public static void Register(IServiceCollection services)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        ServiceDescriptor descriptor = services.Single(item => item.ServiceType == typeof(ISmartCache));
        Type implementation = descriptor.ImplementationType
            ?? throw new InvalidOperationException("The SmartCache service must have a concrete implementation type.");
        services.AddSingleton(implementation);
        services.AddSingleton<MetadataInvalidationTracker>();
        services.AddSingleton<RemoteContentInvalidations>();
        services.AddSingleton<BlobRevisionCoordinator>();
        services.Replace(ServiceDescriptor.Singleton<ISmartCache>(sp =>
        {
            ISmartCache inner = (ISmartCache)sp.GetRequiredService(implementation);
            var revisions = sp.GetRequiredService<BlobRevisionCoordinator>();
            var cache = new CoordinatedSmartCache(
                inner,
                sp.GetRequiredService<ICacheCompanion>(),
                sp.GetRequiredService<MetadataInvalidationTracker>(),
                sp.GetRequiredService<RemoteContentInvalidations>(),
                sp.GetRequiredService<ILogger<CoordinatedSmartCache>>(),
                revisions);
            revisions.Changed += rule =>
            {
                cache.Invalidate(rule);
                sp.GetRequiredService<RemoteContentInvalidations>().Enqueue(rule);
            };
            return cache;
        }));
    }
}

public sealed class RemoteContentInvalidations
{
    private readonly Channel<ContentPathInvalidationRule> queue = Channel.CreateUnbounded<ContentPathInvalidationRule>(
        new UnboundedChannelOptions { SingleReader = true });

    public void Enqueue(ContentPathInvalidationRule rule)
    {
        if (!queue.Writer.TryWrite(rule))
        {
            throw new InvalidOperationException("Unable to queue a remote content invalidation.");
        }
    }

    public IAsyncEnumerable<ContentPathInvalidationRule> ReadAllAsync(CancellationToken cancellationToken) =>
        queue.Reader.ReadAllAsync(cancellationToken);
}
