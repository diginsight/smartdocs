using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Shared.Search;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;

namespace Diginsight.SmartDocs.Web.Search;

/// <summary>Precompute bounded, complete answers to the immutable corpus's most expensive repeated labels/words.</summary>
internal static class SearchRankMaterializer
{
    private const int MinSections = 4096;
    private const int MaxLabels = 64, MaxWords = 8;

    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(SearchRankMaterializer))) ?? NullLogger.Instance;

    internal static void Populate(SqliteConnection db, SqliteTransaction tx, int sections, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { sections });

        if (sections < MinSections) return;
        using var select = db.CreateCommand();
        select.Transaction = tx;
        select.CommandText = "CREATE VIRTUAL TABLE temp.wordCounts USING fts5vocab(main, postings, 'row')";
        select.ExecuteNonQuery();
        // Both lists depend only on this space's visible corpus, never on readers or their queries.
        var candidates = new SortedSet<string>(StringComparer.Ordinal);
        // Each section contributes at most one label (article title OR section heading). Thus
        // every label above this cutoff fits, without truncating a tie at an arbitrary top-N.
        long labelCutoff = Math.Max(MinSections, ((long)sections + MaxLabels - 1) / MaxLabels);
        Collect(candidates, $"""
            SELECT label, min(display) FROM (
              SELECT exactTitle AS label, title AS display FROM articles
              UNION ALL SELECT exactHeading, heading FROM sections WHERE exactHeading IS NOT NULL
            ) WHERE length(label) BETWEEN 2 AND 128 GROUP BY label HAVING count(*) >= {labelCutoff}
            """);
        Collect(candidates, $"""
            SELECT term FROM temp.wordCounts WHERE doc >= {MinSections} AND length(term) BETWEEN 2 AND 128
            ORDER BY doc DESC, term COLLATE BINARY LIMIT {MaxWords}
            """);
        // Many distinct identifiers can share an expensive prefix even when none is a frequent word.
        // Summed posting counts select the work to do at build time; they never score or omit hits.
        var prefixes = new SortedSet<string>(StringComparer.Ordinal);
        for (int length = 2; length <= 8; length++)
            Collect(prefixes, $"""
                SELECT substr(term,1,{length}) AS prefix FROM temp.wordCounts WHERE length(term) > {length}
                GROUP BY prefix HAVING sum(doc) >= {MinSections}
                ORDER BY sum(doc) DESC, prefix COLLATE BINARY LIMIT {MaxWords}
                """);

        using var rank = db.CreateCommand();
        rank.Transaction = tx;
        rank.CommandText = SearchSql.CommandText;
        var match = rank.Parameters.Add("$match", SqliteType.Text);
        var exact = rank.Parameters.Add("$exact", SqliteType.Text);
        rank.Parameters.AddWithValue("$afterTier", -1);
        rank.Parameters.AddWithValue("$afterRank", 0);
        rank.Parameters.AddWithValue("$afterInclusive", 0);
        rank.Parameters.AddWithValue("$limit", SearchResults.Limit + 1);
        using var insert = db.CreateCommand();
        insert.Transaction = tx;
        insert.CommandText = """
            INSERT INTO rankedTerms SELECT $match,$exact,$position,s.sectionId,$tier,$score,$excerpt
            FROM articles a JOIN sections s USING(articleId) WHERE a.route=$route AND s.ordinal=$ordinal
            """;
        foreach (string name in new[] { "$match", "$exact", "$route", "$excerpt" }) insert.Parameters.Add(name, SqliteType.Text);
        foreach (string name in new[] { "$position", "$tier", "$ordinal" }) insert.Parameters.Add(name, SqliteType.Integer);
        insert.Parameters.Add("$score", SqliteType.Real);

        var computed = new HashSet<SearchExpression>();
        foreach (string input in candidates.SelectMany(label => new[] { label, "\"" + label + "\"" }).Concat(prefixes))
        {
            ct.ThrowIfCancellationRequested();
            if (!SearchExpression.TryParse(input, out var expr) || !computed.Add(expr)) continue;
            match.Value = expr.Match;
            exact.Value = expr.Exact;
            // Retain a lookahead article as well as finalized hits. An unlisted
            // prefix, different phrase or exact tier must still use the full query.
            var rows = new List<(string Route, int Ordinal, int Tier, double Score, string Excerpt)>();
            using (var reader = rank.ExecuteReader())
                while (reader.Read())
                    rows.Add((reader.GetString(0), reader.GetInt32(7), reader.GetInt32(6), reader.GetDouble(8), reader.GetString(5)));
            insert.Parameters["$match"].Value = expr.Match;
            insert.Parameters["$exact"].Value = expr.Exact;
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                insert.Parameters["$position"].Value = i + 1;
                insert.Parameters["$route"].Value = row.Route;
                insert.Parameters["$ordinal"].Value = row.Ordinal;
                insert.Parameters["$tier"].Value = row.Tier;
                insert.Parameters["$score"].Value = row.Score;
                insert.Parameters["$excerpt"].Value = row.Excerpt;
                insert.ExecuteNonQuery();
            }
        }

        void Collect(SortedSet<string> result, string sql)
        {
            select.CommandText = sql;
            using var r = select.ExecuteReader();
            while (r.Read())
                for (int column = 0; column < r.FieldCount; column++)
                    result.Add(r.GetString(column).Replace('\uE000', '.'));
        }
    }
}
