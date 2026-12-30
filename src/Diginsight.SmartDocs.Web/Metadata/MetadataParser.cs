using System.Collections.Immutable;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Shared.Navigation;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.Extensions.Logging.Abstractions;
using YamlDotNet.Core;
using YamlDotNet.RepresentationModel;

namespace Diginsight.SmartDocs.Web.Metadata;

/// <summary>Parses one complete metadata file and validates its scope and access policy.</summary>
public sealed class MetadataParser : IMetadataDocumentParser
{
    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(MetadataParser))) ?? NullLogger.Instance;

    public const string FileName = "metadata.yml";
    public const string Schema = "smartdocs-metadata/v1";
    public const int MaxBytes = AccessFile.MaxBytes;

    private static readonly IReadOnlyDictionary<string, string> NavigationKeys =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["label"] = "label", ["nav-label"] = "label",
            ["short"] = "short", ["nav-short"] = "short",
            ["icon"] = "icon", ["nav-icon"] = "icon",
            ["order"] = "order", ["nav-order"] = "order",
            ["hidden"] = "hidden", ["nav-hidden"] = "hidden",
            ["topbar-hidden"] = "topbar-hidden", ["nav-topbar-hidden"] = "topbar-hidden", ["hidden-topbar"] = "topbar-hidden",
            ["topbar-align"] = "topbar-align", ["nav-topbar-align"] = "topbar-align",
            ["article-count"] = "article-count", ["nav-article-count"] = "article-count", ["articles"] = "article-count",
            ["latest-article"] = "latest-article", ["nav-latest-article"] = "latest-article", ["updated"] = "latest-article",
        };

    private static readonly HashSet<string> RepositoryKeys = new(StringComparer.Ordinal)
    {
        "id", "visibility", "internal_peer", "deliberately_public",
    };

    private static readonly HashSet<string> PeerKeys = new(StringComparer.Ordinal)
    {
        "id", "path_env", "default_relative_path", "mirror_strategy", "suffix", "on_missing", "alias_registry",
    };

    private static readonly HashSet<string> AccessKeys = new(StringComparer.Ordinal)
    {
        "permissions", "requires", "roles",
    };

    private static readonly HashSet<string> SpaceKeys = new(StringComparer.Ordinal)
    {
        "title", "icon", "icon-path", "stylesheet-path", "description", "repository-url", "default-theme",
        "accent-color", "accent-color-dark", "header-color", "body-color", "body-color-dark",
        "id", "route-base", "allow-gpt-bot", "access", "access-file-required", "role-scope", "prerender", "search",
    };

    // Compared without case, '-' or '_'. Storage stays with the deployment. Identity and access keys must use
    // their exact spelling, because ignoring a misspelled one would mount or expose the space differently.
    private static readonly HashSet<string> DeploymentOwnedSpaceKeys = new(StringComparer.Ordinal)
    {
        "source", "blob", "filesystem",
    };

    private static readonly IReadOnlyDictionary<string, string> StrictSpaceKeys =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["id"] = "id", ["routebase"] = "route-base", ["allowgptbot"] = "allow-gpt-bot",
            ["access"] = "access", ["accessfilerequired"] = "access-file-required", ["rolescope"] = "role-scope",
        };

    private static readonly HashSet<string> ReservedNavigationKeys = new(StringComparer.OrdinalIgnoreCase)
    {
        "schema", "access", "repository", "space", "permissions", "requires", "roles",
        "id", "visibility", "internal_peer", "deliberately_public",
    };

    public static bool IsReservedNavigationKey(string key) => ReservedNavigationKeys.Contains(key);

    public MetadataOutcome Parse(byte[] bytes, bool isContentRoot)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { isContentRoot });

        ArgumentNullException.ThrowIfNull(bytes);
        string fingerprint = Convert.ToHexStringLower(SHA256.HashData(bytes));
        if (bytes.Length > MaxBytes)
        {
            activity?.SetOutput(new { status = MetadataStatus.Invalid });
            return MetadataOutcome.Invalid($"Metadata exceeds the {MaxBytes}-byte limit.", fingerprint);
        }

        try
        {
            string text = new UTF8Encoding(false, true).GetString(bytes);
            var yaml = new YamlStream();
            yaml.Load(new StringReader(text));
            if (yaml.Documents.Count != 1 || yaml.Documents[0].RootNode is not YamlMappingNode rootNode)
            {
                throw new MetadataFormatException("Metadata must contain one YAML mapping document.");
            }

            Dictionary<string, YamlNode> root = Mapping(rootNode, "metadata", StringComparer.OrdinalIgnoreCase);
            if (!root.TryGetValue("schema", out YamlNode? schemaNode) ||
                Scalar(schemaNode, "schema") != Schema)
            {
                throw new MetadataFormatException($"The supported metadata schema is '{Schema}'.");
            }

            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach ((string key, YamlNode node) in root)
            {
                // Unknown fields are skipped so an older host keeps serving content written for a newer one.
                // Known and reserved names stay strict, so a mis-cased or misplaced policy still fails closed.
                NavigationKeys.TryGetValue(key, out string? canonical);
                if (canonical is null && !ReservedNavigationKeys.Contains(key))
                {
                    continue;
                }

                if (!key.Equals(key.ToLowerInvariant(), StringComparison.Ordinal))
                {
                    throw new MetadataFormatException("Versioned metadata keys must use their documented lowercase spelling.");
                }

                if (key is "schema" or "access" or "repository" or "space")
                {
                    continue;
                }

                if (canonical is null)
                {
                    throw new MetadataFormatException($"Reserved key '{Safe(key)}' is not allowed at the top level.");
                }
                if (!aliases.Add(canonical))
                {
                    throw new MetadataFormatException($"Multiple aliases specify '{canonical}'.");
                }

                string? value = Scalar(node, key);
                if (value is not null)
                {
                    ValidateNavigation(canonical, value);
                }

                values[key.ToLowerInvariant()] = value ?? string.Empty;
            }

            RepositoryMetadata? repository = null;
            AccessFile? access = null;
            SpacePresentation? space = null;
            if (root.TryGetValue("space", out YamlNode? spaceNode))
            {
                if (!isContentRoot)
                    throw new MetadataFormatException("'space' is supported only at a space's content root.");
                space = ParseSpace(spaceNode);
            }
            if (root.TryGetValue("repository", out YamlNode? repositoryNode))
            {
                if (!isContentRoot)
                {
                    throw new MetadataFormatException("'repository' is supported only at the root.");
                }

                repository = ParseRepository(repositoryNode);
            }

            if (root.TryGetValue("access", out YamlNode? accessNode))
            {
                if (!isContentRoot)
                {
                    throw new MetadataFormatException("'access' is supported only at a space's content root.");
                }

                access = ParseAccess(accessNode, fingerprint);
            }

            FolderMeta navigation = FolderMeta.FromValues(values) with
            {
                Values = values.ToImmutableDictionary(StringComparer.OrdinalIgnoreCase),
            };

            activity?.SetOutput(new { status = MetadataStatus.Valid, hasRepository = repository is not null, hasAccess = access is not null });
            return MetadataOutcome.Valid(new MetadataDocument(
                Schema, navigation, repository, access, fingerprint, space));
        }
        catch (MetadataFormatException ex)
        {
            activity?.SetOutput(new { status = MetadataStatus.Invalid });
            return MetadataOutcome.Invalid(ex.Message, fingerprint);
        }
        catch (YamlException ex)
        {
            activity?.SetOutput(new { status = MetadataStatus.Invalid });
            return MetadataOutcome.Invalid(
                $"Invalid YAML at line {ex.Start.Line}, column {ex.Start.Column}: {Safe(ex.Message)}", fingerprint);
        }
        catch (DecoderFallbackException)
        {
            activity?.SetOutput(new { status = MetadataStatus.Invalid });
            return MetadataOutcome.Invalid("Metadata must be valid UTF-8.", fingerprint);
        }
        catch (ArgumentException ex)
        {
            activity?.SetOutput(new { status = MetadataStatus.Invalid });
            return MetadataOutcome.Invalid($"Invalid YAML mapping: {Safe(ex.Message)}", fingerprint);
        }
    }

    private static RepositoryMetadata ParseRepository(YamlNode node)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        Dictionary<string, YamlNode> fields = Mapping(node, "repository", StringComparer.Ordinal);
        RejectUnknown(fields, RepositoryKeys, "repository");
        var peer = ImmutableDictionary.CreateBuilder<string, string?>(StringComparer.Ordinal);
        if (fields.TryGetValue("internal_peer", out YamlNode? peerNode))
        {
            Dictionary<string, YamlNode> peerFields = Mapping(peerNode, "repository.internal_peer", StringComparer.Ordinal);
            RejectUnknown(peerFields, PeerKeys, "repository.internal_peer");
            foreach ((string key, YamlNode value) in peerFields)
            {
                peer[key] = Scalar(value, $"repository.internal_peer.{key}");
            }
        }

        ImmutableArray<string> publicValues = fields.TryGetValue("deliberately_public", out YamlNode? publicNode)
            ? Sequence(publicNode, "repository.deliberately_public").Select((item, index) =>
                Scalar(item, $"repository.deliberately_public[{index}]")
                ?? throw new MetadataFormatException("'repository.deliberately_public' entries must be strings.")).ToImmutableArray()
            : [];
        activity?.SetOutput(new { internalPeerCount = peer.Count, deliberatelyPublicCount = publicValues.Length });
        return new RepositoryMetadata(
            OptionalScalar(fields, "id"),
            OptionalScalar(fields, "visibility"),
            peer.ToImmutable(),
            publicValues);
    }

    internal static bool IsHexColor(string value) => Regex.IsMatch(value, @"\A#(?:[0-9a-fA-F]{3}){1,2}\z");

    internal static SpacePresentation ParseSpace(YamlNode node)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        Dictionary<string, YamlNode> fields = Mapping(node, "space", StringComparer.Ordinal);
        RejectSpaceKeys(fields);
        string? repositoryUrl = OptionalScalar(fields, "repository-url");
        if (!string.IsNullOrEmpty(repositoryUrl) &&
            (!Uri.TryCreate(repositoryUrl, UriKind.Absolute, out Uri? uri) ||
             uri.Scheme is not ("http" or "https")))
            throw new MetadataFormatException("'space.repository-url' must be an HTTP(S) URL.");

        string? id = OptionalScalar(fields, "id");
        if (fields.ContainsKey("id") && (string.IsNullOrWhiteSpace(id) || id.Any(char.IsControl)))
            throw new MetadataFormatException("'space.id' must be a non-empty identifier without control characters.");

        string? routeBase = OptionalScalar(fields, "route-base");
        if (routeBase is not null)
        {
            string segment = routeBase.Trim().Trim('/');
            if (segment.Length > 0 && (!char.IsAsciiLetterOrDigit(segment[0]) ||
                segment.Any(static c => !char.IsAsciiLetterOrDigit(c) && c is not ('.' or '-' or '_'))))
                throw new MetadataFormatException(
                    "'space.route-base' must be '/' or one path segment of letters, digits, '.', '-' or '_' that starts with a letter or digit.");
            routeBase = segment.Length == 0 ? "/" : "/" + segment;
        }

        string? Color(string key)
        {
            string? value = OptionalScalar(fields, key);
            if (value is not null && !IsHexColor(value))
                throw new MetadataFormatException($"'space.{key}' must be a #rgb or #rrggbb hex colour.");
            return value;
        }

        string? access = OptionalScalar(fields, "access");
        if (!SiteAuthorizationOptions.IsAcceptedRequirement(access))
            throw new MetadataFormatException(
                $"'space.access' accepts only an empty value or '{SiteAuthorizationOptions.Authenticated}'.");
        access = string.IsNullOrWhiteSpace(access) ? (access is null ? null : string.Empty) : SiteAuthorizationOptions.Authenticated;

        string? roleScope = OptionalScalar(fields, "role-scope");
        if (roleScope?.Any(char.IsControl) == true)
            throw new MetadataFormatException("'space.role-scope' must not contain control characters.");

        var space = new SpacePresentation(
            OptionalScalar(fields, "title"), OptionalScalar(fields, "icon"),
            OptionalScalar(fields, "icon-path"), OptionalScalar(fields, "stylesheet-path"),
            OptionalScalar(fields, "description"), repositoryUrl,
            OptionalScalar(fields, "default-theme"),
            Color("accent-color"), Color("accent-color-dark"),
            id?.Trim(), routeBase, OptionalBoolean(fields, "allow-gpt-bot"), access,
            OptionalBoolean(fields, "access-file-required"),
            string.IsNullOrWhiteSpace(roleScope) ? null : roleScope.Trim(),
            fields.TryGetValue("prerender", out YamlNode? prerender) ? ParsePrerender(prerender) : null,
            fields.TryGetValue("search", out YamlNode? search) ? ParseSearch(search) : null,
            HeaderColor: Color("header-color"),
            BodyColor: Color("body-color"),
            BodyColorDark: Color("body-color-dark"));
        activity?.SetOutput(new { space.Id, space.RouteBase, space.Access, space.AccessFileRequired });
        return space;
    }

    private static SpacePrerenderMetadata ParsePrerender(YamlNode node)
    {
        const string path = "space.prerender";
        var fields = Mapping(node, path, StringComparer.Ordinal);
        CheckOptionSpelling(fields, path, "enabled", "write-back", "min-source-bytes");
        long? minimum = null;
        if (OptionalScalar(fields, "min-source-bytes") is string text)
        {
            if (!long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out long bytes) || bytes < 0)
                throw new MetadataFormatException("'space.prerender.min-source-bytes' must be a non-negative 64-bit integer.");
            minimum = bytes;
        }

        return new(OptionalBoolean(fields, "enabled", path), OptionalBoolean(fields, "write-back", path), minimum);
    }

    private static SpaceSearchMetadata ParseSearch(YamlNode node)
    {
        const string path = "space.search";
        var fields = Mapping(node, path, StringComparer.Ordinal);
        CheckOptionSpelling(fields, path, "enabled", "client-enabled", "immutable-file-system");
        return new(OptionalBoolean(fields, "enabled", path), OptionalBoolean(fields, "client-enabled", path),
            OptionalBoolean(fields, "immutable-file-system", path));
    }

    private static void CheckOptionSpelling(Dictionary<string, YamlNode> fields, string path, params string[] known)
    {
        foreach (string key in fields.Keys)
        {
            if (known.Contains(key.ToLowerInvariant()) && !known.Contains(key))
                throw new MetadataFormatException($"'{path}.{Safe(key)}' must use its documented lowercase spelling.");
        }
    }

    private static bool? OptionalBoolean(Dictionary<string, YamlNode> fields, string key, string path = "space")
    {
        string? value = fields.TryGetValue(key, out YamlNode? node) ? Scalar(node, $"{path}.{key}") : null;
        if (value is null)
            return null;
        return bool.TryParse(value.Trim(), out bool result)
            ? result
            : throw new MetadataFormatException($"'{path}.{key}' must be true or false.");
    }

    private static AccessFile ParseAccess(YamlNode node, string fingerprint)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { fingerprint });

        Dictionary<string, YamlNode> fields = Mapping(node, "access", StringComparer.Ordinal);
        RejectUnknown(fields, AccessKeys, "access");

        Dictionary<string, string?>? permissions = null;
        if (fields.TryGetValue("permissions", out YamlNode? permissionsNode) && !IsNull(permissionsNode))
        {
            permissions = Mapping(permissionsNode, "access.permissions", StringComparer.Ordinal)
                .ToDictionary(static pair => pair.Key, pair => Scalar(pair.Value, $"access.permissions.{pair.Key}"), StringComparer.Ordinal);
        }

        List<string?>? requires = null;
        if (fields.TryGetValue("requires", out YamlNode? requiresNode) && !IsNull(requiresNode))
        {
            requires = Sequence(requiresNode, "access.requires")
                .Select((item, index) => Scalar(item, $"access.requires[{index}]")).ToList();
        }

        Dictionary<string, List<string?>?>? roles = null;
        if (fields.TryGetValue("roles", out YamlNode? rolesNode) && !IsNull(rolesNode))
        {
            roles = new Dictionary<string, List<string?>?>(StringComparer.Ordinal);
            foreach ((string role, YamlNode grants) in Mapping(rolesNode, "access.roles", StringComparer.Ordinal))
            {
                roles.Add(role, IsNull(grants) ? null : Sequence(grants, $"access.roles.{role}")
                    .Select((item, index) => Scalar(item, $"access.roles.{role}[{index}]")).ToList());
            }
        }

        AccessFileOutcome outcome = AccessFile.ValidatePolicy(permissions, requires, roles, fingerprint);
        activity?.SetOutput(new { outcome.Status });
        return outcome.File ?? throw new MetadataFormatException(outcome.Problem ?? "The access policy is invalid.");
    }

    private static Dictionary<string, YamlNode> Mapping(YamlNode node, string path, StringComparer comparer)
    {
        if (node is not YamlMappingNode mapping)
        {
            throw new MetadataFormatException($"'{path}' must be a mapping.");
        }

        var result = new Dictionary<string, YamlNode>(comparer);
        foreach (KeyValuePair<YamlNode, YamlNode> entry in mapping.Children)
        {
            string? key = Scalar(entry.Key, $"{path} key");
            if (string.IsNullOrWhiteSpace(key) || !result.TryAdd(key, entry.Value))
            {
                throw new MetadataFormatException($"'{path}' contains an empty or duplicate key.");
            }
        }

        return result;
    }

    private static IEnumerable<YamlNode> Sequence(YamlNode node, string path) =>
        node is YamlSequenceNode sequence
            ? sequence.Children
            : throw new MetadataFormatException($"'{path}' must be a sequence.");

    private static string? OptionalScalar(Dictionary<string, YamlNode> mapping, string key) =>
        mapping.TryGetValue(key, out YamlNode? value) ? Scalar(value, key) : null;

    private static string? Scalar(YamlNode node, string path)
    {
        if (node is not YamlScalarNode scalar)
        {
            throw new MetadataFormatException($"'{Safe(path)}' must be a scalar.");
        }

        return IsNull(scalar) ? null : scalar.Value;
    }

    private static bool IsNull(YamlNode node) =>
        node is YamlScalarNode scalar &&
        scalar.Style is ScalarStyle.Plain or ScalarStyle.Any &&
        (string.IsNullOrEmpty(scalar.Value) || scalar.Value == "~" ||
         scalar.Value.Equals("null", StringComparison.OrdinalIgnoreCase));

    private static void RejectUnknown(Dictionary<string, YamlNode> fields, HashSet<string> accepted, string path)
    {
        foreach (string key in fields.Keys)
        {
            if (!accepted.Contains(key))
            {
                throw new MetadataFormatException($"Unknown key '{Safe(key)}' in '{path}'.");
            }
        }
    }

    private static void RejectSpaceKeys(Dictionary<string, YamlNode> fields)
    {
        foreach (string key in fields.Keys)
        {
            if (SpaceKeys.Contains(key))
            {
                continue;
            }
            if (SpaceKeys.Contains(key.ToLowerInvariant()))
            {
                throw new MetadataFormatException("Versioned metadata keys must use their documented lowercase spelling.");
            }

            string normalized = string.Concat(key.Where(static c => c is not ('-' or '_'))).ToLowerInvariant();
            if (DeploymentOwnedSpaceKeys.Contains(normalized))
            {
                throw new MetadataFormatException($"'space.{Safe(key)}' is owned by the deployment configuration.");
            }
            if (StrictSpaceKeys.TryGetValue(normalized, out string? expected))
            {
                throw new MetadataFormatException($"'space.{Safe(key)}' must be spelled '{expected}'.");
            }
        }
    }

    private static void ValidateNavigation(string key, string value)
    {
        bool valid = key switch
        {
            "order" => double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) && double.IsFinite(number),
            "hidden" or "topbar-hidden" => bool.TryParse(value, out _),
            "topbar-align" => value.Equals("left", StringComparison.OrdinalIgnoreCase) ||
                              value.Equals("right", StringComparison.OrdinalIgnoreCase),
            "article-count" => int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out _),
            "latest-article" => DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out _),
            _ => true,
        };
        if (!valid)
        {
            throw new MetadataFormatException($"Navigation value '{key}' has an invalid type or value.");
        }
    }

    private static string Safe(string value)
    {
        string text = string.Concat(value.Take(160).Select(static c => char.IsControl(c) ? ' ' : c));
        return value.Length > 160 ? text + "..." : text;
    }

    internal sealed class MetadataFormatException(string message) : Exception(message);
}
