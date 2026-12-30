using System.Text.RegularExpressions;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Diginsight.SmartDocs.Web.Desktop;

internal sealed partial class DesktopViewer
{
    private static readonly Regex Segment = new(@"\A[A-Za-z0-9][A-Za-z0-9._-]*\z");
    private readonly HashSet<string> stylesheets = new(StringComparer.Ordinal);

    private static DesktopViewer ReadCollection(string path, YamlMappingNode document)
    {
        CheckKeys(document, "collection", "version", "title", "spaces");
        string title = document.Children.TryGetValue("title", out var titleNode)
            ? Text(titleNode, "title") : Path.GetFileNameWithoutExtension(path);
        if (string.IsNullOrWhiteSpace(title))
            throw new InvalidDataException("Provide a nonblank collection title.");
        if (!document.Children.TryGetValue("spaces", out var list) || list is not YamlSequenceNode entries ||
            entries.Children.Count is < 1 or > 32)
            throw new InvalidDataException("Provide one to 32 entries under spaces.");

        var site = new Site { Version = 2, Title = title };
        var viewer = new DesktopViewer(site);
        string directory = Path.GetDirectoryName(path)!;
        for (int i = 0; i < entries.Children.Count; i++)
        {
            try
            {
                Space space = ReadEntry(entries.Children[i], directory, entries.Children.Count > 1);
                int conflict = site.Spaces.FindIndex(other =>
                    ContainsRoot(space.Root, other.Root) || ContainsRoot(other.Root, space.Root));
                if (conflict >= 0)
                    throw new InvalidDataException($"root overlaps entry {conflict + 1}. Select separate, non-nested folders.");
                site.Spaces.Add(space);
            }
            catch (Exception ex) when (ex is InvalidDataException or MetadataParser.MetadataFormatException or
                IOException or UnauthorizedAccessException or ArgumentException)
            {
                throw new InvalidDataException($"Entry {i + 1}: {ex.Message}", ex);
            }
        }

        // Decide all unnamed IDs together so two unlabelled checkouts named 'docs' are symmetric.
        var names = site.Spaces.Where(s => s.Id.Length == 0)
            .Select(s => Path.GetFileName(s.Root)).CountBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < site.Spaces.Count; i++)
        {
            Space space = site.Spaces[i];
            if (space.Id.Length == 0)
            {
                string name = Path.GetFileName(space.Root);
                space.Id = Segment.IsMatch(name) && names[name] == 1 ? name : $"space-{i + 1}";
            }
            space.RouteBase ??= "/" + space.Id;
            for (int j = 0; j < i; j++)
            {
                Space other = site.Spaces[j];
                if (other.Id.Equals(space.Id, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"Entries {j + 1} and {i + 1} share id '{space.Id}'. Supply distinct IDs.");
                if (string.Equals(other.RouteBase, space.RouteBase, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException($"Entries {j + 1} and {i + 1} share routeBase '{space.RouteBase}'. Supply distinct routes.");
            }
            if (!string.IsNullOrEmpty(space.StylesheetPath))
                viewer.stylesheets.Add("/_content" + space.RouteBase.TrimEnd('/') + "/" + space.StylesheetPath);
        }
        return viewer;
    }

    private static Space ReadEntry(YamlNode node, string directory, bool multiple)
    {
        if (node is not YamlMappingNode entry || !entry.Children.TryGetValue("root", out var rootNode))
            throw new InvalidDataException("Provide a mapping with a root folder.");
        string root = Text(rootNode, "root");
        if (Path.IsPathRooted(root) && !Path.IsPathFullyQualified(root))
            throw new InvalidDataException("Use a relative root or a fully qualified local drive path.");
        root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(root, directory));
        CheckLocalDrive(root);
        CheckRoot(root);
        SpacePresentation supplied = MetadataParser.ParseSpace(ToMetadata(entry, "space"));
        SpacePresentation? folder = ReadMetadata(root);
        ValidatePresentation(supplied);
        if (folder is not null)
            ValidatePresentation(folder);

        string? id = supplied.Id ?? folder?.Id;
        if (id is not null && !Segment.IsMatch(id))
            throw new InvalidDataException("Supply an id starting with a letter or digit and using only ASCII letters, digits, '.', '-' and '_'.");
        if (multiple && supplied.RouteBase == "/")
            throw new InvalidDataException("The index owns '/'. Set routeBase to a prefix such as '/guides'.");
        if (supplied.RoleScope is not null && folder?.RoleScope is not null &&
            !supplied.RoleScope.Equals(folder.RoleScope, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("roleScope conflicts with the folder policy. Omit it or match the folder.");

        return new Space
        {
            Root = root,
            Id = id ?? "",
            RouteBase = supplied.RouteBase ?? (multiple && folder?.RouteBase == "/" ? null : folder?.RouteBase),
            Title = supplied.Title ?? (string.IsNullOrWhiteSpace(folder?.Title) ? Path.GetFileName(root) : folder.Title),
            Icon = supplied.Icon ?? folder?.Icon,
            IconPath = Asset(supplied.IconPath ?? folder?.IconPath),
            StylesheetPath = Asset(supplied.StylesheetPath ?? folder?.StylesheetPath),
            Description = supplied.Description ?? folder?.Description,
            RepositoryUrl = supplied.RepositoryUrl ?? folder?.RepositoryUrl,
            DefaultTheme = supplied.DefaultTheme ?? folder?.DefaultTheme,
            AccentColor = supplied.AccentColor ?? folder?.AccentColor,
            AccentColorDark = supplied.AccentColorDark ?? folder?.AccentColorDark,
            HeaderColor = supplied.HeaderColor ?? folder?.HeaderColor,
            BodyColor = supplied.BodyColor ?? folder?.BodyColor,
            BodyColorDark = supplied.BodyColorDark ?? folder?.BodyColorDark,
            Options = supplied with
            {
                Access = string.IsNullOrEmpty(supplied.Access) ? folder?.Access : supplied.Access,
                AccessFileRequired = supplied.AccessFileRequired == true || folder?.AccessFileRequired == true,
                RoleScope = supplied.RoleScope ?? folder?.RoleScope,
                AllowGptBot = supplied.AllowGptBot ?? folder?.AllowGptBot,
                Search = new(supplied.Search?.Enabled ?? folder?.Search?.Enabled,
                    supplied.Search?.ClientEnabled ?? folder?.Search?.ClientEnabled,
                    supplied.Search?.ImmutableFileSystem ?? folder?.Search?.ImmutableFileSystem),
                Prerender = new(supplied.Prerender?.Enabled ?? folder?.Prerender?.Enabled,
                    supplied.Prerender?.WriteBack ?? folder?.Prerender?.WriteBack,
                    supplied.Prerender?.MinSourceBytes ?? folder?.Prerender?.MinSourceBytes)
            }
        };
    }

    private static string? Asset(string? path) => path?.Trim().Replace('\\', '/');

    private static void ValidatePresentation(SpacePresentation values)
    {
        if (!string.IsNullOrEmpty(values.DefaultTheme) &&
            !ThemeCatalog.Resolve(null).Any(theme => theme.Id == values.DefaultTheme))
            throw new InvalidDataException("Unknown defaultTheme. Use a desktop theme such as 'cosmo'.");
        foreach ((string field, string? path) in new[] { ("iconPath", Asset(values.IconPath)), ("stylesheetPath", Asset(values.StylesheetPath)) })
        {
            if (string.IsNullOrEmpty(path))
                continue;
            if (path.Contains(':') || path.Split('/').Any(s => s is "" or "." or ".." ||
                    s.EndsWith('.') || s.EndsWith(' ') || s.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) ||
                (field == "stylesheetPath" && !path.EndsWith(".css", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException($"Use a relative {field} inside the root folder, with a .css file for stylesheets.");
        }
    }

    private static string Text(YamlNode node, string key, bool allowEmpty = false)
    {
        if (node is not YamlScalarNode { Value: string text } scalar ||
            (!allowEmpty && string.IsNullOrWhiteSpace(text)) ||
            (scalar.Style == ScalarStyle.Plain && (text is "" or "~" || text.Equals("null", StringComparison.OrdinalIgnoreCase))))
            throw new InvalidDataException($"Supply a non-null scalar for {key}.");
        return text;
    }

    private static void CheckKeys(YamlMappingNode map, string section, params string[] allowed)
    {
        foreach (YamlNode key in map.Children.Keys)
        {
            string name = Text(key, section);
            if (!allowed.Contains(name))
                throw new InvalidDataException($"Remove unknown {section} key '{name}'.");
        }
    }

    // The manifest vocabulary is closed. Translate only its documented fields before using the
    // metadata value validators, which intentionally tolerate future folder attributes.
    private static YamlMappingNode ToMetadata(YamlMappingNode map, string section)
    {
        var result = new YamlMappingNode();
        foreach ((YamlNode key, YamlNode value) in map.Children)
        {
            string name = Text(key, section);
            if (section == "space" && (name == "root" || name.StartsWith("x-", StringComparison.Ordinal) && name.Length > 2))
                continue;
            string canonical = (section, name) switch
            {
                ("space", "id" or "title" or "description" or "icon" or "access" or "search" or "prerender") => name,
                ("space", "routeBase") => "route-base",
                ("space", "iconPath") => "icon-path",
                ("space", "stylesheetPath") => "stylesheet-path",
                ("space", "repositoryUrl") => "repository-url",
                ("space", "defaultTheme") => "default-theme",
                ("space", "accentColor") => "accent-color",
                ("space", "accentColorDark") => "accent-color-dark",
                ("space", "headerColor") => "header-color",
                ("space", "bodyColor") => "body-color",
                ("space", "bodyColorDark") => "body-color-dark",
                ("space", "allowGptBot") => "allow-gpt-bot",
                ("space", "accessFileRequired") => "access-file-required",
                ("space", "roleScope") => "role-scope",
                ("search" or "prerender", "enabled") => name,
                ("search", "clientEnabled") => "client-enabled",
                ("search", "immutableFileSystem") => "immutable-file-system",
                ("prerender", "writeBack") => "write-back",
                ("prerender", "minSourceBytes") => "min-source-bytes",
                _ => throw new InvalidDataException($"Remove unknown {section} key '{name}'.")
            };
            if (name is "search" or "prerender")
            {
                if (value is not YamlMappingNode group)
                    throw new InvalidDataException($"Supply a mapping for {name}.");
                result.Add(canonical, ToMetadata(group, name));
                continue;
            }
            string text = Text(value, name, name is not ("title" or "id" or "routeBase"));
            if (name == "routeBase" && text != "/" && (!text.StartsWith('/') || !Segment.IsMatch(text[1..])))
                throw new InvalidDataException("Use a routeBase such as '/guides' or '/'.");
            if (name == "id" && !Segment.IsMatch(text))
                throw new InvalidDataException("Use a single URL segment as id, for example 'example.guides'.");
            if ((section != "space" || name is "accessFileRequired" or "allowGptBot") &&
                value is not YamlScalarNode { Style: ScalarStyle.Plain })
                throw new InvalidDataException($"Use an unquoted boolean or integer for {name}.");
            result.Add(canonical, value);
        }
        return result;
    }

    private static SpacePresentation? ReadMetadata(string root)
    {
        string? incorrect = null;
        foreach (var file in new DirectoryInfo(root).EnumerateFileSystemInfos())
        {
            if (file.Name == MetadataParser.FileName)
            {
                var outcome = new MetadataParser().Parse(ReadLocalFile(file.FullName, MetadataParser.MaxBytes), isContentRoot: true);
                if (outcome.Status != MetadataStatus.Valid)
                    throw new InvalidDataException($"Correct metadata.yml: {outcome.Problem}");
                return outcome.Document?.Space;
            }
            if (file is FileInfo && MetadataFiles.IsCarrierKey(file.Name))
                incorrect = file.Name;
        }
        if (incorrect is not null)
            throw new InvalidDataException($"Convert '{incorrect}' to versioned metadata.yml.");
        return null;
    }

    private static byte[] ReadLocalFile(string path, int limit)
    {
        if (!IsReadable(Path.GetDirectoryName(path)!, path))
            throw new InvalidDataException($"Choose an existing file without links or junctions: {path}");
        try
        {
            using FileStream stream = File.OpenRead(path);
            var buffer = new byte[limit + 1];
            int count = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
            if (count > limit)
                throw new InvalidDataException($"Reduce {Path.GetFileName(path)} to at most {limit} bytes.");
            return buffer[..count];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidDataException($"Cannot read '{Path.GetFileName(path)}'. Check its location, permissions and file locks.", ex);
        }
    }

    private static void CheckLocalDrive(string path)
    {
        if (path.StartsWith(@"\\", StringComparison.Ordinal) ||
            (OperatingSystem.IsWindows() && new DriveInfo(path).DriveType == DriveType.Network))
            throw new InvalidDataException("Choose a local drive, not a network or device path.");
    }

    private static bool ContainsRoot(string parent, string child) =>
        parent.Equals(child, StringComparison.OrdinalIgnoreCase) ||
        child.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
}
