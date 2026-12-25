using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Rendering;
using Diginsight.SmartDocs.Web.Shared.Search;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;

namespace Diginsight.SmartDocs.Web.Search;

public sealed record SearchArtifact(
    [property: JsonPropertyName("schema")] int Schema,
    [property: JsonPropertyName("rules")] string Rules,
    [property: JsonPropertyName("pipeline")] string Pipeline,
    [property: JsonPropertyName("spaceId")] string SpaceId,
    [property: JsonPropertyName("configHash")] string ConfigHash,
    [property: JsonPropertyName("sha256")] string Sha256,
    [property: JsonPropertyName("encodedBytes")] long EncodedBytes,
    [property: JsonPropertyName("decodedBytes")] long DecodedBytes,
    [property: JsonPropertyName("articles")] int Articles,
    [property: JsonPropertyName("sections")] int Sections);

public static class SearchIndexBuilder
{
    public const int Schema = 1;
    public const int ApplicationId = 0x53445331; // SDS1
    public const string Rules = "smartdocs-search/v1-markdig-toc-unicode61-technical1-rank3-title-nav";
    public const long DefaultMaxBytes = 536870912;
    internal const string ArticlesTable = "CREATE TABLE articles(articleId INTEGER PRIMARY KEY, route TEXT NOT NULL UNIQUE, breadcrumb TEXT NOT NULL, title TEXT NOT NULL, exactTitle TEXT NOT NULL, navOrder INTEGER NOT NULL)";
    internal const string SectionsTable = "CREATE TABLE sections(sectionId INTEGER PRIMARY KEY, articleId INTEGER NOT NULL REFERENCES articles, ordinal INTEGER NOT NULL, anchor TEXT, heading TEXT, exactHeading TEXT, UNIQUE(articleId, ordinal))";
    internal const string PostingsTable = "CREATE VIRTUAL TABLE postings USING fts5(title, heading, body, tokenize='unicode61 remove_diacritics 2 tokenchars ''_#''')";
    internal const string RankedTermsTable = "CREATE TABLE rankedTerms(expression TEXT NOT NULL, exact TEXT NOT NULL, position INTEGER NOT NULL, sectionId INTEGER NOT NULL REFERENCES sections, tier INTEGER NOT NULL, score REAL NOT NULL, excerpt TEXT NOT NULL, PRIMARY KEY(expression,exact,position)) WITHOUT ROWID";

    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(SearchIndexBuilder))) ?? NullLogger.Instance;

    /// <summary>Physical source inventory only. No generated output or linked directory is traversed.</summary>
    public static IEnumerable<string> EnumerateFiles(string root, SearchBuildSettings settings, CancellationToken ct) =>
        new SearchCorpus(root, settings).EnumerateFiles(ct);

    public static Task<SearchArtifact> BuildAsync(string root, IEnumerable<string> names, SearchBuildSettings settings,
        string outputDir, Action<string> warn, CancellationToken ct, long maxIndexBytes = DefaultMaxBytes) =>
        BuildWithRendersAsync(root, names, settings, outputDir, warn, ct, null, maxIndexBytes);

    public static async Task<SearchArtifact> BuildWithRendersAsync(string root, IEnumerable<string> names, SearchBuildSettings settings,
        string outputDir, Action<string> warn, CancellationToken ct, string? renderDir, long maxIndexBytes = DefaultMaxBytes)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { settings.SpaceId, maxIndexBytes });

        ct.ThrowIfCancellationRequested();
        if (maxIndexBytes < 4096) throw new InvalidDataException("The search index byte budget is less than one SQLite page.");
        var corpus = new SearchCorpus(root, settings);
        await corpus.LoadAsync(names, warn, ct);
        var renderer = new MarkdigMarkdownRenderer();
        string pipeline = renderer.PipelineId!;
        Directory.CreateDirectory(outputDir);
        string stage = Path.Combine(outputDir, ".build-" + Guid.NewGuid().ToString("N") + ".sqlite");
        string gzip = stage + ".gz";
        int articles = 0, sections = 0;
        try
        {
            using (var db = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = stage, Pooling = false }.ToString()))
            {
                db.Open();
                using var interrupted = ct.Register(() => SQLitePCL.raw.sqlite3_interrupt(db.Handle!));
                Execute($"PRAGMA page_size=4096; PRAGMA max_page_count={Math.Min(uint.MaxValue - 1L, maxIndexBytes / 4096)};" +
                    $" PRAGMA journal_mode=OFF; PRAGMA temp_store=MEMORY; PRAGMA application_id={ApplicationId}; PRAGMA user_version={Schema};");
                using (var tx = db.BeginTransaction())
                {
                    Execute(ArticlesTable + ";" + SectionsTable + ";" + PostingsTable + ";" + RankedTermsTable + ";", tx);
                    using var article = Insert("INSERT INTO articles VALUES ($id,$route,$breadcrumb,$title,$exact,$navOrder)", tx);
                    using var section = Insert("INSERT INTO sections VALUES ($id,$article,$ordinal,$anchor,$heading,$exact)", tx);
                    using var posting = Insert("INSERT INTO postings(rowid,title,heading,body) VALUES ($id,$title,$heading,$body)", tx);
                    var navigation = new List<(int Id, SortTuple[] Path, string Key)>();
                    foreach (var entry in corpus.Articles(warn, ct))
                    {
                        ct.ThrowIfCancellationRequested();
                        if (new FileInfo(entry.Full).Length > maxIndexBytes)
                            throw new InvalidDataException("A search source exceeds the generation byte budget.");
                        byte[] source = await File.ReadAllBytesAsync(entry.Full, ct);
                        string markdown = Encoding.UTF8.GetString(source);
                        FrontMatterInfo head = FrontMatter.Parse(markdown);
                        if (head.Hidden) continue;
                        string contentDir = RenderedArtifacts.ContentDirOf(entry.Mounted);
                        RenderedPage page = await ReadRenderingAsync(renderDir, pipeline, entry.Key, entry.Mounted, source, ct)
                            ?? renderer.Render(markdown, contentDir);
                        int skipPrefix = FrontMatterPrefix(markdown, contentDir, page, renderer);
                        if (skipPrefix < 0) { warn($"Skipping ambiguous front matter: {entry.Key}"); continue; }
                        RenderedSearchText extracted = RenderedSearchText.Extract(page, head.Title, skipPrefix);
                        string title = head.Title ?? extracted.FirstHeading ?? entry.Fallback;
                        Write(article, ++articles, entry.Route, entry.Breadcrumb, title, SearchWords.ExactText(title), 0);
                        navigation.Add((articles, entry.NavPath, entry.Key));
                        for (int i = 0; i < extracted.Passages.Count; i++)
                        {
                            ct.ThrowIfCancellationRequested();
                            SearchPassage p = extracted.Passages[i];
                            Write(section, ++sections, articles, i, p.Anchor, p.Heading, p.Heading is null ? null : SearchWords.ExactText(p.Heading));
                            Write(posting, sections, i == 0 ? SearchWords.ForPostings(title) : null,
                                p.Heading is null ? null : SearchWords.ForPostings(p.Heading), SearchWords.ForPostings(p.Body));
                        }
                    }
                    WriteNavOrder(db, tx, navigation, ct);
                    Execute("INSERT INTO postings(postings) VALUES('optimize'); INSERT INTO postings(postings) VALUES('integrity-check');", tx);
                    SearchRankMaterializer.Populate(db, tx, sections, ct);
                    tx.Commit();
                }
                Execute("VACUUM");

                void Execute(string sql, SqliteTransaction? tx = null)
                {
                    using var cmd = db.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = sql;
                    cmd.ExecuteNonQuery();
                }

                SqliteCommand Insert(string sql, SqliteTransaction tx)
                {
                    var cmd = db.CreateCommand();
                    cmd.Transaction = tx;
                    cmd.CommandText = sql;
                    foreach (string name in sql[(sql.LastIndexOf('(') + 1)..^1].Split(','))
                        cmd.Parameters.Add(new SqliteParameter(name, DBNull.Value));
                    cmd.Prepare();
                    return cmd;
                }
            }

            long size = new FileInfo(stage).Length;
            if (size > maxIndexBytes) throw new InvalidDataException("Search index exceeds its configured byte budget.");
            SearchIndexReader.Verify(stage, articles, sections, ct);
            string digest;
            await using (var input = File.OpenRead(stage))
            {
                digest = Convert.ToHexStringLower(await SHA256.HashDataAsync(input, ct));
                input.Position = 0;
                await using var compressed = File.Create(gzip);
                await using var encoder = new GZipStream(compressed, CompressionLevel.Optimal);
                await input.CopyToAsync(encoder, ct);
            }
            long encoded = new FileInfo(gzip).Length;
            ct.ThrowIfCancellationRequested();
            File.Move(stage, Path.Combine(outputDir, "index.sqlite"), true);
            File.Move(gzip, Path.Combine(outputDir, "index.sqlite.gz"), true);
            activity?.SetOutput(new { articles, sections, encodedBytes = encoded, decodedBytes = size });
            return new(Schema, Rules, pipeline, settings.SpaceId, settings.Fingerprint, digest, encoded, size, articles, sections);
        }
        catch (SqliteException) when (ct.IsCancellationRequested) { throw new OperationCanceledException(ct); }
        finally
        {
            File.Delete(stage);
            File.Delete(gzip);
        }
    }

    private static void Write(SqliteCommand cmd, params object?[] values)
    {
        for (int i = 0; i < values.Length; i++) cmd.Parameters[i].Value = values[i] ?? DBNull.Value;
        cmd.ExecuteNonQuery();
    }

    /// <summary>
    /// Stores each indexed article's zero-based position in the menu's depth-first order
    /// (the space index is 0). Positions count only the pages actually indexed.
    /// </summary>
    private static void WriteNavOrder(SqliteConnection db, SqliteTransaction tx,
        List<(int Id, SortTuple[] Path, string Key)> navigation, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { navigation.Count });

        navigation.Sort((x, y) => SearchCorpus.CompareNavPaths(x.Path, y.Path) is int c && c != 0
            ? c : string.CompareOrdinal(x.Key, y.Key));
        using var update = db.CreateCommand();
        update.Transaction = tx;
        update.CommandText = "UPDATE articles SET navOrder = $order WHERE articleId = $id";
        var order = update.Parameters.Add("$order", SqliteType.Integer);
        var id = update.Parameters.Add("$id", SqliteType.Integer);
        update.Prepare();
        for (int i = 0; i < navigation.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            order.Value = i;
            id.Value = navigation[i].Id;
            update.ExecuteNonQuery();
        }
    }

    private static int FrontMatterPrefix(string markdown, string contentDir, RenderedPage page, MarkdigMarkdownRenderer renderer)
    {
        // Navigation accepts BOM/whitespace before YAML. Markdig may display it. Identify the
        // exact rendered prefix from just that header, never reparsing the body or inventing IDs.
        string leading = markdown.TrimStart('\uFEFF', ' ', '\r', '\n', '\t');
        if (leading.Length == markdown.Length || !leading.StartsWith("---", StringComparison.Ordinal)) return 0;
        int close = markdown.IndexOf("\n---", markdown.Length - leading.Length + 3, StringComparison.Ordinal);
        if (close < 0) return 0; // An ordinary horizontal rule, not a front-matter block.
        int nextLine = markdown.IndexOf('\n', close + 4);
        string htmlPrefix = renderer.Render(nextLine < 0 ? markdown : markdown[..(nextLine + 1)], contentDir).Html;
        return page.Html.StartsWith(htmlPrefix, StringComparison.Ordinal) ? htmlPrefix.Length : -1;
    }

    private static async Task<RenderedPage?> ReadRenderingAsync(string? dir, string pipeline, string key, string mounted, byte[] source, CancellationToken ct)
    {
        if (dir is null || RenderedArtifacts.PathFor(key, pipeline) is not { } name) return null;
        try
        {
            if (SearchCorpus.SafeFile(dir, name) is not { } full || new FileInfo(full).Length > RenderedArtifacts.MaxBytes) return null;
            RenderedArtifact? stored = RenderedArtifacts.TryParse(await File.ReadAllBytesAsync(full, ct));
            return stored is not null && RenderedArtifacts.Matches(stored, pipeline, mounted) &&
                stored.Header.SourceLength == source.LongLength && stored.Header.SourceMd5 == RenderedArtifacts.Md5Of(source)
                ? stored.Page : null;
        }
        catch (FileNotFoundException) { return null; }
        catch (DirectoryNotFoundException) { return null; }
    }
}
