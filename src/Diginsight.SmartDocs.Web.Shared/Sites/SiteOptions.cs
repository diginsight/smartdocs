using System.Text.Json.Serialization;

namespace Diginsight.SmartDocs.Web.Shared.Sites;

/// <summary>
/// Site configuration bound from the <c>Site</c> section. One deployment serves one site, which
/// publishes one or more <see cref="SpaceOptions">spaces</see>. Where a space mounts is stated by
/// its <see cref="SpaceOptions.RouteBase"/> and by nothing else — the number of configured spaces
/// never affects routing.
/// </summary>
public sealed class SiteOptions
{
    /// <summary>Site title shown in the shell and used as the page-title fallback.</summary>
    public string Title { get; set; } = "Diginsight SmartDocs";

    /// <summary>Path served (with a 404) when a request resolves to nothing.</summary>
    public string NotFoundPath { get; set; } = "404.html";

    /// <summary>Optional shared secret guarding the cache-invalidation endpoint.</summary>
    public string InvalidateApiKey { get; set; } = string.Empty;

    /// <summary>Publisher-level branding, applied to every space this deployment serves.</summary>
    public BrandingOptions Branding { get; set; } = new();

    /// <summary>Introductory line of the generated space index, editable without a rebuild.</summary>
    public string IndexIntro { get; set; } = SiteShellOptions.DefaultIndexIntro;
    public bool UseRootFolderLanding { get; set; }

    /// <summary>
    /// Palettes this deployment offers, replacing the product's built-in set when non-empty.
    /// <para>
    /// Declared ONLY by an environment overlay, never here — configuration binds a JSON array by
    /// index, so a base-file entry would be patched rather than replaced and a deployment could
    /// never offer fewer themes than the product ships. This mirrors the rule <c>Site:Spaces</c>
    /// already follows, and for the same reason.
    /// </para>
    /// </summary>
    public IList<ThemeOption> Themes { get; set; } = new List<ThemeOption>();

    /// <summary>
    /// Folder names to treat as asset folders in addition to the built-in set
    /// (<c>images</c>, <c>img</c>, <c>assets</c>, <c>asset</c>, <c>media</c>, <c>attachments</c>,
    /// <c>files</c>). An asset folder never appears in navigation, at any depth. Declared only by an
    /// environment overlay, for the same array-binding reason as <see cref="Themes"/>.
    /// </summary>
    public IList<string> AssetFolders { get; set; } = new List<string>();

    public IList<SpaceOptions> Spaces { get; set; } = new List<SpaceOptions>();

    /// <summary>Site-wide reader authorization: the default requirement and the session lifetime.</summary>
    public SiteAuthorizationOptions Authorization { get; set; } = new();

    /// <summary>Persisted, publish-time rendered articles. Off by default: the read path is then exactly the render-on-miss path.</summary>
    public SitePrerenderOptions Prerender { get; set; } = new();

    public SiteSearchOptions Search { get; set; } = new();

    /// <summary>Rendering-pipeline start-up behavior.</summary>
    public SiteRenderingOptions Rendering { get; set; } = new();

    /// <summary>
    /// When true, the interactive client shows a saved, confirmed article immediately on revisit and
    /// checks it with the server only after the reader has stayed on it for a second. False restores
    /// blocking navigation, where every article selection waits for the server.
    /// </summary>
    public bool ArticlePreviewEnabled { get; set; } = true;
}

/// <summary>
/// Rendered-article artifacts, bound from <c>Site:Prerender</c>. A publisher renders each article
/// when it uploads it and stores the result under the reserved <c>.smartdocs/render</c> folder of the
/// same container; a reader then loads that artifact instead of fetching and rendering the source. Every
/// setting can be overridden for one space through <see cref="SpaceOptions.Prerender"/>.
/// </summary>
public sealed class SitePrerenderOptions
{
    /// <summary>
    /// Read artifacts. When false, nothing about the read path changes: no artifact is requested and
    /// the article is fetched and rendered as before.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// After rendering an article whose artifact was missing or unusable, store the result so later
    /// cold reads don't pay the render again. Needs data-write permission for the host's identity on
    /// the container; a write that is refused is logged and never affects the response. Requires
    /// <see cref="Enabled"/>.
    /// </summary>
    public bool WriteBack { get; set; }

    /// <summary>
    /// Smallest source size, in bytes, worth persisting a rendering for. Governs what lazy write-back
    /// stores and is the value a publisher uses by default; smaller articles are rendered on demand.
    /// 0 persists every article.
    /// </summary>
    public long MinSourceBytes { get; set; }

    /// <summary>Stops the host at start-up on a threshold it cannot honor.</summary>
    public void Validate(string scope)
    {
        if (MinSourceBytes < 0)
        {
            throw new InvalidOperationException($"{scope}:MinSourceBytes must not be negative.");
        }
    }
}

/// <summary>Per-space overrides of <see cref="SitePrerenderOptions"/>; a null value inherits the site's.</summary>
public sealed class SpacePrerenderOptions
{
    public bool? Enabled { get; set; }
    public bool? WriteBack { get; set; }
    public long? MinSourceBytes { get; set; }

    public void Validate(string scope)
    {
        if (MinSourceBytes < 0)
        {
            throw new InvalidOperationException($"{scope}:MinSourceBytes must not be negative.");
        }
    }
}

public sealed class SiteSearchOptions
{
    public bool Enabled { get; set; }
    public bool ClientEnabled { get; set; }
    public long MaxIndexBytes { get; set; } = 512L * 1024 * 1024;
    public long CacheBudgetBytes { get; set; } = 2L * 1024 * 1024 * 1024;

    public void Validate()
    {
        if (MaxIndexBytes is < 4096 or > int.MaxValue || CacheBudgetBytes < 3 * MaxIndexBytes)
            throw new InvalidOperationException("Site:Search requires MaxIndexBytes between 4096 and 2147483647 and CacheBudgetBytes of at least three times MaxIndexBytes.");
    }
}

public sealed class SpaceSearchOptions
{
    public bool? Enabled { get; set; }
    public bool? ClientEnabled { get; set; }
    /// <summary>Operator guarantees this unwatched directory is immutable until restart or explicit invalidation.</summary>
    public bool ImmutableFileSystem { get; set; }
}

/// <summary>Rendering-pipeline behavior at process start, bound from <c>Site:Rendering</c>.</summary>
public sealed class SiteRenderingOptions
{
    /// <summary>
    /// Render a small built-in document once in the background at start-up, so the first reader does not
    /// pay the one-time cost of preparing the Markdown pipeline. Off by default.
    /// </summary>
    public bool WarmupOnStart { get; set; }
}

/// <summary>
/// Site-wide authorization settings, bound from <c>Site:Authorization</c>. Roles aren't configured
/// here: each space maps them in its content-root metadata, and no setting grants every space,
/// because a permission that opens every space would belong to no repository.
/// </summary>
public sealed class SiteAuthorizationOptions
{
    /// <summary>The permission every signed-in reader holds, and the only value a floor or the default accepts.</summary>
    public const string Authenticated = "authenticated";

    /// <summary>
    /// The requirement every node carries in addition to its space's: empty, or <c>authenticated</c>
    /// to make the whole site private to signed-in readers.
    /// </summary>
    public string DefaultRequirement { get; set; } = string.Empty;

    /// <summary>Skip the sign-in landing page and challenge anonymous page requests that need authentication.</summary>
    public bool AutoRedirectToSignIn { get; set; }

    /// <summary>
    /// How long a sign-in lasts, without sliding. Roles refresh only at sign-in, so this bounds how
    /// long a removed grant keeps working.
    /// </summary>
    public TimeSpan SessionLifetime { get; set; } = TimeSpan.FromHours(8);

    /// <summary>True for the values a deployment floor or the site default accepts: empty or <c>authenticated</c>.</summary>
    public static bool IsAcceptedRequirement(string? value) =>
        string.IsNullOrWhiteSpace(value) ||
        string.Equals(value.Trim(), Authenticated, StringComparison.OrdinalIgnoreCase);

    /// <summary>Stops the host on a setting it can't enforce, naming the setting.</summary>
    public void Validate()
    {
        if (!IsAcceptedRequirement(DefaultRequirement))
        {
            throw new InvalidOperationException(
                $"Site:Authorization:DefaultRequirement is '{DefaultRequirement}'. Expected an empty value or '{Authenticated}'.");
        }

        if (SessionLifetime <= TimeSpan.Zero)
        {
            throw new InvalidOperationException(
                $"Site:Authorization:SessionLifetime is '{SessionLifetime}'. It must be a positive duration, such as '08:00:00'.");
        }
    }
}

/// <summary>Publisher identity. Branding is per deployment, never per space.</summary>
public sealed class BrandingOptions
{
    public string ProductName { get; set; } = "Diginsight SmartDocs";

    /// <summary>Content-relative path to the logo, or empty to use the built-in icon.</summary>
    public string LogoPath { get; set; } = string.Empty;

    /// <summary>Bootstrap-icon name used when <see cref="LogoPath"/> is empty.</summary>
    public string IconClass { get; set; } = "bi-lightbulb-fill";

    /// <summary>Named theme applied on first load; users may override it locally.</summary>
    public string DefaultTheme { get; set; } = string.Empty;

    /// <summary>Show the theme picker and reset action in the About menu.</summary>
    public bool ThemesSelectionEnabled { get; set; } = true;

    /// <summary>Show the independent light/dark switch in the title bar.</summary>
    public bool ThemesSwitchEnabled { get; set; } = true;
}

/// <summary>
/// The part of the site configuration the shell needs, sent to the browser through <c>/_site</c>.
/// Spaces travel as <see cref="SpaceShellInfo"/>, so no storage identity ever reaches the client.
/// </summary>
public sealed class SiteShellOptions
{
    public const string DefaultIndexIntro = "The current site includes documentation for the following repositories:";

    public string Title { get; set; } = "Diginsight SmartDocs";
    public BrandingOptions Branding { get; set; } = new();
    public string IndexIntro { get; set; } = DefaultIndexIntro;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool UseRootFolderLanding { get; set; }
    public List<SpaceShellInfo> Spaces { get; set; } = new();

    /// <summary>
    /// Where the shell fetches the brand mark, or empty to fall back to
    /// <see cref="BrandingOptions.IconClass"/>. Resolved by the host, never by the browser: the
    /// configured <see cref="BrandingOptions.LogoPath"/> names a key inside some space's content
    /// set, and which space that is — or whether any space carries it at all — is knowledge the
    /// client does not have.
    /// </summary>
    public string LogoUrl { get; set; } = string.Empty;

    /// <summary>
    /// The palettes the picker offers, resolved by the host. The browser is told which themes exist
    /// but never how they are painted — the host has already written their tokens into the document,
    /// so a theme cannot be selectable without being renderable.
    /// </summary>
    public List<ThemeOption> Themes { get; set; } = new();

    /// <summary>
    /// True when the host signs readers in, so the shell offers <b>Sign in</b> and <b>Sign out</b>.
    /// Written only when true, so a host without sign-in sends the same <c>/_site</c> body as before.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool SignInEnabled { get; set; }

    /// <summary>
    /// True when <see cref="SiteOptions.ArticlePreviewEnabled"/> is off. Written only when true, so a
    /// host with previews on sends the same <c>/_site</c> body as before.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool ArticlePreviewDisabled { get; set; }

    public static SiteShellOptions From(SiteOptions site, string logoUrl = "", bool signInEnabled = false) => new()
    {
        Title = site.Title,
        Branding = site.Branding,
        IndexIntro = site.IndexIntro,
        UseRootFolderLanding = site.UseRootFolderLanding,
        Spaces = site.Spaces.Select(space =>
        {
            SpaceShellInfo shell = SpaceShellInfo.From(space);
            shell.SearchEnabled = space.Search?.Enabled ?? site.Search.Enabled;
            return shell;
        }).ToList(),
        LogoUrl = logoUrl,
        Themes = ThemeCatalog.Resolve(site.Themes).ToList(),
        SignInEnabled = signInEnabled,
        ArticlePreviewDisabled = !site.ArticlePreviewEnabled,
    };
}

/// <summary>Public, display-only view of a <see cref="SpaceOptions"/>.</summary>
public sealed class SpaceShellInfo
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool SearchEnabled { get; set; }
    public string Id { get; set; } = string.Empty;
    public string RouteBase { get; set; } = "/";
    public string Title { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    /// <summary>Mounted content URL of the configured image, or empty to render Icon.</summary>
    public string IconUrl { get; set; } = string.Empty;
    /// <summary>Mounted content URL of the space's own stylesheet, or empty when it has none.</summary>
    public string StylesheetUrl { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string RepositoryUrl { get; set; } = string.Empty;
    public string DefaultTheme { get; set; } = string.Empty;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public string AccentColor { get; set; } = string.Empty;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public string AccentColorDark { get; set; } = string.Empty;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public string HeaderColor { get; set; } = string.Empty;
    public string BodyColor { get; set; } = string.Empty;
    public string BodyColorDark { get; set; } = string.Empty;

    public static SpaceShellInfo From(SpaceOptions space) => new()
    {
        Id = space.Id,
        RouteBase = space.RouteBase,
        Title = string.IsNullOrWhiteSpace(space.Title) ? space.Id : space.Title,
        Icon = space.Icon,
        IconUrl = ContentUrl(space, space.IconPath),
        StylesheetUrl = ContentUrl(space, space.StylesheetPath),
        Description = space.Description,
        RepositoryUrl = space.RepositoryUrl,
        DefaultTheme = space.DefaultTheme,
        AccentColor = space.AccentColor,
        AccentColorDark = space.AccentColorDark,
        HeaderColor = space.HeaderColor,
        BodyColor = space.BodyColor,
        BodyColorDark = space.BodyColorDark,
    };

    [JsonIgnore]
    public string? SurfaceStyle
    {
        get
        {
            string? style = null;
            if (!string.IsNullOrEmpty(AccentColor))
                style = $"--space-accent: {AccentColor}; --space-accent-dark: {(string.IsNullOrEmpty(AccentColorDark) ? AccentColor : AccentColorDark)};";
            if (!string.IsNullOrEmpty(BodyColor))
                style += $"--space-body: {BodyColor};";
            if (!string.IsNullOrEmpty(BodyColorDark))
                style += $"--space-body-dark: {BodyColorDark};";
            return style;
        }
    }

    [JsonIgnore]
    public string? PageStyle => string.IsNullOrEmpty(HeaderColor) ? SurfaceStyle
        : $"--space-header: {HeaderColor}; {SurfaceStyle}";

    private static string ContentUrl(SpaceOptions space, string path) =>
        string.IsNullOrWhiteSpace(path) ? string.Empty
            : "/_content/" + string.Join("/", SpaceRegistry.ToRoute(space,
                path.Trim().Replace('\\', '/')).TrimStart('/').Split('/').Select(Uri.EscapeDataString));

    [JsonIgnore]
    public bool IsRootMounted => string.IsNullOrWhiteSpace(RouteBase) || RouteBase.Trim() == "/";

    /// <summary>The route-base segment (e.g. <c>apidevice</c>), or empty for a root-mounted space.</summary>
    [JsonIgnore]
    public string Segment => IsRootMounted ? string.Empty : RouteBase.Trim().Trim('/');

    /// <summary>The space's landing route, rooted: <c>/</c> or <c>/apidevice</c>.</summary>
    [JsonIgnore]
    public string HomeRoute => "/" + Segment;
}

public sealed class SiteShellState
{
    public string Title { get; private set; } = "Diginsight SmartDocs";
    public BrandingOptions Branding { get; private set; } = new();
    public string IndexIntro { get; private set; } = SiteShellOptions.DefaultIndexIntro;
    public bool UseRootFolderLanding { get; private set; }
    public IReadOnlyList<SpaceShellInfo> Spaces { get; private set; } = Array.Empty<SpaceShellInfo>();
    public bool IsConfigured { get; private set; }

    /// <summary>Brand-mark URL resolved by the host, or empty to use the built-in icon.</summary>
    public string LogoUrl { get; private set; } = string.Empty;

    /// <summary>The palettes this deployment offers, in menu order.</summary>
    public IReadOnlyList<ThemeOption> Themes { get; private set; } = ThemeCatalog.BuiltIn;

    /// <summary>True when the host signs readers in.</summary>
    public bool SignInEnabled { get; private set; }

    /// <summary>True unless the host turned article previews off.</summary>
    public bool ArticlePreviewEnabled { get; private set; } = true;

    /// <summary>True when this deployment has a brand mark to render in place of the icon.</summary>
    public bool HasLogo => !string.IsNullOrWhiteSpace(LogoUrl);

    public event Action? Changed;

    public SiteShellState()
    {
    }

    public SiteShellState(SiteOptions site, string logoUrl = "")
    {
        Apply(SiteShellOptions.From(site, logoUrl));
    }

    /// <summary>True when no space claims the site root, so <c>/</c> serves the generated space index.</summary>
    public bool ServesIndexAtRoot => Spaces.Count > 0 && !Spaces.Any(static s => s.IsRootMounted);

    /// <summary>True when the site publishes more than one space, so a switcher is worth showing.</summary>
    public bool IsMultiSpace => Spaces.Count > 1;

    public void Apply(SiteShellOptions site)
    {
        Title = string.IsNullOrWhiteSpace(site.Title) ? "Diginsight SmartDocs" : site.Title;
        Branding = site.Branding ?? new BrandingOptions();
        IndexIntro = string.IsNullOrWhiteSpace(site.IndexIntro) ? SiteShellOptions.DefaultIndexIntro : site.IndexIntro;
        UseRootFolderLanding = site.UseRootFolderLanding;
        Spaces = site.Spaces ?? new List<SpaceShellInfo>();
        LogoUrl = site.LogoUrl ?? string.Empty;
        Themes = ThemeCatalog.Resolve(site.Themes);
        SignInEnabled = site.SignInEnabled;
        ArticlePreviewEnabled = !site.ArticlePreviewDisabled;
        IsConfigured = true;
        Changed?.Invoke();
    }

    /// <summary>
    /// The space that owns a route, by the same rule as <see cref="SpaceRegistry.TryResolve"/>:
    /// a prefixed space whose segment starts the route wins, else the root-mounted space, else none
    /// (the route belongs to the generated index).
    /// </summary>
    public SpaceShellInfo? ResolveSpace(string? route)
    {
        string path = (route ?? string.Empty).Replace('\\', '/').Trim('/');
        int slash = path.IndexOf('/');
        string first = slash >= 0 ? path[..slash] : path;

        if (first.Length > 0)
        {
            foreach (SpaceShellInfo space in Spaces)
            {
                if (!space.IsRootMounted && string.Equals(space.Segment, first, StringComparison.OrdinalIgnoreCase))
                {
                    return space;
                }
            }
        }

        return Spaces.FirstOrDefault(static s => s.IsRootMounted);
    }

    /// <summary>True when <paramref name="segment"/> is the route base of a prefixed space.</summary>
    public bool IsMountSegment(string? segment) =>
        !string.IsNullOrEmpty(segment) &&
        Spaces.Any(s => !s.IsRootMounted && string.Equals(s.Segment, segment.Trim('/'), StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// One published documentation set. <see cref="Id"/> and <see cref="BlobOptions.ContainerName"/>
/// are configured independently and are never derived from one another: identifiers read naturally
/// with dots, container names must satisfy Azure's lowercase-and-hyphen rule.
/// <para>
/// In the web host, only the storage settings (<see cref="Source"/>, <see cref="Blob"/>,
/// <see cref="FileSystem"/>) must be configured. Every other setting the deployment leaves out is
/// filled at startup from the <c>space</c> block of the space's root <c>metadata.yml</c>.
/// </para>
/// </summary>
public sealed class SpaceOptions
{
    /// <summary>Stable identifier, e.g. <c>diginsight.smartdocs</c>. Keys the cache and the metrics snapshot.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Mount point. <c>/</c> (or empty) mounts the space at the site root; any other value mounts it
    /// under that prefix and reserves the prefix's first segment.
    /// </summary>
    public string RouteBase { get; set; } = "/";

    /// <summary>Display name shown in the space switcher and the generated index.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Emoji or icon shown beside the title.</summary>
    public string Icon { get; set; } = string.Empty;

    /// <summary>Image path relative to this space's content root; takes precedence over Icon.</summary>
    public string IconPath { get; set; } = string.Empty;

    /// <summary>
    /// Stylesheet path relative to this space's content root, linked on this space's pages only. It
    /// lets a documentation repository own the presentation of its content, such as screenshots.
    /// </summary>
    public string StylesheetPath { get; set; } = string.Empty;

    /// <summary>Optional one-line summary shown on the space's card in the generated index.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Repository this documentation was generated from, linked from the index.</summary>
    public string RepositoryUrl { get; set; } = string.Empty;

    /// <summary>
    /// Optional theme from the site's catalog. When set, this space has its own saved reader
    /// preference; otherwise it inherits the site's theme and shared preference.
    /// </summary>
    public string DefaultTheme { get; set; } = string.Empty;

    /// <summary>
    /// Optional hex colour (<c>#rgb</c> or <c>#rrggbb</c>) for links, selections and the default header.
    /// </summary>
    public string AccentColor { get; set; } = string.Empty;

    /// <summary>
    /// Optional repository accent for dark themes. When omitted, <see cref="AccentColor"/> remains in use.
    /// </summary>
    public string AccentColorDark { get; set; } = string.Empty;

    /// <summary>Optional title bar colour behind white text, independent of the surface accents.</summary>
    public string HeaderColor { get; set; } = string.Empty;

    /// <summary>Optional light background shared by the article, side panes and index card.</summary>
    public string BodyColor { get; set; } = string.Empty;

    /// <summary>Optional dark background. Omit it to keep the dark theme's own background.</summary>
    public string BodyColorDark { get; set; } = string.Empty;

    /// <summary>Whether GPTBot may crawl this space's published content. Denied by default.</summary>
    public bool AllowGptBot { get; set; }

    /// <summary>
    /// The deployment's floor for this space: empty, or <c>authenticated</c> to admit only signed-in
    /// readers whatever the space's repository declares. It adds to the space's access file and the
    /// site default, and never lifts either. Any other value stops the host at startup, because a
    /// floor naming a repository's permission could be satisfied by that repository's own mappings.
    /// Set by an environment overlay or, when the overlay leaves it empty, by <c>space.access</c> in the
    /// space's root <c>metadata.yml</c> (read at startup).
    /// </summary>
    public string Access { get; set; } = string.Empty;

    /// <summary>
    /// When true, the space is hidden unless a valid logical access policy is present. During
    /// compatibility migration that policy may come from the legacy access file; otherwise it is
    /// the <c>access</c> section of root <c>metadata.yml</c>. Off by default; turned on by either the
    /// deployment or <c>space.access-file-required</c> in root metadata.
    /// </summary>
    public bool AccessFileRequired { get; set; }

    /// <summary>Optional provider scope whose roles apply here, matched case-insensitively after trimming. Not sent to the shell.</summary>
    public string? RoleScope { get; set; }

    /// <summary>Active content source for this space: <c>Blob</c> or <c>FileSystem</c>.</summary>
    public string Source { get; set; } = "Blob";

    public SpaceBlobOptions Blob { get; set; } = new();

    public SpaceFileSystemOptions FileSystem { get; set; } = new();

    /// <summary>Overrides of <c>Site:Prerender</c> for this space only. Null inherits the site's settings.</summary>
    public SpacePrerenderOptions? Prerender { get; set; }

    public SpaceSearchOptions? Search { get; set; }

    /// <summary>True when this space claims the site root.</summary>
    public bool IsRootMounted =>
        string.IsNullOrWhiteSpace(RouteBase) || RouteBase == "/";

    /// <summary>The route base without trailing slash, e.g. <c>/diginsight.smartdocs</c>. Empty when root-mounted.</summary>
    public string NormalizedRouteBase =>
        IsRootMounted ? string.Empty : "/" + RouteBase.Trim('/');
}

public sealed class SpaceBlobOptions
{
    public string AccountUri { get; set; } = string.Empty;
    public string ContainerName { get; set; } = string.Empty;
}

public sealed class SpaceFileSystemOptions
{
    /// <summary>Root folder holding the Markdown content, resolved against the content root.</summary>
    public string RootPath { get; set; } = ".";
    public bool WatchForChanges { get; set; }
    public bool SkipReparsePoints { get; set; }
}
