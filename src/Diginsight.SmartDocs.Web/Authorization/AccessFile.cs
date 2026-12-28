using System.Collections.Immutable;
using System.Text;
using System.Text.RegularExpressions;
using Diginsight.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;

namespace Diginsight.SmartDocs.Web.Authorization;

/// <summary>The outcome of reading a space's canonical access section.</summary>
public enum AccessFileStatus
{
    /// <summary>No access section at the space's content root.</summary>
    Missing,

    /// <summary>An access section whose content passed every rule.</summary>
    Valid,

    /// <summary>An invalid access section. The space is hidden until valid metadata is published.</summary>
    Invalid,

    /// <summary>A read that failed for a reason other than "not found". Never cached.</summary>
    Unreadable,
}

/// <summary>
/// A space's parsed <c>metadata.yml</c> access section: the permissions it declares, the ones a reader needs
/// to see the space, and what each app role grants in this space only.
/// <para>
/// The parser is strict on purpose. An unknown access key, a duplicate or reserved name, an unknown schema,
/// or a reference to an undeclared permission makes the whole file invalid, and an invalid file hides
/// its space, so a typo can never publish what it was meant to restrict.
/// </para>
/// </summary>
public sealed partial class AccessFile
{
    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(AccessFile))) ?? NullLogger.Instance;

    internal const string RetiredFileName = "access.metadata.yml";

    /// <summary>
    /// Upper bound on the canonical metadata file's size. The bound keeps a
    /// mistaken or hostile upload — YAML aliases included — from costing more than a page to parse.
    /// </summary>
    public const int MaxBytes = 64 * 1024;

    private const int MaxQuotedLength = 80;

    private static readonly ImmutableSortedSet<string> EmptySet =
        ImmutableSortedSet.Create<string>(StringComparer.OrdinalIgnoreCase);

    private AccessFile(
        ImmutableSortedSet<string> permissions,
        ImmutableSortedDictionary<string, string?> permissionDescriptions,
        ImmutableSortedSet<string> requires,
        ImmutableSortedDictionary<string, ImmutableSortedSet<string>> roles,
        string fingerprint)
    {
        Permissions = permissions;
        PermissionDescriptions = permissionDescriptions;
        Requires = requires;
        Roles = roles;
        Fingerprint = fingerprint;
    }

    /// <summary>The permission names the space declares, case-insensitive.</summary>
    public ImmutableSortedSet<string> Permissions { get; }

    /// <summary>Optional descriptions retained with the declared permission names.</summary>
    public ImmutableSortedDictionary<string, string?> PermissionDescriptions { get; }

    /// <summary>The permissions a reader needs to see the space, all of them. May contain <c>authenticated</c>.</summary>
    public ImmutableSortedSet<string> Requires { get; }

    /// <summary>What each app role value grants in this space. Keys and values are case-insensitive.</summary>
    public ImmutableSortedDictionary<string, ImmutableSortedSet<string>> Roles { get; }

    /// <summary>Lower-case hexadecimal SHA-256 of the file's bytes.</summary>
    public string Fingerprint { get; }

    /// <summary>What <paramref name="role"/> grants in this space, or nothing when the space doesn't map it.</summary>
    public ImmutableSortedSet<string> Grants(string role) =>
        Roles.TryGetValue(role, out ImmutableSortedSet<string>? granted) ? granted : EmptySet;

    /// <summary>
    /// True when <paramref name="key"/> names an access file at any depth. The key is canonicalized
    /// first — dot segments resolved, trailing dots and spaces removed, alternate data streams cut —
    /// because a file system can resolve <c>access.metadata.yml.</c> or <c>access.metadata.yml::$DATA</c>
    /// to the same file, and the exclusion must hold for every spelling that reaches it.
    /// </summary>
    public static bool IsAccessFileKey(string? key) =>
        IsKeyNamed(key, RetiredFileName);

    internal static bool IsKeyNamed(string? key, string fileName) =>
        CanonicalSegments(key) is { Count: > 0 } segments
        && string.Equals(segments[^1], fileName, StringComparison.OrdinalIgnoreCase);

    /// <summary>Rebuilds a previously validated access section from a cached copy.</summary>
    internal static AccessFile Restore(
        IEnumerable<string> permissions,
        IEnumerable<string> requires,
        IEnumerable<KeyValuePair<string, IEnumerable<string>>> roles,
        string fingerprint,
        IEnumerable<KeyValuePair<string, string?>>? descriptions = null)
    {
        ImmutableSortedSet<string> declared = ToSet(permissions);
        return new(
            declared,
            (descriptions ?? declared.Select(static name => new KeyValuePair<string, string?>(name, null)))
                .ToImmutableSortedDictionary(static pair => pair.Key, static pair => pair.Value, StringComparer.OrdinalIgnoreCase),
            ToSet(requires),
            roles.ToImmutableSortedDictionary(
                static pair => pair.Key,
                static pair => ToSet(pair.Value),
                StringComparer.OrdinalIgnoreCase),
            fingerprint);
    }

    /// <summary>Validates an already-parsed canonical access section.</summary>
    internal static AccessFileOutcome ValidatePolicy(
        Dictionary<string, string?>? permissions,
        List<string?>? requires,
        Dictionary<string, List<string?>?>? roles,
        string fingerprint) =>
        Validate(new Document
        {
            Permissions = permissions,
            Requires = requires,
            Roles = roles,
        }, fingerprint);

    private static ImmutableSortedSet<string> ToSet(IEnumerable<string> names) =>
        ImmutableSortedSet.CreateRange(StringComparer.OrdinalIgnoreCase, names);

    private static AccessFileOutcome Validate(Document document, string fingerprint)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { fingerprint });

        var declared = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string name in document.Permissions?.Keys ?? Enumerable.Empty<string>())
        {
            if (NameProblem(name, "permission name") is { } problem)
            {
                return AccessFileOutcome.Invalid(problem, fingerprint);
            }

            if (IsAuthenticated(name))
            {
                return AccessFileOutcome.Invalid(
                    $"'{AccessRequirement.Authenticated}' is reserved for every signed-in reader, so 'permissions' can't declare it.",
                    fingerprint);
            }

            if (!declared.Add(name))
            {
                return AccessFileOutcome.Invalid($"Permission '{name}' is declared more than once, ignoring case.", fingerprint);
            }
        }

        var requires = new List<string>();
        foreach (string? entry in document.Requires ?? [])
        {
            if (NameProblem(entry, "permission name in 'requires'") is { } problem)
            {
                return AccessFileOutcome.Invalid(problem, fingerprint);
            }

            string name = entry!;
            if (IsAuthenticated(name))
            {
                requires.Add(AccessRequirement.Authenticated);
                continue;
            }

            if (!declared.Contains(name))
            {
                return AccessFileOutcome.Invalid($"'requires' names '{name}', which 'permissions' doesn't declare.", fingerprint);
            }

            requires.Add(name);
        }

        var roleValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var roles = new List<KeyValuePair<string, IEnumerable<string>>>();
        foreach ((string role, List<string?>? granted) in
                 document.Roles ?? Enumerable.Empty<KeyValuePair<string, List<string?>?>>())
        {
            if (NameProblem(role, "role value") is { } problem)
            {
                return AccessFileOutcome.Invalid(problem, fingerprint);
            }

            if (!roleValues.Add(role))
            {
                return AccessFileOutcome.Invalid($"Role '{role}' is mapped more than once, ignoring case.", fingerprint);
            }

            var permissions = new List<string>();
            foreach (string? entry in granted ?? [])
            {
                if (NameProblem(entry, $"permission name granted by role '{role}'") is { } grantProblem)
                {
                    return AccessFileOutcome.Invalid(grantProblem, fingerprint);
                }

                string name = entry!;
                if (IsAuthenticated(name))
                {
                    return AccessFileOutcome.Invalid(
                        $"Role '{role}' grants '{AccessRequirement.Authenticated}', which is reserved for every signed-in reader.",
                        fingerprint);
                }

                if (!declared.Contains(name))
                {
                    return AccessFileOutcome.Invalid(
                        $"Role '{role}' grants '{name}', which 'permissions' doesn't declare.", fingerprint);
                }

                permissions.Add(name);
            }

            roles.Add(new(role, permissions));
        }

        activity?.SetOutput(new
        {
            status = AccessFileStatus.Valid,
            permissionCount = declared.Count,
            requiresCount = requires.Count,
            roleCount = roles.Count,
        });
        return AccessFileOutcome.Valid(Restore(declared, requires, roles, fingerprint, document.Permissions));
    }

    private static bool IsAuthenticated(string name) =>
        string.Equals(name, AccessRequirement.Authenticated, StringComparison.OrdinalIgnoreCase);

    /// <summary>Why <paramref name="name"/> isn't a valid name, or null. Only valid names are echoed unquoted elsewhere.</summary>
    private static string? NameProblem(string? name, string what) =>
        name is not null && NamePattern().IsMatch(name)
            ? null
            : $"{Quote(name)} isn't a valid {what}: a name starts with a letter and continues with letters, digits, '.', '-', or '_'.";

    /// <summary>Quotes untrusted text for a log line: control characters escaped, length bounded.</summary>
    private static string Quote(string? text) =>
        text is null ? "An empty entry" : "'" + Sanitize(text) + "'";

    private static string Sanitize(string text)
    {
        var builder = new StringBuilder(Math.Min(text.Length, MaxQuotedLength) + 8);
        foreach (char c in text)
        {
            if (builder.Length >= MaxQuotedLength)
            {
                builder.Append('…');
                break;
            }

            if (char.IsControl(c))
            {
                builder.Append("\\u").Append(((int)c).ToString("x4"));
            }
            else
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }

    private static List<string> CanonicalSegments(string? key)
    {
        var segments = new List<string>();
        foreach (string raw in (key ?? string.Empty).Replace('\\', '/').Split('/'))
        {
            if (raw.Length == 0 || raw == ".")
            {
                continue;
            }

            if (raw == "..")
            {
                if (segments.Count > 0)
                {
                    segments.RemoveAt(segments.Count - 1);
                }

                continue;
            }

            string segment = raw;
            int colon = segment.IndexOf(':');
            if (colon >= 0)
            {
                segment = segment[..colon];
            }

            segment = segment.TrimEnd('.', ' ');
            if (segment.Length > 0)
            {
                segments.Add(segment);
            }
        }

        return segments;
    }

    /// <summary>Whether a provider role uses the same grammar as a policy role.</summary>
    public static bool IsValidRoleName(string? name) => name is not null && NamePattern().IsMatch(name);

    [GeneratedRegex(@"\A[A-Za-z][A-Za-z0-9._-]*\z", RegexOptions.CultureInvariant)]
    private static partial Regex NamePattern();

    /// <summary>The canonical parser's access-policy projection.</summary>
    private sealed class Document
    {
        public Dictionary<string, string?>? Permissions { get; set; }

        public List<string?>? Requires { get; set; }

        public Dictionary<string, List<string?>?>? Roles { get; set; }
    }
}

/// <summary>
/// The result of reading one space's access file: <see cref="AccessFileStatus.Valid"/> carries the
/// parsed <see cref="File"/>; <see cref="AccessFileStatus.Invalid"/> and
/// <see cref="AccessFileStatus.Unreadable"/> carry the <see cref="Problem"/> in words an author can act on.
/// </summary>
public sealed class AccessFileOutcome
{
    private AccessFileOutcome(AccessFileStatus status, AccessFile? file, string? problem, string? fingerprint)
    {
        Status = status;
        File = file;
        Problem = problem;
        Fingerprint = fingerprint;
    }

    public static AccessFileOutcome Missing { get; } = new(AccessFileStatus.Missing, null, null, null);

    public AccessFileStatus Status { get; }

    public AccessFile? File { get; }

    public string? Problem { get; }

    /// <summary>SHA-256 of the bytes that were read, when a file was read.</summary>
    public string? Fingerprint { get; }

    public static AccessFileOutcome Valid(AccessFile file) =>
        new(AccessFileStatus.Valid, file, null, file.Fingerprint);

    public static AccessFileOutcome Invalid(string problem, string? fingerprint) =>
        new(AccessFileStatus.Invalid, null, problem, fingerprint);

    public static AccessFileOutcome Unreadable(string problem) =>
        new(AccessFileStatus.Unreadable, null, problem, null);
}
