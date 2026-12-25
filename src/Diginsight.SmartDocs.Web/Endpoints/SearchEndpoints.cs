using System.Diagnostics;
using System.Threading.RateLimiting;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.Navigation;
using Diginsight.SmartDocs.Web.Search;
using Diginsight.SmartDocs.Web.Shared.Search;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Diginsight.SmartDocs.Web.Endpoints;

public static class SearchEndpoints
{
    private const string Policy = "smartdocs-search";
    private const long DecodedBudget = 8 * 1024 * 1024;

    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(SearchEndpoints))) ?? NullLogger.Instance;

    public static void AddSearch(this IServiceCollection services)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        services.AddSingleton<ISearchIndexStore, SearchIndexStore>();
        services.AddSingleton<SearchClientAssets>();
        services.AddSingleton<FileSystemWatchState>();
        services.AddOpenApi("search", o => o.ShouldInclude = api => api.GroupName == "search");
        services.AddRateLimiter(options =>
        {
            options.AddPolicy(Policy, http => RateLimitPartition.GetTokenBucketLimiter(
                http.Connection.RemoteIpAddress?.ToString() ?? "local", _ => new TokenBucketRateLimiterOptions
                {
                    TokenLimit = 40, TokensPerPeriod = 20, ReplenishmentPeriod = TimeSpan.FromSeconds(5),
                    AutoReplenishment = true
                }));
            options.OnRejected = async (context, ct) =>
            {
                context.HttpContext.Response.Headers.CacheControl = HttpValidators.NoStorePrivate;
                context.HttpContext.Response.Headers.RetryAfter = "5";
                await Results.Problem(statusCode: 429, title: "Too many search requests.").ExecuteAsync(context.HttpContext);
            };
        });
    }

    public static void UseSearch(this WebApplication app)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        app.UseRouting();
        app.UseWhen(c => c.Request.Path.StartsWithSegments("/_search"), branch => branch.Use(async (context, next) =>
        {
            context.Response.Headers.CacheControl = HttpValidators.NoStorePrivate;
            var size = context.Features.Get<Microsoft.AspNetCore.Http.Features.IHttpMaxRequestBodySizeFeature>();
            if (size is { IsReadOnly: false }) size.MaxRequestBodySize = 4096;
            await next(context);
        }));
        app.UseRateLimiter();
    }

    public static void MapSearch(this WebApplication app)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        RouteGroupBuilder group = app.MapGroup("/_search").WithGroupName("search").WithTags("Search")
            .RequireRateLimiting(Policy);
        group.MapGet("/manifest", ManifestAsync).WithName("SearchManifest")
            .WithSummary("Select a delivery mode for one visible space.")
            .WithDescription("Returns download details only for a current, public, budget-eligible index.")
            .Produces<SearchManifestResponse>().Produces(304).ProducesProblem(404).ProducesProblem(429).ProducesProblem(503);
        group.MapGet("/index/{spaceId}/{revision}/{digest}", IndexAsync).WithName("SearchIndex")
            .WithSummary("Download the current verified small public index.")
            .WithDescription("Gzip representation; the manifest's SHA-256 covers the decoded SQLite database.")
            .Produces(200, contentType: "application/octet-stream").Produces(304).ProducesProblem(404).ProducesProblem(429).ProducesProblem(503);
        group.MapPost("/query", QueryAsync).WithName("SearchQuery")
            .WithSummary("Search a space or federate the spaces visible to this reader.")
            .WithDescription("Returns up to twenty article groups and a continuation when more match. Every page authorizes before querying. Complete is false if a visible space is unavailable.")
            .Produces<SearchQueryResponse>().Produces(204).ProducesProblem(400).ProducesProblem(404)
            .ProducesProblem(409).ProducesProblem(429).ProducesProblem(503);
        if (app.Environment.IsDevelopment()) app.MapOpenApi("/_search/openapi/{documentName}.json");
    }

    private static async Task<IResult> ManifestAsync(string space, HttpContext http, SpaceRegistry registry,
        IOptions<SiteOptions> site, ReaderAccess access, ISearchIndexStore store, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { space });

        Located location = await LocateAsync(space, registry, site.Value.Search, access, store, ct);
        using SearchIndexLease? lease = location.Lease;
        if (lease is null) return location.Visible ? Unavailable(http) : NotFound();
        SearchArtifact a = lease.Artifact;
        SearchManifestResponse response = location.Local && ClientFits(http, a)
            ? new(lease.Space.Id, lease.Revision, "local", $"{http.Request.PathBase}/_search/index/{Uri.EscapeDataString(lease.Space.Id)}/{lease.Revision}/{a.Sha256}",
                a.Sha256, a.EncodedBytes, a.DecodedBytes, a.Schema)
            : new(lease.Space.Id, lease.Revision, "server");
        if (!store.IsCurrent(lease.Space, lease.Revision)) return Unavailable(http);
        http.Response.Headers.Vary = "Accept-Encoding";
        activity?.SetOutput(new { response.Mode });
        return HttpValidators.IsNotModified(http, HttpValidators.Tag(lease.Space.Id, lease.Revision, a.Sha256,
            response.Mode, response.IndexUrl), HttpValidators.RevalidatePrivate) ? TypedResults.StatusCode(304) : TypedResults.Ok(response);
    }

    private static async Task<IResult> IndexAsync(string spaceId, string revision, string digest, HttpContext http,
        SpaceRegistry registry, IOptions<SiteOptions> site, ReaderAccess access, ISearchIndexStore store, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId, revision, digest });

        Located location = await LocateAsync(spaceId, registry, site.Value.Search, access, store, ct);
        SearchIndexLease? lease = location.Lease;
        if (lease is null) return location.Visible ? Unavailable(http) : NotFound();
        http.Response.RegisterForDispose(lease);
        if (!location.Local || revision != lease.Revision || digest != lease.Artifact.Sha256 || !ClientFits(http, lease.Artifact)) return NotFound();
        if (!store.IsCurrent(lease.Space, revision)) return Unavailable(http);
        http.Response.Headers.Vary = "Accept-Encoding";
        if (HttpValidators.IsNotModified(http, HttpValidators.Tag("gzip-v1", revision, digest), HttpValidators.RevalidatePrivate))
            return TypedResults.StatusCode(304);
        http.Response.Headers.ContentEncoding = "gzip";
        return TypedResults.PhysicalFile(lease.GzipPath, "application/octet-stream");
    }

    private static async Task<IResult> QueryAsync(SearchQueryRequest request, HttpContext http, SpaceRegistry registry,
        IOptions<SiteOptions> options, ReaderAccess access, ISearchIndexStore store, ILoggerFactory logs, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(SearchEndpoints.logger, () => new { request.Scope, request.SpaceId });

        bool global = request.Scope == "all-visible";
        if ((!global && (request.Scope != "space" || string.IsNullOrWhiteSpace(request.SpaceId))) ||
            (global && request.SpaceId is not null) || !SearchExpression.TryParse(request.Text, out var expression))
            return Results.Problem(statusCode: 400, title: "Invalid search scope or query.");
        SearchContinuation? after = request.Continuation;
        if (after is not null && (after.Tier is < 0 or > 3 || after.Rank < 1 ||
            string.IsNullOrWhiteSpace(after.SpaceId) || string.IsNullOrWhiteSpace(after.Version) || after.Version.Length > 128))
            return Results.Problem(statusCode: 400, title: "Invalid search continuation.");
        SpaceOptions? point = global ? null : registry.ById(request.SpaceId!);
        if (!global && point is null) return NotFound();
        SiteSearchOptions site = options.Value.Search;
        SpaceOptions[] targets = global
            ? registry.All.Where(s => s.Search?.Enabled ?? site.Enabled).ToArray() : [point!];
        var groups = new SpaceResult?[targets.Length];
        var scopes = new Authorized?[targets.Length];
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
        deadline.CancelAfter(TimeSpan.FromSeconds(3));
        var logger = logs.CreateLogger("SmartDocs.Search");
        long started = Stopwatch.GetTimestamp();
        var parallel = new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = deadline.Token };
        try
        {
            await Parallel.ForEachAsync(Enumerable.Range(0, targets.Length), parallel, async (i, token) =>
            {
                scopes[i] = await AuthorizeAsync(targets[i], site, access, store, token);
                if (scopes[i] is not null) groups[i] = new(targets[i], null, []);
            });
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested && deadline.IsCancellationRequested)
        {
            return Unavailable(http);
        }
        try
        {
            await Parallel.ForEachAsync(Enumerable.Range(0, targets.Length).Where(i => scopes[i] is not null), parallel, async (i, token) =>
            {
                SpaceOptions space = targets[i];
                using SearchIndexLease? lease = await OpenAuthorizedAsync(scopes[i]!, store, token);
                if (lease is null) return;
                try
                {
                    SearchHit[] hits = await store.QueryAsync(lease, expression!, token, after);
                    var ranked = hits.GroupBy(h => h.Route, StringComparer.Ordinal).Select(g => g.First());
                    var articles = SearchResults.FromHits(space.Id, space.NormalizedRouteBase, hits, SearchResults.Limit + 1)
                        .Zip(ranked, (article, hit) => (article, hit.Tier, hit.Rank)).ToArray();
                    groups[i] = new(space, lease.Revision, articles);
                }
                catch (SqliteException ex) when (!token.IsCancellationRequested)
                {
                    logger.LogWarning(ex, "Could not query verified index for {SpaceId}", space.Id);
                }
            });
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested && deadline.IsCancellationRequested)
        {
            logger.LogDebug("Search deadline reached; only completed, still-current authorized results can be returned");
        }
        var visible = groups.OfType<SpaceResult>().ToArray();
        string version = HttpValidators.Tag(request.Scope, request.SpaceId, expression!.Match, expression.Exact, access.Roles.Id,
            string.Join('\n', visible.OrderBy(s => s.Space.Id, StringComparer.Ordinal)
                .Select(s => $"{s.Space.Id}:{s.Revision}:{store.IsCurrent(s.Space, s.Revision ?? "")}")));
        if (after is not null && after.Version != version)
            return Results.Problem(statusCode: 409, title: "Search scope or content changed. Restart the search.");
        if (visible.Length == 0) return global ? TypedResults.NoContent() : NotFound();
        var ready = visible.Where(s => s.Revision is { } rev && store.IsCurrent(s.Space, rev)).ToArray();
        if (ready.Length == 0) return Unavailable(http);
        var page = ready.SelectMany(s => s.Articles)
            .OrderBy(x => x.Tier).ThenBy(x => x.Rank).ThenBy(x => x.Article.SpaceId, StringComparer.Ordinal)
            .ThenBy(x => x.Article.Href, StringComparer.Ordinal).Take(SearchResults.Limit + 1).ToArray();
        bool complete = ready.Length == visible.Length;
        SearchContinuation? next = complete && page.Length > SearchResults.Limit
            ? new(page[SearchResults.Limit - 1].Tier, page[SearchResults.Limit - 1].Rank,
                page[SearchResults.Limit - 1].Article.SpaceId, version)
            : null;
        var results = page.Take(SearchResults.Limit).Select(x => x.Article).ToArray();
        logger.LogDebug("Search {Scope}: {Ready} available spaces, {Count} article groups in {Elapsed} ms",
            global ? "all-visible" : "space", ready.Length, results.Length, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
        activity?.SetOutput(new { complete, count = results.Length, hasNext = next is not null });
        return TypedResults.Ok(new SearchQueryResponse(complete, results, next));
    }

    private static async Task<Located> LocateAsync(string id, SpaceRegistry registry, SiteSearchOptions site,
        ReaderAccess access, ISearchIndexStore store, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { id });

        if (registry.ById(id) is not { } space ||
            await AuthorizeAsync(space, site, access, store, ct) is not { } authorized) return new(false, false, null);
        return new(true, authorized.Local, await OpenAuthorizedAsync(authorized, store, ct));
    }

    private static async Task<Authorized?> AuthorizeAsync(SpaceOptions space, SiteSearchOptions site,
        ReaderAccess access, ISearchIndexStore store, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId = space.Id });

        if (!(space.Search?.Enabled ?? site.Enabled)) return null;
        string? before = store.FileStamp(space);
        PathAccessDecision decision;
        try { decision = await access.ResolvePathAccessAsync(space.NormalizedRouteBase, ct); }
        catch (BlobPublicationUnavailableException) { return null; } // Cannot establish visibility.
        activity?.SetOutput(new { visible = decision.IsVisible, isPublic = decision.IsPublic });
        return decision.IsVisible ? new(space, before, decision.IsPublic && (space.Search?.ClientEnabled ?? site.ClientEnabled)) : null;
    }

    private static async Task<SearchIndexLease?> OpenAuthorizedAsync(Authorized authorized, ISearchIndexStore store, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId = authorized.Space.Id });

        SearchIndexLease? lease;
        try { lease = await store.OpenAsync(authorized.Space, ct); }
        catch (BlobPublicationUnavailableException) { return null; }
        if (lease is not null && authorized.FileStamp is not null && lease.Revision != authorized.FileStamp)
        {
            lease.Dispose();
            return null;
        }
        return lease;
    }

    private static bool ClientFits(HttpContext http, SearchArtifact artifact) => artifact.DecodedBytes <= DecodedBudget &&
        http.RequestServices.GetRequiredService<SearchClientAssets>().Fits(http.Request, artifact.EncodedBytes);

    private static IResult NotFound() => Results.Problem(statusCode: 404, title: "Search space not found.");
    private static IResult Unavailable(HttpContext http)
    {
        http.Response.Headers.RetryAfter = "2";
        return Results.Problem(statusCode: 503, title: "Search is temporarily unavailable.");
    }

    private sealed record Located(bool Visible, bool Local, SearchIndexLease? Lease);
    private sealed record Authorized(SpaceOptions Space, string? FileStamp, bool Local);
    private sealed record SpaceResult(SpaceOptions Space, string? Revision, (SearchArticle Article, int Tier, int Rank)[] Articles);
}
