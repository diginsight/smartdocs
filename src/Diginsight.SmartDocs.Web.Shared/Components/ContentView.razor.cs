using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Diginsight.SmartDocs.Web.Shared.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

namespace Diginsight.SmartDocs.Web.Shared.Components;

public partial class ContentView
{
    [Parameter] public string? Path { get; set; }

    [PersistentState] public string? PersistedPageRoute { get; set; }
    [PersistentState] public RenderedPage? PersistedPage { get; set; }

    private RenderedPage? _page;
    private bool _loading = true;
    private int _load;
    private IReadOnlyList<Crumb> _trail = Array.Empty<Crumb>();
    private NavLeaf? _prev;
    private NavLeaf? _next;
    private IReadOnlyList<NavChild>? _sectionChildren;

    // The normalized route of the article on screen, which may be a saved copy still being checked.
    private string? _displayedRoute;

    // Browser selection ownership also applies to blocking loads. Only previews use the LRU.
    private ArticlePreviewController? _previews;
    private ArticlePreviewCache? _changes;
    private string? _displayedETag;
    private bool _arrival;

    // The saved copy on screen and its pending update check, or null for a confirmed page.
    private ArticleSelection? _selection;
    private bool _checking;
    private bool _checkFailed;

    // True at the site root when no space claims it: the root then shows the generated space index.
    private bool _isSpaceIndex;

    protected override void OnInitialized()
    {
        if (Services.GetService<IArticleFetcher>() is { } fetcher)
        {
            _changes = Services.GetRequiredService<ArticlePreviewCache>();
            _changes.SourceChanged += OnSourceChanged;
            _previews = new ArticlePreviewController(fetcher, Site.ArticlePreviewEnabled ? _changes : null);
        }
    }

    protected override Task OnParametersSetAsync() => LoadArticleAsync();

    private async Task LoadArticleAsync()
    {
        if (_displayedRoute is not null) Position("articleLeaving");
        int load = ++_load;
        _previews?.Cancel();
        _selection = null;
        _checking = false;
        _checkFailed = false;
        _displayedETag = null;
        _arrival = false;
        _loading = true;
        _prev = _next = null;
        _trail = Array.Empty<Crumb>();
        _sectionChildren = null;
        Toc.SetEntries(Array.Empty<TocEntry>());

        _isSpaceIndex = Norm(Path).Length == 0 && Site.ServesIndexAtRoot;
        if (_isSpaceIndex)
        {
            _page = null;
            _displayedRoute = null;
            _loading = false;
            Article.Clear();
            return;
        }

        string requestedRoute = Norm(Path);
        if (string.Equals(PersistedPageRoute, requestedRoute, StringComparison.OrdinalIgnoreCase))
        {
            _page = PersistedPage;
        }
        else if (string.Equals(Bootstrap.PageRoute, requestedRoute, StringComparison.OrdinalIgnoreCase))
        {
            _page = Bootstrap.Page;
        }
        else if (_previews is { } previews)
        {
            ArticleSelection selection = previews.Select(Path);
            if (selection.SavedPage is { } saved)
            {
                _page = saved;
                _selection = selection;
                _displayedETag = selection.SavedETag;
            }
            else
            {
                ArticleFetchResult result;
                try
                {
                    result = await previews.LoadAsync(selection);
                }
                catch (OperationCanceledException) when (selection.Token.IsCancellationRequested)
                {
                    return; // superseded by a newer selection
                }

                if (load != _load) return;
                if (result.Status == ArticleFetchStatus.HostEntry)
                {
                    // A full document request uses the host's branded entry page and real HTTP status.
                    Navigation.NavigateTo(Navigation.Uri, forceLoad: true);
                    return;
                }

                _page = result.Status == ArticleFetchStatus.Page ? result.Page : null;
                _displayedETag = result.ETag;
            }
        }
        else
        {
            var page = await Loader.LoadAsync(Path);
            if (load != _load) return;
            _page = page;
        }

        // Only a page the server has just confirmed may answer a later visit to the same route
        // without a request. A saved copy clears the slot instead, so it can never be reused unchecked.
        Confirm(_selection is null ? requestedRoute : null, _page);
        _displayedRoute = requestedRoute;
        _arrival = _page is not null;
        _loading = false;
        Toc.SetEntries(_page?.Toc ?? Array.Empty<TocEntry>());
        PublishArticle();

        if (_selection is { } pending)
        {
            // Show the saved copy before anything else is awaited, then check it once the reader has
            // stayed on it for the delay.
            StateHasChanged();
            _ = RunCheckAsync(load, pending, immediate: false);
        }

        // When no markdown content exists, check if this is a section with children
        // and show a section landing page instead of "Not found".
        bool rootLanding = requestedRoute.Length == 0 && Site.UseRootFolderLanding;
        if (_page is null && (!string.IsNullOrEmpty(Path) || rootLanding))
        {
            string prefix = rootLanding ? "" : Path!.Replace('\\', '/').Trim('/') + "/";
            var children = await NavProvider.GetChildrenAsync(prefix);
            if (load != _load) return;
            if (rootLanding)
                _sectionChildren = children.Where(child => child.Route is null || Norm(child.Route).Length != 0).ToArray();
            else if (children.Count > 0)
                _sectionChildren = children;
        }

        // Breadcrumb is built from cheap per-level nav (the active-branch levels are already cached)
        // plus the article title — no dependency on the whole-tree flat index, so first paint (and
        // prerender) is never blocked by a cold index walk.
        var trail = requestedRoute.Length == 0 ? Array.Empty<Crumb>() : await BuildTrailFromRouteAsync(requestedRoute);
        if (load != _load) return;
        _trail = trail;

        // Prev/next only for an article that exists — a route that rendered nothing has no place in
        // the reading order. It loads in the background so it never blocks the article.
        if (_page is not null)
        {
            _ = LoadPrevNextAsync(Path, load);
        }
    }

    // The persisted and bootstrap slots answer a revisit without any request, so they hold only what
    // the server confirmed for the route on screen; null clears them.
    private void Confirm(string? route, RenderedPage? page)
    {
        PersistedPageRoute = route;
        PersistedPage = route is null ? null : page;
        Bootstrap.PageRoute = route;
        Bootstrap.Page = route is null ? null : page;
    }

    // Push current article metadata to the footer status bar.
    private void PublishArticle()
    {
        if (_page is not null && !string.IsNullOrWhiteSpace(_page.Title))
        {
            Article.Set(_page.Title, _page.WordCount);
        }
        else
        {
            Article.Clear();
        }
    }

    private void OnSourceChanged(string path)
    {
        _ = InvokeAsync(async () =>
        {
            if (_changes is null || _isSpaceIndex || !PageLoader.Candidates(Path).Contains(path, StringComparer.OrdinalIgnoreCase))
                return;

            if (_loading || _page is null)
            {
                // Even a late cold response or a persisted empty landing may predate this save.
                Confirm(null, null);
                await LoadArticleAsync();
                StateHasChanged();
                return;
            }

            _checking = _checkFailed = false;
            _selection = _previews!.Refresh(Path, _page, _displayedETag);
            Confirm(null, null);
            StateHasChanged();
            await RunCheckAsync(_load, _selection, immediate: true);
        });
    }

    private async Task RunCheckAsync(int load, ArticleSelection selection, bool immediate)
    {
        try
        {
            ArticleCheckResult result = await _previews!.CheckAsync(selection, immediate,
                Site.ArticlePreviewEnabled && selection.SavedETag is not null ? ShowChecking : null);
            await InvokeAsync(() => ApplyCheckAsync(load, selection, result));
        }
        catch (OperationCanceledException) when (selection.Token.IsCancellationRequested)
        {
            return; // superseded, or the view left
        }
        catch (Exception ex)
        {
            await DispatchExceptionAsync(ex);
        }

        void ShowChecking()
        {
            if (load != _load || !ReferenceEquals(selection, _selection)) return;
            _checking = true;
            StateHasChanged();
        }
    }

    private async Task ApplyCheckAsync(int load, ArticleSelection selection, ArticleCheckResult result)
    {
        if (load != _load || !ReferenceEquals(_selection, selection))
        {
            return; // a newer selection owns the view
        }

        string route = Norm(Path);
        _checking = false;
        switch (result.Outcome)
        {
            case ArticleCheckOutcome.Unchanged:
                _selection = null;
                Confirm(route, _page);
                StateHasChanged();
                return;

            case ArticleCheckOutcome.Changed:
                if (result.Page?.Html != _page?.Html) Position("articleChanging");
                _selection = null;
                _page = result.Page;
                _displayedETag = result.ETag;
                Confirm(route, _page);
                Toc.SetEntries(_page?.Toc ?? Array.Empty<TocEntry>());
                PublishArticle();
                StateHasChanged();

                IReadOnlyList<Crumb> trail = await BuildTrailFromRouteAsync(route);
                if (load != _load) return;
                _trail = trail;
                StateHasChanged();
                _ = LoadPrevNextAsync(Path, load);
                return;

            case ArticleCheckOutcome.NoContent:
                Position("articleWithdrawn");
                _selection = null;
                _page = null;
                _displayedETag = null;
                _prev = _next = null;
                Confirm(route, null);
                Toc.SetEntries(Array.Empty<TocEntry>());
                PublishArticle();
                StateHasChanged();
                bool rootLanding = route.Length == 0 && Site.UseRootFolderLanding;
                if (!string.IsNullOrEmpty(Path) || rootLanding)
                {
                    var children = await NavProvider.GetChildrenAsync(rootLanding ? "" : Path!.Replace('\\', '/').Trim('/') + "/");
                    if (load != _load) return;
                    _sectionChildren = rootLanding
                        ? children.Where(child => child.Route is null || Norm(child.Route).Length != 0).ToArray()
                        : children.Count > 0 ? children : null;
                }

                StateHasChanged();
                return;

            case ArticleCheckOutcome.HostEntry:
                Position("articleWithdrawn");
                _selection = null;
                _page = null;
                Confirm(null, null);
                Toc.SetEntries(Array.Empty<TocEntry>());
                PublishArticle();
                StateHasChanged();
                Navigation.NavigateTo(Navigation.Uri, forceLoad: true);
                return;

            default:
                // The saved copy stays on screen, labeled, until a retry or a new selection.
                _checkFailed = true;
                StateHasChanged();
                return;
        }
    }

    private void RetryCheck()
    {
        if (_selection is not { } selection || !_checkFailed)
        {
            return;
        }

        _checkFailed = false;
        _ = RunCheckAsync(_load, selection, immediate: true);
    }

    // WASM interop is synchronous: no other selection can take ownership between capture and commit.
    private void Position(string operation)
    {
        if (JS is not IJSInProcessRuntime browser) return;
        try
        {
            browser.InvokeVoid("appUi." + operation);
        }
        catch (JSException ex)
        {
            Services.GetRequiredService<ILogger<ContentView>>().LogWarning(ex, "Article positioning failed: {Operation}", operation);
        }
    }

    // Enhance newly rendered articles, including saved copies replaced after revalidation.
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (_loading || _page is null)
        {
            return;
        }

        if (_arrival)
        {
            _arrival = false;
            Position("articleArrived");
        }
        try
        {
            await JS.InvokeVoidAsync("appUi.renderArticle");
        }
        catch (JSException ex)
        {
            Services.GetRequiredService<ILogger<ContentView>>().LogWarning(ex, "Could not enhance article");
        }
    }

    // Prev/next follow the menu's reading order — depth-first over the levels, the order the flat
    // index used to list — but are computed from levels instead of the whole-tree index: the levels
    // of the active branch, already loaded for the breadcrumb and the sidebar, plus, at a folder's
    // edge, the neighbouring section's levels. The walk stays inside the reader's space.
    private async Task LoadPrevNextAsync(string? forPath, int load)
    {
        try
        {
            (NavLeaf? prev, NavLeaf? next) = await FindNeighboursAsync(Norm(forPath));
            if (load != _load || _page is null)
            {
                return; // navigated away while the neighbours were loading
            }

            _prev = prev;
            _next = next;

            await InvokeAsync(StateHasChanged);
        }
        catch
        {
            // Background prev/next is best-effort; never surface a fault (e.g. disposed mid-navigation).
        }
    }

    private const int MaxTreeDepth = 32;

    private async Task<(NavLeaf? Prev, NavLeaf? Next)> FindNeighboursAsync(string route)
    {
        if (route.Length == 0)
        {
            return (null, null);
        }

        // Locate the article: from the space's top level down the branch that contains it, keeping the
        // level and position at each depth.
        var branch = new List<(IReadOnlyList<NavChild> Level, int Index)>();
        string prefix = ScopePrefix(route);
        for (int depth = 0; depth < MaxTreeDepth; depth++)
        {
            IReadOnlyList<NavChild> level = await LevelAsync(prefix);
            int leaf = IndexOf(level, n => IsLeaf(n) && Norm(n.Route) == route);
            if (leaf >= 0)
            {
                branch.Add((level, leaf));
                return (await StepAsync(branch, -1), await StepAsync(branch, +1));
            }

            int section = IndexOf(level, n => n.IsSection && n.Prefix is { Length: > 0 } p && IsAncestorOrSelf(Norm(p), route));
            if (section < 0)
            {
                return (null, null); // not in the menu (hidden, or a section's own landing page)
            }

            branch.Add((level, section));
            prefix = level[section].Prefix!;
        }

        return (null, null);
    }

    // The nearest article before (direction -1) or after (+1) the located one: siblings first, then
    // the ancestors' siblings, descending into any section found on the way.
    private async Task<NavLeaf?> StepAsync(List<(IReadOnlyList<NavChild> Level, int Index)> branch, int direction)
    {
        for (int frame = branch.Count - 1; frame >= 0; frame--)
        {
            (IReadOnlyList<NavChild> level, int index) = branch[frame];
            for (int i = index + direction; i >= 0 && i < level.Count; i += direction)
            {
                if (await EdgeLeafAsync(level[i], direction, 0) is { } found)
                {
                    return found;
                }
            }
        }

        return null;
    }

    // The first (+1) or last (-1) article under a node, in reading order.
    private async Task<NavLeaf?> EdgeLeafAsync(NavChild node, int direction, int depth)
    {
        if (IsLeaf(node))
        {
            return new NavLeaf(node.Text, node.Route!, string.Empty, node.Date, node.Author);
        }

        if (!node.IsSection || node.Prefix is not { Length: > 0 } prefix || depth >= MaxTreeDepth)
        {
            return null;
        }

        IReadOnlyList<NavChild> level = await NavProvider.GetChildrenAsync(prefix);
        for (int i = direction > 0 ? 0 : level.Count - 1; i >= 0 && i < level.Count; i += direction)
        {
            if (await EdgeLeafAsync(level[i], direction, depth + 1) is { } found)
            {
                return found;
            }
        }

        return null;
    }

    // A level as the reading order sees it. At the site root a root-mounted space shares its level
    // with the other spaces' mount points, which belong to the space switcher, not to this space.
    private async Task<IReadOnlyList<NavChild>> LevelAsync(string prefix)
    {
        IReadOnlyList<NavChild> level = await NavProvider.GetChildrenAsync(prefix);
        return prefix.Length == 0
            ? level.Where(n => !(n.IsSection && Site.IsMountSegment(n.Prefix))).ToList()
            : level;
    }

    // An entry the reading order visits: an article, or a folder collapsed into a single link.
    private static bool IsLeaf(NavChild n) => !n.IsSection && !string.IsNullOrEmpty(n.Route);

    private static bool IsAncestorOrSelf(string ancestor, string route) =>
        route == ancestor || route.StartsWith(ancestor + "/", StringComparison.Ordinal);

    private static int IndexOf(IReadOnlyList<NavChild> level, Func<NavChild, bool> match)
    {
        for (int i = 0; i < level.Count; i++)
        {
            if (match(level[i]))
            {
                return i;
            }
        }

        return -1;
    }

    // Builds a breadcrumb from a route's ancestor levels. Each level is cheap and cached, so this
    // works for section pages the flat index does not enumerate as leaves.
    private async Task<IReadOnlyList<Crumb>> BuildTrailFromRouteAsync(string route)
    {
        string[] segs = route.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var crumbs = new List<Crumb>();
        string parent = string.Empty;
        for (int i = 0; i < segs.Length; i++)
        {
            string prefix = parent.Length == 0 ? segs[i] : parent + "/" + segs[i];
            IReadOnlyList<NavChild> level = await NavProvider.GetChildrenAsync(parent);
            NavChild? node = null;
            foreach (NavChild n in level)
            {
                if (Norm(n.Prefix) == prefix || Norm(n.Route) == prefix)
                {
                    node = n;
                    break;
                }
            }

            bool last = i == segs.Length - 1;
            string text = node?.Text ?? _page?.Title ?? segs[i].Replace('-', ' ').Replace('_', ' ');
            string? crumbRoute = !last && node?.Route is { Length: > 0 } r ? "/" + r.TrimStart('/') : null;
            crumbs.Add(new Crumb(text, crumbRoute));
            parent = prefix;
        }

        return crumbs;
    }

    private static string Norm(string? route) =>
        (route ?? string.Empty).Replace('\\', '/').Trim('/').ToLowerInvariant();

    // Nav prefix of the space owning a route: a prefixed space's route-base segment, as configured,
    // or empty for the root-mounted space.
    private string ScopePrefix(string? route) =>
        Site.ResolveSpace(route) is { IsRootMounted: false } space ? space.Segment : string.Empty;

    /// <summary>Derive a human-readable title from the current path for section landing pages.</summary>
    private string SectionTitle()
    {
        string path = (Path ?? string.Empty).Replace('\\', '/').Trim('/');
        if (path.Length == 0 && Site.UseRootFolderLanding)
            return Site.Title;

        // A space's own landing, when its content has no index page: the space title.
        if (Site.ResolveSpace(path) is { IsRootMounted: false } space &&
            string.Equals(space.Segment, path, StringComparison.OrdinalIgnoreCase))
        {
            return space.Title;
        }

        string lastSeg = path.Contains('/') ? path[(path.LastIndexOf('/') + 1)..] : path;
        // Strip numeric prefix (e.g. "02.01-azure" → "azure") and title-case
        int dash = lastSeg.IndexOf('-');
        string raw = dash >= 0 ? lastSeg[(dash + 1)..] : lastSeg;
        return System.Globalization.CultureInfo.CurrentCulture.TextInfo
            .ToTitleCase(raw.Replace('-', ' ').Replace('_', ' '));
    }

    public void Dispose()
    {
        ++_load;
        if (_changes is not null)
        {
            _changes.SourceChanged -= OnSourceChanged;
            _changes = null;
            Position("articleLeaving");
        }
        _previews?.Dispose();
        Toc.SetEntries(Array.Empty<TocEntry>());
    }
}
