namespace Diginsight.SmartDocs.Web.Shared.Rendering;

/// <summary>
/// Owns one view's article selection at a time. A saved copy shows at once; its update check waits
/// <see cref="CheckDelay"/>, so a reader moving through the tree sends a request only for the article
/// they stop on. Each new selection cancels the previous one's delay and request, and nothing a
/// superseded selection learns is admitted or reported: its tasks end cancelled.
/// </summary>
public sealed class ArticlePreviewController : IDisposable
{
    public static readonly TimeSpan CheckDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan FeedbackDelay = TimeSpan.FromMilliseconds(200);

    private readonly IArticleFetcher _fetcher;
    private readonly ArticlePreviewCache? _cache;
    private readonly TimeProvider _time;
    private ArticleSelection? _current;
    private bool _disposed;

    public ArticlePreviewController(IArticleFetcher fetcher, ArticlePreviewCache? cache, TimeProvider? time = null)
    {
        _fetcher = fetcher ?? throw new ArgumentNullException(nameof(fetcher));
        _cache = cache;
        _time = time ?? TimeProvider.System;
        if (_cache is not null) _cache.Invalidated += OnInvalidated;
    }

    /// <summary>
    /// Makes <paramref name="route"/> the current selection, cancelling the previous one, and reports
    /// the saved copy if there is one.
    /// </summary>
    public ArticleSelection Select(string? route)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        string key = ArticlePreviewCache.Key(route);
        return _cache is not null && _cache.TryGet(key, out RenderedPage page, out string etag)
            ? TakeOwnership(new ArticleSelection(route, key, page, etag))
            : TakeOwnership(new ArticleSelection(route, key, null, null));
    }

    /// <summary>Recheck the body still on screen, even if the corresponding preview was evicted.</summary>
    public ArticleSelection Refresh(string? route, RenderedPage displayed, string? etag) =>
        TakeOwnership(new ArticleSelection(route, ArticlePreviewCache.Key(route), displayed, etag));

    private ArticleSelection TakeOwnership(ArticleSelection selection)
    {
        Interlocked.Exchange(ref _current, selection)?.Cancel();
        return selection;
    }

    /// <summary>Cancels the current selection, when the view leaves articles altogether.</summary>
    public void Cancel() => Interlocked.Exchange(ref _current, null)?.Cancel();

    public bool IsCurrent(ArticleSelection selection) =>
        ReferenceEquals(Volatile.Read(ref _current), selection) && !selection.Token.IsCancellationRequested;

    /// <summary>
    /// Loads a selection without a saved copy at once, and saves what the server confirms. Request
    /// failures propagate, as they do for a blocking load.
    /// </summary>
    /// <exception cref="OperationCanceledException">The selection was superseded.</exception>
    public async Task<ArticleFetchResult> LoadAsync(ArticleSelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);
        ArticleFetchResult result = await _fetcher.FetchAsync(selection.Route, cancellationToken: selection.Token);
        selection.Token.ThrowIfCancellationRequested();
        if (result is { Status: ArticleFetchStatus.Page, Page: { } page })
        {
            _cache?.Admit(selection.Key, page, result.ETag);
        }
        else
        {
            _cache?.Remove(selection.Key);
        }

        return result;
    }

    /// <summary>
    /// Checks a selection's saved copy with the server, after <see cref="CheckDelay"/> unless
    /// <paramref name="immediate"/> or an invalidation of that route wakes it first.
    /// </summary>
    /// <exception cref="OperationCanceledException">The selection was superseded.</exception>
    public async Task<ArticleCheckResult> CheckAsync(ArticleSelection selection, bool immediate = false, Action? onSlow = null)
    {
        ArgumentNullException.ThrowIfNull(selection);
        if (selection.SavedPage is not { } saved)
        {
            throw new InvalidOperationException("Only a selection with a saved copy has anything to check.");
        }

        if (!immediate && !selection.Wake.Task.IsCompleted)
        {
            using var delay = CancellationTokenSource.CreateLinkedTokenSource(selection.Token);
            await Task.WhenAny(Task.Delay(CheckDelay, _time, delay.Token), selection.Wake.Task);
            delay.Cancel();
        }

        selection.Token.ThrowIfCancellationRequested();
        ArticleFetchResult result;
        try
        {
            Task<ArticleFetchResult> fetch = _fetcher.FetchAsync(selection.Route, selection.SavedETag, saved, selection.Token);
            if (onSlow is not null && !fetch.IsCompleted)
            {
                using var feedback = CancellationTokenSource.CreateLinkedTokenSource(selection.Token);
                await Task.WhenAny(fetch, Task.Delay(FeedbackDelay, _time, feedback.Token));
                feedback.Cancel();
                if (!fetch.IsCompleted && IsCurrent(selection)) onSlow();
            }
            result = await fetch;
        }
        catch (Exception ex) when (ex is HttpRequestException or IOException or OperationCanceledException
                                   or System.Text.Json.JsonException or InvalidOperationException)
        {
            selection.Token.ThrowIfCancellationRequested();
            // The saved copy stays shown and stays saved: a failed check proves nothing about it.
            return ArticleCheckResult.Failed(ex);
        }

        selection.Token.ThrowIfCancellationRequested();
        switch (result.Status)
        {
            case ArticleFetchStatus.NoContent:
                _cache?.Remove(selection.Key);
                return ArticleCheckResult.NoContent;

            case ArticleFetchStatus.HostEntry:
                _cache?.Remove(selection.Key);
                return ArticleCheckResult.HostEntry;
        }

        if (result.Page is not { } page)
        {
            _cache?.Remove(selection.Key);
            return ArticleCheckResult.Failed(new InvalidOperationException("The article response carried no page."));
        }

        if (ArticlePreviewCache.IsStrong(result.ETag) && string.Equals(result.ETag, selection.SavedETag, StringComparison.Ordinal))
        {
            _cache?.Admit(selection.Key, saved, selection.SavedETag);
            return ArticleCheckResult.Unchanged(saved);
        }

        _cache?.Admit(selection.Key, page, result.ETag);
        return ArticleCheckResult.Changed(page) with { ETag = result.ETag };
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_cache is not null) _cache.Invalidated -= OnInvalidated;
        Cancel();
    }

    private void OnInvalidated(IReadOnlyCollection<string> keys)
    {
        if (Volatile.Read(ref _current) is { } current && keys.Contains(current.Key, StringComparer.Ordinal))
        {
            current.Wake.TrySetResult();
        }
    }
}

/// <summary>One selection of an article: the route, its saved copy if any, and its cancellation.</summary>
public sealed class ArticleSelection
{
    private readonly CancellationTokenSource _cts = new();

    internal ArticleSelection(string? route, string key, RenderedPage? savedPage, string? savedETag)
    {
        Route = route;
        Key = key;
        SavedPage = savedPage;
        SavedETag = savedETag;
        Token = _cts.Token;
    }

    /// <summary>The route as navigated, sent to the server unchanged.</summary>
    public string? Route { get; }

    /// <summary>The normalized route the saved copies are keyed by.</summary>
    public string Key { get; }

    /// <summary>The saved copy shown at selection, or null when the article must load first.</summary>
    public RenderedPage? SavedPage { get; }

    public string? SavedETag { get; }

    public CancellationToken Token { get; }

    internal TaskCompletionSource Wake { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    internal void Cancel()
    {
        _cts.Cancel();
        _cts.Dispose();
    }
}

public enum ArticleCheckOutcome
{
    /// <summary>The server confirmed the saved copy.</summary>
    Unchanged,

    /// <summary>The server returned a different page, which replaces the saved copy.</summary>
    Changed,

    /// <summary>The route has no page of its own any more.</summary>
    NoContent,

    /// <summary>The server refused or lost the route: the host's entry page must load.</summary>
    HostEntry,

    /// <summary>The check could not complete; the saved copy stays shown and saved.</summary>
    Failed,
}

public sealed record ArticleCheckResult(ArticleCheckOutcome Outcome, RenderedPage? Page = null, Exception? Error = null)
{
    public string? ETag { get; init; }

    public static ArticleCheckResult NoContent { get; } = new(ArticleCheckOutcome.NoContent);

    public static ArticleCheckResult HostEntry { get; } = new(ArticleCheckOutcome.HostEntry);

    public static ArticleCheckResult Unchanged(RenderedPage page) => new(ArticleCheckOutcome.Unchanged, page);

    public static ArticleCheckResult Changed(RenderedPage page) => new(ArticleCheckOutcome.Changed, page);

    public static ArticleCheckResult Failed(Exception error) => new(ArticleCheckOutcome.Failed, null, error);
}
