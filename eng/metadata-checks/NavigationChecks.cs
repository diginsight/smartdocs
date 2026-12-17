using Diginsight.SmartDocs.Web.Client;
using Diginsight.SmartDocs.Web.Client.Layout;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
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
        });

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
