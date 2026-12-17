namespace Diginsight.SmartDocs.Web.Shared.Rendering;

/// <summary>What one article request answered, before anything decides how to react to it.</summary>
public enum ArticleFetchStatus
{
    /// <summary>The server returned a rendered page.</summary>
    Page,

    /// <summary>The route has no page of its own (a section folder): <c>204 No Content</c>.</summary>
    NoContent,

    /// <summary>
    /// The server answered <c>401</c>, <c>403</c>, <c>404</c> or <c>503</c>: only a full document
    /// request shows the host's own entry page with the real status.
    /// </summary>
    HostEntry,
}

/// <param name="Page">The rendered page, when <see cref="Status"/> is <see cref="ArticleFetchStatus.Page"/>.</param>
/// <param name="ETag">The response's entity tag exactly as sent, or null when it carried none.</param>
public sealed record ArticleFetchResult(ArticleFetchStatus Status, RenderedPage? Page = null, string? ETag = null)
{
    public static ArticleFetchResult NoContent { get; } = new(ArticleFetchStatus.NoContent);

    public static ArticleFetchResult HostEntry { get; } = new(ArticleFetchStatus.HostEntry);
}

/// <summary>
/// One cancellable article request, separated from navigation: it reports what the server answered
/// and never redirects, so a caller checking a saved copy decides for itself what to do.
/// </summary>
public interface IArticleFetcher
{
    /// <param name="knownETag">
    /// The strong entity tag of a copy the caller already holds, sent as the request's validator.
    /// </param>
    /// <param name="knownPage">
    /// That copy. When the server confirms <paramref name="knownETag"/> — a <c>304</c>, or a response
    /// carrying the same tag — the fetcher returns this object instead of reading the body again.
    /// </param>
    Task<ArticleFetchResult> FetchAsync(
        string? route,
        string? knownETag = null,
        RenderedPage? knownPage = null,
        CancellationToken cancellationToken = default);
}
