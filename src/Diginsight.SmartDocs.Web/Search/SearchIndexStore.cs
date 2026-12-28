using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Diginsight.SmartDocs.Web.Shared.Search;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Options;

namespace Diginsight.SmartDocs.Web.Search;

public interface ISearchIndexStore
{
    Task<SearchIndexLease?> OpenAsync(SpaceOptions space, CancellationToken ct);
    Task<SearchHit[]> QueryAsync(SearchIndexLease lease, SearchExpression expression, CancellationToken ct, SearchContinuation? after = null);
    string? FileStamp(SpaceOptions space);
    bool IsCurrent(SpaceOptions space, string revision);
}

public sealed class SearchIndexLease(SpaceOptions space, string revision, SearchArtifact artifact,
    string directory, Action release) : IDisposable
{
    private Action? releaseOnce = release;
    public SpaceOptions Space => space;
    public string Revision => revision;
    public SearchArtifact Artifact => artifact;
    public string DatabasePath => Path.Combine(directory, "index.sqlite");
    public string GzipPath => DatabasePath + ".gz";
    public void Dispose() => Interlocked.Exchange(ref releaseOnce, null)?.Invoke();
}

/// <summary>A replica-local cache of verified, immutable files. Only an intentional search starts a fill.</summary>
public sealed class SearchIndexStore(IOptions<SiteOptions> options, SpaceRegistry spaces, SpaceContentRegistry content,
    MetadataInvalidationTracker invalidations, BlobRevisionCoordinator revisions, IWebHostEnvironment environment,
    IHostApplicationLifetime lifetime, TimeProvider clock, ILogger<SearchIndexStore> logger,
    FileSystemWatchState watchers) : ISearchIndexStore, IAsyncDisposable
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { AllowDuplicateProperties = false };
    private readonly Dictionary<string, Slot> slots = new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim writer = new(1);
    private readonly SemaphoreSlim readers = new(4);
    private readonly object gate = new();
    private readonly string instance = Guid.NewGuid().ToString("N");
    private readonly Lazy<DirectoryInfo> root = new(() => Directory.CreateTempSubdirectory("smartdocs-search-"));
    private readonly CancellationTokenSource stopping = CancellationTokenSource.CreateLinkedTokenSource(lifetime.ApplicationStopping);
    private long residentBytes;

    public async Task<SearchIndexLease?> OpenAsync(SpaceOptions space, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId = space.Id });

        var snapshot = content.Get(space.Id).Source is BlobContentSource ? await revisions.ReadyAsync(space, ct) : null;
        if (snapshot?.Release is { SearchSha256: null }) return null;
        string revision = snapshot?.Revision ?? FileRevision(space);
        string key = snapshot?.Release is null ? space.Id : $"{space.Id}/{revision}/{snapshot.ManifestSha256}";
        Task pending;
        Slot slot;
        lock (gate)
        {
            foreach (var unused in slots.Where(s => s.Key != key && s.Value.Active is null &&
                s.Value.Filling is { IsCompletedSuccessfully: true } && clock.GetUtcNow() >= s.Value.RetryAt).ToArray())
                slots.Remove(unused.Key);
            if (!slots.TryGetValue(key, out Slot? found)) slots[key] = found = new Slot();
            slot = found;
            if (slot.Active is { } active && active.Revision == revision && Current(space, revision)) return Pin(active);
            if (!Current(space, revision)) return null;
            if (slot.Active is { } old) Retire(slot, old);
            if (slot.Filling is null || slot.Filling.IsCompleted)
            {
                if (slot.Filling?.Exception is { } fault)
                    logger.LogError(fault.GetBaseException(), "Previous search fill failed for {SpaceId}", space.Id);
                if (slot.Attempt == revision && clock.GetUtcNow() < slot.RetryAt) return null;
                slot.Attempt = revision;
                // A shared build must neither inherit the reader's HttpContext nor stop when that reader types again.
                using (ExecutionContext.SuppressFlow())
                    slot.Filling = Task.Run(() => FillAsync(slot, space, revision, snapshot, stopping.Token));
            }
            pending = slot.Filling;
        }
        try
        {
            if (snapshot?.Release is null) await pending.WaitAsync(TimeSpan.FromMilliseconds(200), ct);
            else await pending.WaitAsync(ct); // The immutable fill has its own deadline; a cold switch is not an outage.
        }
        catch (TimeoutException) { return null; }
        lock (gate)
            return slot.Active is { } ready && ready.Revision == revision && Current(space, revision)
                ? Pin(ready) : null;
    }

    public string? FileStamp(SpaceOptions space) => content.Get(space.Id).Source is FileSystemContentSource ? FileRevision(space) : null;

    public bool IsCurrent(SpaceOptions space, string revision) => Current(space, revision);

    public async Task<SearchHit[]> QueryAsync(SearchIndexLease lease, SearchExpression expression, CancellationToken ct, SearchContinuation? after = null)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId = lease.Space.Id });

        await readers.WaitAsync(ct);
        try { return SearchIndexReader.Query(lease.DatabasePath, expression, ct, after, lease.Space.Id, SearchResults.Limit + 1); }
        finally { readers.Release(); }
    }

    private bool Current(SpaceOptions space, string revision) => content.Get(space.Id).Source is BlobContentSource
        ? revisions.IsCurrent(space.Id, revision)
        : (space.Search?.ImmutableFileSystem == true || watchers.Covers(space.Id)) && FileRevision(space) == revision;

    private string FileRevision(SpaceOptions space)
    {
        long generation = space.IsRootMounted
            ? invalidations.GenerationForRootSpace(p => spaces.TryResolve(p, out SpaceOptions s, out _) && s == space)
            : invalidations.Generation(space.NormalizedRouteBase.Trim('/'));
        return instance + "-" + generation.ToString(CultureInfo.InvariantCulture);
    }

    private async Task FillAsync(Slot slot, SpaceOptions space, string revision,
        BlobRevisionCoordinator.Snapshot? snapshot, CancellationToken stoppingToken)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId = space.Id, revision });

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        if (snapshot?.Release is not null) timeout.CancelAfter(TimeSpan.FromMinutes(15));
        CancellationToken ct = timeout.Token;
        bool acquired = false;
        string? stage = null;
        try
        {
            await writer.WaitAsync(ct);
            acquired = true;
            if (snapshot?.Release is null && !Current(space, revision)) return;
            SiteOptions site = options.Value;
            SearchBuildSettings settings = new(space.Id, space.IsRootMounted ? "/" : space.NormalizedRouteBase,
                spaces.Prefixed.Select(s => s.NormalizedRouteBase).ToArray(), site.AssetFolders.ToArray());
            long limit = site.Search.MaxIndexBytes;
            BlobContentSource? blob = content.Get(space.Id).Source as BlobContentSource;
            // The search objects of a revision live in the layout its marker was read from.
            StorageLayout layout = snapshot?.Layout ?? StorageLayout.Current;
            SearchArtifact? artifact = blob is null ? null :
                await ReadManifestAsync(blob.Container, layout, revision, snapshot?.Release, settings, limit, ct);
            // Reserve peak scratch space (SQLite compaction / compressed + decoded file). Only one fill owns it.
            long scratch = artifact is null ? limit * 3 : artifact.DecodedBytes + artifact.EncodedBytes;
            lock (gate)
            {
                foreach (Slot victim in slots.Values.Where(s => s.Active is { Pins: 0 })
                    .OrderBy(s => s.Active!.LastUsed).ToArray())
                {
                    if (residentBytes + scratch <= site.Search.CacheBudgetBytes) break;
                    Retire(victim, victim.Active!);
                }
                if (residentBytes + scratch > site.Search.CacheBudgetBytes)
                    throw new IOException("The search cache disk budget is in use.");
            }
            stage = Path.Combine(root.Value.FullName, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            if (blob is null)
            {
                string source = Path.GetFullPath(space.FileSystem.RootPath, environment.ContentRootPath);
                if (Path.GetRelativePath(source, stage).Split(Path.DirectorySeparatorChar)[0] != ".."
                    && !Path.IsPathRooted(Path.GetRelativePath(source, stage)))
                    throw new InvalidOperationException("The search cache must be outside the content root.");
                artifact = await SearchIndexBuilder.BuildAsync(source, SearchIndexBuilder.EnumerateFiles(source, settings, ct),
                    settings, stage, m => logger.LogWarning("Search inventory: {Diagnostic}", m), ct, limit);
            }
            else
            {
                await MaterializeAsync(blob.Container, layout, artifact!, stage, ct);
            }
            Validate(artifact!, settings, limit);
            ct.ThrowIfCancellationRequested();
            lock (gate)
            {
                if (snapshot?.Release is null && !Current(space, revision)) return;
                Generation generation = new(space, revision, artifact!, stage);
                slot.Active = generation;
                residentBytes += generation.Size;
                stage = null;
                logger.LogInformation("Activated search index for {SpaceId}: {Articles} articles, {Bytes} bytes",
                    space.Id, artifact!.Articles, generation.Size);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested && !stoppingToken.IsCancellationRequested)
        {
            lock (gate) slot.RetryAt = clock.GetUtcNow().AddSeconds(5);
            logger.LogWarning("Search fill deadline expired for {SpaceId}", space.Id);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or
            JsonException or SqliteException or InvalidOperationException or RequestFailedException)
        {
            lock (gate) slot.RetryAt = clock.GetUtcNow().AddSeconds(5);
            logger.LogWarning(ex, "Search generation unavailable for {SpaceId}; it will be retried on demand", space.Id);
        }
        finally
        {
            try { if (stage is not null) Directory.Delete(stage, true); }
            finally { if (acquired) writer.Release(); }
        }
    }

    private static async Task<SearchArtifact> ReadManifestAsync(BlobContainerClient container, StorageLayout layout,
        string revision, BlobRelease? release, SearchBuildSettings settings, long limit, CancellationToken ct)
    {
        BlobDownloadStreamingResult download = (await container.GetBlobClient($"{layout.SearchPrefix}/revisions/{revision}/manifest.json")
            .DownloadStreamingAsync(cancellationToken: ct)).Value;
        await using Stream input = download.Content;
        if (download.Details.ContentLength is <= 0 or > 16384) throw new InvalidDataException("Invalid search manifest length.");
        byte[] bytes = new byte[download.Details.ContentLength];
        await input.ReadExactlyAsync(bytes, ct);
        Publication? manifest = JsonSerializer.Deserialize<Publication>(bytes, Json);
        if (manifest?.Revision != revision || manifest.Artifact is null) throw new InvalidDataException("Search publication mismatch.");
        if (release is not null && (BlobRelease.Digest(bytes) != release.SearchManifestSha256 ||
            manifest.ContentSha256 != release.ContentSha256 || manifest.Artifact.Sha256 != release.SearchSha256))
            throw new InvalidDataException("Search index does not belong to this release.");
        Validate(manifest.Artifact, settings, limit);
        return manifest.Artifact;
    }

    private static void Validate(SearchArtifact artifact, SearchBuildSettings settings, long limit)
    {
        if (artifact.Schema != SearchIndexBuilder.Schema || artifact.Rules != SearchIndexBuilder.Rules ||
            artifact.Pipeline != new MarkdigMarkdownRenderer().PipelineId || artifact.SpaceId != settings.SpaceId ||
            artifact.ConfigHash != settings.Fingerprint || artifact.DecodedBytes is < 512 || artifact.DecodedBytes > limit ||
            artifact.EncodedBytes <= 0 || artifact.EncodedBytes > limit || artifact.Articles < 0 ||
            artifact.Sections < artifact.Articles || artifact.Sha256 is not { Length: 64 } ||
            !artifact.Sha256.All(c => char.IsAsciiHexDigitLower(c)))
            throw new InvalidDataException("Incompatible search artifact.");
    }

    private static async Task MaterializeAsync(BlobContainerClient container, StorageLayout layout, SearchArtifact artifact,
        string stage, CancellationToken ct)
    {
        string database = Path.Combine(stage, "index.sqlite");
        BlobDownloadStreamingResult download = (await container.GetBlobClient($"{layout.SearchPrefix}/objects/{artifact.Sha256}.sqlite.gz")
            .DownloadStreamingAsync(cancellationToken: ct)).Value;
        await using Stream input = download.Content;
        if (download.Details.ContentLength != artifact.EncodedBytes) throw new InvalidDataException("Search object length mismatch.");
        await CopyExactAsync(input, database + ".gz", artifact.EncodedBytes, ct);
        await using FileStream compressed = File.OpenRead(database + ".gz");
        using var inflater = new GZipStream(compressed, CompressionMode.Decompress);
        await CopyExactAsync(inflater, database, artifact.DecodedBytes, ct);
        await using FileStream decoded = File.OpenRead(database);
        if (!Convert.ToHexStringLower(await SHA256.HashDataAsync(decoded, ct)).Equals(artifact.Sha256, StringComparison.Ordinal))
            throw new InvalidDataException("Search object digest mismatch.");
        SearchIndexReader.Verify(database, artifact.Articles, artifact.Sections, ct);
    }

    private static async Task CopyExactAsync(Stream input, string path, long remaining, CancellationToken ct)
    {
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 65536, true);
        byte[] buffer = new byte[65536];
        int count;
        while ((count = await input.ReadAsync(buffer, ct)) != 0)
        {
            if ((remaining -= count) < 0) throw new InvalidDataException("Oversized search artifact.");
            await output.WriteAsync(buffer.AsMemory(0, count), ct);
        }
        if (remaining != 0) throw new InvalidDataException("Truncated search artifact.");
    }

    private SearchIndexLease Pin(Generation generation)
    {
        generation.Pins++;
        generation.LastUsed = clock.GetTimestamp();
        return new(generation.Space, generation.Revision, generation.Artifact, generation.Directory, () =>
        {
            lock (gate)
            {
                if (--generation.Pins == 0 && generation.Retired) Delete(generation);
            }
        });
    }

    private void Retire(Slot slot, Generation generation)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId = generation.Space.Id, generation.Revision });

        slot.Active = null;
        generation.Retired = true;
        if (generation.Pins == 0) Delete(generation);
    }

    private void Delete(Generation generation)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId = generation.Space.Id, generation.Revision });

        Directory.Delete(generation.Directory, true);
        residentBytes -= generation.Size;
    }

    public async ValueTask DisposeAsync()
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        await stopping.CancelAsync();
        Task[] fills;
        lock (gate) fills = slots.Values.Select(s => s.Filling).OfType<Task>().ToArray();
        try { await Task.WhenAll(fills); }
        catch (OperationCanceledException) when (stopping.IsCancellationRequested) { }
        lock (gate)
        {
            foreach (Slot slot in slots.Values) if (slot.Active is { } generation) Retire(slot, generation);
            if (root.IsValueCreated && residentBytes == 0) root.Value.Delete();
        }
        stopping.Dispose();
        writer.Dispose();
        readers.Dispose();
    }

    private sealed record Publication(string Revision, SearchArtifact Artifact, string? ContentSha256 = null);
    private sealed class Slot
    {
        public Generation? Active;
        public Task? Filling;
        public string? Attempt;
        public DateTimeOffset RetryAt;
    }
    private sealed record Generation(SpaceOptions Space, string Revision, SearchArtifact Artifact, string Directory)
    {
        public long Size => Artifact.DecodedBytes + Artifact.EncodedBytes;
        public long LastUsed;
        public int Pins;
        public bool Retired;
    }
}
