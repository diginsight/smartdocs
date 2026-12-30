using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared;
using Diginsight.SmartDocs.Web.Shared.Sites;

namespace Diginsight.SmartDocs.Web.Sites;

/// <summary>
/// Completes each configured space from the <c>space</c> block of its root <c>metadata.yml</c>, once at
/// startup.
/// <para>
/// The deployment keeps the storage (<c>Source</c>, <c>Blob</c>, <c>FileSystem</c>), so a new space needs
/// only a content source; its identity, mount and presentation can travel with the content. A setting
/// present in configuration wins, even when empty, and metadata fills only what configuration leaves
/// out. Access settings combine toward the stricter value, so metadata can raise a deployment's floor
/// but never lower it.
/// </para>
/// <para>
/// A space without an identifier after the merge is skipped, so a missing, unreadable or invalid file
/// never mounts a half-described space. A space configured with an identifier keeps today's
/// behavior and mounts from configuration alone. A space whose identifier or route base comes from
/// content and collides with another space is skipped instead of stopping the host; collisions the
/// deployment configured itself still stop it in <see cref="SpaceRegistry"/>.
/// </para>
/// </summary>
internal static class SpaceMetadataComposer
{
    private const int MaxAttempts = 3;
    private static readonly TimeSpan AttemptTimeout = TimeSpan.FromSeconds(15);

    public static List<SpaceOptions> Compose(
        IConfigurationSection spaces,
        Func<SpaceOptions, CancellationToken, Task<MetadataOutcome>> read,
        Func<string, bool> acceptsTheme,
        ILogger logger,
        IDictionary<SpaceOptions, string>? startupDigests = null)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        IConfigurationSection[] sections = spaces.GetChildren().ToArray();
        SpaceOptions[] configured = sections.Select(static s => s.Get<SpaceOptions>() ?? new SpaceOptions()).ToArray();
        MetadataOutcome[] outcomes = Task.WhenAll(configured.Select(space => ReadAsync(space, read, logger)))
            .GetAwaiter().GetResult();

        var composed = new List<(SpaceOptions Space, bool IdFromMetadata, bool RouteReserved)>();
        for (int index = 0; index < sections.Length; index++)
        {
            SpaceOptions space = configured[index];
            MetadataOutcome outcome = outcomes[index];
            SpacePresentation? metadata = outcome.Document?.Space;
            bool idFromMetadata = string.IsNullOrWhiteSpace(space.Id);
            List<string> filled = Merge(sections[index], space, metadata, acceptsTheme, logger, index);
            if (startupDigests is not null && string.Equals(space.Source, "Blob", StringComparison.OrdinalIgnoreCase))
                startupDigests[space] = BlobRelease.StartupDigest(metadata);
            if (string.IsNullOrWhiteSpace(space.Id))
            {
                logger.LogError(
                    "Space Site:Spaces:{Index} is not mounted: it configures no Id and its root metadata supplies none (metadata {Status}: {Problem})",
                    index, outcome.Status, outcome.Problem ?? "no space.id");
                continue;
            }

            if (outcome.Status is MetadataStatus.Invalid or MetadataStatus.Unreadable)
            {
                logger.LogWarning(
                    "Space {SpaceId} mounts from configuration only: its root metadata is {Status} ({Problem})",
                    space.Id, outcome.Status, outcome.Problem);
            }

            logger.LogInformation(
                "Space {SpaceId} @ {RouteBase}: metadata {Status}; filled from metadata: {Fields}",
                space.Id, space.IsRootMounted ? "/" : space.NormalizedRouteBase, outcome.Status,
                filled.Count == 0 ? "none" : string.Join(", ", filled));
            // A route the deployment chose, or the default route of a space the deployment named, is
            // reserved: its collisions stay SpaceRegistry's startup errors, exactly as before.
            bool routeReserved = sections[index]["RouteBase"] is not null ||
                                 (!idFromMetadata && !filled.Contains(nameof(SpaceOptions.RouteBase)));
            composed.Add((space, idFromMetadata, routeReserved));
        }

        List<SpaceOptions> result = SkipMetadataCollisions(composed, logger);
        activity?.SetOutput(new { configured = sections.Length, mounted = result.Count });
        return result;
    }

    /// <summary>Reads root metadata from the space's own storage, without caching or any request context.</summary>
    public static Func<SpaceOptions, CancellationToken, Task<MetadataOutcome>> CreateReader(
        string contentRootPath, ILoggerFactory loggerFactory)
    {
        var parser = new MetadataParser();
        return async (space, ct) =>
        {
            IContentSource source;
            if (string.Equals(space.Source, "FileSystem", StringComparison.OrdinalIgnoreCase))
            {
                source = new FileSystemContentSource(
                    Path.GetFullPath(Path.Combine(contentRootPath, space.FileSystem.RootPath)),
                    loggerFactory.CreateLogger<FileSystemContentSource>(), space.FileSystem.SkipReparsePoints);
            }
            else if (string.Equals(space.Source, "Blob", StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(space.Blob.AccountUri) && !string.IsNullOrWhiteSpace(space.Blob.ContainerName))
            {
                var blob = new BlobContentSource(space.Blob.AccountUri, space.Blob.ContainerName,
                    loggerFactory.CreateLogger<BlobContentSource>());
                return await ReadBlobRootAsync(space, blob, parser, ct);
            }
            else
            {
                return MetadataOutcome.Unreadable($"Source '{space.Source}' has no readable location configured.");
            }

            var content = await source.GetAsync(MetadataParser.FileName, ct);
            return content is null ? MetadataOutcome.Missing : parser.Parse(content.Bytes, isContentRoot: true);
        };
    }

    internal static async Task<MetadataOutcome> ReadBlobRootAsync(SpaceOptions space, BlobContentSource blob,
        MetadataParser parser, CancellationToken ct)
    {
        var (pointer, _, _) = await BlobPublication.ReadAsync(blob.Container, null, null, null, ct);
        if (pointer.State != "ready") return MetadataOutcome.Unreadable("Publication is incomplete.");
        if (pointer.Release is { } release) return await ReadReleaseRootAsync(space, blob, release, parser, ct);
        var content = await blob.GetAsync(MetadataParser.FileName, ct);
        return content is null ? MetadataOutcome.Missing : parser.Parse(content.Bytes, isContentRoot: true);
    }

    internal static async Task<MetadataOutcome> ReadReleaseRootAsync(SpaceOptions space, BlobContentSource blob,
        BlobRelease release, MetadataParser parser, CancellationToken ct)
    {
        var content = (await blob.DownloadSourceAsync(release, MetadataParser.FileName, null, ct)).Content;
        var result = content is null ? MetadataOutcome.Missing : parser.Parse(content.Bytes, isContentRoot: true);
        var presentation = result.Document?.Space;
        string? id = string.IsNullOrWhiteSpace(space.Id) ? presentation?.Id : space.Id;
        // The final route can come from configuration or this presentation. Check it after composition.
        if (release.SpaceId != id || release.StartupSha256 != BlobRelease.StartupDigest(presentation) ||
            (space.AccessFileRequired || presentation?.AccessFileRequired == true) && result.Document?.Access is null)
            return MetadataOutcome.Unreadable("Release does not match the space or its required policy.");
        return result;
    }

    private static async Task<MetadataOutcome> ReadAsync(
        SpaceOptions space, Func<SpaceOptions, CancellationToken, Task<MetadataOutcome>> read, ILogger logger)
    {
        MetadataOutcome outcome = MetadataOutcome.Unreadable("The root metadata was not read.");
        for (int attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            using var timeout = new CancellationTokenSource(AttemptTimeout);
            try
            {
                outcome = await read(space, timeout.Token);
            }
            catch (Exception ex)
            {
                outcome = MetadataOutcome.Unreadable($"{ex.GetType().Name}: {ex.Message}");
            }

            if (outcome.Status != MetadataStatus.Unreadable || attempt == MaxAttempts)
            {
                break;
            }

            logger.LogWarning("Reading root metadata for space {SpaceId} failed (attempt {Attempt}): {Problem}",
                space.Id, attempt, outcome.Problem);
            await Task.Delay(TimeSpan.FromSeconds(attempt));
        }

        return outcome;
    }

    private static List<string> Merge(
        IConfigurationSection config, SpaceOptions space, SpacePresentation? metadata,
        Func<string, bool> acceptsTheme, ILogger logger, int index)
    {
        var filled = new List<string>();
        if (metadata is null)
        {
            return filled;
        }

        void Fill(string key, string? value, Action<string> apply)
        {
            if (config[key] is null && value is not null)
            {
                apply(value);
                filled.Add(key);
            }
        }

        if (string.IsNullOrWhiteSpace(space.Id) && metadata.Id is not null)
        {
            space.Id = metadata.Id;
            filled.Add(nameof(SpaceOptions.Id));
        }

        Fill(nameof(SpaceOptions.RouteBase), metadata.RouteBase, v => space.RouteBase = v);
        Fill(nameof(SpaceOptions.Title), metadata.Title, v => space.Title = v);
        Fill(nameof(SpaceOptions.Icon), metadata.Icon, v => space.Icon = v);
        Fill(nameof(SpaceOptions.IconPath), metadata.IconPath, v => space.IconPath = v);
        Fill(nameof(SpaceOptions.StylesheetPath), metadata.StylesheetPath, v => space.StylesheetPath = v);
        Fill(nameof(SpaceOptions.Description), metadata.Description, v => space.Description = v);
        Fill(nameof(SpaceOptions.RepositoryUrl), metadata.RepositoryUrl, v => space.RepositoryUrl = v);
        Fill(nameof(SpaceOptions.AccentColor), metadata.AccentColor, v => space.AccentColor = v);
        Fill(nameof(SpaceOptions.AccentColorDark), metadata.AccentColorDark, v => space.AccentColorDark = v);
        Fill(nameof(SpaceOptions.HeaderColor), metadata.HeaderColor, v => space.HeaderColor = v);
        Fill(nameof(SpaceOptions.BodyColor), metadata.BodyColor, v => space.BodyColor = v);
        Fill(nameof(SpaceOptions.BodyColorDark), metadata.BodyColorDark, v => space.BodyColorDark = v);
        if (metadata.DefaultTheme is { Length: > 0 } theme && config[nameof(SpaceOptions.DefaultTheme)] is null &&
            !acceptsTheme(theme))
        {
            logger.LogWarning(
                "Ignoring space.default-theme '{Theme}' from the root metadata of Site:Spaces:{Index}: it is not in the site's theme catalog",
                theme, index);
        }
        else
        {
            Fill(nameof(SpaceOptions.DefaultTheme), metadata.DefaultTheme, v => space.DefaultTheme = v);
        }

        void FillOption<T>(string key, T? value, Action<T> apply) where T : struct
        {
            if (config[key] is null && value is T setting)
            {
                apply(setting);
                filled.Add(key);
            }
        }

        FillOption(nameof(SpaceOptions.AllowGptBot), metadata.AllowGptBot, v => space.AllowGptBot = v);
        FillOption("Prerender:Enabled", metadata.Prerender?.Enabled, v => (space.Prerender ??= new()).Enabled = v);
        FillOption("Prerender:WriteBack", metadata.Prerender?.WriteBack, v => (space.Prerender ??= new()).WriteBack = v);
        FillOption("Prerender:MinSourceBytes", metadata.Prerender?.MinSourceBytes, v => (space.Prerender ??= new()).MinSourceBytes = v);
        FillOption("Search:Enabled", metadata.Search?.Enabled, v => (space.Search ??= new()).Enabled = v);
        FillOption("Search:ClientEnabled", metadata.Search?.ClientEnabled, v => (space.Search ??= new()).ClientEnabled = v);
        FillOption("Search:ImmutableFileSystem", metadata.Search?.ImmutableFileSystem, v => (space.Search ??= new()).ImmutableFileSystem = v);

        if (string.IsNullOrWhiteSpace(space.Access) && metadata.Access is { Length: > 0 } access)
        {
            space.Access = access;
            filled.Add(nameof(SpaceOptions.Access));
        }

        if (!space.AccessFileRequired && metadata.AccessFileRequired == true)
        {
            space.AccessFileRequired = true;
            filled.Add(nameof(SpaceOptions.AccessFileRequired));
        }

        if (string.IsNullOrWhiteSpace(space.RoleScope) && metadata.RoleScope is not null)
        {
            space.RoleScope = metadata.RoleScope;
            filled.Add(nameof(SpaceOptions.RoleScope));
        }

        return filled;
    }

    // Configured identifiers and route bases are reserved first, so a collision they cause alone still stops the
    // host in SpaceRegistry, as it always has. Content can only remove its own space, never another one.
    private static List<SpaceOptions> SkipMetadataCollisions(
        List<(SpaceOptions Space, bool IdFromMetadata, bool RouteReserved)> spaces, ILogger logger)
    {
        var ids = new HashSet<string>(spaces.Where(static s => !s.IdFromMetadata).Select(static s => s.Space.Id),
            StringComparer.OrdinalIgnoreCase);
        var routes = new HashSet<string>(spaces.Where(static s => s.RouteReserved).Select(static s => RouteKey(s.Space)),
            StringComparer.OrdinalIgnoreCase);
        var result = new List<SpaceOptions>();
        foreach ((SpaceOptions space, bool idFromMetadata, bool routeReserved) in spaces)
        {
            if (idFromMetadata && !ids.Add(space.Id))
            {
                logger.LogError("Space {SpaceId} from root metadata is not mounted: another space already uses that Id", space.Id);
                continue;
            }

            if (!routeReserved && !routes.Add(RouteKey(space)))
            {
                logger.LogError(
                    "Space {SpaceId} is not mounted: route base {RouteBase} from its root metadata is already used by another space",
                    space.Id, space.IsRootMounted ? "/" : space.NormalizedRouteBase);
                if (idFromMetadata) ids.Remove(space.Id);
                continue;
            }

            result.Add(space);
        }

        return result;
    }

    private static string RouteKey(SpaceOptions space) => space.IsRootMounted ? "/" : space.NormalizedRouteBase;
}
