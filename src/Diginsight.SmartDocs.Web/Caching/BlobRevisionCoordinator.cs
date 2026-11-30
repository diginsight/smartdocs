using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Azure;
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
        SpaceOptions[] relevant = RelevantSpaces(path);
        foreach (SpaceOptions space in relevant)
        {
            State state = states.GetOrAdd(space.Id, _ => new State());
            if (http.HttpContext is { } context)
            {
                ConcurrentDictionary<string, Lazy<Task>> checks;
                lock (context.Items)
                {
                    if (!context.Items.TryGetValue(requestKey, out object? value))
                    {
                        context.Items[requestKey] = value = new ConcurrentDictionary<string, Lazy<Task>>();
                    }
                    checks = (ConcurrentDictionary<string, Lazy<Task>>)value!;
                }
                await checks.GetOrAdd(space.Id, _ => new Lazy<Task>(
                    () => CheckAsync(space, state, context.RequestAborted))).Value.WaitAsync(ct);
            }
            else
            {
                await CheckAsync(space, state, ct);
            }
        }
        return CurrentVersion(path);
    }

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

    private async Task CheckAsync(SpaceOptions space, State state, CancellationToken ct)
    {
        await state.Gate.WaitAsync(ct);
        try
        {
            var source = (BlobContentSource)content.Get(space.Id).Source;
            (BlobPublication publication, ETag etag) =
                await BlobPublication.ReadAsync(source.Container, state.ETag, state.LastRead, ct);
            state.ETag = etag;
            state.LastRead = publication;
            if (publication.State != "ready")
            {
                throw new BlobPublicationUnavailableException("A Blob publication is incomplete.");
            }
            if (publication.Revision == state.AppliedRevision) return;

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
        }
        catch (Exception ex) when (ex is RequestFailedException or JsonException or IOException)
        {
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
        public ETag? ETag;
        public BlobPublication? LastRead;
    }
}
