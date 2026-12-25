using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Services;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.Extensions.Logging.Abstractions;

namespace Diginsight.SmartDocs.Web.Search;

public sealed record SearchBuildSettings(
    [property: JsonPropertyName("spaceId")] string SpaceId,
    [property: JsonPropertyName("routeBase")] string RouteBase,
    [property: JsonPropertyName("mounts")] string[] Mounts,
    [property: JsonPropertyName("assetFolders")] string[] AssetFolders)
{
    [JsonIgnore]
    public string Fingerprint => Convert.ToHexStringLower(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new
    {
        spaceId = SpaceId,
        routeBase = NormalizeMount(RouteBase),
        mounts = AllMounts().Select(s => s.ToUpperInvariant()).Order(StringComparer.Ordinal),
        assetFolders = AllAssets().Select(s => s.ToUpperInvariant()).Order(StringComparer.Ordinal),
    })));

    internal static string NormalizeMount(string routeBase) => "/" + routeBase.Trim().Trim('/');
    internal IEnumerable<string> AllMounts() => Mounts.Append(RouteBase).Select(NormalizeMount)
        .Where(s => s != "/").Distinct(StringComparer.OrdinalIgnoreCase);
    internal HashSet<string> AllAssets() => new(NavRules.AssetFolderNames.Concat(AssetFolders), StringComparer.OrdinalIgnoreCase);
}

internal sealed class SearchCorpus
{
    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(SearchCorpus))) ?? NullLogger.Instance;

    private readonly string root;
    private readonly SpaceOptions current;
    private readonly SpaceRegistry spaces;
    private readonly HashSet<string> assets;
    private readonly Dictionary<string, FolderMeta> folders = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> keys = new(StringComparer.Ordinal);
    private readonly Dictionary<string, string?> folded = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> normalChildren = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> hasSubfolder = new(StringComparer.OrdinalIgnoreCase);

    internal SearchCorpus(string root, SearchBuildSettings settings)
    {
        if (string.IsNullOrWhiteSpace(settings.SpaceId) || settings.RouteBase is null || settings.Mounts is null ||
            settings.AssetFolders is null || settings.Mounts.Any(m => m is null) || settings.AssetFolders.Any(a => a is null))
            throw new InvalidDataException("Search settings require spaceId, routeBase, mounts and assetFolders.");
        this.root = Path.GetFullPath(root);
        GuardRoot(this.root);
        current = new SpaceOptions { Id = settings.SpaceId, Source = "FileSystem", RouteBase = SearchBuildSettings.NormalizeMount(settings.RouteBase) };
        assets = settings.AllAssets();
        var mounts = new List<SpaceOptions> { current };
        // We cannot prove a different space lacks a candidate from this inventory. Include a
        // possible root even on a prefix-only site: an explicit landing route is always safe.
        foreach (string mount in settings.AllMounts().Append("/"))
        {
            if (mount.Equals(current.RouteBase, StringComparison.OrdinalIgnoreCase)) continue;
            string id = "other-" + mounts.Count;
            if (id.Equals(current.Id, StringComparison.OrdinalIgnoreCase)) id += "-";
            mounts.Add(new SpaceOptions { Id = id, RouteBase = mount, Source = "FileSystem" });
        }
        foreach (SpaceOptions space in mounts)
            if (!space.IsRootMounted && !IsSafeName(space.NormalizedRouteBase.Trim('/')))
                throw new InvalidDataException("Invalid search mount.");
        spaces = new SpaceRegistry(mounts);
    }

    internal IEnumerable<string> EnumerateFiles(CancellationToken ct)
    {
        var todo = new Stack<(string Full, string Key)>();
        var parser = new MetadataParser();
        todo.Push((root, ""));
        while (todo.TryPop(out var dir))
        {
            ct.ThrowIfCancellationRequested();
            if ((File.GetAttributes(dir.Full) & FileAttributes.ReparsePoint) != 0) continue;
            // Look up only the canonical carrier. The normal inventory validation also rejects
            // retired/misnamed carriers. A hidden folder need not even enumerate its descendants.
            string metaPath = Path.Combine(dir.Full, MetadataParser.FileName);
            if (File.Exists(metaPath))
            {
                var file = new FileInfo(metaPath);
                if ((file.Attributes & FileAttributes.ReparsePoint) != 0 || file.Length > MetadataParser.MaxBytes)
                    throw new InvalidDataException("Unreadable metadata in search inventory.");
                MetadataOutcome meta = parser.Parse(File.ReadAllBytes(metaPath), dir.Key.Length == 0);
                if (meta.Document is null) throw new InvalidDataException("Invalid metadata in search inventory.");
                if (meta.Document.Navigation.Hidden)
                {
                    yield return dir.Key.Length == 0 ? MetadataParser.FileName : dir.Key + "/" + MetadataParser.FileName;
                    continue;
                }
            }
            foreach (FileSystemInfo entry in new DirectoryInfo(dir.Full).EnumerateFileSystemInfos())
            {
                ct.ThrowIfCancellationRequested();
                string name = entry.Name;
                string key = dir.Key.Length == 0 ? name : dir.Key + "/" + name;
                bool folder = (entry.Attributes & FileAttributes.Directory) != 0;
                if (folder)
                {
                    if ((entry.Attributes & FileAttributes.ReparsePoint) == 0 && IsSafeName(name) &&
                        !ExcludedFolder(name, dir.Key.Length == 0) && Owns(key))
                        todo.Push((entry.FullName, key));
                }
                else if (MetadataFiles.IsCarrierKey(name) ||
                    (NavRules.IsMarkdown(name) && IsSafeName(name)))
                {
                    // A linked .md may shadow a legitimate landing page. Keep its *name* as
                    // candidate evidence, but never open a reparse point below the configured root.
                    yield return key;
                }
            }
        }
    }

    internal async Task LoadAsync(IEnumerable<string> inventory, Action<string> warn, CancellationToken ct)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        var metadata = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string name in inventory)
        {
            ct.ThrowIfCancellationRequested();
            string key = name.Replace('\\', '/');
            string[] segments = key.Split('/');
            if (!NavRules.IsMarkdown(segments[^1]) && !MetadataFiles.IsCarrierKey(segments[^1])) continue;
            if (segments.SkipLast(1).Where((s, i) => ExcludedFolder(s, i == 0)).Any()) continue;
            if (!IsSafeKey(key))
            {
                if (MetadataFiles.IsCarrierKey(key)) throw new InvalidDataException("Unsafe metadata name in the search inventory.");
                warn($"Skipping unsafe search source: {key}");
                continue;
            }
            if (!Owns(key))
            {
                warn($"Skipping a search source shadowed by another mount: {key}");
                continue;
            }
            string parent = Folder(key);
            for (string dir = parent; dir.Length != 0; dir = Folder(dir)) hasSubfolder.Add(Folder(dir));
            if (MetadataFiles.IsCarrierKey(key)) { metadata.Add(key); continue; }
            if (!keys.Add(key)) continue;
            if (!folded.TryAdd(key, key)) folded[key] = null;
            if (!NavRules.IsExcludedName(segments[^1]) && !NavRules.IsIndexName(key))
                normalChildren[parent] = normalChildren.GetValueOrDefault(parent) + 1;
        }

        var parser = new MetadataParser();
        foreach (string key in metadata.OrderBy(k => k.Count(c => c == '/')))
        {
            ct.ThrowIfCancellationRequested();
            string folder = Folder(key);
            if (folder.Length != 0 && IsHiddenAncestor(folder)) continue;
            if (Path.GetFileName(key) != MetadataParser.FileName)
                throw new InvalidDataException($"Private metadata must use its canonical name: {key}");
            string full = SafeFile(root, key) ?? throw new InvalidDataException($"Linked metadata is not searchable: {key}");
            if (new FileInfo(full).Length > MetadataParser.MaxBytes) throw new InvalidDataException($"Oversize search metadata: {key}");
            MetadataOutcome parsed = parser.Parse(await File.ReadAllBytesAsync(full, ct), folder.Length == 0);
            if (parsed.Document is not { } document || !folders.TryAdd(folder, document.Navigation))
                throw new InvalidDataException($"Invalid or ambiguous metadata for search: {key}");
        }
    }

    private bool IsHiddenAncestor(string folder)
    {
        while (true)
        {
            if (folders.GetValueOrDefault(folder)?.Hidden == true) return true;
            if (folder.Length == 0) return false;
            folder = Folder(folder);
        }
    }

    internal IEnumerable<(string Key, string Mounted, string Full, string Route, string Breadcrumb, string Fallback, SortTuple[] NavPath)> Articles(Action<string> warn, CancellationToken ct)
    {
        foreach (string key in keys.Order(StringComparer.Ordinal))
        {
            ct.ThrowIfCancellationRequested();
            if (NavRules.IsExcludedName(Path.GetFileName(key))) continue;
            string folder = Folder(key);
            var crumbs = new List<string>();
            var navPath = new List<SortTuple>();
            bool hidden = folders.GetValueOrDefault("")?.Hidden == true;
            string prefix = "";
            foreach (string segment in folder.Split('/', StringSplitOptions.RemoveEmptyEntries))
            {
                prefix = prefix.Length == 0 ? segment : prefix + "/" + segment;
                FolderMeta? meta = folders.GetValueOrDefault(prefix);
                hidden |= meta?.Hidden == true;
                crumbs.Add(meta?.Label ?? NavRules.Label(segment));
                // The same sibling key the menu sorts by: a folder's metadata order, else its name.
                navPath.Add(meta?.Order is double order
                    ? new SortTuple(0, order, segment.ToLowerInvariant())
                    : NavRules.SortKey(segment));
            }
            // An index/readme page is its folder's own link, ahead of the folder's children.
            navPath.Add(NavRules.IsIndexName(key) ? new SortTuple(-1, 0, string.Empty) : NavRules.SortKey(Path.GetFileName(key)));
            if (hidden) continue;
            if (key.EndsWith(".qmd", StringComparison.OrdinalIgnoreCase))
            {
                warn($"Skipping .qmd (no page candidate): {key}");
                continue;
            }

            string? route = Routes(key).FirstOrDefault(r => Wins(r, key, false) && Wins(r, key, true));
            if (route is null || SafeFile(root, key) is not { } full)
            {
                warn($"Skipping a linked or unresolvable search source: {key}");
                continue;
            }
            bool collapsed = normalChildren.GetValueOrDefault(folder) == 1 && !hasSubfolder.Contains(folder);
            string fallback = (NavRules.IsIndexName(key) || collapsed) && crumbs.Count != 0
                ? crumbs[^1] : NavRules.Label(Path.GetFileNameWithoutExtension(key));
            yield return (key, SpaceRegistry.ToRoute(current, key).Trim('/'), full, route, string.Join(" › ", crumbs), fallback, navPath.ToArray());
        }
    }

    /// <summary>Depth-first menu order: compare sibling keys level by level, as the menu sorts each level.</summary>
    internal static int CompareNavPaths(SortTuple[] x, SortTuple[] y)
    {
        for (int i = 0; i < Math.Min(x.Length, y.Length); i++)
        {
            int c = x[i].Group.CompareTo(y[i].Group);
            if (c == 0) c = x[i].Num.CompareTo(y[i].Num);
            if (c == 0) c = string.CompareOrdinal(x[i].Text, y[i].Text);
            if (c != 0) return c;
        }
        return x.Length.CompareTo(y.Length);
    }

    private static IEnumerable<string> Routes(string key)
    {
        // index/readme/overview can represent a folder. If a sibling wins there, the article's
        // own route can still represent its real content; never advance past a hidden winner.
        if (NavRules.IsIndexName(key) || Path.GetFileName(key).Equals("overview.md", StringComparison.OrdinalIgnoreCase))
            yield return NavRules.Route(Folder(key));
        yield return NavRules.Route(key);
        yield return key;
    }

    private bool Wins(string route, string key, bool foldCase)
    {
        string mounted = SpaceRegistry.ToRoute(current, route).Trim('/');
        if (!Owns(mounted, alreadyMounted: true)) return false;
        foreach (string candidate in PageLoader.Candidates(mounted))
        {
            if (!spaces.TryResolve(candidate, out SpaceOptions owner, out string inner) || owner != current) return false;
            if (foldCase)
            {
                if (folded.TryGetValue(inner, out string? found)) return found == key;
            }
            else if (keys.Contains(inner)) return inner == key;
        }
        return false;
    }

    private bool Owns(string key, bool alreadyMounted = false) =>
        spaces.TryResolve(alreadyMounted ? key : SpaceRegistry.ToRoute(current, key), out SpaceOptions owner, out _) && owner == current;

    private bool ExcludedFolder(string name, bool atRoot) =>
        NavRules.IsExcludedName(name) || assets.Contains(name) || NavRules.IsInfrastructure(name, true, atRoot) || MetadataFiles.IsCarrierKey(name);

    private static string Folder(string key) => key.LastIndexOf('/') is int slash && slash >= 0 ? key[..slash] : "";

    private static bool IsSafeName(string segment) =>
        segment.Length > 0 && segment[^1] is not ('.' or ' ') && !segment.Any(char.IsControl) &&
        segment.IndexOfAny([':', '<', '>', '"', '|', '?', '*', '%', '/', '\\']) < 0 &&
        ContentKeyGuard.IsSafe(segment);

    private static bool IsSafeKey(string key) => key.Split('/').All(IsSafeName);

    private static void GuardRoot(string root)
    {
        if ((File.GetAttributes(root) & (FileAttributes.ReparsePoint | FileAttributes.Directory)) != FileAttributes.Directory)
            throw new InvalidDataException("Search source root must be a non-linked directory.");
    }

    internal static string? SafeFile(string root, string key)
    {
        GuardRoot(root);
        string full = root;
        foreach (string segment in key.Split('/'))
        {
            full = Path.Combine(full, segment);
            if ((File.GetAttributes(full) & FileAttributes.ReparsePoint) != 0) return null;
        }
        return full;
    }
}
