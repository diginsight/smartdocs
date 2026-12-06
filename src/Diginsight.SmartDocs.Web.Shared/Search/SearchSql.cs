namespace Diginsight.SmartDocs.Web.Shared.Search;

/// <summary>The native reader and in-memory browser worker run this same parameterized statement.
/// A precomputed answer is valid only for both bound parameters. The miss gate precedes the
/// FTS cursor, so a complete precomputed answer never even opens the common posting list.</summary>
public static class SearchSql
{
    public const string CommandText = """
        WITH cached AS MATERIALIZED (
            SELECT position, sectionId, tier, score, excerpt FROM rankedTerms WHERE expression = $match AND exact = $exact
        ), miss AS MATERIALIZED (
            SELECT 1 WHERE NOT EXISTS (SELECT 1 FROM cached)
        ), matched AS MATERIALIZED (
            SELECT rowid AS sectionId, bm25(postings, 12.0, 6.0, 1.0) AS score
            FROM miss CROSS JOIN postings WHERE postings MATCH $match
        ), scored AS (
            SELECT m.sectionId, s.articleId, s.ordinal, m.score,
                   CASE WHEN s.ordinal = 0 AND a.exactTitle = $exact THEN 0
                        WHEN s.exactHeading = $exact THEN 1 ELSE 2 END AS tier
            FROM matched m JOIN sections s ON s.sectionId = m.sectionId
            JOIN articles a ON a.articleId = s.articleId
        ), ranked AS MATERIALIZED (
            SELECT *, row_number() OVER (PARTITION BY articleId ORDER BY tier, score, ordinal) AS passage
            FROM scored
        ), best AS MATERIALIZED (
            SELECT r.articleId, r.tier, r.score, a.route, r.ordinal FROM ranked r JOIN articles a USING(articleId)
            WHERE r.passage = 1 ORDER BY r.tier, r.score, a.route COLLATE BINARY, r.ordinal LIMIT 20
        ), ordered AS MATERIALIZED (
            SELECT articleId, row_number() OVER (ORDER BY tier, score, route COLLATE BINARY, ordinal) AS articleRank FROM best
        ), hits AS (
            SELECT (b.articleRank-1)*2 + r.passage AS position, s.sectionId, r.tier, r.score,
                   COALESCE(NULLIF(substr(replace(snippet(postings, 2, '', '', ' … ', 24), char(57344), '.'), 1, 1024), ''), s.heading, a.title) AS excerpt
            FROM ordered b JOIN ranked r ON r.articleId = b.articleId AND r.passage <= 2
            JOIN articles a ON a.articleId = r.articleId JOIN sections s ON s.sectionId = r.sectionId
            CROSS JOIN postings ON postings.rowid = r.sectionId AND postings MATCH $match
            UNION ALL SELECT position, sectionId, tier, score, excerpt FROM cached
        )
        SELECT a.route AS route, a.breadcrumb AS breadcrumb, a.title AS title, s.anchor AS anchor, s.heading AS heading,
               h.excerpt AS excerpt, h.tier AS tier, s.ordinal AS ordinal, h.score AS score
        FROM hits h JOIN sections s ON s.sectionId = h.sectionId JOIN articles a ON a.articleId = s.articleId
        ORDER BY h.position
        """;
}
