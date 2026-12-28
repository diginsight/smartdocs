using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Diginsight.SmartDocs.Web.Client;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Microsoft.AspNetCore.Components;

/// <summary>
/// Saved article copies: the one-second check, selection ownership, entity-tag outcomes, the size
/// bounds, folder invalidation, and the HTTP mapping the checks rely on.
/// </summary>
internal static class ArticlePreviewChecks
{
    private static readonly TimeSpan Wait = TimeSpan.FromSeconds(5);

    public static async Task RunAsync(Action<bool, string> assert)
    {
        await DelayAsync(assert);
        await TraversalAsync(assert);
        await FeedbackAsync(assert);
        await SourceChangesAsync(assert);
        await OutcomesAsync(assert);
        await SupersededAsync(assert);
        await FailureAsync(assert);
        await InvalidationAsync(assert);
        Bounds(assert);
        Folders(assert);
        await HttpMappingAsync(assert);
    }

    private static async Task DelayAsync(Action<bool, string> assert)
    {
        var (time, fetcher, cache, controller) = Create();
        using var owned = controller;
        RenderedPage a = Page("A");
        fetcher.Answer = route => new ArticleFetchResult(ArticleFetchStatus.Page, a, "\"a1\"");

        await controller.LoadAsync(controller.Select("docs/a")).WaitAsync(Wait);
        assert(fetcher.Count == 1 && cache.Count == 1, "a miss loads at once and saves the confirmed page");

        ArticleSelection revisit = controller.Select("docs/a");
        assert(ReferenceEquals(revisit.SavedPage, a) && revisit.SavedETag == "\"a1\"",
            "a revisit reports the saved copy and its entity tag without a request");

        fetcher.Answer = route => new ArticleFetchResult(ArticleFetchStatus.Page, Page("A"), "\"a1\"");
        Task<ArticleCheckResult> check = controller.CheckAsync(revisit);
        time.Advance(TimeSpan.FromMilliseconds(999));
        await Task.Delay(50);
        assert(fetcher.Count == 1 && !check.IsCompleted, "no check request is sent before one second");

        time.Advance(TimeSpan.FromMilliseconds(1));
        ArticleCheckResult result = await check.WaitAsync(Wait);
        assert(fetcher.Count == 2 && fetcher.Last.KnownETag == "\"a1\"",
            "one conditional check request is sent at one second, carrying the saved tag");
        assert(result.Outcome == ArticleCheckOutcome.Unchanged && ReferenceEquals(result.Page, a),
            "an equal strong tag keeps the saved copy on screen unchanged");
    }

    private static async Task TraversalAsync(Action<bool, string> assert)
    {
        var (time, fetcher, cache, controller) = Create();
        using var owned = controller;
        fetcher.Answer = route => new ArticleFetchResult(ArticleFetchStatus.Page, Page(route!), $"\"{route}\"");
        await controller.LoadAsync(controller.Select("docs/a")).WaitAsync(Wait);
        await controller.LoadAsync(controller.Select("docs/b")).WaitAsync(Wait);
        fetcher.Reset();

        ArticleSelection firstA = controller.Select("docs/a");
        Task<ArticleCheckResult> checkFirstA = controller.CheckAsync(firstA);
        ArticleSelection b = controller.Select("docs/b");
        Task<ArticleCheckResult> checkB = controller.CheckAsync(b);
        ArticleSelection secondA = controller.Select("docs/a");
        Task<ArticleCheckResult> checkSecondA = controller.CheckAsync(secondA);

        time.Advance(TimeSpan.FromSeconds(1));
        ArticleCheckResult result = await checkSecondA.WaitAsync(Wait);
        bool firstCancelled = await EndsCancelledAsync(checkFirstA);
        bool bCancelled = await EndsCancelledAsync(checkB);
        assert(fetcher.Count == 1 && fetcher.Last.Route == "docs/a",
            "A → B → A within the delay sends one request, for the article the reader stopped on");
        assert(firstCancelled && bCancelled && result.Outcome == ArticleCheckOutcome.Unchanged,
            "the superseded selections' checks end cancelled and only the current one reports");
        assert(!controller.IsCurrent(firstA) && controller.IsCurrent(secondA),
            "each selection replaces the previous one as the current selection");
    }

    private static async Task FeedbackAsync(Action<bool, string> assert)
    {
        var (time, fetcher, cache, controller) = Create();
        using var owned = controller;
        cache.Admit("a", Page("A"), "\"a\"");
        int messages = 0;
        var shown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void Slow() { messages++; shown.TrySetResult(); }

        Task<ArticleCheckResult> skipped = controller.CheckAsync(controller.Select("a"), onSlow: Slow);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fetcher.Gate = release.Task;
        fetcher.Answer = _ => ArticleFetchResult.HostEntry;
        Task<ArticleFetchResult> cold = controller.LoadAsync(controller.Select("cold"));
        ArticleSelection current = controller.Select("a");
        Task<ArticleCheckResult> check = controller.CheckAsync(current, onSlow: Slow);
        release.SetResult();
        assert(await EndsCancelledAsync(skipped) && await EndsCancelledAsync(cold) && fetcher.Count == 1,
            "saved → cold → saved cancels the delay and discards a late denial");
        var slow = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fetcher.Gate = slow.Task;
        fetcher.Answer = _ => throw new HttpRequestException("offline");
        time.Advance(TimeSpan.FromSeconds(1));
        await time.FeedbackScheduled.Task.WaitAsync(Wait);
        time.Advance(TimeSpan.FromMilliseconds(199));
        assert(messages == 0 && fetcher.Count == 2 && fetcher.Last.Route == "a", "dispatch is quiet through 199 ms");
        time.Advance(TimeSpan.FromMilliseconds(1));
        await shown.Task.WaitAsync(Wait);
        slow.SetResult();
        assert((await check.WaitAsync(Wait)).Outcome == ArticleCheckOutcome.Failed && messages == 1,
            "only the slow check reports at 200 ms and can fail");
        fetcher.Gate = null;
        fetcher.Answer = _ => new(ArticleFetchStatus.Page, Page("A"), "\"a\"");
        await controller.CheckAsync(current, immediate: true, onSlow: Slow);
        time.Advance(TimeSpan.FromSeconds(1));
        assert(messages == 1 && fetcher.Count == 3, "a fast retry dispatches immediately and cannot leak a timer");

        using var disabled = new ArticlePreviewController(fetcher, null, time);
        ArticleSelection first = disabled.Select("a");
        await disabled.LoadAsync(first);
        assert(disabled.Select("a").SavedPage is null && first.Token.IsCancellationRequested && fetcher.Last.KnownETag is null,
            "preview-off loads are owned and never admit or send a saved validator");
    }

    private static async Task SourceChangesAsync(Action<bool, string> assert)
    {
        var (_, fetcher, cache, controller) = Create();
        using var owned = controller;
        cache.Admit("docs/a", Page("A"), "\"a\"");
        cache.Admit("other/a", Page("Other"), "\"b\"");
        cache.Admit("docs", Page("Home"), "\"h\"");
        cache.Admit("", Page("Root"), "\"r\"");
        var changes = new List<string>();
        cache.SourceChanged += changes.Add;
        foreach (string file in new[] { "docs/a.md", "docs/overview.md", "README.md", "docs/new.md" })
            cache.NotifySourceChanged(file);
        assert(changes.Count == 4 && cache.Count == 1 && cache.TryGet("other/a", out _, out _),
            "source changes match mounted candidates including landings and notify even without a saved copy");

        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fetcher.Gate = gate.Task;
        fetcher.Answer = _ => ArticleFetchResult.HostEntry;
        RenderedPage bootstrap = Page("Before");
        Task<ArticleCheckResult> stale = controller.CheckAsync(controller.Refresh("docs/a", bootstrap, null), immediate: true);
        ArticleSelection replacement = controller.Refresh("docs/a", bootstrap, null);
        gate.SetResult();
        assert(await EndsCancelledAsync(stale), "another save on the same route suppresses an obsolete host redirect");
        fetcher.Answer = _ => new(ArticleFetchStatus.Page, Page("After"), "\"new\"");
        ArticleCheckResult result = await controller.CheckAsync(replacement, immediate: true);
        assert(result.Page?.Title == "After" && cache.TryGet("docs/a", out _, out string tag) && tag == "\"new\"",
            "a bootstrap article can refresh without a saved validator and only the last answer is admitted");
    }

    private static async Task OutcomesAsync(Action<bool, string> assert)
    {
        (string Name, Func<string?, ArticleFetchResult> Answer, ArticleCheckOutcome Outcome, bool Saved, string? ETag)[] cases =
        [
            ("a changed tag", _ => new(ArticleFetchStatus.Page, Page("A2"), "\"a2\""), ArticleCheckOutcome.Changed, true, "\"a2\""),
            ("a missing tag", _ => new(ArticleFetchStatus.Page, Page("A2")), ArticleCheckOutcome.Changed, false, null),
            ("a weak tag", _ => new(ArticleFetchStatus.Page, Page("A2"), "W/\"a1\""), ArticleCheckOutcome.Changed, false, null),
            ("204", _ => ArticleFetchResult.NoContent, ArticleCheckOutcome.NoContent, false, null),
            ("401, 403, 404 or 503", _ => ArticleFetchResult.HostEntry, ArticleCheckOutcome.HostEntry, false, null),
        ];

        foreach (var c in cases)
        {
            var (_, fetcher, cache, controller) = Create();
            using var owned = controller;
            fetcher.Answer = _ => new ArticleFetchResult(ArticleFetchStatus.Page, Page("A"), "\"a1\"");
            await controller.LoadAsync(controller.Select("docs/a")).WaitAsync(Wait);

            fetcher.Answer = c.Answer;
            ArticleCheckResult result = await controller.CheckAsync(controller.Select("docs/a"), immediate: true).WaitAsync(Wait);
            bool saved = cache.TryGet("docs/a", out RenderedPage page, out string etag);
            assert(result.Outcome == c.Outcome, $"{c.Name} settles the check as {c.Outcome}");
            assert(saved == c.Saved && (!saved || (etag == c.ETag && page.Title == "A2")),
                c.Saved
                    ? $"{c.Name} replaces the saved copy with the new page"
                    : $"{c.Name} leaves no saved copy that a later visit could show unchecked");
        }
    }

    private static async Task SupersededAsync(Action<bool, string> assert)
    {
        var (_, fetcher, cache, controller) = Create();
        using var owned = controller;
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fetcher.Gate = release.Task;
        fetcher.Answer = _ => new ArticleFetchResult(ArticleFetchStatus.Page, Page("A"), "\"a1\"");

        Task<ArticleFetchResult> load = controller.LoadAsync(controller.Select("docs/a"));
        controller.Select("docs/b");
        release.SetResult();
        assert(await EndsCancelledAsync(load) && cache.Count == 0,
            "a load answered after its selection was superseded is neither saved nor reported");

        fetcher.Gate = null;
        await controller.LoadAsync(controller.Select("docs/a")).WaitAsync(Wait);
        release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fetcher.Gate = release.Task;
        fetcher.Answer = _ => new ArticleFetchResult(ArticleFetchStatus.Page, Page("A2"), "\"a2\"");
        Task<ArticleCheckResult> check = controller.CheckAsync(controller.Select("docs/a"), immediate: true);
        controller.Select("docs/b");
        release.SetResult();
        bool cancelled = await EndsCancelledAsync(check);
        assert(cancelled && cache.TryGet("docs/a", out _, out string etag) && etag == "\"a1\"",
            "a check answered after its selection was superseded changes neither the view nor the saved copy");
    }

    private static async Task FailureAsync(Action<bool, string> assert)
    {
        var (_, fetcher, cache, controller) = Create();
        using var owned = controller;
        fetcher.Answer = _ => new ArticleFetchResult(ArticleFetchStatus.Page, Page("A"), "\"a1\"");
        await controller.LoadAsync(controller.Select("docs/a")).WaitAsync(Wait);

        fetcher.Answer = _ => throw new HttpRequestException("offline");
        ArticleSelection selection = controller.Select("docs/a");
        ArticleCheckResult failed = await controller.CheckAsync(selection, immediate: true).WaitAsync(Wait);
        assert(failed.Outcome == ArticleCheckOutcome.Failed && failed.Error is HttpRequestException &&
               cache.TryGet("docs/a", out _, out string etag) && etag == "\"a1\"",
            "a failed check keeps the saved copy shown and saved");

        fetcher.Answer = _ => new ArticleFetchResult(ArticleFetchStatus.Page, Page("A"), "\"a1\"");
        ArticleCheckResult retried = await controller.CheckAsync(selection, immediate: true).WaitAsync(Wait);
        assert(retried.Outcome == ArticleCheckOutcome.Unchanged, "a retry of the same selection checks again at once");
    }

    private static async Task InvalidationAsync(Action<bool, string> assert)
    {
        var (_, fetcher, cache, controller) = Create();
        using var owned = controller;
        fetcher.Answer = _ => new ArticleFetchResult(ArticleFetchStatus.Page, Page("A"), "\"a1\"");
        await controller.LoadAsync(controller.Select("space/folder/a")).WaitAsync(Wait);
        await controller.LoadAsync(controller.Select("space/other/b")).WaitAsync(Wait);
        fetcher.Reset();

        fetcher.Answer = _ => new ArticleFetchResult(ArticleFetchStatus.Page, Page("A2"), "\"a2\"");
        Task<ArticleCheckResult> check = controller.CheckAsync(controller.Select("space/folder/a"));
        cache.RemoveChanged(["", "space", "space/other"]);
        await Task.Delay(50);
        assert(fetcher.Count == 0 && !check.IsCompleted && cache.TryGet("space/folder/a", out _, out _),
            "a change in another folder neither removes the copy nor wakes its check");

        cache.RemoveChanged(["", "space", "space/folder"]);
        ArticleCheckResult result = await check.WaitAsync(Wait);
        assert(fetcher.Count == 1 && result.Outcome == ArticleCheckOutcome.Changed,
            "a change in the article's folder wakes its pending check without waiting for the delay");
        assert(cache.TryGet("space/folder/a", out RenderedPage page, out _) && page.Title == "A2",
            "the woken check saves the changed page");
    }

    private static void Bounds(Action<bool, string> assert)
    {
        var byCount = new ArticlePreviewCache(maxEntries: 2, maxBytes: 1 << 20);
        byCount.Admit("a", Page("A"), "\"a\"");
        byCount.Admit("b", Page("B"), "\"b\"");
        byCount.TryGet("a", out _, out _);
        byCount.Admit("c", Page("C"), "\"c\"");
        assert(byCount.Count == 2 && byCount.TryGet("a", out _, out _) && !byCount.TryGet("b", out _, out _),
            "above the entry limit the least recently used copy is evicted");

        long size = ArticlePreviewCache.EstimateBytes(Page("A"));
        var bySize = new ArticlePreviewCache(maxEntries: 10, maxBytes: 2 * size);
        bySize.Admit("a", Page("A"), "\"a\"");
        bySize.Admit("b", Page("B"), "\"b\"");
        bySize.Admit("c", Page("C"), "\"c\"");
        assert(bySize.Count == 2 && bySize.Bytes == 2 * size && !bySize.TryGet("a", out _, out _),
            "above the size budget the least recently used copy is evicted");

        var oversize = new ArticlePreviewCache(maxEntries: 10, maxBytes: size);
        oversize.Admit("a", Page("A"), "\"a\"");
        bool admitted = oversize.Admit("a", Page("A much longer title"), "\"a2\"");
        assert(!admitted && oversize.Count == 0 && oversize.Bytes == 0,
            "an oversize page is not saved and removes the copy it would have replaced");

        var tags = new ArticlePreviewCache();
        tags.Admit("a", Page("A"), "\"a\"");
        bool weak = tags.Admit("a", Page("A"), "W/\"a\"");
        bool missing = tags.Admit("b", Page("B"), null);
        assert(!weak && !missing && tags.Count == 0,
            "a page without a strong entity tag is not saved and removes the earlier copy");
    }

    private static void Folders(Action<bool, string> assert)
    {
        assert(ArticlePreviewCache.Key("/Docs\\Guide/Intro/#setup") == "docs/guide/intro",
            "saved copies are keyed by the lower-case route path without the fragment");

        var cache = new ArticlePreviewCache();
        foreach (string route in new[] { "docs/a", "docs/a/x", "docs/ab", "other/c" })
        {
            cache.Admit(route, Page(route), $"\"{route}\"");
        }

        IReadOnlyCollection<string>? raised = null;
        cache.Invalidated += keys => raised = keys;
        assert(cache.RemoveUnder([""]).Count == 0 && cache.Count == 4 && raised is null,
            "an empty folder prefix removes nothing");

        IReadOnlyCollection<string> removed = cache.RemoveUnder(["docs/a"]);
        assert(removed.Order().SequenceEqual(["docs/a", "docs/a/x"]) && raised is not null && cache.Count == 2,
            "folder removal takes the folder's own route and its descendants, not a sibling sharing the prefix");

        assert(ArticlePreviewCache.DeepestFolders(["", "docs", "docs/a", "Docs/B/"]).Order()
                .SequenceEqual(["docs/a", "docs/b"]),
            "only the deepest reported folders are used, never their ancestors or the root");
    }

    private static async Task HttpMappingAsync(Action<bool, string> assert)
    {
        RenderedPage known = Page("A");
        foreach (HttpStatusCode status in new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Forbidden, HttpStatusCode.NotFound, HttpStatusCode.ServiceUnavailable })
        {
            var (source, navigation) = Http(_ => new HttpResponseMessage(status));
            ArticleFetchResult result = await source.FetchAsync("docs/a", "\"a1\"", known);
            assert(result.Status == ArticleFetchStatus.HostEntry && navigation.Calls.Count == 0,
                $"{(int)status} reports the host entry page without navigating");
        }

        var (noContent, _) = Http(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        assert((await noContent.FetchAsync("docs", "\"a1\"", known)).Status == ArticleFetchStatus.NoContent,
            "204 reports a route without a page of its own");

        var (same, _) = Http(_ => Response("not json", "\"a1\""));
        ArticleFetchResult unchanged = await same.FetchAsync("docs/a", "\"a1\"", known);
        assert(ReferenceEquals(unchanged.Page, known) && unchanged.ETag == "\"a1\"",
            "a response carrying the saved strong tag returns the saved page without reading the body");

        var (changed, _) = Http(_ => Response(Page("A2"), "\"a2\""));
        ArticleFetchResult updated = await changed.FetchAsync("docs/a", "\"a1\"", known);
        assert(updated.Page?.Title == "A2" && updated.ETag == "\"a2\"", "a different tag returns the new page and tag");

        var (weak, _) = Http(_ => Response(Page("A2"), "W/\"a1\""));
        ArticleFetchResult weakResult = await weak.FetchAsync("docs/a", "W/\"a1\"", known);
        assert(!ReferenceEquals(weakResult.Page, known) && weakResult.Page?.Title == "A2",
            "a weak tag never proves the saved page unchanged");

        HttpRequestMessage? sent = null;
        var (validated, _) = Http(request =>
        {
            sent = request;
            return new HttpResponseMessage(HttpStatusCode.NotModified);
        });
        ArticleFetchResult confirmed = await validated.FetchAsync("docs/a", "\"a1\"", known);
        bool noStore = sent is not null && sent.Options.TryGetValue(
            new HttpRequestOptionsKey<IDictionary<string, object>>("WebAssemblyFetchOptions"), out var fetch) &&
            fetch.TryGetValue("cache", out object? mode) && Equals(mode, "no-store");
        assert(sent?.Headers.IfNoneMatch.SingleOrDefault()?.ToString() == "\"a1\"" && noStore,
            "a check sends the saved strong tag itself and bypasses the browser cache");
        assert(confirmed.Status == ArticleFetchStatus.Page && ReferenceEquals(confirmed.Page, known) &&
                confirmed.ETag == "\"a1\"",
            "a 304 to the saved tag confirms the saved page without a body");

        sent = null;
        var (plain, _) = Http(request =>
        {
            sent = request;
            return Response(Page("A"), "\"a1\"");
        });
        await plain.FetchAsync("docs/a");
        assert(sent is not null && sent.Headers.IfNoneMatch.Count == 0 && sent.Options.Count() == 0,
            "a load without a saved copy leaves validation and caching to the browser");

        var (bare304, _) = Http(_ => new HttpResponseMessage(HttpStatusCode.NotModified));
        bool failed = false;
        try
        {
            await bare304.FetchAsync("docs/a");
        }
        catch (HttpRequestException)
        {
            failed = true;
        }

        assert(failed, "a 304 to a load that sent no validator is a failure, not a confirmation");

        var (forbidden, redirects) = Http(_ => new HttpResponseMessage(HttpStatusCode.Forbidden));
        RenderedPageResolution resolution = await forbidden.ResolveRenderedAsync("docs/a");
        assert(resolution.Page is null && redirects.Calls is [{ ForceLoad: true }],
            "the blocking resolver still loads the host entry page for a refused route");
    }

    private static (ManualTime, CountingFetcher, ArticlePreviewCache, ArticlePreviewController) Create()
    {
        var time = new ManualTime();
        var fetcher = new CountingFetcher();
        var cache = new ArticlePreviewCache();
        return (time, fetcher, cache, new ArticlePreviewController(fetcher, cache, time));
    }

    private static RenderedPage Page(string title) =>
        new($"<h1 id=\"top\">{title}</h1>", title, [new TocEntry(1, title, "top")], 1);

    private static HttpResponseMessage Response(object body, string etag)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = body is string text ? new StringContent(text) : JsonContent.Create(body),
        };
        response.Headers.ETag = EntityTagHeaderValue.Parse(etag);
        return response;
    }

    private static (HttpContentSource, RecordingNavigation) Http(Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var navigation = new RecordingNavigation();
        var http = new HttpClient(new StubHandler(respond)) { BaseAddress = new Uri("https://docs.example/") };
        return (new HttpContentSource(http, navigation), navigation);
    }

    private static async Task<bool> EndsCancelledAsync(Task task)
    {
        try
        {
            await task.WaitAsync(Wait);
            return false;
        }
        catch (OperationCanceledException)
        {
            return task.IsCanceled;
        }
    }

    private sealed class CountingFetcher : IArticleFetcher
    {
        private readonly List<(string? Route, string? KnownETag)> _calls = [];

        public Func<string?, ArticleFetchResult> Answer { get; set; } = _ => ArticleFetchResult.NoContent;

        public Task? Gate { get; set; }

        public int Count
        {
            get { lock (_calls) return _calls.Count; }
        }

        public (string? Route, string? KnownETag) Last
        {
            get { lock (_calls) return _calls[^1]; }
        }

        public void Reset()
        {
            lock (_calls) _calls.Clear();
        }

        public async Task<ArticleFetchResult> FetchAsync(
            string? route, string? knownETag = null, RenderedPage? knownPage = null, CancellationToken cancellationToken = default)
        {
            lock (_calls) _calls.Add((route, knownETag));
            if (Gate is { } gate)
            {
                await gate; // ignores the token, like a response already on its way
            }

            return Answer(route);
        }
    }

    /// <summary>A clock whose timers fire only when the test advances it.</summary>
    private sealed class ManualTime : TimeProvider
    {
        private readonly object _gate = new();
        private readonly List<ManualTimer> _timers = [];
        public TaskCompletionSource FeedbackScheduled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private long _ticks = new DateTimeOffset(2026, 12, 16, 0, 0, 0, TimeSpan.Zero).UtcTicks;

        public override DateTimeOffset GetUtcNow()
        {
            lock (_gate) return new DateTimeOffset(_ticks, TimeSpan.Zero);
        }

        public override long GetTimestamp()
        {
            lock (_gate) return _ticks;
        }

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var timer = new ManualTimer(this, callback, state);
            timer.Change(dueTime, period);
            if (dueTime == TimeSpan.FromMilliseconds(200)) FeedbackScheduled.TrySetResult();
            return timer;
        }

        public void Advance(TimeSpan by)
        {
            List<ManualTimer> due;
            lock (_gate)
            {
                _ticks += by.Ticks;
                due = _timers.Where(t => t.Due <= _ticks).ToList();
                foreach (ManualTimer timer in due)
                {
                    timer.Due = null;
                }
            }

            foreach (ManualTimer timer in due)
            {
                timer.Fire();
            }
        }

        private sealed class ManualTimer(ManualTime owner, TimerCallback callback, object? state) : ITimer
        {
            public long? Due { get; set; }

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                lock (owner._gate)
                {
                    if (!owner._timers.Contains(this))
                    {
                        owner._timers.Add(this);
                    }

                    Due = dueTime == Timeout.InfiniteTimeSpan ? null : owner._ticks + dueTime.Ticks;
                }

                return true;
            }

            public void Fire() => callback(state);

            public void Dispose()
            {
                lock (owner._gate) owner._timers.Remove(this);
            }

            public ValueTask DisposeAsync()
            {
                Dispose();
                return ValueTask.CompletedTask;
            }
        }
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }

    private sealed class RecordingNavigation : NavigationManager
    {
        public RecordingNavigation() => Initialize("https://docs.example/", "https://docs.example/docs/a");

        public List<NavigationOptions> Calls { get; } = [];

        protected override void NavigateToCore(string uri, NavigationOptions options) => Calls.Add(options);
    }
}
