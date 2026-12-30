using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Diginsight.Components.Configuration;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Metadata;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Win32.SafeHandles;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Diginsight.SmartDocs.Web.Desktop;

internal sealed partial class DesktopViewer
{
    public const string Switch = "--desktop";
    public const string ManifestExtension = ".smartdocs-spaces";
    private const string SelectionHelp = "Select one local folder, .spaces file, or .smartdocs-spaces file. " +
        "Use --desktop [--rbacenabled true|false] <target>. RBAC is off by default.";
    private static readonly HashSet<string> DefaultNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "default.spaces", "default.smartdocs-spaces", "defaut.spaces", "defaut.smartdocs-spaces"
    };
    private const int MaxManifestBytes = 64 * 1024;
    private const string OpenPath = "/_desktop/open/";
    private static readonly Regex Slug = new(@"\A[a-z0-9][a-z0-9-]{0,62}\z");
    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(DesktopViewer))) ?? NullLogger.Instance;
    private readonly string secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private readonly string cookie = "SmartDocsDesktop-" + Guid.NewGuid().ToString("N");
    private string? host;
    private volatile bool viewerOpened;

    private DesktopViewer(Site site) => Definition = site;

    private Site Definition { get; }
    public bool RbacEnabled { get; private set; }

    public static DesktopViewer FromArgs(string[] args)
    {
        bool rbacEnabled = args switch
        {
            [Switch, _] => false,
            [Switch, "--rbacenabled", string value, _] => value.ToLowerInvariant() switch
            {
                "true" or "$true" => true,
                "false" or "$false" => false,
                _ => throw new ArgumentException(SelectionHelp)
            },
            _ => throw new ArgumentException(SelectionHelp)
        };
        string target = args[^1];
        if (string.IsNullOrWhiteSpace(target) || target.StartsWith("--", StringComparison.Ordinal))
            throw new ArgumentException(SelectionHelp);

        DesktopViewer viewer = OpenTarget(target);
        viewer.RbacEnabled = rbacEnabled;
        return viewer;
    }

    private static DesktopViewer OpenTarget(string target)
    {
        string path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(target));
        CheckLocalDrive(path);
        if (Directory.Exists(path))
        {
            CheckRoot(path);
            FileSystemInfo[] defaults;
            try
            {
                defaults = new DirectoryInfo(path).EnumerateFileSystemInfos()
                    .Where(entry => DefaultNames.Contains(entry.Name) &&
                        (entry is FileInfo || entry.Attributes.HasFlag(FileAttributes.ReparsePoint)))
                    .OrderBy(entry => entry.Name, StringComparer.Ordinal).ToArray();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new InvalidDataException("Cannot check this folder for a default collection. Check read permissions or open a file explicitly.", ex);
            }
            if (defaults.Length > 1)
                throw new InvalidDataException($"Conflicting defaults: {string.Join(", ", defaults.Select(f => f.Name))}. Open one file explicitly or rename the others.");
            if (defaults.Length == 0)
            {
                Space space = new() { Id = "local", Title = Path.GetFileName(path), Root = path, RouteBase = "/" };
                ApplyPresentation(space);
                return new(new Site { Title = space.Title, Spaces = [space] });
            }
            path = defaults[0].FullName;
        }

        string extension = Path.GetExtension(path);
        if (!extension.Equals(ManifestExtension, StringComparison.OrdinalIgnoreCase) &&
            !extension.Equals(".spaces", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException(SelectionHelp);

        try
        {
            byte[] bytes = ReadLocalFile(path, MaxManifestBytes);
            using var reader = new StreamReader(new MemoryStream(bytes), new UTF8Encoding(false, true));
            string text = reader.ReadToEnd();
            var events = new Parser(new StringReader(text));
            bool alias = false;
            bool tagged = false;
            int depth = 0;
            while (events.MoveNext())
            {
                alias |= events.Current is AnchorAlias;
                tagged |= events.Current is NodeEvent { Tag.IsEmpty: false };
                depth += events.Current?.NestingIncrease ?? 0;
                if (depth > 64)
                    throw new InvalidDataException("Reduce YAML nesting to at most 64 levels.");
            }

            var yaml = new YamlStream();
            yaml.Load(new StringReader(text));
            if (yaml.Documents.Count != 1 || yaml.Documents[0].RootNode is not YamlMappingNode document ||
                !document.Children.TryGetValue("version", out YamlNode? version) || version is not YamlScalarNode number)
                throw new InvalidDataException("Use one YAML mapping with version: 1 or version: 2.");
            return number.Value switch
            {
                "1" => ReadLegacy(path, text),
                "2" when alias => throw new InvalidDataException("Replace YAML aliases with explicit entries in version 2."),
                "2" when tagged => throw new InvalidDataException("Remove explicit YAML tags from the version 2 collection."),
                "2" when reader.CurrentEncoding.CodePage != Encoding.UTF8.CodePage =>
                    throw new InvalidDataException("Save the version 2 file as UTF-8."),
                "2" => ReadCollection(path, document),
                _ => throw new InvalidDataException("Unsupported version. Use version: 1 or version: 2.")
            };
        }
        catch (YamlException ex)
        {
            throw new InvalidDataException($"Correct the YAML in {Path.GetFileName(path)} at line {ex.Start.Line}, column {ex.Start.Column}. Check for duplicate or invalid keys.", ex);
        }
        catch (DecoderFallbackException ex)
        {
            throw new InvalidDataException($"Save {Path.GetFileName(path)} as UTF-8.", ex);
        }
    }

    private static DesktopViewer ReadLegacy(string path, string text)
    {
        using var reader = new StringReader(text);
        Site site = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance)
                                             .WithDuplicateKeyChecking().Build().Deserialize<Site>(reader)
                                             ?? throw new InvalidDataException("The SmartDocs Spaces file is empty.");
        if (site.Version != 1 || string.IsNullOrWhiteSpace(site.Title) || site.Spaces is not { Count: > 0 and <= 32 })
            throw new InvalidDataException("A SmartDocs Spaces file needs version: 1, a title, and one to 32 spaces.");

        for (int i = 0; i < site.Spaces.Count; i++)
        {
            Space space = site.Spaces[i];
            if (space is null || !Slug.IsMatch(space.Id ?? "") || string.IsNullOrWhiteSpace(space.Title) ||
                string.IsNullOrWhiteSpace(space.Root))
                throw new InvalidDataException($"Entry {i + 1}: use a lowercase slug as id, a title, and a folder as root.");
            space.RouteBase ??= "/" + space.Id;
            if (!space.RouteBase.StartsWith('/') || !Slug.IsMatch(space.RouteBase[1..]))
                throw new InvalidDataException($"Entry {i + 1}: use a routeBase such as '/guides'.");
            space.Root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(space.Root, Path.GetDirectoryName(path)!));
            CheckRoot(space.Root);
            ApplyPresentation(space);
        }

        return new(site);
    }

    public void Configure(WebApplicationBuilder builder, ILoggerFactory loggerFactory)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(
            logger, () => new { title = Definition.Title, spaceCount = Definition.Spaces.Count });

        var settings = new Dictionary<string, string?>
        {
            ["AllowedHosts"] = "127.0.0.1",
            ["Site:Title"] = Definition.Title,
            ["Site:Branding:ProductName"] = Definition.Title,
            ["Site:IndexIntro"] = "Open documentation directly from these folders:",
            ["Site:UseRootFolderLanding"] = "true",
            ["Site:Search:ClientEnabled"] = "true",
            ["Diginsight:Activities:EnablePayloadLogging"] = "false",
            ["Observability:Log4NetEnabled"] = "false",
            ["OpenTelemetry:EnableMetrics"] = "false",
            ["OpenTelemetry:EnableTraces"] = "false"
        };
        for (int i = 0; i < Definition.Spaces.Count; i++)
        {
            Space space = Definition.Spaces[i];
            string key = $"Site:Spaces:{i}:";
            settings[key + "Id"] = space.Id;
            settings[key + "Title"] = space.Title;
            settings[key + "Description"] = space.Description;
            settings[key + "Icon"] = space.Icon;
            settings[key + "IconPath"] = space.IconPath;
            settings[key + "StylesheetPath"] = space.StylesheetPath;
            settings[key + "RepositoryUrl"] = space.RepositoryUrl;
            settings[key + "DefaultTheme"] = space.DefaultTheme;
            settings[key + "AccentColor"] = space.AccentColor;
            settings[key + "AccentColorDark"] = space.AccentColorDark;
            settings[key + "HeaderColor"] = space.HeaderColor;
            settings[key + "BodyColor"] = space.BodyColor;
            settings[key + "BodyColorDark"] = space.BodyColorDark;
            settings[key + "RouteBase"] = space.RouteBase;
            settings[key + "Source"] = "FileSystem";
            settings[key + "FileSystem:RootPath"] = space.Root;
            settings[key + "FileSystem:WatchForChanges"] = "true";
            settings[key + "FileSystem:SkipReparsePoints"] = "true";
            // Keep policy classification (including search download eligibility) independent of filtering.
            var policy = space.Options ?? space.LegacyPresentation;
            if (policy is not null)
            {
                settings[key + "Access"] = policy.Access ?? "";
                settings[key + "AccessFileRequired"] = (policy.AccessFileRequired == true).ToString();
                settings[key + "RoleScope"] = policy.RoleScope;
            }
            if (space.Options is { } options)
            {
                settings[key + "Search:Enabled"] = options.Search?.Enabled?.ToString();
                settings[key + "Search:ClientEnabled"] = options.Search?.ClientEnabled?.ToString();
                settings[key + "Prerender:MinSourceBytes"] = options.Prerender?.MinSourceBytes?.ToString(System.Globalization.CultureInfo.InvariantCulture);
                void Disable(string setting, bool? requested)
                {
                    settings[key + setting] = "false";
                    if (requested == true)
                        loggerFactory.CreateLogger<DesktopViewer>().LogWarning(
                            "Entry {Entry}: Desktop disables {Setting} for live, read-only sources.", i + 1, setting);
                }
                Disable("AllowGptBot", options.AllowGptBot);
                Disable("Search:ImmutableFileSystem", options.Search?.ImmutableFileSystem);
                Disable("Prerender:Enabled", options.Prerender?.Enabled);
                Disable("Prerender:WriteBack", options.Prerender?.WriteBack);
            }
        }

        builder.Configuration.Sources.Clear();
        builder.Configuration.AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddInMemoryCollection(settings);
        // The Diginsight hook initializes its shared logger. Give it no deployment providers.
        HostBuilderExtensions.ConfigureAppConfiguration2(builder.Environment,
            new ConfigurationBuilder().SetFileProvider(new NullFileProvider()), loggerFactory);
        builder.WebHost.ConfigureKestrel(options => options.Listen(IPAddress.Loopback, 0));
    }

    public void Protect(WebApplication app)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        app.Use(async (context, next) =>
        {
            HttpRequest request = context.Request;
            HttpResponse response = context.Response;
            string? expectedHost = Volatile.Read(ref host);
            string fetchSite = request.Headers["Sec-Fetch-Site"].ToString();
            string origin = request.Headers.Origin.ToString();
            if (expectedHost is null || !string.Equals(request.Host.Value, expectedHost, StringComparison.Ordinal) ||
                fetchSite is "cross-site" or "same-site" ||
                (origin.Length != 0 && origin != $"http://{expectedHost}"))
            {
                response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            response.Headers["Referrer-Policy"] = "no-referrer";
            response.Headers.XContentTypeOptions = "nosniff";
            response.Headers.ContentSecurityPolicy = "default-src 'self'; " +
                "script-src 'self' 'wasm-unsafe-eval'; style-src 'self' 'unsafe-inline'; " +
                "img-src 'self' data:; object-src 'none'; frame-src 'none'; frame-ancestors 'none'; " +
                $"connect-src 'self' ws://{expectedHost}; form-action 'none'; base-uri 'self'";
            response.Headers.CacheControl = "no-store";
            if (HttpMethods.IsGet(request.Method) && request.Path.Value == OpenPath + secret)
            {
                viewerOpened = true;
                response.Cookies.Append(cookie, secret, new CookieOptions
                {
                    HttpOnly = true, SameSite = SameSiteMode.Strict, Path = "/"
                });
                response.Redirect("/");
                return;
            }

            if (!request.Cookies.TryGetValue(cookie, out string? value) || value != secret)
            {
                response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }

            if (request.Path == "/_desktop/signin")
            {
                if (!HttpMethods.IsPost(request.Method))
                {
                    response.Headers.Allow = "POST";
                    response.StatusCode = StatusCodes.Status405MethodNotAllowed;
                    return;
                }
                if (fetchSite != "same-origin" || origin.Length == 0 || request.Headers["X-SmartDocs-Desktop"] != "signin")
                {
                    response.StatusCode = StatusCodes.Status403Forbidden;
                    return;
                }

                using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
                    context.RequestAborted, app.Lifetime.ApplicationStopping);
                try
                {
                    await SignInAsync(context.RequestServices, cancellation.Token);
                    response.StatusCode = StatusCodes.Status204NoContent;
                }
                catch (DesktopSignInException ex)
                {
                    await Results.Problem(title: ex.Message, statusCode: StatusCodes.Status503ServiceUnavailable)
                        .ExecuteAsync(context);
                }
                return;
            }

            // A local file must never execute as a document from the viewer's origin.
            if (request.Path.StartsWithSegments("/_content"))
            {
                response.Headers.Append("Content-Security-Policy", "sandbox; default-src 'none'");
                response.OnStarting(state =>
                {
                    var raw = (HttpResponse)state;
                    string? type = raw.ContentType?.Split(';', 2)[0];
                    if (type == "text/css" && raw.StatusCode == StatusCodes.Status200OK &&
                        stylesheets.Contains(raw.HttpContext.Request.Path.Value ?? ""))
                        return Task.CompletedTask;
                    if (type is not ("image/png" or "image/jpeg" or "image/gif" or "image/webp" or
                        "image/avif" or "image/x-icon" or "image/bmp" or "image/svg+xml" or "text/markdown" or "text/plain"))
                    {
                        raw.ContentType = "application/octet-stream";
                        raw.Headers.ContentDisposition = "attachment";
                    }
                    return Task.CompletedTask;
                }, response);
            }
            await next(context);
        });
    }

    public async Task RunAsync(WebApplication app)
    {
        string edge = FindEdge();
        string profile = Directory.CreateTempSubdirectory("smartdocs-viewer-").FullName;
        try
        {
            // Complete the activity while the host's logging providers are still alive.
            using var activity = Observability.ActivitySource.StartMethodActivity(logger);
            await app.StartAsync();
            var address = new Uri(app.Urls.Single());
            Volatile.Write(ref host, address.Authority);
            var launch = new ProcessStartInfo(edge);
            launch.ArgumentList.Add("--user-data-dir=" + profile);
            launch.ArgumentList.Add("--no-first-run");
            launch.ArgumentList.Add("--disable-sync");
            launch.ArgumentList.Add("--disable-background-mode");
            launch.ArgumentList.Add("--app=" + new Uri(address, OpenPath + secret));
            using Process launcher = Process.Start(launch) ?? throw new InvalidOperationException("Could not start Microsoft Edge.");
            using Process? child = await FindRelaunchedBrowserAsync(launcher);
            Process browser = child ?? launcher;
            try
            {
                await browser.WaitForExitAsync(app.Lifetime.ApplicationStopping);
            }
            catch (OperationCanceledException) when (app.Lifetime.ApplicationStopping.IsCancellationRequested)
            {
                if (!browser.HasExited)
                    browser.CloseMainWindow();
            }
        }
        finally
        {
            await app.StopAsync();
            await app.DisposeAsync();
            try
            {
                Directory.Delete(profile, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Console.Error.WriteLine($"Could not remove the temporary SmartDocs browser profile: {ex.Message}");
            }
        }
    }

    public static bool IsReadable(string root, string path)
    {
        string relative = Path.GetRelativePath(root, path);
        if (Path.IsPathRooted(relative) || relative == ".." ||
            relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            return false;
        try
        {
            for (string? current = path; current is not null; current = Path.GetDirectoryName(current))
                if ((File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                    return false;
            return true;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return false;
        }
    }

    private static void CheckRoot(string path)
    {
        if (path == Path.GetPathRoot(path) || path.StartsWith(@"\\", StringComparison.Ordinal) ||
            !Directory.Exists(path) || !IsReadable(path, path))
            throw new InvalidDataException($"Choose an existing local folder without junctions or symbolic links: {path}");
    }

    private static void ApplyPresentation(Space space)
    {
        string file = Path.Combine(space.Root, MetadataParser.FileName);
        if (!File.Exists(file))
            return;

        MetadataOutcome outcome = new MetadataParser().Parse(File.ReadAllBytes(file), isContentRoot: true);
        if (outcome.Status != MetadataStatus.Valid)
            throw new InvalidDataException($"Invalid space metadata at '{file}': {outcome.Problem}");

        SpacePresentation? presentation = outcome.Document?.Space;
        if (presentation is null)
            return;

        space.LegacyPresentation = presentation;
        space.Title = string.IsNullOrWhiteSpace(presentation.Title) ? space.Title : presentation.Title;
        space.Icon = presentation.Icon ?? space.Icon;
        space.IconPath = presentation.IconPath ?? space.IconPath;
        space.StylesheetPath = presentation.StylesheetPath ?? space.StylesheetPath;
        space.Description = presentation.Description ?? space.Description;
        space.RepositoryUrl = presentation.RepositoryUrl ?? space.RepositoryUrl;
        space.DefaultTheme = presentation.DefaultTheme ?? space.DefaultTheme;
        space.AccentColor = presentation.AccentColor ?? space.AccentColor;
        space.AccentColorDark = presentation.AccentColorDark ?? space.AccentColorDark;
        space.HeaderColor = presentation.HeaderColor ?? space.HeaderColor;
        space.BodyColor = presentation.BodyColor ?? space.BodyColor;
        space.BodyColorDark = presentation.BodyColorDark ?? space.BodyColorDark;
    }

    private static string FindEdge()
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        string edge = new[] { Environment.SpecialFolder.ProgramFilesX86, Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.LocalApplicationData }
            .Select(folder => Path.Combine(Environment.GetFolderPath(folder), "Microsoft", "Edge", "Application", "msedge.exe"))
            .FirstOrDefault(File.Exists) ?? throw new FileNotFoundException("Install Microsoft Edge to open SmartDocs Desktop.");
        activity?.SetOutput(new { edge });
        return edge;
    }

    private async Task<Process?> FindRelaunchedBrowserAsync(Process launcher)
    {
        using var activity = Observability.ActivitySource.StartMethodActivity(logger, () => new { launcherId = launcher.Id });

        // Edge can start a second browser process for a new profile and exit the initial launcher.
        // Wait on that browser, not on the launcher that handed the viewer off to it.
        await Task.WhenAny(launcher.WaitForExitAsync(), Task.Delay(750));
        if (!launcher.HasExited)
            return null;

        using SafeFileHandle snapshot = CreateToolhelp32Snapshot(2, 0);
        var entry = new ProcessEntry { Size = (uint)Marshal.SizeOf<ProcessEntry>(), Name = "" };
        if (!snapshot.IsInvalid && Process32First(snapshot, ref entry))
        {
            do
            {
                if (entry.ParentId == launcher.Id && entry.Name.Equals("msedge.exe", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        return Process.GetProcessById((int)entry.ProcessId);
                    }
                    catch (ArgumentException)
                    {
                        // Edge closed while its process snapshot was being read.
                    }
                }
            }
            while (Process32Next(snapshot, ref entry));
        }
        // The viewer may already have opened and closed during the launcher handoff.
        if (launcher.ExitCode == 0 && viewerOpened)
            return null;
        throw new InvalidOperationException($"Microsoft Edge closed before the viewer started (exit code {launcher.ExitCode}).");
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public uint Size, Usage, ProcessId;
        public UIntPtr DefaultHeap;
        public uint ModuleId, Threads, ParentId;
        public int Priority;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string Name;
    }

    [DllImport("kernel32.dll")]
    private static extern SafeFileHandle CreateToolhelp32Snapshot(uint flags, uint processId);

    [DllImport("kernel32.dll", EntryPoint = "Process32FirstW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32First(SafeFileHandle snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll", EntryPoint = "Process32NextW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool Process32Next(SafeFileHandle snapshot, ref ProcessEntry entry);

    public static void ShowError(Exception ex)
    {
        Console.Error.WriteLine(ex.Message);
        if (OperatingSystem.IsWindows())
            MessageBox(IntPtr.Zero, ex.Message, "SmartDocs Desktop", 0x10);
    }

    [DllImport("user32.dll", EntryPoint = "MessageBoxW", CharSet = CharSet.Unicode)]
    private static extern int MessageBox(IntPtr window, string text, string title, uint type);

    public static bool IsLaunchError(Exception ex) =>
        ex is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or
            InvalidOperationException or Win32Exception or YamlException;

    private sealed class Site
    {
        public int Version { get; set; }
        public string Title { get; set; } = "";
        public List<Space> Spaces { get; set; } = [];
    }

    private sealed class Space
    {
        [YamlIgnore]
        public SpacePresentation? Options { get; init; }
        [YamlIgnore]
        public SpacePresentation? LegacyPresentation { get; set; }
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public string? Icon { get; set; }
        public string? IconPath { get; set; }
        public string? StylesheetPath { get; set; }
        public string? RepositoryUrl { get; set; }
        public string? DefaultTheme { get; set; }
        public string? AccentColor { get; set; }
        public string? AccentColorDark { get; set; }
        public string? HeaderColor { get; set; }
        public string? BodyColor { get; set; }
        public string? BodyColorDark { get; set; }
        public string? RouteBase { get; set; }
        public string Root { get; set; } = "";
    }
}
