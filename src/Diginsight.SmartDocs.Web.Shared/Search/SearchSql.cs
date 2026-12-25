namespace Diginsight.SmartDocs.Web.Shared.Search;

/// <summary>The native reader and in-memory browser worker run this same parameterized statement.
/// A precomputed answer is valid only for both bound parameters. The miss gate precedes the
/// FTS cursor, so a complete precomputed answer never even opens the common posting list.
/// Articles are ordered by tier (exact title, exact heading, title containing every term, other),
/// then by BM25 boosted by menu position: score × (1 + 1.5 × 10 / (10 + navOrder)). The boost is
/// bounded (×2.5 for the space index, fading toward ×1), so it reorders only comparable matches.</summary>
public static class SearchSql
{
    public const string CommandText = """
        WITH stored AS MATERIALIZED (
            SELECT position, sectionId, tier, score, excerpt FROM rankedTerms WHERE expression = $match AND exact = $exact
        ), storedArticles AS MATERIALIZED (
            SELECT s.articleId, row_number() OVER (ORDER BY min(c.position)) AS articleRank
            FROM stored c JOIN sections s ON s.sectionId = c.sectionId GROUP BY s.articleId
        ), cached AS MATERIALIZED (
            SELECT c.*, a.articleRank FROM stored c JOIN sections s ON s.sectionId = c.sectionId
            JOIN storedArticles a USING(articleId)
            WHERE $afterRank = 0 AND a.articleRank <= $limit
              AND ((SELECT count(*) FROM storedArticles) < 20 OR (SELECT count(*) FROM storedArticles) >= $limit)
        ), miss AS MATERIALIZED (
            SELECT 1 WHERE NOT EXISTS (SELECT 1 FROM cached)
        ), matched AS MATERIALIZED (
            SELECT rowid AS sectionId, bm25(postings, 12.0, 6.0, 1.0) AS score
            FROM miss CROSS JOIN postings WHERE postings MATCH $match
        ), titled AS MATERIALIZED (
            SELECT rowid AS sectionId FROM miss CROSS JOIN postings WHERE postings MATCH 'title : (' || $match || ')'
        ), scored AS (
            SELECT m.sectionId, s.articleId, s.ordinal, m.score,
                   CASE WHEN s.ordinal = 0 AND a.exactTitle = $exact THEN 0
                        WHEN s.exactHeading = $exact THEN 1
                        WHEN m.sectionId IN (SELECT sectionId FROM titled) THEN 2 ELSE 3 END AS tier
            FROM matched m JOIN sections s ON s.sectionId = m.sectionId
            JOIN articles a ON a.articleId = s.articleId
        ), ranked AS MATERIALIZED (
            SELECT *, row_number() OVER (PARTITION BY articleId ORDER BY tier, score, ordinal) AS passage
            FROM scored
        ), best AS MATERIALIZED (
            SELECT r.articleId, r.tier, r.score * (1.0 + 15.0 / (10.0 + a.navOrder)) AS boosted, a.route, r.ordinal
            FROM ranked r JOIN articles a USING(articleId)
            WHERE r.passage = 1
        ), ordered AS MATERIALIZED (
            SELECT articleId, tier, row_number() OVER (ORDER BY tier, boosted, route COLLATE BINARY, ordinal) AS articleRank FROM best
        ), page AS MATERIALIZED (
            SELECT articleId, articleRank FROM ordered
            WHERE $afterRank = 0 OR tier > $afterTier OR
                (tier = $afterTier AND (articleRank > $afterRank OR (articleRank = $afterRank AND $afterInclusive = 1)))
            ORDER BY articleRank LIMIT $limit
        ), hits AS (
            SELECT (b.articleRank-1)*2 + r.passage AS position, b.articleRank, s.sectionId, r.tier, r.score,
                   COALESCE(NULLIF(substr(replace(snippet(postings, 2, '', '', ' … ', 24), char(57344), '.'), 1, 1024), ''), s.heading, a.title) AS excerpt
            FROM page b JOIN ranked r ON r.articleId = b.articleId AND r.passage <= 2
            JOIN articles a ON a.articleId = r.articleId JOIN sections s ON s.sectionId = r.sectionId
            CROSS JOIN postings ON postings.rowid = r.sectionId AND postings MATCH $match
            UNION ALL SELECT position, articleRank, sectionId, tier, score, excerpt FROM cached
        )
        SELECT a.route AS route, a.breadcrumb AS breadcrumb, a.title AS title, s.anchor AS anchor, s.heading AS heading,
               h.excerpt AS excerpt, h.tier AS tier, s.ordinal AS ordinal, h.score AS score, h.articleRank AS rank
        FROM hits h JOIN sections s ON s.sectionId = h.sectionId JOIN articles a ON a.articleId = s.articleId
        ORDER BY h.position
        """;
}
