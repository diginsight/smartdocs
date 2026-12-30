using Diginsight;
using Diginsight.AspNetCore;
using Diginsight.Components;
using Diginsight.Components.Configuration;
using Diginsight.Diagnostics;
using Diginsight.SmartCache;
using Diginsight.SmartCache.Externalization.Http;
using Diginsight.SmartCache.Externalization.Redis;
using Diginsight.SmartCache.Externalization.ServiceBus;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.Components;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Desktop;
using Diginsight.SmartDocs.Web.Endpoints;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Navigation;
using Diginsight.SmartDocs.Web.Rendering;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Diginsight.SmartDocs.Web.Shared.Services;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Diginsight.SmartDocs.Web.Sites;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Components.Web;
using Diginsight.Diagnostics.AspNetCore;
using OpenTelemetry.Trace;

namespace Diginsight.SmartDocs.Web;

public class Program
{
    private static readonly string SmartCacheServiceBusSubscriptionName = Guid.NewGuid().ToString("N");

    public static int Main(string[] args)
    {
        if (args is not [DesktopViewer.Switch, ..])
        {
            Run(args, null);
            return 0;
        }

        try
        {
            Run([], DesktopViewer.FromArgs(args));
            return 0;
        }
        catch (Exception ex) when (DesktopViewer.IsLaunchError(ex))
        {
            DesktopViewer.ShowError(ex);
            return 1;
        }
    }

    private static void Run(string[] args, DesktopViewer? desktop)
    {
        // Diginsight early logging (console + log4net to %USERPROFILE%\LogFiles\Diginsight\Diginsight.SmartDocs.Web.<date>.log).
        using var observabilityManager = new ObservabilityManager();
        LoggerFactoryStaticAccessor.LoggerFactory = observabilityManager.LoggerFactory;
        ILogger logger = observabilityManager.LoggerFactory.CreateLogger(typeof(Program));

        WebApplication app;
        using (var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { args }))
        {
            var builder = desktop is null ? WebApplication.CreateBuilder(args) :
                WebApplication.CreateBuilder(new WebApplicationOptions
                {
                    ContentRootPath = AppContext.BaseDirectory,
                    EnvironmentName = Environments.Production
                });

            // Merge external/environment configuration (e.g. the Testmc overlay from the sibling
            // smartdocs.internal repo, selected via AppsettingsEnvironmentName + ExternalConfigurationFolder).
            if (desktop is null)
                builder.Host.ConfigureAppConfiguration2(observabilityManager.LoggerFactory);
            else
                desktop.Configure(builder, observabilityManager.LoggerFactory);

            IServiceCollection services = builder.Services;
            IConfiguration configuration = builder.Configuration;
            IWebHostEnvironment environment = builder.Environment;

            bool documentTelemetryEnabled = configuration.GetValue<bool>("Observability:DocumentRetrievalEnabled");
            if (documentTelemetryEnabled &&
                string.IsNullOrWhiteSpace(configuration["OpenTelemetry:AzureMonitorConnectionString"]) &&
                configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"] is { Length: > 0 } connectionString)
            {
                builder.Configuration.AddInMemoryCollection(
                    [new KeyValuePair<string, string?>("OpenTelemetry:AzureMonitorConnectionString", connectionString)]);
            }

            // Diginsight telemetry integrated with OpenTelemetry (+ log4net file logging).
            services.AddAspNetCoreObservability(configuration, environment, out IOpenTelemetryOptions openTelemetryOptions);
            observabilityManager.AttachTo(services);
            services.AddHttpObservability(openTelemetryOptions);

            if (documentTelemetryEnabled)
            {
                if (!openTelemetryOptions.EnableTraces)
                    throw new InvalidOperationException("Document retrieval telemetry requires OpenTelemetry:EnableTraces.");

                services.AddOpenTelemetry().WithTracing(tracing => tracing
                    .AddSource(DocumentTelemetry.SourceName)
                    .SetHttpHeadersSampler(
                        sp => new ParentBasedSampler(new TraceIdRatioBasedSampler(
                            sp.GetRequiredService<IOptions<OpenTelemetryOptions>>().Value.TracingSamplingRatio)),
                        static (_, fallback) => new DocumentSampler(fallback)));
            }

            services.TryAddSingleton<EarlyLoggingManager>(observabilityManager);
            services.AddHttpContextAccessor();
            services.AddScoped(sp =>
            {
                HttpRequest? request = sp.GetRequiredService<IHttpContextAccessor>().HttpContext?.Request;
                Uri baseAddress = request is null
                    ? new Uri("http://localhost/")
                    : new Uri($"{request.Scheme}://{request.Host}{request.PathBase}/");
                return new HttpClient { BaseAddress = baseAddress };
            });
            services.AddDynamicLogLevel<DefaultDynamicLogLevelInjector>();
            services.AddParallelService(configuration);

            // Razor Components host with interactive WebAssembly components (prerendered by default).
            services.AddScoped(_ => new NavigationBootstrapState
            {
                Desktop = desktop is null ? null : new(desktop.RbacEnabled, desktop.IsSignedIn)
            });
            services.AddRazorComponents()
                .AddInteractiveWebAssemblyComponents()
                .RegisterPersistentService<NavigationBootstrapState>(RenderMode.InteractiveWebAssembly);
            // The prerendered sign-in component reads the request's reader; the browser restores the
            // same state from the bootstrap record NavigationBootstrapMiddleware writes.
            services.AddCascadingAuthenticationState();

            // Dynamic responses worth compressing: navigation JSON and Markdown source. HTML is left
            // out on purpose — a prerendered page carries an antiforgery token next to reflected input,
            // the combination compression side channels exploit. Static web assets are served
            // precompressed by MapStaticAssets and pass through untouched.
            services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;
                options.MimeTypes = ["application/json", "text/markdown", "text/plain", "image/svg+xml"];
            });

            // The site and the spaces it publishes. Bound eagerly rather than through IOptions because
            // the route table and the per-space content sources are built during startup, before any
            // request exists — and because a misconfigured space must stop the host here, loudly,
            // rather than surface later as an empty sidebar.
            services.Configure<SiteOptions>(configuration.GetSection("Site"));
            SiteOptions siteOptions = configuration.GetSection("Site").Get<SiteOptions>()
                ?? throw new InvalidOperationException("Missing 'Site' configuration section.");
            IReadOnlyList<ThemeOption> themes = ThemeCatalog.Resolve(siteOptions.Themes);

            // A space's identity, mount and presentation may come from its root metadata.yml; the
            // deployment always owns where the content is stored. The composed list replaces the bound
            // one everywhere, so the registry, the shell and IOptions<SiteOptions> agree.
            var startupDigests = new Dictionary<SpaceOptions, string>();
            if (desktop is null)
            {
                siteOptions.Spaces = SpaceMetadataComposer.Compose(
                    configuration.GetSection("Site:Spaces"),
                    SpaceMetadataComposer.CreateReader(environment.ContentRootPath, observabilityManager.LoggerFactory),
                    theme => themes.Any(t => t.Id == theme),
                    logger, startupDigests);
                services.PostConfigure<SiteOptions>(options => options.Spaces = siteOptions.Spaces);
            }

            // A site default or session lifetime the host can't enforce stops it here, like a
            // misconfigured space; space floors are checked by SpaceRegistry below.
            siteOptions.Authorization.Validate();
            siteOptions.Prerender.Validate("Site:Prerender");
            siteOptions.Search.Validate();
            bool searchEnabled = siteOptions.Spaces.Any(s => s.Search?.Enabled ?? siteOptions.Search.Enabled);
            if (searchEnabled) services.AddSearch();
            foreach (SpaceOptions space in siteOptions.Spaces)
            {
                space.Prerender?.Validate($"Site:Spaces:{space.Id}:Prerender");
                if ((space.Search?.Enabled ?? siteOptions.Search.Enabled) && space.Source.Equals("FileSystem", StringComparison.OrdinalIgnoreCase)
                    && !space.FileSystem.WatchForChanges && space.Search?.ImmutableFileSystem != true)
                    logger.LogWarning("Search for {SpaceId} is unavailable: configure a content watcher or declare an immutable snapshot", space.Id);
            }

            foreach (SpaceOptions space in siteOptions.Spaces)
            {
                if (!string.IsNullOrWhiteSpace(space.DefaultTheme) && !themes.Any(t => t.Id == space.DefaultTheme))
                {
                    throw new InvalidOperationException(
                        $"Space '{space.Id}' DefaultTheme '{space.DefaultTheme}' is not in the site's theme catalog.");
                }

                void ValidateColor(string key, string value)
                {
                    if (!string.IsNullOrEmpty(value) && !MetadataParser.IsHexColor(value))
                        throw new InvalidOperationException(
                            $"Space '{space.Id}' {key} '{value}' must be a #rgb or #rrggbb colour.");
                }

                ValidateColor(nameof(space.AccentColor), space.AccentColor);
                ValidateColor(nameof(space.AccentColorDark), space.AccentColorDark);
                ValidateColor(nameof(space.HeaderColor), space.HeaderColor);
                ValidateColor(nameof(space.BodyColor), space.BodyColor);
                ValidateColor(nameof(space.BodyColorDark), space.BodyColorDark);
            }

            SignInConfiguration signIn = desktop is null ? SignInConfiguration.From(configuration) : new(false);
            services.AddSingleton(signIn);
            if (desktop is null)
            {
                services.AddSingleton<IReaderRoleSource, PrincipalRoleSource>();
                services.AddRoleProvider(configuration, siteOptions, signIn, logger, out var delegatedScopes);
                services.AddReaderSignIn(configuration, signIn, siteOptions.Authorization, delegatedScopes);
                logger.LogInformation("Reader sign-in is {State}", signIn.Enabled ? "enabled" : "disabled");
            }
            else
            {
                // Unmapped-role warnings contain claim values, which aren't desktop diagnostics.
                builder.Logging.AddFilter(typeof(SpaceVisibilityEvaluator).FullName, LogLevel.Error);
                desktop.AddReader(services, configuration, siteOptions, logger);
            }

            // Populated after the container is built (see BrandingAssetResolver), so the scoped
            // factory below — which only ever runs once a request is being served — reads the
            // resolved value and the prerendered header already carries the mark.
            var brandingAssets = new BrandingAssets();
            services.AddSingleton(brandingAssets);
            services.AddScoped(sp =>
            {
                // Only the spaces this request's reader may see: the prerendered shell, the bootstrap
                // state the browser hydrates from, and the generated space index all follow it.
                SiteShellOptions shell = SiteEndpoints.ForReader(
                    SiteShellOptions.From(siteOptions, brandingAssets.LogoUrl, signIn.Enabled),
                    sp.GetRequiredService<ReaderAccess>().VisibleSpaces);
                sp.GetRequiredService<NavigationBootstrapState>().Site = shell;
                var state = new SiteShellState();
                state.Apply(shell);
                return state;
            });
            services.AddScoped(_ => new ThemeState(themes));
            var spaceRegistry = new SpaceRegistry(siteOptions.Spaces);
            services.AddSingleton(spaceRegistry);
            services.AddSingleton(sp => new DocumentTelemetry(
                spaceRegistry, sp.GetRequiredService<IHttpContextAccessor>(), documentTelemetryEnabled));
            logger.LogInformation(
                "Site '{Title}' publishes {Count} space(s): {Spaces}",
                siteOptions.Title,
                spaceRegistry.All.Count,
                string.Join(", ", spaceRegistry.All.Select(static s => $"{s.Id} @ {(s.IsRootMounted ? "/" : s.NormalizedRouteBase)}")));

            // Physical server-side content source for one space: FileSystem (repo clone) or Blob
            // (storage), selected per space. Returned as the concrete type so the caller keeps both
            // the reader and the lister without a downcast.
            IContentSource CreatePhysicalContentSource(IServiceProvider sp, SpaceOptions space)
            {
                if (string.Equals(space.Source, "FileSystem", StringComparison.OrdinalIgnoreCase))
                {
                    IWebHostEnvironment env = sp.GetRequiredService<IWebHostEnvironment>();
                    string root = Path.GetFullPath(Path.Combine(env.ContentRootPath, space.FileSystem.RootPath));
                    return new FileSystemContentSource(root,
                        sp.GetRequiredService<ILogger<FileSystemContentSource>>(), space.FileSystem.SkipReparsePoints);
                }

                return new BlobContentSource(space.Blob.AccountUri, space.Blob.ContainerName,
                    sp.GetRequiredService<ILogger<BlobContentSource>>()) { StartupSha256 = startupDigests.GetValueOrDefault(space) };
            }

            // SmartCache over the content source (Diginsight convention). Core options bind from
            // Diginsight:SmartCache (MaxAge / AbsoluteExpiration / SlidingExpiration + class-aware
            // overrides like MaxAge@CachedContentSource). Always on; distributed sync is opt-in:
            //   • Diginsight:SmartCache:ServiceBus (ConnectionString + TopicName) → Service Bus companion
            //   • Diginsight:SmartCache:Redis:Configuration → Redis passive backing store
            services.ConfigureClassAware<SmartCacheCoreOptions>(configuration.GetSection("Diginsight:SmartCache"));

            services.AddSingleton(TimeProvider.System);
            SmartCacheBuilder smartCacheBuilder = services
                .AddSmartCache(configuration, environment, observabilityManager.LoggerFactory)
                .AddHttp();

            // The library caps its memory cache at 10,000,000 units of estimated size, which a startup
            // warm-up of raw article headers alone nearly filled. The cap is a deployment decision, so
            // it comes from configuration; without a value the library default stays in force.
            if (configuration.GetValue<long?>("Diginsight:SmartCache:SizeLimit") is > 0 and long sizeLimit)
            {
                smartCacheBuilder.SetSizeLimit(sizeLimit);
            }

            // Distributed cross-instance invalidation via Service Bus is opt-in: only wire the Service
            // Bus companion when it is actually configured. Otherwise AddSmartCache's default
            // (single-instance, in-process) companion is kept — required for the DI container to
            // resolve ICacheCompanion when running standalone (e.g. local dev, no Service Bus).
            IConfigurationSection serviceBusSection = configuration.GetSection("Diginsight:SmartCache:ServiceBus");
            bool serviceBusConfigured =
                !string.IsNullOrEmpty(serviceBusSection[nameof(SmartCacheServiceBusOptions.ConnectionString)])
                && !string.IsNullOrEmpty(serviceBusSection[nameof(SmartCacheServiceBusOptions.TopicName)]);
            if (serviceBusConfigured)
            {
                smartCacheBuilder.SetServiceBusCompanion(
                    static (_, _) => true,
                    sbo =>
                    {
                        serviceBusSection.Bind(sbo);
                        sbo.SubscriptionName = SmartCacheServiceBusSubscriptionName;
                    });
            }

            // Opt-in Redis passive backing store (distributed, multi-instance).
            string? smartCacheRedis = configuration["Diginsight:SmartCache:Redis:Configuration"];
            if (!string.IsNullOrWhiteSpace(smartCacheRedis))
            {
                smartCacheBuilder.AddRedis(o =>
                {
                    o.Configuration = smartCacheRedis;
                    o.KeyPrefix = configuration["Diginsight:SmartCache:Redis:KeyPrefix"] ?? "smartdocs-content:";
                });
            }

            SmartCacheCoordination.Register(services);

            // One physical source per space, joined into a single path namespace by the mounted
            // source (each prefixed space under its route-base segment), with one SmartCache
            // decorator in front of the whole namespace. Every cache key, nav level, metrics cell and
            // invalidation rule is a content path, and a mounted path is unique across spaces — so
            // caching the joined namespace, rather than each space separately, is what keeps two
            // spaces' "index.md" from sharing an entry.
            // How stale an answer may be when no invalidation call arrived. Bound eagerly, like the
            // site options above, because the content sources are built here rather than resolved.
            var freshness = new ContentFreshnessOptions();
            configuration.GetSection("Diginsight:SmartCache:SmartDocs").Bind(freshness);
            services.AddSingleton(freshness);

            services.AddSingleton(sp => new SpaceContentRegistry(
                spaceRegistry.All.Select(space =>
                {
                    IContentSource physical = CreatePhysicalContentSource(sp, space);
                    return new SpaceContentAccess(space, physical, (IContentLister)physical);
                })));
            services.AddSingleton<IMetadataDocumentParser, MetadataParser>();
            services.AddSingleton(sp => new ContentMetadataProvider(
                sp.GetRequiredService<SpaceContentRegistry>(),
                spaceRegistry,
                sp.GetRequiredService<ISmartCache>(),
                sp.GetRequiredService<MetadataInvalidationTracker>(),
                sp.GetRequiredService<IMetadataDocumentParser>(),
                freshness,
                sp.GetRequiredService<ILogger<ContentMetadataProvider>>()));
            services.AddSingleton(sp => new SpaceMountedContentSource(
                spaceRegistry,
                sp.GetRequiredService<SpaceContentRegistry>(),
                sp.GetRequiredService<ILogger<SpaceMountedContentSource>>()));
            // Stored renderings are opt-in: with Site:Prerender off (the default) the policy answers
            // "off" for every key and the read path is the one without them. The write-back queue is
            // only registered when some space can use it.
            services.AddSingleton(new PrerenderPolicy(siteOptions, spaceRegistry));
            if (siteOptions.Spaces.Any(s =>
                (s.Prerender?.Enabled ?? siteOptions.Prerender.Enabled) &&
                (s.Prerender?.WriteBack ?? siteOptions.Prerender.WriteBack)))
            {
                services.AddSingleton<ArtifactWriteBackService>();
                services.AddSingleton<IArtifactWriteBackScheduler>(
                    sp => sp.GetRequiredService<ArtifactWriteBackService>());
                services.AddHostedService(sp => sp.GetRequiredService<ArtifactWriteBackService>());
            }

            if (siteOptions.Rendering.WarmupOnStart)
            {
                services.AddHostedService<RenderingWarmupService>();
            }

            services.AddSingleton(sp =>
            {
                SpaceMountedContentSource mounted = sp.GetRequiredService<SpaceMountedContentSource>();
                return new CachedContentSource(
                    mounted,
                    mounted,
                    sp.GetRequiredService<ISmartCache>(),
                    sp.GetRequiredService<MetadataInvalidationTracker>(),
                    freshness,
                    sp.GetRequiredService<ContentMetadataProvider>(),
                    sp.GetRequiredService<IMarkdownRenderer>(),
                    sp.GetRequiredService<ILogger<CachedContentSource>>(),
                    sp.GetRequiredService<PrerenderPolicy>(),
                    sp.GetService<IArtifactWriteBackScheduler>(),
                    sp.GetRequiredService<DocumentTelemetry>());
            });
            services.AddSingleton<IContentSource>(sp => sp.GetRequiredService<CachedContentSource>());
            services.AddSingleton<IContentLister>(sp => sp.GetRequiredService<CachedContentSource>());

            // Authorization and navigation project the same cached root metadata snapshot.
            services.AddSingleton<AccessFileProvider>();
            // Effective requirements: the site default, a space's floor, and its access file, combined
            // per check so no cache entry ever holds one.
            services.AddSingleton(sp => new AccessRequirementResolver(
                spaceRegistry,
                sp.GetRequiredService<AccessFileProvider>(),
                siteOptions.Authorization,
                sp.GetRequiredService<ILogger<AccessRequirementResolver>>()));
            // One visibility rule for every surface and for the push hub; ReaderAccess holds its
            // verdicts for the current request, evaluated once by the middleware below.
            services.AddSingleton<SpaceVisibilityEvaluator>();
            services.AddSingleton<ReaderCountComposer>();
            services.AddSingleton<ActiveRoleSets>();
            services.AddSingleton(sp => new VisibleMetadataFingerprint(
                sp.GetRequiredService<IContentLister>(),
                sp.GetRequiredService<ContentMetadataProvider>(),
                spaceRegistry,
                siteOptions,
                sp.GetRequiredService<MetadataInvalidationTracker>(),
                freshness,
                TimeProvider.System,
                sp.GetRequiredService<ILogger<VisibleMetadataFingerprint>>(),
                sp.GetRequiredService<BlobRevisionCoordinator>()));
            services.AddScoped<ReaderAccess>();

            services.AddSingleton<IMarkdownRenderer, MarkdigMarkdownRenderer>();
            services.AddSingleton<RenderedPageProvider>();
            // Pages reach readers only through the access check, which depends on the request.
            services.AddScoped<IRenderedPageResolver, AuthorizingRenderedPageResolver>();
            services.AddScoped<PageLoader>();
            services.AddScoped<TocState>();
            services.AddScoped<SidebarState>();
            services.AddScoped<NavStats>();
            services.AddScoped<ArticleState>();
            // Dynamic, spec-compliant menu built on demand from the live content hierarchy. No
            // IMemoryCache is registered here: SmartCache's builder registers its own, and SmartCache
            // itself keeps a private memory cache, so nothing in this application resolves one.
            services.AddSingleton<FolderMetricsIndex>();
            // The inner builder gets a lazy handle on the decorator that wraps it, so the whole-tree
            // walk behind GetIndexAsync reads each level through the cache instead of re-listing the
            // tree. Lazy breaks the cycle: it is never forced in the constructor, only on first walk.
            services.AddSingleton<DynamicNavBuilder>(sp => new DynamicNavBuilder(
                sp.GetRequiredService<IContentLister>(),
                sp.GetRequiredService<FolderMetricsIndex>(),
                sp.GetRequiredService<IParallelService>(),
                new Lazy<INavBuilder>(() => sp.GetRequiredService<CachedDynamicNavBuilder>()),
                sp.GetRequiredService<ILogger<DynamicNavBuilder>>(),
                spaceRegistry,
                siteOptions.AssetFolders,
                configuration.GetValue<bool>("Site:NavigationListingProbeEnabled")));
            services.AddSingleton<CachedDynamicNavBuilder>(sp => new CachedDynamicNavBuilder(
                sp.GetRequiredService<DynamicNavBuilder>(),
                sp.GetRequiredService<ISmartCache>(),
                sp.GetRequiredService<IParallelService>(),
                freshness,
                sp.GetRequiredService<ILogger<CachedDynamicNavBuilder>>()));
            services.AddSingleton<INavBuilder>(sp => sp.GetRequiredService<CachedDynamicNavBuilder>());
            services.AddSingleton(sp => new FolderRecordProvider(
                sp.GetRequiredService<INavBuilder>(),
                sp.GetRequiredService<IContentLister>(),
                sp.GetRequiredService<FolderMetricsIndex>(),
                siteOptions,
                spaceRegistry,
                sp.GetRequiredService<ILogger<FolderRecordProvider>>()));
            services.AddScoped<INavProvider, ServerNavProvider>();

            // Live navigation metadata push: SignalR hub + the publisher that broadcasts folder
            // aggregates on content change and once the startup warm-up has computed the counts.
            services.AddSignalR();
            services.AddSingleton<NavChangePublisher>();
            services.AddHostedService(sp => sp.GetRequiredService<NavChangePublisher>());
            services.AddSingleton<ForegroundRequestGate>();
            services.AddSingleton<NavigationWarmupService>();
            services.AddSingleton<INavigationWarmupQueue>(
                sp => sp.GetRequiredService<NavigationWarmupService>());
            services.AddHostedService(
                sp => sp.GetRequiredService<NavigationWarmupService>());
            services.AddHostedService<RemoteNavigationInvalidationService>();
            // One path for every content change: the publish endpoint (Blob spaces) and the local
            // file watcher (FileSystem spaces with WatchForChanges) both report through it.
            services.AddSingleton<ContentChangeNotifier>();
            services.AddHostedService<FileSystemContentWatcher>();

            builder.UseDiginsightServiceProvider(true);

            app = builder.Build();
            logger.LogDebug("Host built");
            desktop?.Protect(app);

            if (documentTelemetryEnabled &&
                string.IsNullOrWhiteSpace(configuration["OpenTelemetry:AzureMonitorConnectionString"]))
                app.Logger.LogWarning("Document retrieval telemetry is enabled without an Azure Monitor connection string; the Azure dashboard will not receive these observations.");

            if (!app.Environment.IsDevelopment())
            {
                app.UseExceptionHandler("/error", createScopeForErrors: true);
                if (desktop is null)
                {
                    app.UseHsts();
                    app.UseHttpsRedirection();
                }
            }

            app.UseResponseCompression();
            if (searchEnabled) app.UseSearch();

            app.Use(async (context, next) =>
            {
                try
                {
                    await next(context);
                }
                catch (BlobPublicationUnavailableException) when (!context.Response.HasStarted)
                {
                    context.Response.Clear();
                    context.Response.Headers.CacheControl = HttpValidators.NoStorePrivate;
                    context.Response.Headers.RetryAfter = "5";
                    await Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                        title: "Content publication is temporarily unavailable.").ExecuteAsync(context);
                }
            });

            // Capture the principal before any content is served. Full component pages also need the
            // global space list for their shell; point APIs resolve only the scopes they touch.
            if (signIn.Enabled)
            {
                app.UseAuthentication();
            }

            app.Use(static async (context, next) =>
            {
                ReaderAccess reader = context.RequestServices.GetRequiredService<ReaderAccess>();
                await reader.InitializeAsync(context);
                await next(context);
            });

            app.Use(async (context, next) =>
            {
                // The hub tracks its short connection setup, not the lifetime of a transport.
                using IDisposable? request = context.Request.Path.StartsWithSegments(NavHubContract.Route)
                    ? null
                    : app.Services.GetRequiredService<ForegroundRequestGate>().Enter();
                await next(context);
            });

            // A route that names nothing in the content — the browser's /favicon.ico, a mistyped link,
            // or a crawler's misresolved relative link — is answered with a 404 here, before the page
            // router would prerender a "Not found" page for it with status 200.
            app.UsePageRouteGuard();
            app.UseMiddleware<NavigationBootstrapMiddleware>();

            app.UseAntiforgery();

            // Map fingerprinted static assets (app.css + the WASM _framework payload). Must run before
            // AddInteractiveWebAssemblyRenderMode so the client bootstrap (blazor.web.js) is served.
            app.MapStaticAssets();

            // Content passthrough + dynamic navigation APIs (see the *Endpoints classes).
            app.MapContentEndpoints();
            app.MapNavEndpoints();
            if (searchEnabled) app.MapSearch();
            app.MapSiteEndpoints();
            app.MapAuthEndpoints(signIn);
            app.MapTestContentEndpoints(app.Configuration);
            app.MapHub<NavHub>(NavHubContract.Route, options =>
            {
                // A connection outlives the request that opened it, so it must end with the session that
                // authorized it, or a reader whose session expired would keep receiving pushes.
                options.CloseOnAuthenticationExpiration = true;
            });

            app.MapRazorComponents<App>()
                .AddInteractiveWebAssemblyRenderMode()
                .AddAdditionalAssemblies(typeof(Diginsight.SmartDocs.Web.Client.Marker).Assembly);
        }

        // Drain results must reach the hub before any content write can happen.
        app.Services.GetRequiredService<NavChangePublisher>().Wire();

        // Locate the publisher's mark before the first request, so the prerendered header already
        // carries it. One read of one asset; a space that cannot answer is skipped with a warning.
        BrandingAssetResolver.Resolve(app.Services, logger);

        if (desktop is null)
            app.Run();
        else
            desktop.RunAsync(app).GetAwaiter().GetResult();
    }
}
