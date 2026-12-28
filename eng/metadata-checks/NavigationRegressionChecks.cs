using System.Collections.Concurrent;
using System.Security.Claims;
using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Diginsight.Components;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.Client;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Navigation;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using static MetadataRegressionChecks;

internal static class NavigationRegressionChecks
{
    public static async Task RunAsync()
    {
        var space = new SpaceOptions
        {
            Id = "product-a", RouteBase = "/product-a", Title = "Product A Handbook", Source = "FileSystem",
        };
        var site = new SiteOptions { Title = "Documentation site", Spaces = [space] };
        var spaces = new SpaceRegistry(site.Spaces);
        var nav = new Navigation();
        using var services = new ServiceCollection().BuildServiceProvider();
        using var metrics = new FolderMetricsIndex(services, spaces, NullLogger<FolderMetricsIndex>.Instance);
        var folders = new FolderRecordProvider(nav, new Content(), metrics, site, spaces,
            NullLogger<FolderRecordProvider>.Instance);

        FolderRecord mount = await folders.GetAsync("/PRODUCT-A/");
        Assert(mount.Label == space.Title && mount.Route == "product-a" &&
            mount.Icon == "journal-bookmark" && mount.Classification == "section" && mount.HasChildren,
            "A mount record must retain configured identity even when its parent node is unavailable.");

        nav.Children =
        [
            new NavChild("Documentation", "old-route", "product-a", "book", true, false)
            {
                SourceFolder = "product-a",
            },
        ];
        FolderRecord refreshed = await folders.GetAsync("product-a");
        Assert(refreshed.Label == mount.Label && refreshed.Route == mount.Route && refreshed.Icon == mount.Icon,
            "A stale parent navigation node must not replace a mount's configured identity.");

        nav.Children = [];
        FolderRecord chapter = await folders.GetAsync("product-a/chapter");
        Assert(chapter.Label == "Documentation" && chapter.Icon == "book",
            "Ordinary folders must still use authored metadata.");
        Assert(folders.Unknown("product-a").Label != space.Title &&
            folders.Unknown("product-a").Route is null,
            "The inaccessible-folder projection must not disclose the configured mount identity.");
        Assert((await folders.GetAsync("")).Label == site.Title,
            "The site root must keep its own identity.");

        var bootstrap = new NavigationBootstrapState();
        bootstrap.SetLevel("", [new NavChild(space.Title, "product-a", "product-a",
            "journal-bookmark", true, true)]);
        bootstrap.SetLevel("product-a", []);
        bootstrap.SetFolderRecords([mount]);
        using var http = new HttpClient(new NoRequests());
        var client = new HttpNavProvider(http, bootstrap);
        Assert((await client.GetChildrenAsync(""))[0].Text == space.Title,
            "The initial client level must show the configured title.");
        await client.GetChildrenAsync("product-a");
        client.ApplyFolderRecords([refreshed with { ArticleCount = 42, Coverage = Coverage.Complete }]);
        NavChild homeMount = (await client.GetChildrenAsync(""))[0];
        Assert(homeMount.Text == space.Title && homeMount.Icon == mount.Icon && homeMount.ArticleCount == 42,
            "Returning Home after a folder-record push must preserve identity while updating counts.");

        await CheckSpaceCountsAsync();
        await CheckColdConnectionAsync();
        await CheckVisibleLevelAsync();
        await CheckStorageLookaheadAsync();
        await CheckDisabledWarmupAsync();
        Console.WriteLine("PASS: navigation identity, cold hub delivery, refresh races, visible levels, and disabled warmup.");
    }

    private static async Task CheckDisabledWarmupAsync()
    {
        IConfiguration configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Site:NavigationWarmupEnabled"] = "false",
            ["Site:NavigationPrefetch"] = "true",
        }).Build();
        var space = new SpaceOptions { Id = "docs", RouteBase = "/docs", Source = "FileSystem" };
        var spaces = new SpaceRegistry([space]);
        var site = new SiteOptions { Spaces = [space] };
        var nav = new Navigation();
        var registrations = new ServiceCollection();
        registrations.AddLogging();
        registrations.AddParallelService(configuration);
        registrations.AddSingleton<INavBuilder>(nav);
        using var services = registrations.BuildServiceProvider();
        using var metrics = new FolderMetricsIndex(services, spaces, NullLogger<FolderMetricsIndex>.Instance, configuration);
        var source = new BlockingContent();
        var registry = new SpaceContentRegistry([new(space, source, source)]);
        var cache = new MetadataProviderChecks.Cache();
        var invalidations = new MetadataInvalidationTracker();
        var freshness = new ContentFreshnessOptions();
        var metadata = new ContentMetadataProvider(registry, spaces, cache, invalidations, new MetadataParser(),
            freshness, NullLogger<ContentMetadataProvider>.Instance);
        var requirements = new AccessRequirementResolver(spaces,
            new AccessFileProvider(registry, metadata, NullLogger<AccessFileProvider>.Instance),
            site.Authorization, NullLogger<AccessRequirementResolver>.Instance);
        var evaluator = new SpaceVisibilityEvaluator(spaces, requirements, NullLogger<SpaceVisibilityEvaluator>.Instance);
        var records = new FolderRecordProvider(nav, source, metrics, site, spaces, NullLogger<FolderRecordProvider>.Instance);
        var fingerprints = new VisibleMetadataFingerprint(source, metadata, spaces, site, invalidations, freshness,
            TimeProvider.System, NullLogger<VisibleMetadataFingerprint>.Instance);
        var active = new ActiveRoleSets();
        var groups = new TestHub();
        var foreground = new ForegroundRequestGate();
        using var publisher = new NavChangePublisher(metrics, nav, records, groups, active, evaluator, requirements,
            new ReaderCountComposer(metrics, spaces), spaces, fingerprints, foreground, NullLogger<NavChangePublisher>.Instance);
        var cachedNav = new CachedDynamicNavBuilder(nav, cache, services.GetRequiredService<IParallelService>(),
            freshness, NullLogger<CachedDynamicNavBuilder>.Instance);
        using var warmup = new NavigationWarmupService(cachedNav, metrics, publisher, foreground, configuration,
            new StartedLifetime(), TimeProvider.System, NullLogger<NavigationWarmupService>.Instance);
        var notifier = new ContentChangeNotifier(cachedNav, publisher, warmup, NullLogger<ContentChangeNotifier>.Instance);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await publisher.StartAsync(deadline.Token);
        await warmup.StartAsync(deadline.Token);
        try
        {
            warmup.SuggestChildren([new NavChild("Docs", "docs", "docs", null, true, true)]);
            warmup.SuggestChangedParent("docs/article.md");
            await warmup.ExecuteTask!.WaitAsync(deadline.Token);
            await publisher.ExecuteTask!.WaitAsync(deadline.Token);
            RoleSet anonymous = RoleSet.FromPrincipal(new ClaimsPrincipal());
            active.Add("lean", anonymous);
            var inbox = new Inbox();
            await publisher.SendCurrentCountsAsync(inbox, anonymous, deadline.Token);
            Assert(inbox.Visibility?.SequenceEqual(["docs"]) == true,
                "Lean mode must still authorize and deliver visible spaces.");

            await cachedNav.GetChildrenAsync("docs", deadline.Token);
            await cachedNav.GetChildrenAsync("docs", deadline.Token);
            Assert(nav.Reads == 1, "Lean mode must still cache requested navigation levels.");
            int pushes = groups.Pushes;
            await notifier.NotifyAsync(["docs/article.md.tmp", "docs/article.md"]);
            await cachedNav.GetChildrenAsync("docs", deadline.Token);
            Assert(nav.Reads == 2 && groups.Pushes == pushes && groups.Articles.SequenceEqual(["docs/article.md"]),
                "An atomic Markdown save must evict the cache and refresh readers once without a document reload or eager rebuild.");
            pushes = groups.Pushes;
            await notifier.NotifyAsync(null);
            Assert(groups.Pushes == pushes + 1, "Whole-site invalidation must still notify visible readers.");

            source.Policy = "schema: smartdocs-metadata/v1\naccess: {requires: [authenticated]}";
            metadata.Invalidate(["docs/metadata.yml"]);
            pushes = groups.Pushes;
            await notifier.NotifyAsync(["docs/metadata.yml"]);
            var revoked = new Inbox();
            await publisher.SendCurrentCountsAsync(revoked, anonymous, deadline.Token);
            Assert(groups.Pushes == pushes + 1 && revoked.Visibility is { Length: 0 },
                "Lean mode must preserve access revocation and its reader refresh.");

            string snapshot = Path.GetTempFileName();
            try
            {
                await File.WriteAllTextAsync(snapshot, $$$"""
                    {"$format":2,"cells":{"":{"Count":3,"Coverage":{{{(int)Coverage.Complete}}}}},
                    "rootOwn":{"Count":3,"Coverage":{{{(int)Coverage.Complete}}}}}
                    """, deadline.Token);
                Assert(await metrics.LoadSnapshotAsync(snapshot, deadline.Token) == 1,
                    "The fixture must seed a previously computed count.");
                metrics.Invalidate("docs");
                Assert(metrics.TryGet("") is null && metrics.TryGetRootOwn() is null && metrics.Dump().Count == 0,
                    "Lean invalidation must discard stale metrics, not leave old complete counts or dirty rebuilds.");
                await metrics.LoadSnapshotAsync(snapshot, deadline.Token);
                metrics.InvalidateAll();
                metrics.ScheduleDrain();
                await Task.Delay(TimeSpan.FromMilliseconds(650), deadline.Token);
                Assert(metrics.Dump().Count == 0 && nav.Reads == 2 && !source.Started.Task.IsCompleted,
                    "Disabled warmup must not prefetch, fold metrics, rediscover, or crawl metadata after connection or invalidation.");
            }
            finally
            {
                File.Delete(snapshot);
            }
        }
        finally
        {
            source.Release.TrySetResult();
            await warmup.StopAsync(CancellationToken.None);
            await publisher.StopAsync(CancellationToken.None);
        }
    }

    private sealed class StartedLifetime : IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted => new(canceled: true);
        public CancellationToken ApplicationStopping => CancellationToken.None;
        public CancellationToken ApplicationStopped => CancellationToken.None;
        public void StopApplication() { }
    }

    private static async Task CheckSpaceCountsAsync()
    {
        var root = new SpaceOptions { Id = "root", RouteBase = "/", Source = "FileSystem", Access = "authenticated" };
        var mounted = new SpaceOptions { Id = "docs", RouteBase = "/docs", Source = "FileSystem" };
        var site = new SiteOptions { Spaces = [root, mounted] };
        var spaces = new SpaceRegistry(site.Spaces);
        var source = new BlockingContent();
        var registry = new SpaceContentRegistry([new(root, source, source), new(mounted, source, source)]);
        var metadata = new ContentMetadataProvider(registry, spaces, new MetadataProviderChecks.Cache(),
            new MetadataInvalidationTracker(), new MetadataParser(), new ContentFreshnessOptions(),
            NullLogger<ContentMetadataProvider>.Instance);
        var requirements = new AccessRequirementResolver(spaces,
            new AccessFileProvider(registry, metadata, NullLogger<AccessFileProvider>.Instance),
            site.Authorization, NullLogger<AccessRequirementResolver>.Instance);
        var evaluator = new SpaceVisibilityEvaluator(spaces, requirements, NullLogger<SpaceVisibilityEvaluator>.Instance);
        using var services = new ServiceCollection().BuildServiceProvider();
        using var metrics = new FolderMetricsIndex(services, spaces, NullLogger<FolderMetricsIndex>.Instance);
        var nav = new Navigation();
        var folders = new FolderRecordProvider(nav, new Content(), metrics, site, spaces, NullLogger<FolderRecordProvider>.Instance);
        var counts = new ReaderCountComposer(metrics, spaces);
        string snapshot = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(snapshot, $$$"""
                {"$format":2,"cells":{"":{"Count":10,"Coverage":{{{(int)Coverage.Complete}}}},
                "docs":{"Count":7,"Coverage":{{{(int)Coverage.Complete}}}}},
                "rootOwn":{"Count":3,"Coverage":{{{(int)Coverage.Complete}}}}}
                """);
            Assert(await metrics.LoadSnapshotAsync(snapshot) == 2, "The fixture must seed both aggregate cells.");

            var guest = new ReaderAccess(spaces, evaluator, requirements, folders, counts, NullLogger<ReaderAccess>.Instance);
            await guest.InitializeAsync(new DefaultHttpContext());
            FolderRecord guestRoot = await guest.GetFolderAsync("");
            Assert(guestRoot.ArticleCount == 7 && guestRoot.RootSpaceArticles is null,
                "A guest receives only the mounted space's contribution to the site total, not the protected root-space count.");

            var author = new RoleProviderChecks.AllFilesSource();
            var local = new ReaderAccess(spaces, evaluator, requirements, folders, counts, NullLogger<ReaderAccess>.Instance, author);
            await local.InitializeAsync(new DefaultHttpContext());
            Assert((await local.GetFolderAsync("")).ArticleCount == 10 && !local.Roles.IsSignedIn &&
                ActiveRoleSets.GroupOf(local.Roles) != ActiveRoleSets.GroupOf(guest.Roles) &&
                ActiveRoleSets.GroupOf(local.Roles) != ActiveRoleSets.GroupOf(RoleSet.SignedIn([])),
                "All files includes protected root counts and uses a distinct live group, not a signed-in identity.");

            var signedIn = new ReaderAccess(spaces, evaluator, requirements, folders, counts, NullLogger<ReaderAccess>.Instance);
            await signedIn.InitializeAsync(new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity("test")),
            });
            FolderRecord signedInRoot = await signedIn.GetFolderAsync("");
            Assert(signedInRoot.ArticleCount == 10 && signedInRoot.RootSpaceArticles is { Count: 3, Coverage: Coverage.Complete },
                "The root space's own count must not be confused with the full site total.");

            var bootstrap = new NavigationBootstrapState();
            var server = new ServerNavProvider(nav, guest, bootstrap, NullLogger<ServerNavProvider>.Instance);
            await server.GetChildrenAsync("docs");
            using var http = new HttpClient(new NoRequests());
            var client = new HttpNavProvider(http, bootstrap);
            Assert(await client.GetFolderAsync("docs") is { ArticleCount: 7, Coverage: Coverage.Complete } && nav.Reads == 1,
                "A direct space load carries its aggregate even without child sections or an extra request.");
        }
        finally
        {
            File.Delete(snapshot);
        }
    }

    private static async Task CheckStorageLookaheadAsync()
    {
        var container = new PagedContainer();
        var blob = new BlobContentSource(container, NullLogger<BlobContentSource>.Instance);
        var space = new SpaceOptions
        {
            Id = "docs", RouteBase = "/docs", Source = "Blob",
            Blob = new SpaceBlobOptions { AccountUri = "https://example.invalid", ContainerName = "docs" },
        };
        var spaces = new SpaceRegistry([space]);
        var registry = new SpaceContentRegistry([new(space, blob, blob)]);
        var mounted = new SpaceMountedContentSource(spaces, registry, NullLogger<SpaceMountedContentSource>.Instance);
        var cache = new MetadataProviderChecks.Cache();
        var freshness = new ContentFreshnessOptions();
        var tracker = new MetadataInvalidationTracker();
        var metadata = new ContentMetadataProvider(registry, spaces, cache, tracker, new MetadataParser(), freshness,
            NullLogger<ContentMetadataProvider>.Instance);
        var source = new CachedContentSource(mounted, mounted, cache, tracker, freshness, metadata,
            new MarkdigMarkdownRenderer(), NullLogger<CachedContentSource>.Instance);

        ChildListing probe = await source.ListForLookaheadAsync("docs/wide", Classify);
        Assert(!probe.Complete && container.Pages == 1 && probe.Items.Count == 3 &&
            probe.Items.All(item => item.Path.StartsWith("docs/wide/", StringComparison.Ordinal)),
            "Conclusive lookahead must stop before the next Blob page and preserve mounted paths.");
        await source.ListForLookaheadAsync("docs/wide", Classify);
        Assert(container.Pages == 1, "Repeated lookahead must reuse the cached partial listing.");
        IReadOnlyList<ChildEntry> full = await source.ListChildrenAsync("docs/wide");
        Assert(full.Count == 4 && full[^1].Name == "z.md" && container.Pages == 3,
            "Expansion must replace a cached partial listing with the entire level.");
        ChildListing afterExpansion = await source.ListForLookaheadAsync("docs/wide", Classify);
        Assert(afterExpansion.Complete && container.Pages == 3, "Lookahead must reuse an already complete listing.");
        ChildListing noMetadata = await source.ListForLookaheadAsync("docs/no-metadata", Classify);
        Assert(noMetadata.Complete && noMetadata.Items.Count == 3 && container.Pages == 5,
            "Even with two articles, absent metadata must be established by reading all pages.");

        string root = Directory.CreateTempSubdirectory("smartdocs-lookahead-").FullName;
        try
        {
            string wide = Directory.CreateDirectory(Path.Combine(root, "wide")).FullName;
            Directory.CreateDirectory(Path.Combine(wide, "sub"));
            foreach (string name in new[] { "METADATA.YML", "z1.md", "z2.md", "z3.md" })
                await File.WriteAllTextAsync(Path.Combine(wide, name), "");
            var fs = new FileSystemContentSource(root, NullLogger<FileSystemContentSource>.Instance);
            IReadOnlyList<ChildEntry> all = await fs.ListChildrenAsync("wide");
            ChildListing leading = await fs.ListForLookaheadAsync("wide", Classify);
            int stop = all.ToList().FindIndex(child => Classify(child) == LookaheadEvidence.Metadata) + 1;
            Assert(!leading.Complete && stop > 0 && leading.Items.SequenceEqual(all.Take(stop)),
                "FileSystem lookahead must preserve listing order, including case-insensitive metadata matches.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }

        static LookaheadEvidence Classify(ChildEntry child) => child.IsFolder ? LookaheadEvidence.Subfolder
            : child.Name.Equals("metadata.yml", StringComparison.OrdinalIgnoreCase) ? LookaheadEvidence.Metadata
            : child.Name.EndsWith(".md", StringComparison.Ordinal) ? LookaheadEvidence.Article
            : LookaheadEvidence.None;
    }

    private sealed class PagedContainer : BlobContainerClient
    {
        public int Pages { get; private set; }

        public override AsyncPageable<BlobHierarchyItem> GetBlobsByHierarchyAsync(
            BlobTraits traits = BlobTraits.None, BlobStates states = BlobStates.None, string delimiter = default!,
            string prefix = default!, CancellationToken cancellationToken = default) =>
            new Listing(this, prefix);

        private sealed class Listing(PagedContainer owner, string prefix) : AsyncPageable<BlobHierarchyItem>
        {
            public override async IAsyncEnumerator<BlobHierarchyItem> GetAsyncEnumerator(CancellationToken cancellationToken = default)
            {
                await Task.Yield();
                cancellationToken.ThrowIfCancellationRequested();
                owner.Pages++;
                yield return File("a.md");
                yield return File("b.md");
                if (prefix == "wide/") yield return File("metadata.yml");
                cancellationToken.ThrowIfCancellationRequested();
                owner.Pages++;
                yield return File("z.md");
            }

            public override IAsyncEnumerable<Page<BlobHierarchyItem>> AsPages(string? continuationToken = null, int? pageSizeHint = null) =>
                throw new NotSupportedException();

            private BlobHierarchyItem File(string name) =>
                BlobsModelFactory.BlobHierarchyItem(prefix: null, blob: BlobsModelFactory.BlobItem(name: prefix + name));
        }
    }

    private static async Task CheckVisibleLevelAsync()
    {
        var spaces = new SpaceRegistry([new SpaceOptions { Id = "docs", RouteBase = "/", Source = "FileSystem" }]);
        var registrations = new ServiceCollection();
        registrations.AddLogging();
        registrations.AddParallelService(new ConfigurationBuilder().Build());
        using var services = registrations.BuildServiceProvider();
        using var metrics = new FolderMetricsIndex(services, spaces, NullLogger<FolderMetricsIndex>.Instance);
        var source = new ClassificationContent();
        var nav = new DynamicNavBuilder(source, metrics, services.GetRequiredService<IParallelService>(),
            new Lazy<INavBuilder>(() => throw new InvalidOperationException("One level must not need the index walker.")),
            NullLogger<DynamicNavBuilder>.Instance, spaces);
        IReadOnlyList<NavChild> level = await nav.GetChildrenAsync("");
        Assert(level.Any(node => node.Prefix == "branch" && node.IsSection), "A meaningful subfolder makes a section.");
        Assert(level.Any(node => node.Prefix == "multiple" && node.IsSection), "A second article makes a section.");
        Assert(level.Any(node => node.Route == "single/page" && !node.IsSection), "One article collapses to its link.");
        Assert(level.Any(node => node.Route == "fallback" && !node.IsSection), "A hidden single article falls back to the index.");
        Assert(!level.Any(node => node.Route == "empty" || node.Prefix == "empty"), "An asset-only folder is omitted.");
        Assert(!source.Listed.Contains("branch/deep") && source.Heads.Order().SequenceEqual(["fallback/hidden.md", "single/page.md"]),
            "A visible level must not recurse or fetch the article heads of closed multi-article sections.");
    }

    private static async Task CheckColdConnectionAsync()
    {
        var visible = new SpaceOptions { Id = "public", RouteBase = "/public", Source = "FileSystem" };
        var hidden = new SpaceOptions { Id = "hidden", RouteBase = "/hidden", Source = "FileSystem", Access = "authenticated" };
        var spaces = new SpaceRegistry([visible, hidden]);
        var site = new SiteOptions { Title = "Docs", Spaces = [visible, hidden] };
        var source = new BlockingContent();
        var hiddenSource = new BlockingContent();
        var registry = new SpaceContentRegistry([new(visible, source, source), new(hidden, hiddenSource, hiddenSource)]);
        var invalidations = new MetadataInvalidationTracker();
        var freshness = new ContentFreshnessOptions();
        var metadata = new ContentMetadataProvider(registry, spaces, new MetadataProviderChecks.Cache(),
            invalidations, new MetadataParser(), freshness, NullLogger<ContentMetadataProvider>.Instance);
        var requirements = new AccessRequirementResolver(spaces,
            new AccessFileProvider(registry, metadata, NullLogger<AccessFileProvider>.Instance),
            site.Authorization, NullLogger<AccessRequirementResolver>.Instance);
        var evaluator = new SpaceVisibilityEvaluator(spaces, requirements, NullLogger<SpaceVisibilityEvaluator>.Instance);
        using var services = new ServiceCollection().BuildServiceProvider();
        using var metrics = new FolderMetricsIndex(services, spaces, NullLogger<FolderMetricsIndex>.Instance);
        var nav = new Navigation();
        var records = new FolderRecordProvider(nav, source, metrics, site, spaces, NullLogger<FolderRecordProvider>.Instance);
        var counts = new ReaderCountComposer(metrics, spaces);
        var fingerprints = new VisibleMetadataFingerprint(source, metadata, spaces, site, invalidations, freshness,
            TimeProvider.System, NullLogger<VisibleMetadataFingerprint>.Instance);
        var groups = new TestHub();
        var active = new ActiveRoleSets();
        RoleSet anonymous = RoleSet.FromPrincipal(new ClaimsPrincipal());
        active.Add("failed", anonymous);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var foreground = new ForegroundRequestGate();
        using var publisher = new NavChangePublisher(metrics, nav, records, groups, active, evaluator, requirements,
            counts, spaces, fingerprints, foreground, NullLogger<NavChangePublisher>.Instance);
        await publisher.StartAsync(deadline.Token);
        try
        {
            try
            {
                await publisher.SendCurrentCountsAsync(new Inbox(failVisibility: true), anonymous, deadline.Token);
                Assert(false, "A failed initial visibility send must fail the connection.");
            }
            catch (IOException)
            {
                Assert(!source.Started.Task.IsCompleted && groups.Pushes == 0,
                    "A failed initial visibility send must not start verification or broadcast a refresh.");
            }
            active.Remove("failed");
            active.Add("first", anonymous);
            var first = new Inbox();
            using (foreground.Enter())
            {
                await publisher.SendCurrentCountsAsync(first, anonymous, deadline.Token).WaitAsync(deadline.Token);
                Assert(first.Visibility?.SequenceEqual(["public"]) == true && nav.Reads == 0,
                    "The cold hub must send authorized visibility without building a navigation level.");
                Task completed = await Task.WhenAny(source.Started.Task, Task.Delay(TimeSpan.FromMilliseconds(100), deadline.Token));
                Assert(completed != source.Started.Task,
                    "Background fingerprint reconciliation must yield while a foreground request is active.");
            }
            await source.Started.Task.WaitAsync(deadline.Token);
            Assert(!source.Release.Task.IsCompleted, "The initial hub messages must not wait for fingerprint listing.");
            active.Add("second", anonymous);
            var second = new Inbox();
            await publisher.SendCurrentCountsAsync(second, anonymous, deadline.Token).WaitAsync(deadline.Token);
            Assert(second.Visibility?.SequenceEqual(["public"]) == true,
                "A second reader must not wait for an in-flight fingerprint.");
            await publisher.PublishChangeAsync("hidden/metadata.yml").WaitAsync(deadline.Token);
            Assert(groups.Pushes == 0, "A hidden-only change must neither wait for verification nor refresh this group.");
            await publisher.PublishChangeAsync("hidden/secret.md").WaitAsync(deadline.Token);
            await publisher.PublishChangeAsync("public/nested/page.md").WaitAsync(deadline.Token);
            await publisher.PublishChangeAsync("public/image.png").WaitAsync(deadline.Token);
            Assert(groups.Articles.SequenceEqual(["public/nested/page.md"]),
                "A body-only edit notifies the visible group without leaking hidden keys or waiting for metrics.");
            invalidations.Invalidate(new ContentPathInvalidationRule("public/nested"));
            source.Release.TrySetResult();
            await groups.Refresh.WaitAsync(deadline.Token);
            Assert(!source.Listed.Contains("hidden") && !hiddenSource.Started.Task.IsCompleted,
                "Fingerprint work must not read an invisible space.");
            await publisher.PublishChangeAsync("public/metadata.yml").WaitAsync(deadline.Token);
            Assert(groups.Pushes == 2, "A visible targeted metadata change must still refresh the group.");

            await publisher.StopAsync(deadline.Token);
            source.Policy = "schema: smartdocs-metadata/v1\naccess: {requires: [authenticated]}";
            metadata.Invalidate(["public/metadata.yml"]);
            int pushes = groups.Pushes;
            await publisher.PublishChangeAsync("public/metadata.yml").WaitAsync(deadline.Token);
            Assert(groups.Pushes == pushes + 1, "Revoking access must refresh a group that previously saw the space.");
            var revoked = new Inbox();
            await publisher.SendCurrentCountsAsync(revoked, anonymous, deadline.Token).WaitAsync(deadline.Token);
            Assert(revoked.Visibility is { Length: 0 }, "A later connection must not receive the revoked space.");
            await publisher.PublishChangeAsync("public/revoked.md").WaitAsync(deadline.Token);
            Assert(groups.Articles.Count == 1, "A reader that lost visibility receives no article keys.");

            source.Policy = "schema: smartdocs-metadata/v1\naccess: {}";
            metadata.Invalidate(["public/metadata.yml"]);
            pushes = groups.Pushes;
            await publisher.PublishChangeAsync("public/metadata.yml").WaitAsync(deadline.Token);
            Assert(groups.Pushes == pushes + 1, "Granting access must refresh a group that can now see the space.");

            var reader = new ReaderAccess(spaces, evaluator, requirements, records, counts, NullLogger<ReaderAccess>.Instance);
            await reader.InitializeAsync(new DefaultHttpContext());
            nav.Children = [new NavChild("Chapter", "public/chapter", "public/chapter", null, true, true)
            {
                SourceFolder = "public",
                Metadata = FolderMeta.None,
            }];
            var bootstrap = new NavigationBootstrapState();
            var provider = new ServerNavProvider(nav, reader, bootstrap, NullLogger<ServerNavProvider>.Instance);
            int before = nav.Reads;
            await provider.GetChildrenAsync("public");
            await provider.GetFolderAsync("public/chapter");
            Assert(nav.Reads == before + 1, "Prerender must reuse folder records projected from the visible level.");

            await provider.GetTotalAsync();
            Assert(nav.Reads == before + 1,
                "Prerender must include the root count record without building another level.");
            string payload = System.Text.Json.JsonSerializer.Serialize(bootstrap);
            var restored = System.Text.Json.JsonSerializer.Deserialize<NavigationBootstrapState>(payload)
                ?? throw new InvalidOperationException("Could not restore the prerendered navigation state.");
            using var http = new HttpClient(new NoRequests());
            var browser = new HttpNavProvider(http, restored);
            Assert((await browser.GetTotalAsync()) is { Coverage: Coverage.None },
                "Hydration must reuse the root record without HTTP and preserve unknown count coverage.");
        }
        finally
        {
            source.Release.TrySetResult();
            await publisher.StopAsync(CancellationToken.None);
        }
    }

    internal sealed class Navigation : INavBuilder
    {
        public int Reads { get; private set; }
        public IReadOnlyList<NavChild> Children { get; set; } = [];
        public Task<IReadOnlyList<NavChild>> GetChildrenAsync(string prefix, CancellationToken ct = default)
        {
            Reads++;
            return Task.FromResult(Children);
        }
        public Task<IReadOnlyList<NavLeaf>> GetIndexAsync(CancellationToken ct = default) =>
            throw new NotSupportedException();
    }

    private sealed class BlockingContent : IContentSource, IContentLister
    {
        public ConcurrentQueue<string> Listed { get; } = new();
        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public string Policy { get; set; } = "schema: smartdocs-metadata/v1\naccess: {}";
        public Task<ContentResult?> GetAsync(string key, CancellationToken ct = default) =>
            Task.FromResult<ContentResult?>(key == "metadata.yml"
                ? new ContentResult(System.Text.Encoding.UTF8.GetBytes(Policy), "application/yaml", Policy)
                : null);
        public Task<string?> ReadHeadAsync(string key, CancellationToken ct = default) =>
            throw new InvalidOperationException("Article heads are unnecessary for the initial hub delivery.");
        public Task<FolderMeta> ReadFolderMetaAsync(string key, CancellationToken ct = default) =>
            Task.FromResult(FolderMeta.None);
        public async Task<IReadOnlyList<ChildEntry>> ListChildrenAsync(string prefix, CancellationToken ct = default)
        {
            Listed.Enqueue(prefix);
            Started.TrySetResult();
            await Release.Task.WaitAsync(ct);
            return [];
        }
    }

    private sealed class ClassificationContent : IContentLister
    {
        public ConcurrentQueue<string> Listed { get; } = new();
        public ConcurrentQueue<string> Heads { get; } = new();
        public Task<IReadOnlyList<ChildEntry>> ListChildrenAsync(string prefix, CancellationToken ct = default)
        {
            Listed.Enqueue(prefix);
            return Task.FromResult<IReadOnlyList<ChildEntry>>(prefix switch
            {
                "" => [Folder("branch"), Folder("multiple"), Folder("single"), Folder("fallback"), Folder("empty")],
                "branch" => [Folder("deep")],
                "multiple" => [File("one.md"), File("two.md"), File("three.md")],
                "single" => [File("page.md")],
                "fallback" => [File("index.md"), File("hidden.md")],
                "empty" => [Folder("images")],
                _ => throw new InvalidOperationException($"Unexpected traversal of '{prefix}'."),
            });

            ChildEntry Folder(string name) => new(name, true, prefix.Length == 0 ? name : $"{prefix}/{name}");
            ChildEntry File(string name) => new(name, false, $"{prefix}/{name}");
        }
        public Task<string?> ReadHeadAsync(string key, CancellationToken ct = default)
        {
            Heads.Enqueue(key);
            return Task.FromResult<string?>(key == "fallback/hidden.md" ? "---\ndraft: true\n---\n" : null);
        }
    }

    private sealed class Inbox(bool failVisibility = false) : IClientProxy
    {
        public string[]? Visibility { get; private set; }
        public Task SendCoreAsync(string method, object?[] args, CancellationToken ct = default)
        {
            if (method == NavHubContract.VisibleSpaces)
            {
                if (failVisibility) return Task.FromException(new IOException("Simulated transport failure."));
                Visibility = (string[])args[0]!;
            }
            return Task.CompletedTask;
        }
    }

    private sealed class TestHub : IHubContext<NavHub>
    {
        private readonly Broadcast broadcast = new();
        public int Pushes => broadcast.Pushes;
        public IReadOnlyList<string> Articles => broadcast.Articles;
        public Task Refresh => broadcast.Refresh.Task;
        public IHubClients Clients => broadcast;
        public IGroupManager Groups => throw new NotSupportedException();

        private sealed class Broadcast : IHubClients, IClientProxy
        {
            public int Pushes { get; private set; }
            public List<string> Articles { get; } = [];
            public TaskCompletionSource Refresh { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
            public IClientProxy Group(string name) => this;
            public Task SendCoreAsync(string method, object?[] args, CancellationToken ct = default)
            {
                if (method == NavHubContract.ArticleChanged && args is [string path]) Articles.Add(path);
                if (method == NavHubContract.RefreshRequired)
                {
                    Pushes++;
                    Refresh.TrySetResult();
                }
                return Task.CompletedTask;
            }
            public IClientProxy All => throw new NotSupportedException();
            public IClientProxy AllExcept(IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
            public IClientProxy Client(string connectionId) => throw new NotSupportedException();
            public IClientProxy Clients(IReadOnlyList<string> connectionIds) => throw new NotSupportedException();
            public IClientProxy GroupExcept(string groupName, IReadOnlyList<string> excludedConnectionIds) => throw new NotSupportedException();
            public IClientProxy Groups(IReadOnlyList<string> groupNames) => throw new NotSupportedException();
            public IClientProxy User(string userId) => throw new NotSupportedException();
            public IClientProxy Users(IReadOnlyList<string> userIds) => throw new NotSupportedException();
        }
    }

    private sealed class Content : IContentLister
    {
        public Task<FolderMeta> ReadFolderMetaAsync(string key, CancellationToken ct = default) =>
            Task.FromResult(FolderMeta.FromValues(new Dictionary<string, string>
            {
                ["label"] = "Documentation", ["icon"] = "book",
            }));
        public Task<IReadOnlyList<ChildEntry>> ListChildrenAsync(string prefix, CancellationToken ct = default) =>
            throw new NotSupportedException();
        public Task<string?> ReadHeadAsync(string key, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }

    private sealed class NoRequests : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            throw new InvalidOperationException($"Unexpected navigation request: {request.RequestUri}");
    }
}
