using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Diginsight.SmartDocs.Web.Shared.Services;

namespace Diginsight.SmartDocs.Web.Rendering;

/// <summary>
/// Resolves a page route to its rendered article. Each candidate file is looked up through the
/// article record, which already holds the source, head, rendered page and response bytes in one
/// cache entry, and a candidate that does not exist is a cached miss on its own path. Resolution
/// therefore keeps no separate route entry: a change to any candidate invalidates exactly the
/// record it touches, and the next request re-applies the candidate precedence from those records.
/// </summary>
public sealed class RenderedPageProvider(
    CachedContentSource content,
    ILogger<RenderedPageProvider> logger) : IRenderedPageResolver
{
    public async Task<RenderedPageResolution> ResolveRenderedAsync(
        string? routePath,
        CancellationToken cancellationToken = default)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { routePath });

        string route = (routePath ?? string.Empty).Replace('\\', '/').Trim('/');
        foreach (string candidate in PageLoader.Candidates(route))
        {
            CachedContentSource.CachedArticleRecord article =
                await content.GetArticleRecordAsync(candidate, cancellationToken);
            if (article.Content is null)
            {
                continue;
            }

            activity?.SetOutput(new { found = article.Page is not null, candidate });
            return article.Page is { } page && article.ResponseBytes is { } responseBytes
                ? RenderedPageResolution.Found(page, candidate, responseBytes, article.ResponseETag)
                : RenderedPageResolution.Nothing;
        }

        activity?.SetOutput(new { found = false });
        return RenderedPageResolution.Nothing;
    }
}