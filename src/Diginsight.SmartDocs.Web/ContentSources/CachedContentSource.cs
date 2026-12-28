using Diginsight.Diagnostics;
using Diginsight.Runtime;
using Diginsight.SmartCache;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;

namespace Diginsight.SmartDocs.Web.ContentSources;

/// <summary>
/// SmartCache decorator over an inner <see cref="IContentSource"/>. One versioned article entry
/// carries its source bytes, parsed navigation head, rendered page, and serialized response.
/// <para>
/// Only text Markdown keys (<c>.md</c>/<c>.qmd</c>) are cached for the full-content fetch; binary
/// assets (images, downloads) pass straight through. A menu can fill only the bounded head and a page
/// promotes that same entry to the full article representation.
/// </para>
/// </summary>
public sealed class CachedContentSource(
    IContentSource inner,
    IContentLister innerLister,
    ISmartCache smartCache,
    MetadataInvalidationTracker invalidations,
    ContentFreshnessOptions freshness,
    ContentMetadataProvider metadata,
    IMarkdownRenderer renderer,
    ILogger<CachedContentSource> logger,
    PrerenderPolicy? prerender = null,
    IArtifactWriteBackScheduler? writeBackScheduler = null,
    DocumentTelemetry? documents = null) : IContentSource, IContentLister
{
    private const string ArticleCacheKind = "article-v2";
    private readonly string origin = Guid.NewGuid().ToString("N");

    public async Task<ContentResult?> GetAsync(string contentKey, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey });

        // Binary assets bypass the distributed cache — only Markdown source is worth caching.
        if (!IsCacheable(contentKey))
        {
            return await inner.GetAsync(contentKey, ct);
        }

        CachedArticleRecord record = await GetArticleRecordAsync(contentKey, ct);
        if (record is { Exists: true, Content: null })
        {
            // Held as a stored rendering, which carries no source: raw delivery reads the source.
            return await inner.GetAsync(contentKey, ct);
        }

        activity?.SetOutput(new { found = record.Content is not null });
        return record.Content;
    }

    public Task<CachedArticleRecord> GetArticleRecordAsync(string contentKey, CancellationToken ct = default)
    {
        if (!IsCacheable(contentKey))
        {
            throw new ArgumentException("Only Markdown content has an article cache record.", nameof(contentKey));
        }

        var key = new ContentPathCacheKey(ArticleCacheKind, ContentPathCacheKey.Normalize(contentKey));
        return GetRecordAsync();

        async Task<CachedArticleRecord> GetRecordAsync()
        {
            using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey });
            using DocumentTelemetry.Retrieval? retrieval = documents?.Start(key.Path);
            try
            {
                CachedArticleRecord? previous = smartCache.TryGetDirectFromMemory(
                    key, out _, out object? cached) ? cached as CachedArticleRecord : null;

                async Task<CachedArticleRecord> BuildAsync(CancellationToken innerCt)
                {
                    retrieval?.CacheMiss();
                    retrieval?.Stage("source_read");
                    long startedGeneration = invalidations.Generation(key);
                    PrerenderSettings settings = prerender?.For(contentKey) ?? PrerenderSettings.Off;
                    string? pipelineId = settings.Read && inner is IRenderedArtifactReader reader &&
                        reader.SupportsArtifacts(contentKey) ? renderer.PipelineId : null;
                    bool artifactAttempted = false;
                    string? rejectedArtifactETag = null;
                    if (pipelineId is not null && previous?.Content is null)
                    {
                        ArtifactRead artifact = await TryReadArtifactAsync(
                            contentKey, pipelineId, previous?.ArtifactETag, innerCt, retrieval);
                        if (artifact.Record is { } fromArtifact)
                        {
                            return fromArtifact;
                        }

                        if (artifact.Unchanged && previous is not null)
                        {
                            return previous with { FullNeedsValidation = false };
                        }

                        artifactAttempted = artifact.Conclusive;
                        rejectedArtifactETag = artifact.RejectedETag;
                    }

                    ContentResult? content;
                    if (previous?.Content is { } previousContent &&
                        inner is IConditionalContentSource conditionalSource)
                    {
                        ContentValidationResult validation = await conditionalSource.GetIfChangedAsync(
                            contentKey, previousContent.ETag, innerCt);
                        content = validation.NotModified ? previousContent : validation.Content;
                    }
                    else
                    {
                        content = await inner.GetAsync(contentKey, innerCt);
                    }

                    if (content is null)
                    {
                        return CachedArticleRecord.Missing;
                    }

                    if (previous is { Content: { } priorContent, Page: not null, ResponseBytes: not null } &&
                        string.Equals(priorContent.ETag, content.ETag, StringComparison.Ordinal))
                    {
                        return previous with { Content = content, FullNeedsValidation = false };
                    }

                    RenderedArticle article = await RenderedArtifacts.RenderAsync(renderer, contentKey, content.Bytes, innerCt, retrieval);
                    retrieval?.Stage("unknown");
                    if (artifactAttempted && settings.WriteBack && pipelineId is not null &&
                        (smartCache is not CoordinatedSmartCache coordinated || !coordinated.IsImmutable(key.Path)))
                    {
                        ScheduleWriteBack(
                            key, contentKey, pipelineId, content, article, settings.MinSourceBytes,
                            rejectedArtifactETag, startedGeneration);
                    }

                    return new CachedArticleRecord(
                        true,
                        content,
                        article.Head,
                        article.Page,
                        article.ResponseBytes,
                        article.ResponseETag);
                }

                CachedArticleRecord record = await ReadRecordAsync(key, freshness.Content, BuildAsync, ct, retrieval);
                if (!record.Exists && freshness.Missing < freshness.Content)
                {
                    record = await ReadRecordAsync(key, freshness.Missing, BuildAsync, ct, retrieval);
                }
                while (record.Exists && (!record.HasFullRepresentation() || record.FullNeedsValidation))
                {
                    previous = record;
                    retrieval?.CacheMiss();
                    record = await ReadRecordAsync(key, TimeSpan.Zero, BuildAsync, ct, retrieval);
                }

                retrieval?.Complete(record.Exists);
                activity?.SetOutput(new { found = record.Exists });
                return record;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                retrieval?.Cancel();
                throw;
            }
            catch (Exception exception)
            {
                retrieval?.Fail(exception);
                throw;
            }
        }
    }

    /// <summary>The outcome of asking a source for a stored rendering.</summary>
    /// <param name="Record">The record built from a usable rendering.</param>
    /// <param name="Unchanged">The held rendering is still current.</param>
    /// <param name="Conclusive">The source answered, so write-back may fill a gap it found.</param>
    /// <param name="RejectedETag">Version of a stored rendering that cannot be used here and may be replaced.</param>
    private readonly record struct ArtifactRead(
        CachedArticleRecord? Record, bool Unchanged, bool Conclusive, string? RejectedETag);

    private async Task<ArtifactRead> TryReadArtifactAsync(
        string contentKey, string pipelineId, string? heldETag, CancellationToken ct,
        DocumentTelemetry.Retrieval? retrieval)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { contentKey, pipelineId });

        ContentValidationResult result;
        try
        {
            result = await ((IRenderedArtifactReader)inner).ReadArtifactAsync(contentKey, pipelineId, heldETag, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            // A failed read says nothing about whether a rendering exists, so the article is read and
            // rendered the usual way and nothing is written.
            PrerenderDiagnostics.Read("error");
            retrieval?.Artifact("error");
            logger.LogWarning(ex, "Could not read the stored rendering of {Key}; rendering it instead", contentKey);
            activity?.SetOutput(new { outcome = "error" });
            return new ArtifactRead(null, false, false, null);
        }

        if (result.NotModified)
        {
            PrerenderDiagnostics.Read("unchanged");
            retrieval?.Artifact("unchanged");
            activity?.SetOutput(new { outcome = "unchanged" });
            return new ArtifactRead(null, true, false, null);
        }

        if (result.Content is not { } stored)
        {
            PrerenderDiagnostics.Read("miss");
            retrieval?.Artifact("miss");
            activity?.SetOutput(new { outcome = "miss" });
            return new ArtifactRead(null, false, true, null);
        }

        RenderedArtifact? parsed = stored.Bytes.Length <= RenderedArtifacts.MaxBytes
            ? RenderedArtifacts.TryParse(stored.Bytes)
            : null;
        if (parsed is null || !RenderedArtifacts.Matches(parsed, pipelineId, contentKey))
        {
            PrerenderDiagnostics.Read("invalid");
            retrieval?.Artifact("invalid");
            logger.LogInformation(
                "The stored rendering of {Key} is not usable by pipeline {Pipeline}; rendering it instead",
                contentKey,
                pipelineId);
            activity?.SetOutput(new { outcome = "invalid" });
            return new ArtifactRead(null, false, true, stored.ETag);
        }

        PrerenderDiagnostics.Read("hit");
        retrieval?.Artifact("hit");
        var record = new CachedArticleRecord(
            true, null, parsed.Header.Head, parsed.Page, parsed.ResponseBytes, parsed.ResponseETag,
            ArtifactETag: stored.ETag);
        activity?.SetOutput(new { outcome = "hit" });
        return new ArtifactRead(record, false, true, null);
    }

    /// <summary>
    /// Stores the rendering just made, off the request path. Nothing here can fail a request: the
    /// article has already been rendered, and a refused or lost write is only counted.
    /// </summary>
    private void ScheduleWriteBack(
        ContentPathCacheKey key,
        string contentKey,
        string pipelineId,
        ContentResult content,
        RenderedArticle article,
        long minSourceBytes,
        string? rejectedETag,
        long startedGeneration)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(
            logger, () => new { contentKey, pipelineId, minSourceBytes, startedGeneration });

        if (inner is not IRenderedArtifactWriter writer || writeBackScheduler is null ||
            !writer.SupportsArtifacts(contentKey))
        {
            return;
        }

        if (content.Bytes.LongLength < minSourceBytes)
        {
            PrerenderDiagnostics.Write("skipped");
            return;
        }

        byte[] artifact = RenderedArtifacts.BuildFor(article, pipelineId, contentKey, content.Bytes);
        writeBackScheduler.TryEnqueue(async ct =>
        {
            // The rendering is only as good as the source it was made from: store it when the source
            // is still that one and no change has been announced since.
            ContentValidationResult current = inner is IConditionalContentSource conditional
                ? await conditional.GetIfChangedAsync(contentKey, content.ETag, ct)
                : (await inner.GetAsync(contentKey, ct)) is { } now && now.ETag == content.ETag
                    ? ContentValidationResult.Unchanged
                    : ContentValidationResult.Missing;
            if (!current.NotModified || invalidations.Generation(key) != startedGeneration)
            {
                PrerenderDiagnostics.Write("skipped");
                return;
            }

            PrerenderDiagnostics.Write(
                await writer.TryWriteArtifactAsync(contentKey, pipelineId, artifact, rejectedETag, ct)
                    ? "stored"
                    : "rejected");
        });
    }

    private async Task<CachedArticleRecord> ReadHeadRecordAsync(string contentKey, CancellationToken ct)
    {
        var key = new ContentPathCacheKey(ArticleCacheKind, ContentPathCacheKey.Normalize(contentKey));

        async Task<CachedArticleRecord> BuildAsync(CancellationToken innerCt)
        {
            CachedArticleRecord? resident = smartCache.TryGetDirectFromMemory(key, out _, out object? cached)
                ? cached as CachedArticleRecord : null;
            string? leadingText = await innerLister.ReadHeadAsync(contentKey, innerCt);
            if (leadingText is null) return CachedArticleRecord.Missing;
            ArticleHead head = FrontMatter.ParseHead(leadingText);
            return resident is null || !resident.HasFullRepresentation()
                ? new CachedArticleRecord(true, null, head, null, null, null)
                : resident with { Head = head, FullNeedsValidation = true };
        }

        CachedArticleRecord record = await ReadRecordAsync(key, freshness.Content, BuildAsync, ct);
        if (!record.Exists && freshness.Missing < freshness.Content)
        {
            record = await ReadRecordAsync(key, freshness.Missing, BuildAsync, ct);
        }

        return record;
    }

    private async Task<CachedArticleRecord> ReadRecordAsync(
        ContentPathCacheKey key,
        TimeSpan maxAge,
        Func<CancellationToken, Task<CachedArticleRecord>> valueFactory,
        CancellationToken ct,
        DocumentTelemetry.Retrieval? retrieval = null)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { key.Path, maxAge });

        bool forceOrigin = false;
        while (true)
        {
            var options = new SmartCacheOperationOptions
            {
                CoalesceRacingCacheMisses = true,
                MaxAge = forceOrigin ? TimeSpan.Zero : maxAge,
            };

            CachedArticleRecord record = await smartCache.GetAsync(
                key,
                async cacheCt =>
                {
                    long started = invalidations.Generation(key);
                    long observed = freshness.Clock.GetUtcNow().UtcTicks;
                    CachedArticleRecord created = await valueFactory(cacheCt);
                    return created with { Origin = origin, Generation = started, ObservedUtcTicks = observed };
                },
                options,
                callerType: typeof(CachedContentSource),
                cancellationToken: ct);
            long current = invalidations.Generation(key);
            if ((record.Origin == origin && record.Generation != current) ||
                (record.Origin != origin && current != 0))
            {
                retrieval?.CacheMiss();
                forceOrigin = true;
                continue;
            }

            activity?.SetOutput(new { found = record.Exists, forcedOrigin = forceOrigin });
            return record;
        }
    }

    /// <summary>
    /// Cached folder listing. This is the read every other layer sits on: a menu level is one
    /// listing plus a head read per child, and the whole-tree walk repeats that for every folder,
    /// so the same folders were being enumerated several times over within one scan. Keyed by
    /// path like the content entries, so the existing branch-scoped invalidation drops it too.
    /// </summary>
    public async Task<IReadOnlyList<ChildEntry>> ListChildrenAsync(string prefix, CancellationToken ct = default) =>
        (await ListChildrenCoreAsync(prefix, null, ct)).Items;

    public Task<ChildListing> ListForLookaheadAsync(
        string prefix, Func<ChildEntry, LookaheadEvidence> classify, CancellationToken ct = default) =>
        ListChildrenCoreAsync(prefix, classify, ct);

    private async Task<ChildListing> ListChildrenCoreAsync(
        string prefix, Func<ChildEntry, LookaheadEvidence>? classify, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { prefix });

        var key = new ContentPathCacheKey("children-v3", ContentPathCacheKey.Normalize(prefix));
        CachedChildren envelope = await ReadAsync(forceComplete: false);
        if (!envelope.Complete && (classify is null || !envelope.Items.Any(new FolderLookahead(classify).Observe)))
        {
            // A partial lookahead can prove a section, but must never stand in for a complete level.
            envelope = await ReadAsync(forceComplete: true);
            if (!envelope.Complete)
            {
                throw new InvalidOperationException($"Full listing of '{prefix}' returned a cached lookahead.");
            }
        }

        LevelInputDeadline.Observe(envelope.ObservedUtcTicks, freshness.Structure);
        activity?.SetOutput(new { count = envelope.Items.Length, envelope.Complete });
        return new(envelope.Items, envelope.Complete);

        Task<CachedChildren> ReadAsync(bool forceComplete) => smartCache.GetAsync(
            key,
            async innerCt =>
            {
                long observed = freshness.Clock.GetUtcNow().UtcTicks;
                ChildListing listing = forceComplete || classify is null
                    ? new(await innerLister.ListChildrenAsync(prefix, innerCt), Complete: true)
                    : await innerLister.ListForLookaheadAsync(prefix, classify, innerCt);
                return new CachedChildren(listing.Items.ToArray(), observed, listing.Complete);
            },
            new SmartCacheOperationOptions
            {
                CoalesceRacingCacheMisses = !forceComplete,
                MaxAge = forceComplete ? TimeSpan.Zero : freshness.Structure,
            },
            callerType: typeof(CachedContentSource),
            cancellationToken: ct);
    }

    /// <summary>
    /// Raw header text, uncached. Navigation uses <see cref="ReadArticleHeadAsync"/> to keep only
    /// parsed fields in the article's SmartCache entry.
    /// </summary>
    public Task<string?> ReadHeadAsync(string key, CancellationToken ct = default) =>
        innerLister.ReadHeadAsync(key, ct);

    /// <summary>
    /// Cached, parsed article header. A page read promotes this same entry with source and rendered
    /// representations; the header read itself remains bounded.
    /// </summary>
    public async Task<ArticleHead> ReadArticleHeadAsync(string key, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { key });
        CachedArticleRecord record;
        try
        {
            record = await ReadHeadRecordAsync(key, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !ct.IsCancellationRequested)
        {
            // A failed origin read is not a deleted article: nothing is cached for this path, the
            // entry is left out of this one build rather than shown without its front matter (which
            // may hide it), and the level is marked stale so its next request rebuilds it.
            logger.LogWarning(ex, "Could not read the head of {Key}; its menu level will be rebuilt", key);
            LevelInputDeadline.Observe(0, TimeSpan.Zero);
            return ArticleHead.Empty with { Hidden = true };
        }

        LevelInputDeadline.Observe(record.ObservedUtcTicks, !record.Exists && freshness.Missing < freshness.Content
            ? freshness.Missing : freshness.Content);
        activity?.SetOutput(new { hasTitle = record.Head.Title is not null, record.Head.Date });
        return record.Head;
    }

    /// <summary>Navigation-only projection of the shared metadata snapshot.</summary>
    public async Task<FolderMeta> ReadFolderMetaAsync(string key, CancellationToken ct = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { key });

        MetadataOutcome outcome = await metadata.GetForMetadataKeyAsync(key, ct);
        activity?.SetOutput(new { outcome.Status });
        return outcome.Document?.Navigation ?? FolderMeta.None;
    }

    private static bool IsCacheable(string contentKey) =>
        contentKey.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ||
        contentKey.EndsWith(".qmd", StringComparison.OrdinalIgnoreCase);

    /// <summary>Serializable article payload, with an explicit size estimate for cache eviction.</summary>
    public sealed record CachedArticleRecord(
        bool Exists,
        ContentResult? Content,
        ArticleHead Head,
        RenderedPage? Page,
        byte[]? ResponseBytes,
        string? ResponseETag,
        string? Origin = null,
        long Generation = 0,
        bool FullNeedsValidation = false,
        long ObservedUtcTicks = 0,
        string? ArtifactETag = null) : ISizeableHeuristically
    {
        public static CachedArticleRecord Missing { get; } =
            new(false, null, ArticleHead.Empty, null, null, null);

        /// <summary>
        /// True when the record can serve a page: it holds the source and its rendering, or it was
        /// built from a stored rendering (<see cref="ArtifactETag"/>), which carries no source.
        /// A head-only record, filled by navigation, is neither.
        /// </summary>
        public bool HasFullRepresentation() =>
            Content is not null || (ArtifactETag is not null && Page is not null && ResponseBytes is not null);

        public HeuristicSizeResult GetSizeHeuristically(HeuristicSizeGetter innerGet)
        {
            long size = 192L + (Content?.Bytes.LongLength ?? 0) + (ResponseBytes?.LongLength ?? 0);
            size += 2L * (
                (Content?.ContentType?.Length ?? 0) +
                (Content?.ETag.Length ?? 0) +
                (Head.Title?.Length ?? 0) +
                (Head.Author?.Length ?? 0) +
                (Page?.Html.Length ?? 0) +
                (Page?.Title.Length ?? 0) +
                (ResponseETag?.Length ?? 0) +
                (ArtifactETag?.Length ?? 0));
            if (Page is { } page)
            {
                size += page.Toc.Sum(static item => 2L * (item.Text.Length + item.Id.Length));
            }

            return new HeuristicSizeResult(size);
        }
    }

    /// <summary>Serializable envelope for a folder listing (an array, so it round-trips through Redis).</summary>
    public sealed record CachedChildren(ChildEntry[] Items, long ObservedUtcTicks, bool Complete) : ISizeableHeuristically
    {
        public HeuristicSizeResult GetSizeHeuristically(HeuristicSizeGetter innerGet) =>
            new(128L + Items.Sum(static item =>
                64L + 2L * (item.Name.Length + item.Path.Length)));
    }

}
