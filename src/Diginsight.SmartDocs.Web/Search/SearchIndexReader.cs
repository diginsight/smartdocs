using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Shared.Search;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;

namespace Diginsight.SmartDocs.Web.Search;

public static class SearchIndexReader
{
    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(SearchIndexReader))) ?? NullLogger.Instance;

    public static SearchHit[] Query(string path, SearchExpression expression, CancellationToken ct,
        SearchContinuation? after = null, string spaceId = "", int limit = SearchResults.Limit)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { spaceId, limit });

        SearchHit[] result = Read(path, ct, db =>
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = SearchSql.CommandText;
            cmd.Parameters.AddWithValue("$match", expression.Match);
            cmd.Parameters.AddWithValue("$exact", expression.Exact);
            cmd.Parameters.AddWithValue("$afterTier", after?.Tier ?? -1);
            cmd.Parameters.AddWithValue("$afterRank", after?.Rank ?? 0);
            cmd.Parameters.AddWithValue("$afterInclusive", after is not null && string.CompareOrdinal(spaceId, after.SpaceId) > 0 ? 1 : 0);
            cmd.Parameters.AddWithValue("$limit", limit);
            using var rows = cmd.ExecuteReader();
            var hits = new List<SearchHit>();
            while (rows.Read())
            {
                ct.ThrowIfCancellationRequested();
                hits.Add(new(rows.GetString(0), rows.GetString(1), rows.GetString(2),
                    rows.IsDBNull(3) ? null : rows.GetString(3), rows.IsDBNull(4) ? null : rows.GetString(4),
                    rows.GetString(5), rows.GetInt32(6), rows.GetInt32(7), rows.GetDouble(8), rows.GetInt32(9)));
            }
            return hits.ToArray();
        });
        activity?.SetOutput(new { count = result.Length });
        return result;
    }

    /// <summary>Checks the immutable file, including the application/schema identity, exact table shapes and manifest counts.</summary>
    public static void Verify(string path, int articles, int sections, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { articles, sections });

        Read(path, ct, db =>
        {
            using var cmd = db.CreateCommand();
            if (!Equals(Scalar("PRAGMA application_id"), (long)SearchIndexBuilder.ApplicationId) ||
                !Equals(Scalar("PRAGMA user_version"), (long)SearchIndexBuilder.Schema) ||
                !Equals(Scalar("SELECT sql FROM sqlite_schema WHERE type='table' AND name='articles'"), SearchIndexBuilder.ArticlesTable) ||
                !Equals(Scalar("SELECT sql FROM sqlite_schema WHERE type='table' AND name='sections'"), SearchIndexBuilder.SectionsTable) ||
                !Equals(Scalar("SELECT sql FROM sqlite_schema WHERE type='table' AND name='postings'"), SearchIndexBuilder.PostingsTable) ||
                !Equals(Scalar("SELECT sql FROM sqlite_schema WHERE type='table' AND name='rankedTerms'"), SearchIndexBuilder.RankedTermsTable) ||
                !Equals(Scalar("PRAGMA quick_check"), "ok") ||
                !Equals(Scalar("SELECT count(*) FROM articles"), (long)articles) ||
                !Equals(Scalar("SELECT count(*) FROM sections"), (long)sections) ||
                !Equals(Scalar("SELECT count(*) FROM postings"), (long)sections))
                throw new InvalidDataException("Invalid SmartDocs search index identity, integrity or counts.");
            return true;

            object? Scalar(string sql)
            {
                ct.ThrowIfCancellationRequested();
                cmd.CommandText = sql;
                return cmd.ExecuteScalar();
            }
        });
    }

    private static T Read<T>(string path, CancellationToken ct, Func<SqliteConnection, T> read)
    {
        ct.ThrowIfCancellationRequested();
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder
            { DataSource = path, Mode = SqliteOpenMode.ReadOnly, Pooling = false }.ToString());
        db.Open();
        // SqliteCommand.Cancel is not a native interrupt. The progress callback also covers
        // cancellation just before the first SQLite instruction starts executing.
        if (ct.CanBeCanceled)
            SQLitePCL.raw.sqlite3_progress_handler(db.Handle!, 1000, static state => ((CancellationToken)state).IsCancellationRequested ? 1 : 0, ct);
        try
        {
            using var setup = db.CreateCommand();
            setup.CommandText = "PRAGMA trusted_schema=OFF; PRAGMA query_only=ON; PRAGMA temp_store=MEMORY;";
            setup.ExecuteNonQuery();
            ct.ThrowIfCancellationRequested();
            return read(db);
        }
        catch (SqliteException) when (ct.IsCancellationRequested) { throw new OperationCanceledException(ct); }
    }
}
