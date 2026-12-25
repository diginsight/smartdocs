using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Azure;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared.Sites;

namespace Diginsight.SmartDocs.Web.Caching;

/// <summary>Checks durable Blob revisions on demand, including when companion delivery was lost.</summary>
public sealed class BlobRevisionCoordinator(
    SpaceContentRegistry content,
    SpaceRegistry spaces,
    IHttpContextAccessor http,
    ILogger<BlobRevisionCoordinator> logger)
{
    private readonly ConcurrentDictionary<string, State> states = new(StringComparer.OrdinalIgnoreCase);
    private readonly object requestKey = new();

    public event Action<ContentPathInvalidationRule>? Changed;

    public async Task<string?> VerifyAsync(string path, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { path });

        SpaceOptions[] relevant = RelevantSpaces(path);
        foreach (SpaceOptions space in relevant)
        {
            await ReadyRevisionAsync(space, ct);
        }
        activity?.SetOutput(new { spaceCount = relevant.Length });
        return CurrentVersion(path);
    }

    public Task<string> ReadyRevisionAsync(SpaceOptions space, CancellationToken ct)
    {
        State state = states.GetOrAdd(space.Id, _ => new State());
        if (http.HttpContext is not { } context) return CheckAsync(space, state, ct);

        ConcurrentDictionary<string, Lazy<Task<string>>> checks;
        lock (context.Items)
        {
            if (!context.Items.TryGetValue(requestKey, out object? value))
            {
                context.Items[requestKey] = value = new ConcurrentDictionary<string, Lazy<Task<string>>>();
            }
            checks = (ConcurrentDictionary<string, Lazy<Task<string>>>)value!;
        }
        return checks.GetOrAdd(space.Id, _ => new Lazy<Task<string>>(
            () => CheckAsync(space, state, context.RequestAborted))).Value.WaitAsync(ct);
    }

    internal bool IsCurrent(string spaceId, string revision) =>
        states.TryGetValue(spaceId, out State? state) && Volatile.Read(ref state.Verified)?.Revision == revision;

    /// <summary>
    /// The storage layout the verified <paramref name="revision"/> was published in, or null when that
    /// revision is no longer the verified one. Reserved objects of a revision are never read across layouts.
    /// </summary>
    internal StorageLayout? LayoutOf(string spaceId, string revision) =>
        states.TryGetValue(spaceId, out State? state) && Volatile.Read(ref state.Verified) is { } verified &&
        verified.Revision == revision ? verified.Layout : null;

    public string? CurrentVersion(string path)
    {
        SpaceOptions[] relevant = RelevantSpaces(path);
        if (relevant.Length == 0) return null;
        var versions = new StringBuilder();
        foreach (SpaceOptions space in relevant)
        {
            if (!states.TryGetValue(space.Id, out State? state)) return null;
            lock (state)
            {
                if (state.BaseRevision is null) return null;
                string revision = state.BaseRevision;
                long latest = 0;
                foreach ((string changed, (string version, long sequence)) in state.Paths)
                {
                    if (sequence > latest && ContentPathCacheKey.OnSameBranch(path, changed))
                    {
                        revision = version;
                        latest = sequence;
                    }
                }
                versions.Append(space.Blob.AccountUri).Append('|').Append(space.Blob.ContainerName)
                    .Append('|').Append(space.NormalizedRouteBase).Append('|').Append(revision).Append('\n');
            }
        }
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(versions.ToString())));
    }

    private SpaceOptions[] RelevantSpaces(string path)
    {
        IEnumerable<SpaceOptions> relevant = path.Length != 0 && spaces.TryResolve(path, out SpaceOptions owner, out _)
            ? [owner] : spaces.All;
        return relevant.Where(space => content.Get(space.Id).Source is BlobContentSource).ToArray();
    }

    private async Task<string> CheckAsync(SpaceOptions space, State state, CancellationToken ct)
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
            source.Layout = layout;
            Volatile.Write(ref state.Verified, new Verified(publication.Revision, layout));
            if (publication.Revision == state.AppliedRevision)
            {
                activity?.SetOutput(new { publication.Revision, changed = false });
                return publication.Revision;
            }

            string mount = space.NormalizedRouteBase.Trim('/');
            string[] changed = publication.Paths.Select(path =>
                mount.Length == 0 ? path : mount + "/" + path.Trim('/')).ToArray();
            bool initialized = state.AppliedRevision is not null;
            bool reset = !initialized || publication.PreviousRevision != state.AppliedRevision ||
                changed.Length == 0 || state.Paths.Count + changed.Length > Navigation.ContentChangeNotifier.MaxTargetedPaths;
            // A chain gap has no reliable list of affected folders. Rebuild projections globally,
            // while evicting cached source records only in the affected space.
            var rule = new ContentPathInvalidationRule(reset ? [mount] : changed,
                changedPaths: reset ? [string.Empty] : changed);
            lock (state)
            {
                if (reset)
                {
                    state.Paths.Clear();
                    state.BaseRevision = publication.Revision;
                }
                else
                {
                    foreach (string path in rule.Paths)
                    {
                        state.Paths[path] = (publication.Revision, ++state.Sequence);
                    }
                }
                // In-flight fills retain their old versioned key. Neither a late fill nor Redis can
                // repopulate the new revision with an answer from before this publication.
                // A cold host has no old revision to evict; startup already owns its discovery.
                if (initialized) Changed?.Invoke(rule);
                state.AppliedRevision = publication.Revision;
            }
            logger.LogInformation("Recovered Blob publication for space {SpaceId}; scope {Scope}, paths {Count}",
                space.Id, reset ? "space" : "paths", rule.Paths.Count);
            activity?.SetOutput(new
            {
                publication.Revision,
                changed = true,
                scope = reset ? "space" : "paths",
                pathCount = rule.Paths.Count,
            });
            return publication.Revision;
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
        public string? BaseRevision;
        public string? AppliedRevision;
        public Verified? Verified;
        public ETag? ETag;
        public BlobPublication? LastRead;
        public StorageLayout? Layout;
    }

    private sealed record Verified(string Revision, StorageLayout Layout);
}
