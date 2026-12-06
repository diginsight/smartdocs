using System.Diagnostics;
using Diginsight.SmartDocs.Web.Search;
using Diginsight.SmartDocs.Web.Shared.Search;
using static MetadataRegressionChecks;

internal static class SearchCapacityCheck
{
    public static async Task RunAsync(int count)
    {
        DirectoryInfo temp = Directory.CreateTempSubdirectory("smartdocs-search-capacity-");
        try
        {
            string source = temp.CreateSubdirectory("source").FullName, output = temp.CreateSubdirectory("out").FullName;
            var settings = new SearchBuildSettings("capacity", "/", [], []);
            long sourceBytes = 0;
            for (int i = 0; i < count; i++)
            {
                string folder = Path.Combine(source, $"chapter-{i / 500:D4}");
                if (i % 500 == 0) Directory.CreateDirectory(folder);
                string text = $"# Module {i:D6}\n\n## Commissioning\n\nSet input channel{i:D6} before starting the controller.\n";
                File.WriteAllText(Path.Combine(folder, $"module-{i:D6}.md"), text);
                sourceBytes += text.Length;
            }
            Console.WriteLine($"Staged {count:N0} synthetic articles ({sourceBytes:N0} source bytes).");
            long started = Stopwatch.GetTimestamp();
            var artifact = await SearchIndexBuilder.BuildAsync(source, SearchIndexBuilder.EnumerateFiles(source, settings, default),
                settings, output, m => throw new InvalidOperationException(m), default);
            Assert(artifact.Articles == count, "Benchmark must include every generated article.");
            Console.WriteLine($"Build {Stopwatch.GetElapsedTime(started).TotalSeconds:F1} s; {artifact.Articles} articles, " +
                $"{artifact.Sections} sections; decoded {artifact.DecodedBytes} B, gzip {artifact.EncodedBytes} B; " +
                $"peak process working set {Process.GetCurrentProcess().PeakWorkingSet64} B.");
            foreach (string query in new[] { $"channel{count - 1:D6}", "commissioning", "controller", "commiss" })
            {
                if (!SearchExpression.TryParse(query, out var expression)) throw new InvalidOperationException("Benchmark query rejected.");
                var ms = new List<double>();
                for (int i = 0; i < 21; i++)
                {
                    started = Stopwatch.GetTimestamp();
                    var hits = SearchIndexReader.Query(Path.Combine(output, "index.sqlite"), expression!, default);
                    Assert(hits.Length > 0, "Benchmark query must match.");
                    double elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                    if (i == 0) Console.WriteLine($"First native query ({query}): {elapsed:F2} ms.");
                    else ms.Add(elapsed);
                }
                Console.WriteLine($"Warm native query ({query}), n=20 p95={ms.Order().ElementAt(18):F2} ms.");
            }
        }
        finally { temp.Delete(true); }
    }
}
