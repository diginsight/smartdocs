using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Azure;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Diginsight.SmartDocs.Web.Sites;

namespace Diginsight.SmartDocs.Web.Caching;

/// <summary>Checks durable Blob revisions on demand, including when companion delivery was lost.</summary>
public sealed class BlobRevisionCoordinator
{
    private readonly SpaceContentRegistry content;
    private readonly SpaceRegistry spaces;
    private readonly IHttpContextAccessor http;
    private readonly ILogger<BlobRevisionCoordinator> logger;
    private readonly ConcurrentDictionary<string, State> states = new(StringComparer.OrdinalIgnoreCase);
    private readonly object requestKey = new();
    private readonly AsyncLocal<IReadOnlyDictionary<string, Snapshot>?> filling = new();

    public BlobRevisionCoordinator(SpaceContentRegistry content, SpaceRegistry spaces,
        IHttpContextAccessor http, ILogger<BlobRevisionCoordinator> logger)
    {
        this.content = content;
        this.spaces = spaces;
        this.http = http;
        this.logger = logger;
        foreach (SpaceContentAccess access in content.All)
        {
            if (access.Source is BlobContentSource blob)
                blob.Resolve = ct => ReadyAsync(access.Space, ct);
        }
    }

    public event Action<ContentPathInvalidationRule>? Changed;

    public async Task<string?> VerifyAsync(string path, CancellationToken ct) =>
        (await CaptureAsync(path, ct)).Version;

    internal async Task<Capture> CaptureAsync(string path, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { path });

        SpaceOptions[] relevant = RelevantSpaces(path);
        var snapshots = new Dictionary<string, Snapshot>(StringComparer.OrdinalIgnoreCase);
        foreach (SpaceOptions space in relevant)
        {
            snapshots[space.Id] = await ReadyAsync(space, ct);
        }
        activity?.SetOutput(new { spaceCount = relevant.Length });
        return new(Version(path, relevant, id => snapshots[id]), snapshots);
    }

    internal async Task<T> RunPinnedAsync<T>(Capture capture, Func<CancellationToken, Task<T>> work, CancellationToken ct)
    {
        if (capture.Snapshots.Count == 0) return await work(ct);
        var parent = filling.Value;
        if (parent is null) filling.Value = capture.Snapshots;
        else
        {
            var combined = new Dictionary<string, Snapshot>(parent, StringComparer.OrdinalIgnoreCase);
            foreach (var pair in capture.Snapshots) combined[pair.Key] = pair.Value;
            filling.Value = combined;
        }
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromMinutes(15));
        try { return await work(timeout.Token); }
        finally { filling.Value = parent; }
    }

    public async Task<string> ReadyRevisionAsync(SpaceOptions space, CancellationToken ct) =>
        (await ReadyAsync(space, ct)).Revision;

    private ConcurrentDictionary<string, Lazy<Task<Snapshot>>> Checks(HttpContext context)
    {
        lock (context.Items)
        {
            if (!context.Items.TryGetValue(requestKey, out object? value))
                context.Items[requestKey] = value = new ConcurrentDictionary<string, Lazy<Task<Snapshot>>>(StringComparer.OrdinalIgnoreCase);
            return (ConcurrentDictionary<string, Lazy<Task<Snapshot>>>)value!;
        }
    }

    internal Task<Snapshot> ReadyAsync(SpaceOptions space, CancellationToken ct)
    {
        if (filling.Value?.TryGetValue(space.Id, out Snapshot? pinned) == true) return Task.FromResult(pinned);
        State state = states.GetOrAdd(space.Id, _ => new State());
        if (http.HttpContext is not { } context) return CheckAsync(space, state, ct);
        return Checks(context).GetOrAdd(space.Id, _ => new Lazy<Task<Snapshot>>(
            () => CheckAsync(space, state, context.RequestAborted))).Value.WaitAsync(ct);
    }

    private Snapshot? Current(string id)
    {
        if (filling.Value?.TryGetValue(id, out Snapshot? pinned) == true) return pinned;
        if (http.HttpContext is { } context)
        {
            return Checks(context).TryGetValue(id, out var check) && check.IsValueCreated && check.Value.IsCompletedSuccessfully
                ? check.Value.Result : null;
        }
        return states.TryGetValue(id, out State? state) ? Volatile.Read(ref state.Verified) : null;
    }

    internal bool IsCurrent(string spaceId, string revision) => Current(spaceId)?.Revision == revision;
    internal string? CurrentManifest(string spaceId) => Current(spaceId)?.ManifestSha256;

    public string? CurrentVersion(string path) => Version(path, RelevantSpaces(path), Current);

    internal bool TryCurrentVersion(string path, out string? version)
    {
        SpaceOptions[] relevant = RelevantSpaces(path);
        version = Version(path, relevant, Current);
        return relevant.Length == 0 || version is not null;
    }

    internal bool TryImmutableVersion(string path, out string? version)
    {
        SpaceOptions[] relevant = RelevantSpaces(path);
        version = null;
        if (relevant.Any(s => Current(s.Id) is null)) return false;
        if (!relevant.Any(s => Current(s.Id)?.Release is not null)) return true;
        version = Version(path, relevant, Current);
        return version is not null;
    }

    internal string? ImmutableVersion(string path)
    {
        TryImmutableVersion(path, out string? version);
        return version;
    }

    private static string? Version(string path, SpaceOptions[] relevant, Func<string, Snapshot?> lookup)
    {
        if (relevant.Length == 0) return null;
        var versions = new StringBuilder();
        foreach (SpaceOptions space in relevant)
        {
            if (lookup(space.Id) is not { } snapshot) return null;
            string revision = snapshot.Paths.FirstOrDefault(p => ContentPathCacheKey.OnSameBranch(path, p.Path)).Revision
                ?? snapshot.BaseRevision;
            versions.Append(space.Blob.AccountUri).Append('|').Append(space.Blob.ContainerName)
                .Append('|').Append(space.NormalizedRouteBase).Append('|').Append(revision);
            if (snapshot.Release is not null) versions.Append('|').Append(snapshot.ManifestSha256);
            versions.Append('\n');
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(versions.ToString())));
    }

    private SpaceOptions[] RelevantSpaces(string path)
    {
        IEnumerable<SpaceOptions> relevant = path.Length != 0 && spaces.TryResolve(path, out SpaceOptions owner, out _)
            ? [owner] : spaces.All;
        return relevant.Where(space => content.Get(space.Id).Source is BlobContentSource).ToArray();
    }

    private async Task<Snapshot> CheckAsync(SpaceOptions space, State state, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { space.Id });

        await state.Gate.WaitAsync(ct);
        try
        {
            var source = (BlobContentSource)content.Get(space.Id).Source;
            (BlobPublication publication, ETag etag, StorageLayout layout) =
                await BlobPublication.ReadAsync(source.Container, state.Layout, state.ETag, state.LastRead, ct);
            if (layout != state.Layout && state.Layout is not null)
            {
                logger.LogInformation("Space {SpaceId} publication moved from the {From} to the {To} storage layout",
                    space.Id, state.Layout.Name, layout.Name);
            }
            state.ETag = etag;
            state.LastRead = publication;
            state.Layout = layout;
            if (publication.State != "ready")
            {
                Volatile.Write(ref state.Verified, null);
                throw new BlobPublicationUnavailableException("A Blob publication is incomplete.");
            }
            if (publication.Release is { } release && (release.SpaceId != space.Id ||
                release.RouteBase != (space.IsRootMounted ? "/" : space.NormalizedRouteBase) ||
                source.StartupSha256 is not null && source.StartupSha256 != release.StartupSha256 ||
                space.AccessFileRequired && !release.Sources.ContainsKey(MetadataParser.FileName)))
                throw new JsonException("Publication does not match the mounted space.");
            if (state.Applied is { Release: not null } last && (publication.Release is null ||
                publication.Release.StartupSha256 != last.Release.StartupSha256 ||
                publication.Revision == last.Revision && publication.ManifestSha256 != last.ManifestSha256))
                throw new JsonException("Unexpected release replacement or startup setting change.");
            if (publication.Revision == state.Applied?.Revision && publication.ManifestSha256 == state.Applied.ManifestSha256 &&
                layout == state.Applied.Layout)
            {
                Volatile.Write(ref state.Verified, state.Applied);
                activity?.SetOutput(new { publication.Revision, changed = false });
                return state.Applied;
            }
            if (publication.Release is { } candidate)
            {
                var root = await SpaceMetadataComposer.ReadReleaseRootAsync(space, source, candidate, new MetadataParser(), ct);
                if (root.Status is MetadataStatus.Invalid or MetadataStatus.Unreadable)
                    throw new JsonException("Cannot verify the active release's root metadata.");
            }

            string mount = space.NormalizedRouteBase.Trim('/');
            string[] changed = publication.Paths.Select(path =>
                mount.Length == 0 ? path : mount + "/" + path.Trim('/')).ToArray();
            bool initialized = state.Applied is not null;
            bool reset = !initialized || publication.PreviousRevision != state.Applied?.Revision ||
                changed.Length == 0 || state.Paths.Count + changed.Length > Navigation.ContentChangeNotifier.MaxTargetedPaths;
            // A chain gap has no reliable list of affected folders. Rebuild projections globally,
            // while evicting cached source records only in the affected space.
            var rule = new ContentPathInvalidationRule(reset ? [mount] : changed,
                changedPaths: reset ? [string.Empty] : changed);
            if (reset)
            {
                state.Paths.Clear();
                state.BaseRevision = publication.Revision;
            }
            else
                foreach (string path in rule.Paths) state.Paths[path] = (publication.Revision, ++state.Sequence);
            // Capture the targeted schema-1 version map as well: an old request must never
            // compute a new cache key for an old physical read.
            var snapshot = new Snapshot(publication.Revision, layout, publication.Release, publication.ManifestSha256,
                state.BaseRevision, state.Paths.OrderByDescending(p => p.Value.Sequence).Select(p => (p.Key, p.Value.Revision)).ToArray());
            if (initialized) Changed?.Invoke(rule);
            state.Applied = snapshot;
            Volatile.Write(ref state.Verified, snapshot);
            logger.LogInformation("Recovered Blob publication for space {SpaceId}; scope {Scope}, paths {Count}",
                space.Id, reset ? "space" : "paths", rule.Paths.Count);
            activity?.SetOutput(new
            {
                publication.Revision,
                changed = true,
                scope = reset ? "space" : "paths",
                pathCount = rule.Paths.Count,
            });
            return snapshot;
        }
        catch (Exception ex) when (ex is RequestFailedException or JsonException or IOException)
        {
            Volatile.Write(ref state.Verified, null);
            logger.LogWarning(ex, "Cannot verify Blob publication for space {SpaceId}; cached answers are unavailable", space.Id);
            throw new BlobPublicationUnavailableException("Content publication could not be verified.", ex);
        }
        finally
        {
            state.Gate.Release();
        }
    }

    private sealed class State
    {
        public readonly SemaphoreSlim Gate = new(1, 1);
        public readonly Dictionary<string, (string Revision, long Sequence)> Paths = new(StringComparer.OrdinalIgnoreCase);
        public long Sequence;
        public string BaseRevision = "";
        public Snapshot? Applied;
        public Snapshot? Verified;
        public ETag? ETag;
        public BlobPublication? LastRead;
        public StorageLayout? Layout;
    }

    internal sealed record Snapshot(string Revision, StorageLayout Layout, BlobRelease? Release, string? ManifestSha256,
        string BaseRevision, (string Path, string Revision)[] Paths);
    internal sealed record Capture(string? Version, IReadOnlyDictionary<string, Snapshot> Snapshots);
}
