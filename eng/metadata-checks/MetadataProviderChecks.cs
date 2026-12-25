using System.Diagnostics.CodeAnalysis;
using System.Text;
using Diginsight.SmartCache;
using Diginsight.SmartCache.Externalization;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.Extensions.Logging.Abstractions;
using static MetadataRegressionChecks;

internal static class MetadataProviderChecks
{
    public static async Task RunAsync()
    {
        var space = new SpaceOptions { Id = "docs", RouteBase = "/docs", Title = "Docs", Source = "FileSystem" };
        var source = new Source();
        var registry = new SpaceContentRegistry([new(space, source, source)]);
        var spaces = new SpaceRegistry([space]);
        var tracker = new MetadataInvalidationTracker();
        var cache = new Cache();
        var provider = new ContentMetadataProvider(registry, spaces, cache, tracker, new MetadataParser(),
            new ContentFreshnessOptions(), NullLogger<ContentMetadataProvider>.Instance);
        source.Files["metadata.yml"] = "schema: smartdocs-metadata/v1\naccess: {requires: [authenticated]}";
        MetadataOutcome first = await provider.GetForSpaceAsync("docs");
        Assert(first.Document?.Access?.Requires.Contains("authenticated") == true, "Root policy is acquired.");
        await provider.GetForSpaceAsync("docs");
        Assert(source.Reads.SequenceEqual(["metadata.yml"]) && source.Listings == 0,
            "Cold canonical fill reads exactly once; warm metadata needs no origin read or legacy probe.");

        source.Files["metadata.yml"] = "schema: smartdocs-metadata/v1\naccess: {requires: []}";
        provider.Invalidate(["docs/metadata.yml"]);
        Assert((await provider.GetForSpaceAsync("docs")).Document?.Access?.Requires.Count == 0,
            "Invalidation rejects a stale snapshot and reads the new policy.");

        cache.Clear();
        source.Files.Remove("metadata.yml");
        source.Files["access.metadata.yml"] = "schema: 1\nrequires: [authenticated]";
        source.Reads.Clear();
        Assert((await provider.GetForSpaceAsync("docs")).Status == MetadataStatus.Invalid,
            "A retired-only root is not silently treated as a public optional policy.");
        Assert(source.Reads.SequenceEqual(["metadata.yml"]), "A retired policy is rejected without being read.");

        cache.Clear();
        source.Files.Clear();
        source.FailReads = true;
        Assert((await provider.GetForSpaceAsync("docs")).Status == MetadataStatus.Unreadable,
            "Origin errors remain explicit unreadable failures.");
        source.FailReads = false;
        source.Files["metadata.yml"] = "schema: smartdocs-metadata/v1\naccess: {}";
        Assert((await provider.GetForSpaceAsync("docs")).Status == MetadataStatus.Valid,
            "Unreadable failures are not retained as a successful absence.");

        var mounted = new SpaceMountedContentSource(spaces, registry, NullLogger<SpaceMountedContentSource>.Instance);
        foreach (string key in new[] { "docs/metadata.yml", "docs/access.metadata.yml", "docs/repository.metadata.yml",
            "docs/ACCESS.METADATA.YML.", "docs/folder/repository.metadata.yml::$DATA" })
        {
            Assert(await mounted.GetAsync(key) is null && await mounted.ReadHeadAsync(key) is null,
                "Canonical and retired carriers stay private through raw/head delivery.");
            Assert((await mounted.GetIfChangedAsync(key, "old")).Content is null,
                "Conditional reads cannot expose private carriers.");
        }
    }

    private sealed class Source : IContentSource, IContentLister
    {
        public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal);
        public List<string> Reads { get; } = [];
        public int Listings { get; private set; }
        public bool FailReads { get; set; }
        public Task<ContentResult?> GetAsync(string contentKey, CancellationToken ct = default)
        {
            Reads.Add(contentKey);
            if (FailReads) throw new IOException("Fixture unavailable.");
            return Task.FromResult(Files.TryGetValue(contentKey, out string? text)
                ? new ContentResult(Encoding.UTF8.GetBytes(text), "application/yaml", text) : null);
        }
        public Task<IReadOnlyList<ChildEntry>> ListChildrenAsync(string prefix, CancellationToken ct = default)
        {
            Listings++;
            return Task.FromResult<IReadOnlyList<ChildEntry>>(
                Files.Keys.Select(key => new ChildEntry(key, false, key)).ToArray());
        }
        public Task<string?> ReadHeadAsync(string key, CancellationToken ct = default) =>
            throw new InvalidOperationException("Private metadata head must not be read.");
    }

    internal sealed class Cache : ISmartCache
    {
        private readonly System.Collections.Concurrent.ConcurrentDictionary<object, object> entries = new();
        public void Clear() => entries.Clear();
        public async Task<T> GetAsync<T>(object key, Func<CancellationToken, Task<T>> fetchAsync,
            SmartCacheOperationOptions? operationOptions = null, Type? callerType = null,
            CancellationToken cancellationToken = default)
        {
            if (operationOptions?.MaxAge != TimeSpan.Zero && entries.TryGetValue(key, out object? cached))
                return (T)cached;
            T value = await fetchAsync(cancellationToken);
            entries[key] = value!;
            return value;
        }
        public bool TryGetDirectFromMemory(object key, [NotNullWhen(true)] out Type? type, out object? value)
        {
            bool found = entries.TryGetValue(key, out value);
            type = value?.GetType();
            return found;
        }
        public void Invalidate(IInvalidationRule rule) => entries.Clear();
        public void Invalidate(InvalidationDescriptor descriptor) => entries.Clear();
        public void AddExternalMiss(CacheMissDescriptor descriptor) => throw new NotSupportedException();
    }
}
