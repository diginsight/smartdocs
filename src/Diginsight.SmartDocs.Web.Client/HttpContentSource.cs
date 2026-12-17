using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Rendering;

namespace Diginsight.SmartDocs.Web.Client;

/// <summary>
/// Client-side content source: fetches raw Markdown from the server's <c>/_content/{key}</c>
/// endpoint. Storage credentials never reach the browser — the server owns them.
/// </summary>
public sealed class HttpContentSource(HttpClient http, NavigationManager navigation) :
    IContentSource,
    IContentPathResolver,
    IRenderedPageResolver,
    IArticleFetcher
{
    /// <summary>Matches <c>ContentEndpoints.ContentKeyHeader</c>, which the client cannot reference.</summary>
    private const string ContentKeyHeader = "X-Content-Key";

    public async Task<RenderedPageResolution> ResolveRenderedAsync(
        string? routePath,
        CancellationToken cancellationToken = default)
    {
        ArticleFetchResult result = await FetchAsync(routePath, cancellationToken: cancellationToken);
        switch (result.Status)
        {
            case ArticleFetchStatus.HostEntry:
                // A full document request uses the host's branded entry page and real HTTP status,
                // including when a Markdown link was followed through the interactive router.
                navigation.NavigateTo(navigation.Uri, forceLoad: true);
                return RenderedPageResolution.Nothing;

            case ArticleFetchStatus.NoContent:
                return RenderedPageResolution.Nothing;

            default:
                return RenderedPageResolution.Found(result.Page!);
        }
    }

    /// <summary>
    /// One <c>/_page</c> request, reported without acting on it. A check of a saved copy sends the
    /// saved strong tag itself and bypasses the browser cache, so an unchanged page answers a bare
    /// <c>304</c> with no body. Leaving the validator to the browser failed whenever its own copy was
    /// gone — evicted, or dropped when a superseded revalidation was cancelled: the check then
    /// downloaded the whole page, and abandoning that unread body kept the browser from storing it, so
    /// every later check downloaded it again. A load without a saved copy keeps the browser's own
    /// revalidation; a <c>304</c> reaching it means the browser had nothing to rebuild the response
    /// from, and is a failure.
    /// </summary>
    public async Task<ArticleFetchResult> FetchAsync(
        string? route,
        string? knownETag = null,
        RenderedPage? knownPage = null,
        CancellationToken cancellationToken = default)
    {
        string path = (route ?? string.Empty).Replace('\\', '/').Trim('/');
        using var request = new HttpRequestMessage(HttpMethod.Get, path.Length == 0 ? "_page" : $"_page/{path}");
        bool conditional = knownPage is not null && ArticlePreviewCache.IsStrong(knownETag);
        if (conditional)
        {
            request.Headers.IfNoneMatch.Add(EntityTagHeaderValue.Parse(knownETag!));
            request.SetBrowserRequestCache(BrowserRequestCache.NoStore);
        }

        using HttpResponseMessage response = await http.SendAsync(
            request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);

        if (conditional && response.StatusCode == HttpStatusCode.NotModified)
        {
            return new ArticleFetchResult(ArticleFetchStatus.Page, knownPage, knownETag);
        }

        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return ArticleFetchResult.NoContent;
        }

        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden
            or HttpStatusCode.NotFound or HttpStatusCode.ServiceUnavailable)
        {
            return ArticleFetchResult.HostEntry;
        }

        response.EnsureSuccessStatusCode();
        string? etag = response.Headers.ETag?.ToString();
        if (knownPage is not null && etag is not null && !response.Headers.ETag!.IsWeak &&
            string.Equals(etag, knownETag, StringComparison.Ordinal))
        {
            return new ArticleFetchResult(ArticleFetchStatus.Page, knownPage, etag);
        }

        RenderedPage? page = await response.Content.ReadFromJsonAsync<RenderedPage>(
            cancellationToken: cancellationToken);
        return page is null
            ? throw new InvalidOperationException($"Rendered page response for '{path}' had no body.")
            : new ArticleFetchResult(ArticleFetchStatus.Page, page, etag);
    }

    /// <summary>
    /// Asks the server to walk the candidate file names where the files actually are. Probing them
    /// from here cost a round trip — and a 404 in the browser console — for every name that did not
    /// exist, which for a section folder was most of them.
    /// </summary>
    public async Task<ContentResolution> ResolveAsync(string? routePath, CancellationToken ct = default)
    {
        string path = (routePath ?? string.Empty).Replace('\\', '/').Trim('/');
        using HttpResponseMessage response = await http.GetAsync(
            path.Length == 0 ? "_page" : $"_page/{path}", ct);

        // A section folder with no page of its own answers 204; a server that predates this
        // endpoint answers 404, and then probing the candidates here is the only way through.
        if (response.StatusCode == HttpStatusCode.NoContent)
        {
            return ContentResolution.Nothing;
        }

        if (!response.IsSuccessStatusCode ||
            !response.Headers.TryGetValues(ContentKeyHeader, out IEnumerable<string>? keys))
        {
            // Without the key the base directory would be a guess, and every relative image on the
            // page would quietly break; reporting nothing sends PageLoader back to probing.
            return ContentResolution.Unhandled;
        }

        byte[] bytes = await response.Content.ReadAsByteArrayAsync(ct);
        string etag = response.Headers.ETag?.Tag ?? string.Empty;
        return ContentResolution.Found(
            keys.First(),
            new ContentResult(bytes, response.Content.Headers.ContentType?.ToString(), etag));
    }

    public async Task<ContentResult?> GetAsync(string contentKey, CancellationToken ct = default)
    {
        using HttpResponseMessage response = await http.GetAsync($"_content/{contentKey}", ct);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        byte[] bytes = await response.Content.ReadAsByteArrayAsync(ct);
        string etag = response.Headers.ETag?.Tag ?? string.Empty;
        return new ContentResult(bytes, response.Content.Headers.ContentType?.ToString(), etag);
    }
}
