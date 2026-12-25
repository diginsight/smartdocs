namespace Diginsight.SmartDocs.Web.Search;

/// <summary>Budgets the actual static resources, not just the database. Never touched on page entry.</summary>
public sealed class SearchClientAssets(IWebHostEnvironment environment, IConfiguration configuration)
{
    private const long ColdBudget = 1024 * 1024;
    private static readonly string[] Files = ["js/search-client.mjs", "js/search-worker.mjs",
        "js/vendor/sqlite-3.54.1/sqlite3.mjs", "js/vendor/sqlite-3.54.1/sqlite3.wasm"];

    private readonly Lazy<long> compressedBytes = new(() =>
    {
        // The SDK's editable-assets handler rewrites even a negotiated .gz with CompressionLevel.NoCompression.
        bool buildOutput = File.Exists(Path.Combine(AppContext.BaseDirectory, environment.ApplicationName + ".staticwebassets.runtime.json"));
        if (configuration.GetValue<bool?>("ReloadStaticAssetsAtRuntime") ?? (environment.IsDevelopment() || buildOutput))
            return ColdBudget;

        long bytes = 0;
        foreach (string name in Files)
        {
            var file = environment.WebRootFileProvider.GetFileInfo(name + ".gz");
            if (!file.Exists || file.Length <= 0) return ColdBudget;
            bytes += file.Length;
        }
        return bytes;
    });

    public bool Fits(HttpRequest request, long encodedIndexBytes) => encodedIndexBytes <= ColdBudget - compressedBytes.Value &&
        request.GetTypedHeaders().AcceptEncoding.Any(e => e.Value.Equals("gzip", StringComparison.OrdinalIgnoreCase) && e.Quality != 0);
}
