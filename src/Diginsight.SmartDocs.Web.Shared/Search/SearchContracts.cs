using System.Text.Json.Serialization;

namespace Diginsight.SmartDocs.Web.Shared.Search;

/// <summary>Identifies the verified search generation and where it may be queried.</summary>
public sealed record SearchManifestResponse(string SpaceId, string Revision, string Mode,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? IndexUrl = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Sha256 = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? EncodedBytes = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] long? DecodedBytes = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] int? Schema = null);

/// <summary>Searches one mounted space or all spaces visible to the current reader.</summary>
public sealed record SearchQueryRequest(string Scope, string? SpaceId, string Text, SearchContinuation? Continuation = null);
/// <summary>Ranked articles; incomplete results exclude one or more temporarily unavailable visible spaces.</summary>
public sealed record SearchQueryResponse(bool Complete, SearchArticle[] Articles,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SearchContinuation? Continuation = null);
/// <summary>Resumes after an article in the same query, reader scope and index generations. Not an access grant.</summary>
public sealed record SearchContinuation(int Tier, int Rank, string SpaceId, string Version);
/// <summary>A searchable article and its highest-ranked passages.</summary>
public sealed record SearchArticle(string SpaceId, string Title, string Href, string Breadcrumb, SearchMatch[] Matches);
/// <summary>A plain-text passage linking to a rendered section or the article introduction.</summary>
public sealed record SearchMatch(string? Heading, string Href, string Excerpt);

public sealed record SearchHit(string Route, string Breadcrumb, string Title, string? Anchor, string? Heading,
    string Excerpt, int Tier, int Ordinal, double Score, int Rank);

public static class SearchResults
{
    public const int Limit = 20;

    public static SearchArticle[] FromHits(string spaceId, string routeBase, IEnumerable<SearchHit> hits, int limit = Limit) =>
        hits.GroupBy(hit => hit.Route, StringComparer.Ordinal).Take(limit).Select(group =>
        {
            SearchHit first = group.First();
            string href = "/" + string.Join('/', (routeBase.Trim('/') + "/" + first.Route.Trim('/'))
                .Split('/', StringSplitOptions.RemoveEmptyEntries).Select(Uri.EscapeDataString));
            return new SearchArticle(spaceId, first.Title, href, first.Breadcrumb, group.Take(2).Select(hit =>
                new SearchMatch(hit.Heading, hit.Anchor is null ? href : href + "#" + Uri.EscapeDataString(hit.Anchor),
                    hit.Excerpt)).ToArray());
        }).ToArray();
}
