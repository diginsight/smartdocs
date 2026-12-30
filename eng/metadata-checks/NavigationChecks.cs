using System.Text.Json;
using Diginsight.SmartDocs.Web.Client;
using Diginsight.SmartDocs.Web.Client.Layout;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Components;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.JSInterop;

internal static class NavigationChecks
{
    public static async Task RunAsync(Action<bool, string> assert)
    {
        var bootstrap = new NavigationBootstrapState();
        var site = new SiteShellState();
        site.Apply(new SiteShellOptions
        {
            Spaces = [new SpaceShellInfo { Id = "gateway", RouteBase = "/gateway", Title = "Gateway" }],
        });
        NavChild article = new("Introduction", "gateway/intro", null, null, false, false);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(bootstrap);
        services.AddSingleton(site);
        services.AddSingleton<SidebarState>();
        services.AddSingleton<NavStats>();
        services.AddSingleton<ArticleState>();
        services.AddSingleton<TocState>();
        services.AddSingleton<ThemeState>();
        services.AddSingleton<HttpClient>();
        services.AddSingleton<NavigationManager, TestNavigation>();
        services.AddSingleton<IJSRuntime, NoJavaScript>();
        var navigation = new TestProvider(bootstrap, article);
        services.AddSingleton<INavProvider>(navigation);
        await using ServiceProvider provider = services.BuildServiceProvider();
        await using var renderer = new HtmlRenderer(provider, provider.GetRequiredService<ILoggerFactory>());

        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            var top = await renderer.RenderComponentAsync<TopMenu>();
            assert(top.ToHtmlString().Contains("Gateway"), "top menu includes the space Home link");
            assert(bootstrap.TryGetLevel("gateway", out var raw) && raw.SequenceEqual([article]),
                "top menu does not replace raw bootstrap children with its synthetic Home link");

            var sidebar = await renderer.RenderComponentAsync<DynNav>();
            string html = sidebar.ToHtmlString();
            assert(html.Contains("Gateway") && html.Contains("Introduction"),
                "sidebar adds Home even when the provider level is already bootstrapped");
            assert(bootstrap.TryGetLevel("gateway", out raw) && raw.SequenceEqual([article]),
                "sidebar preserves raw bootstrap children for WASM hydration and count refreshes");
            assert(navigation.ChildrenRequests == 1,
                "components reuse the raw prerender bootstrap instead of repeating provider reads");

            var client = new HttpNavProvider(new HttpClient(), bootstrap);
            var children = await client.GetChildrenAsync("gateway");
            assert(children.SequenceEqual([article]),
                "hydrated provider does not acquire a synthetic Home that would be added twice on refresh");

            var layout = await renderer.RenderComponentAsync<MainLayout>();
            assert(layout.ToHtmlString().Contains("Light themes") && layout.ToHtmlString().Contains("theme-btn"),
                "existing sites retain both theme controls by default");
            foreach (bool picker in new[] { false, true })
            foreach (bool toggle in new[] { false, true })
            {
                var options = SiteShellOptions.From(new SiteOptions
                {
                    Branding = new() { ThemesSelectionEnabled = picker, ThemesSwitchEnabled = toggle },
                    Spaces = [new() { Id = "gateway", RouteBase = "/gateway", BodyColor = "#eef", BodyColorDark = "#123" }],
                });
                string json = JsonSerializer.Serialize(options, JsonSerializerOptions.Web);
                site.Apply(JsonSerializer.Deserialize<SiteShellOptions>(json, JsonSerializerOptions.Web)!);
                html = layout.ToHtmlString();
                assert(html.Contains(">License</a>") && html.Contains("Light themes") == picker &&
                    html.Contains("Dark themes") == picker && html.Contains("theme-swatch") == picker &&
                    html.Contains("Reset theme") == picker && html.Contains("fixed-theme") == !picker &&
                    html.Contains("theme-btn") == toggle,
                    $"the browser shell renders independent theme controls (picker: {picker}, switch: {toggle})");
            }

            string index = (await renderer.RenderComponentAsync<SpaceIndex>()).ToHtmlString();
            foreach (string surface in new[] { html, index })
                assert(surface.Contains("--space-body: #eef") && surface.Contains("--space-body-dark: #123"),
                    "the layout and index tile show both configured body colours even without an accent");
            site.Spaces[0].BodyColor = site.Spaces[0].BodyColorDark = "";
            site.Spaces[0].AccentColor = "#abc";
            index = (await renderer.RenderComponentAsync<SpaceIndex>()).ToHtmlString();
            assert(index.Contains("--space-accent: #abc") && !index.Contains("--space-body"),
                "an accent alone supplies no body colour");
        });

        var theme = new ThemeState();
        theme.ApplyPreference("minty", "nord", selectionEnabled: false);
        assert(theme.ThemeId == theme.DefaultDark, "fixed palettes restore only the saved mode");
        theme.Toggle();
        assert(theme.ThemeId == "minty", "switching back restores the configured light palette");
        theme.ApplyPreference("nord", "darkly", selectionEnabled: false);
        assert(theme.ThemeId == "nord", "a saved dark palette cannot replace a fixed dark default");
        theme.ApplyPreference("minty", "nord");
        assert(theme.ThemeId == "nord", "selectable palettes still restore the reader's exact choice");

        await ArticlePreviewChecks.RunAsync(assert);
    }

    private sealed class TestProvider(NavigationBootstrapState bootstrap, NavChild article) : INavProvider
    {
        public int ChildrenRequests { get; private set; }

        public Task<IReadOnlyList<NavChild>> GetChildrenAsync(string prefix, CancellationToken ct = default)
        {
            ChildrenRequests++;
            NavChild[] level = [article];
            bootstrap.SetLevel(prefix, level);
            return Task.FromResult<IReadOnlyList<NavChild>>(level);
        }

        public Task<FolderRecord?> GetFolderAsync(string prefix, CancellationToken ct = default) =>
            Task.FromResult<FolderRecord?>(null);

        public Task<FolderArticleStats?> GetTotalAsync(CancellationToken ct = default) =>
            Task.FromResult<FolderArticleStats?>(null);

        public Task<IReadOnlyList<NavLeaf>> GetIndexAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<NavLeaf>>(Array.Empty<NavLeaf>());
    }

    private sealed class TestNavigation : NavigationManager
    {
        public TestNavigation() => Initialize("https://docs.example/", "https://docs.example/gateway/intro");
    }

    private sealed class NoJavaScript : IJSRuntime
    {
        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            throw new InvalidOperationException("Static navigation rendering must not invoke JavaScript.");

        public ValueTask<TValue> InvokeAsync<TValue>(
            string identifier, CancellationToken cancellationToken, object?[]? args) =>
            InvokeAsync<TValue>(identifier, args);
    }
}
