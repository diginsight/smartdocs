using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Diginsight.SmartDocs.Web.Shared.Search;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;

namespace Diginsight.SmartDocs.Web.Client.Layout;

public partial class SearchOverlay
{
    [Parameter] public bool Open { get; set; }
    [Parameter] public SpaceShellInfo? CurrentSpace { get; set; }
    [Parameter] public EventCallback OnClose { get; set; }

    private enum Status { Hint, Invalid, Loading, Ready, Partial, Unavailable, NotOffered }

    private ElementReference _dialog;
    private string _scope = "", _text = "";
    private string? _routeSpace;
    private bool _wasOpen, _showDialog, _disposed, _localFailed;
    private bool _foreground = true, _online = true;
    private Status _status;
    private SearchArticle[] _articles = [];
    private SearchContinuation? _continuation;
    private bool _loadingMore;
    private DateTimeOffset _retryAfter, _verifiedAt;
    private long _requestId;
    private CancellationTokenSource? _request, _context;
    private Task<SearchManifestResponse>? _manifest;
    private Task<IJSObjectReference>? _moduleLoad;
    private IJSObjectReference? _module;
    private DotNetObjectReference<SearchOverlay>? _self;
    private NavHubClient? _hub;
    private AuthenticationStateProvider? _auth;

    private bool CoolingDown => DateTimeOffset.UtcNow < _retryAfter;
    private string DefaultScope => CurrentSpace?.SearchEnabled == true ? CurrentSpace.Id : "";
    private string SpaceTitle(string id) => Site.Spaces.FirstOrDefault(s => s.Id == id)?.Title ?? id;
    private string StatusText => _status switch
    {
        Status.Invalid => "Enter one to eight words or a quoted phrase (up to 128 characters).",
        Status.Loading => "Searching…",
        Status.NotOffered => "No search is available in this scope.",
        Status.Unavailable when !_online => "Search is unavailable while offline.",
        Status.Unavailable => CoolingDown ? "Search is temporarily unavailable. Please wait before retrying." : "Search is temporarily unavailable.",
        Status.Partial => "Partial results: some spaces are temporarily unavailable.",
        Status.Ready => (_continuation is not null ? $"Showing {_articles.Length} matching articles."
            : _articles.Length switch { 0 => "No matching articles.", 1 => "1 matching article.", var n => $"{n} matching articles." })
            + (_localFailed ? " Searched on the server." : ""),
        _ => "Type at least two characters to search the documentation.",
    };

    protected override void OnParametersSet()
    {
        string? routeSpace = CurrentSpace?.Id;
        bool changedSpace = _routeSpace != routeSpace;
        if (Open == _wasOpen && !changedSpace) return;

        ResetContext(keepReadyWorker: !changedSpace && _scope == DefaultScope);
        _routeSpace = routeSpace;
        _scope = DefaultScope;
        _text = "";
        _showDialog = Open && !_wasOpen;
        _wasOpen = Open;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!_showDialog || !Open || !OperatingSystem.IsBrowser()) return;
        _showDialog = false;
        if (_self is null)
        {
            _self = DotNetObjectReference.Create(this);
            _hub = Services.GetRequiredService<NavHubClient>();
            _hub.RefreshRequired += Invalidate;
            _hub.Reconnected += Invalidate;
            _hub.ConnectionLost += Invalidate;
            _hub.VisibleSpaces += VisibleChanged;
            _auth = Services.GetRequiredService<AuthenticationStateProvider>();
            _auth.AuthenticationStateChanged += ReaderChanged;
            Site.Changed += Invalidate;
        }
        await JS.InvokeVoidAsync("appUi.openSearchDialog", _dialog, _self);
    }

    [JSInvokable]
    public async Task Dismiss()
    {
        await JS.InvokeVoidAsync("appUi.closeSearchDialog");
        await OnClose.InvokeAsync();
    }

    private async Task ResultClicked(MouseEventArgs e)
    {
        if (e.Button != 0 || e.CtrlKey || e.MetaKey || e.ShiftKey || e.AltKey) return;
        CancelRequest();
        // Let the browser/router finish its delegated click on the still-connected real anchor.
        await Task.Yield();
        if (Open) await OnClose.InvokeAsync();
    }

    private Task InputChanged(ChangeEventArgs e)
    {
        string text = e.Value?.ToString() ?? "";
        bool same = text.Equals(_text, StringComparison.Ordinal);
        _text = text;
        return same && (_manifest is null || IsFresh) ? Task.CompletedTask : SearchAsync();
    }

    private Task ScopeChanged(ChangeEventArgs e)
    {
        string scope = e.Value?.ToString() ?? "";
        if (_scope == scope) return Task.CompletedTask;
        ResetContext();
        _scope = scope;
        return SearchAsync();
    }

    private Task Retry()
    {
        if (CoolingDown) return Task.CompletedTask;
        ResetContext(keepReadyWorker: true);
        return SearchAsync(debounce: false);
    }

    private Task LoadMore() => _continuation is null || _loadingMore
        ? Task.CompletedTask : SearchAsync(debounce: false, more: true);

    private void VisibleChanged(IReadOnlyList<string> _) => Invalidate();
    private void Invalidate() => _ = InvokeAsync(async () =>
    {
        if (_disposed) return;
        ResetContext();
        if (_scope.Length > 0 && !Site.Spaces.Any(s => s.SearchEnabled && s.Id == _scope))
            _scope = "";
        await SearchAsync();
        StateHasChanged();
    });

    private void ReaderChanged(Task<AuthenticationState> state) => _ = InvokeAsync(async () =>
    {
        ResetContext();
        _text = "";
        if (Open) await Dismiss();
    });

    [JSInvokable]
    public async Task SearchEnvironmentChanged(bool foreground, bool online)
    {
        if (_disposed || (_foreground == foreground && _online == online)) return;
        _foreground = foreground;
        _online = online;
        ResetContext();
        await SearchAsync();
        StateHasChanged();
    }

    private bool IsFresh => _hub?.IsConnected == true && DateTimeOffset.UtcNow - _verifiedAt < TimeSpan.FromSeconds(60);

    private async Task SearchAsync(bool debounce = true, bool more = false)
    {
        CancelRequest();
        SearchContinuation? after = more ? _continuation : null;
        if (!more)
        {
            _articles = [];
            _continuation = null;
        }
        string text = _text; // A trailing space terminates the final-token prefix in the shared grammar.
        bool tooShort = text.Trim().Length < 2;
        if (!Open || !_foreground || tooShort)
        {
            _status = Status.Hint;
            if (tooShort) StopUnfinishedLoad();
            return;
        }
        if (!SearchExpression.TryParse(text, out SearchExpression? expression) || expression is null)
        {
            StopUnfinishedLoad();
            _status = Status.Invalid;
            return;
        }
        if (!_online)
        {
            _status = Status.Unavailable;
            return;
        }

        var request = new CancellationTokenSource();
        _request = request;
        _loadingMore = more;
        CancellationToken token = request.Token;
        long id = ++_requestId;
        try
        {
            if (CoolingDown)
            {
                _status = Status.Unavailable;
                await WaitForRetryAsync(token);
                return;
            }
            if (!more) _status = Status.Loading;
            StateHasChanged();
            if (debounce) await Task.Delay(250, token);

            string scope = _scope;
            SearchQueryResponse? response = null;
            if (scope.Length > 0)
            {
                var manifest = await GetManifestAsync(scope, token);
                token.ThrowIfCancellationRequested();
                if (manifest.Mode == "local" && !_localFailed)
                {
                    if (after is not null && after.Version != manifest.Revision)
                        throw new SearchFailure(false, default, restart: true);
                    try
                    {
                        _moduleLoad ??= JS.InvokeAsync<IJSObjectReference>("import", "./js/search-client.mjs").AsTask();
                        _module = await _moduleLoad.WaitAsync(token);
                        token.ThrowIfCancellationRequested();
                        var hits = await _module.InvokeAsync<SearchHit[]>("query", token, id, manifest,
                            SearchSql.CommandText, expression.Match, expression.Exact, after);
                        token.ThrowIfCancellationRequested();
                        var space = Site.Spaces.FirstOrDefault(s => s.SearchEnabled && s.Id == scope)
                            ?? throw new SearchFailure(true, default);
                        string routeBase = space.IsRootMounted ? "" : space.RouteBase;
                        var articles = SearchResults.FromHits(scope, routeBase, hits, SearchResults.Limit + 1);
                        SearchHit? last = articles.Length > SearchResults.Limit
                            ? hits.GroupBy(h => h.Route, StringComparer.Ordinal).ElementAt(SearchResults.Limit - 1).First() : null;
                        response = new(true, articles.Take(SearchResults.Limit).ToArray(),
                            last is null ? null : new(last.Tier, last.Rank, scope, manifest.Revision));
                    }
                    catch (Exception ex) when (ex is JSException or JsonException or NotSupportedException)
                    {
                        token.ThrowIfCancellationRequested();
                        _localFailed = true;
                        if (_moduleLoad?.IsFaulted == true) _moduleLoad = null;
                        await WorkerActionAsync("reset", false);
                        if (after is not null) throw new SearchFailure(false, default, restart: true);
                    }
                }
            }
            token.ThrowIfCancellationRequested();
            if (response is null)
            {
                using var message = new HttpRequestMessage(HttpMethod.Post, "_search/query")
                {
                    Content = JsonContent.Create(new SearchQueryRequest(scope.Length == 0 ? "all-visible" : "space",
                        scope.Length == 0 ? null : scope, text, after)),
                };
                response = await ReadAsync<SearchQueryResponse>(message, token);
            }
            token.ThrowIfCancellationRequested();
            if (response.Articles is null || response.Articles.Any(a => !LocalLink(a.Href)
                || a.Matches is null || a.Matches.Any(m => !LocalLink(m.Href))))
                throw new JsonException("Invalid result links.");
            _articles = more ? [.. _articles, .. response.Articles] : response.Articles;
            _continuation = response.Continuation;
            _status = response.Complete ? Status.Ready : Status.Partial;
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex) when (ex is SearchFailure or HttpRequestException or JsonException or OperationCanceledException)
        {
            if (token.IsCancellationRequested) return;
            _articles = [];
            _continuation = null;
            _manifest = null;
            if (ex is SearchFailure { Restart: true } && after is not null)
            {
                await SearchAsync(debounce: false);
                return;
            }
            _status = ex is SearchFailure { NotOffered: true } ? Status.NotOffered : Status.Unavailable;
            _retryAfter = ex is SearchFailure f ? f.RetryAfter : default;
            await WorkerActionAsync("reset", false);
            if (!token.IsCancellationRequested && CoolingDown)
            {
                try { await WaitForRetryAsync(token); } catch (OperationCanceledException) when (token.IsCancellationRequested) { }
            }
        }
        finally
        {
            if (ReferenceEquals(_request, request))
            {
                _request = null;
                _loadingMore = false;
            }
            request.Dispose();
        }
    }

    private async Task WaitForRetryAsync(CancellationToken token)
    {
        StateHasChanged();
        TimeSpan wait = _retryAfter - DateTimeOffset.UtcNow;
        if (wait > TimeSpan.Zero) await Task.Delay(wait, token); // Enable the button; never poll the host.
    }

    private Task<SearchManifestResponse> GetManifestAsync(string scope, CancellationToken queryToken)
    {
        // A new search cancels its own POST/query, not a shared manifest read for the same open scope.
        if (_manifest is null || (_manifest.IsCompleted && !IsFresh))
        {
            _context ??= new();
            _manifest = ReadManifestAsync(scope, _context.Token);
        }
        return _manifest.WaitAsync(queryToken);
    }

    private async Task<SearchManifestResponse> ReadManifestAsync(string scope, CancellationToken token)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, "_search/manifest?space=" + Uri.EscapeDataString(scope));
        SearchManifestResponse m = await ReadAsync<SearchManifestResponse>(message, token);
        token.ThrowIfCancellationRequested();
        if (m.SpaceId != scope || string.IsNullOrWhiteSpace(m.Revision) || m.Mode is not ("local" or "server"))
            throw new JsonException("Invalid search manifest.");
        _verifiedAt = DateTimeOffset.UtcNow;
        _localFailed = false;
        if (m.Mode != "local") await WorkerActionAsync("reset", false);
        return m;
    }

    private static bool LocalLink(string? href) => href is { Length: > 0 } && href[0] == '/'
        && !href.StartsWith("//", StringComparison.Ordinal) && !href.Contains('\\') && !href.Any(char.IsControl);

    private sealed class SearchFailure(bool notOffered, DateTimeOffset retryAfter, bool restart = false) : Exception
    {
        public bool NotOffered { get; } = notOffered;
        public DateTimeOffset RetryAfter { get; } = retryAfter;
        public bool Restart { get; } = restart;
    }

    private async Task<T> ReadAsync<T>(HttpRequestMessage message, CancellationToken token)
    {
        message.SetBrowserRequestMode(BrowserRequestMode.SameOrigin)
            .SetBrowserRequestCredentials(BrowserRequestCredentials.SameOrigin)
            .SetBrowserRequestCache(message.Method == HttpMethod.Get ? BrowserRequestCache.NoCache : BrowserRequestCache.NoStore)
            .SetBrowserRequestOption("redirect", "error");
        using var response = await Services.GetRequiredService<HttpClient>().SendAsync(message, token);
        if (!response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NoContent)
        {
            var retry = response.Headers.RetryAfter;
            throw new SearchFailure(response.StatusCode is HttpStatusCode.NoContent or HttpStatusCode.NotFound
                or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden,
                retry?.Date ?? (retry?.Delta is { } delay ? DateTimeOffset.UtcNow + delay : default),
                response.StatusCode == HttpStatusCode.Conflict);
        }
        return await response.Content.ReadFromJsonAsync<T>(token) ?? throw new JsonException("Empty response.");
    }

    private void CancelRequest()
    {
        _loadingMore = false;
        if (_request is not { } request) return;
        _request = null;
        request.Cancel();
        _ = WorkerActionAsync("cancel", _requestId);
    }

    private void StopUnfinishedLoad()
    {
        // Emptying the box aborts cold I/O but does not expire a successfully verified open scope.
        if (_manifest is { IsCompletedSuccessfully: false })
        {
            _context?.Cancel();
            _context?.Dispose();
            _context = null;
            _manifest = null;
        }
        _ = WorkerActionAsync("reset", true);
    }

    private void ResetContext(bool keepReadyWorker = false)
    {
        CancelRequest();
        _context?.Cancel();
        _context?.Dispose();
        _context = null;
        _manifest = null;
        _verifiedAt = _retryAfter = default;
        _localFailed = false;
        _status = Status.Hint;
        _articles = [];
        _continuation = null;
        _ = WorkerActionAsync("reset", keepReadyWorker);
    }

    private async Task WorkerActionAsync(string action, object value)
    {
        if (_module is null) return;
        try { await _module.InvokeVoidAsync(action, value); }
        catch (JSException) { /* The worker/document may already be gone. */ }
        catch (ObjectDisposedException) { }
    }

    public async ValueTask DisposeAsync()
    {
        _disposed = true;
        ResetContext();
        if (_hub is not null)
        {
            _hub.RefreshRequired -= Invalidate;
            _hub.Reconnected -= Invalidate;
            _hub.ConnectionLost -= Invalidate;
            _hub.VisibleSpaces -= VisibleChanged;
        }
        if (_auth is not null) _auth.AuthenticationStateChanged -= ReaderChanged;
        Site.Changed -= Invalidate;
        if (_self is null) return;
        try
        {
            await JS.InvokeVoidAsync("appUi.forgetSearchDialog");
            if (_moduleLoad is not null) await (await _moduleLoad).DisposeAsync();
        }
        catch (JSException) { }
        finally { _self.Dispose(); }
    }
}
