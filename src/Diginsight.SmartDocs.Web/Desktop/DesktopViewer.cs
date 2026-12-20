using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Diginsight.Components.Configuration;
using Diginsight.Diagnostics;
using Diginsight.SmartDocs.Web.Metadata;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Win32.SafeHandles;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Diginsight.SmartDocs.Web.Desktop;

internal sealed class DesktopViewer
{
    public const string Switch = "--desktop";
    public const string ManifestExtension = ".smartdocs-spaces";
    private const int MaxManifestBytes = 64 * 1024;
    private const string OpenPath = "/_desktop/open/";
    private static readonly Regex Slug = new(@"\A[a-z0-9][a-z0-9-]{0,62}\z");
    private static ILogger? cachedLogger;
    private static ILogger logger => (cachedLogger ??= Observability.LoggerFactory?.CreateLogger(typeof(DesktopViewer))) ?? NullLogger.Instance;
    private readonly string secret = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    private readonly string cookie = "SmartDocsDesktop-" + Guid.NewGuid().ToString("N");
    private string? host;

    private DesktopViewer(Site site) => Definition = site;

    private Site Definition { get; }

    public static DesktopViewer FromArgs(string[] args)
    {
        if (args.Length != 2 || string.IsNullOrWhiteSpace(args[1]))
            throw new ArgumentException("Select one folder or one .smartdocs-spaces file.");

        string path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(args[1]));
        if (Directory.Exists(path))
        {
            CheckRoot(path);
            string title = Path.GetFileName(path);
            Space space = new()
            {
                Id = "local", Title = title, Root = path, RouteBase = "/"
            };
            ApplyPresentation(space);
            return new(new Site { Title = space.Title, Spaces = [space] });
        }

        if (!Path.GetExtension(path).Equals(ManifestExtension, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Select an existing folder or a .smartdocs-spaces file.");

        using FileStream stream = File.OpenRead(path);
        var bytes = new byte[MaxManifestBytes + 1];
        int length = stream.ReadAtLeast(bytes, bytes.Length, throwOnEndOfStream: false);
        if (length > MaxManifestBytes)
            throw new InvalidDataException("The SmartDocs Spaces file exceeds 64 KiB.");
        using var buffer = new MemoryStream(bytes, 0, length);
        using var reader = new StreamReader(buffer);
        Site site = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance)
                                             .WithDuplicateKeyChecking().Build().Deserialize<Site>(reader)
                                             ?? throw new InvalidDataException("The SmartDocs Spaces file is empty.");
        if (site.Version != 1 || string.IsNullOrWhiteSpace(site.Title) || site.Spaces is not { Count: > 0 and <= 32 })
            throw new InvalidDataException("A SmartDocs Spaces file needs version: 1, a title, and one to 32 spaces.");

        foreach (Space space in site.Spaces)
        {
            if (space is null || !Slug.IsMatch(space.Id ?? "") || string.IsNullOrWhiteSpace(space.Title) ||
                string.IsNullOrWhiteSpace(space.Root))
                throw new InvalidDataException("Each space needs a lowercase slug as id, a title, and a folder as root.");
            space.RouteBase ??= "/" + space.Id;
            if (!space.RouteBase.StartsWith('/') || !Slug.IsMatch(space.RouteBase[1..]))
                throw new InvalidDataException($"Space '{space.Id}' needs a routeBase such as '/guides'.");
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
            settings[key + "RouteBase"] = space.RouteBase;
            settings[key + "Source"] = "FileSystem";
            settings[key + "FileSystem:RootPath"] = space.Root;
            settings[key + "FileSystem:WatchForChanges"] = "true";
            settings[key + "FileSystem:SkipReparsePoints"] = "true";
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

            // A local file must never execute as a document from the viewer's origin.
            if (request.Path.StartsWithSegments("/_content"))
            {
                response.Headers.Append("Content-Security-Policy", "sandbox; default-src 'none'");
                response.OnStarting(static state =>
                {
                    var raw = (HttpResponse)state;
                    string? type = raw.ContentType?.Split(';', 2)[0];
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
        using var activity = Observability.ActivitySource.StartMethodActivity(logger);

        string edge = FindEdge();
        string profile = Directory.CreateTempSubdirectory("smartdocs-viewer-").FullName;
        try
        {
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

        space.Title = string.IsNullOrWhiteSpace(presentation.Title) ? space.Title : presentation.Title;
        space.Icon = presentation.Icon ?? space.Icon;
        space.IconPath = presentation.IconPath ?? space.IconPath;
        space.StylesheetPath = presentation.StylesheetPath ?? space.StylesheetPath;
        space.Description = presentation.Description ?? space.Description;
        space.RepositoryUrl = presentation.RepositoryUrl ?? space.RepositoryUrl;
        space.DefaultTheme = presentation.DefaultTheme ?? space.DefaultTheme;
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

    private static async Task<Process?> FindRelaunchedBrowserAsync(Process launcher)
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
        Console.Error.WriteLine(ex);
        if (OperatingSystem.IsWindows())
            MessageBox(IntPtr.Zero, ex.Message, "SmartDocs Desktop", 0x10);
    }

    [DllImport("user32.dll", EntryPoint = "MessageBoxW", CharSet = CharSet.Unicode)]
    private static extern int MessageBox(IntPtr window, string text, string title, uint type);

    public static bool IsLaunchError(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException or
            InvalidOperationException or Win32Exception or YamlException;

    private sealed class Site
    {
        public int Version { get; set; }
        public string Title { get; set; } = "";
        public List<Space> Spaces { get; set; } = [];
    }

    private sealed class Space
    {
        public string Id { get; set; } = "";
        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public string? Icon { get; set; }
        public string? IconPath { get; set; }
        public string? StylesheetPath { get; set; }
        public string? RepositoryUrl { get; set; }
        public string? DefaultTheme { get; set; }
        public string? RouteBase { get; set; }
        public string Root { get; set; } = "";
    }
}
