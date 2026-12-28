namespace Diginsight.SmartDocs.Web.ContentSources;

/// <summary>
/// Where a content root keeps the objects SmartDocs reserves for itself beside the articles: the
/// publication marker, the search index and the stored renderings. None of them is ever content.
/// </summary>
public sealed record StorageLayout(string Name, string MarkerBlob, string SearchPrefix, string RenderRoot)
{
    /// <summary>The single reserved folder. Dot-prefixed, so file watchers and navigation ignore it.</summary>
    public const string Root = ".smartdocs";

    public static readonly StorageLayout Current =
        new("current", Root + "/revision.json", Root + "/search/v1", Root + "/render");

    internal static string ReleaseManifest(string revision) => $"{Root}/releases/{revision}/manifest.json";
    internal static string ContentRoot(string revision) => $"{Root}/content/{revision}/";
    internal static StorageLayout WithRenders(string revision) =>
        Current with { RenderRoot = $"{Root}/renders/{revision}" };

    /// <summary>
    /// The layout published before <see cref="Root"/> existed. Read only as a fallback for containers
    /// not yet republished; publishers delete it once they have committed <see cref="Current"/>.
    /// </summary>
    public static readonly StorageLayout Legacy =
        new("legacy", "_smartdocs/revision.json", "_smartdocs/search/v1", ".render");

    /// <summary>
    /// Top-level folders that are never content. The legacy names stay reserved after migration, so a
    /// leftover blob or folder can never be served as an article.
    /// </summary>
    public static IReadOnlyList<string> ReservedFolders { get; } = [Root, "_smartdocs", ".render"];

    /// <summary>
    /// True when a single path segment names a reserved folder. Trailing dots and spaces are dropped by
    /// some file systems, so <c>.smartdocs.</c> names <c>.smartdocs</c>.
    /// </summary>
    public static bool IsReservedSegment(string segment)
    {
        string trimmed = segment.TrimEnd('.', ' ');
        foreach (string reserved in ReservedFolders)
        {
            if (trimmed.Equals(reserved, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True when a container-relative name lies inside a reserved folder.</summary>
    public static bool IsReservedPath(string name)
    {
        string normalized = name.Replace('\\', '/').TrimStart('/');
        int slash = normalized.IndexOf('/');
        return IsReservedSegment(slash < 0 ? normalized : normalized[..slash]);
    }
}
