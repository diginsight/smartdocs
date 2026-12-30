using System.Text;
using Diginsight.SmartDocs.Web.Desktop;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using static MetadataRegressionChecks;

internal static class DesktopCollectionChecks
{
    public static void Run()
    {
        DirectoryInfo fixture = Directory.CreateTempSubdirectory("smartdocs-collection-");
        try
        {
            Check(fixture.FullName);
        }
        finally
        {
            fixture.Delete(true);
        }
        Console.WriteLine("PASS: desktop discovery, both manifest versions, local roots, composition and limits.");
    }

    private static void Check(string root)
    {
        string team = Directory.CreateDirectory(Path.Combine(root, "Team notes")).FullName;
        string product = Directory.CreateDirectory(Path.Combine(team, "product", "docs")).FullName;
        Directory.CreateDirectory(Path.Combine(team, "releases", "docs"));
        string manual = Directory.CreateDirectory(Path.Combine(team, "manual")).FullName;
        Directory.CreateDirectory(Path.Combine(team, "日本語 notes"));
        string file = Path.Combine(team, "team.spaces");
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            ContentRootPath = Path.GetFullPath("src/Diginsight.SmartDocs.Web")
        });

        SiteOptions Open(string path, string? rbac = null)
        {
            DesktopViewer.FromArgs(rbac is null ? ["--desktop", path] : ["--desktop", "--rbacenabled", rbac, path])
                .Configure(builder, NullLoggerFactory.Instance);
            SiteOptions site = builder.Configuration.GetRequiredSection("Site").Get<SiteOptions>()
                ?? throw new InvalidOperationException("Missing bound desktop site.");
            _ = new SpaceRegistry(site.Spaces);
            return site;
        }
        SiteOptions Load(string yaml)
        {
            File.WriteAllText(file, yaml);
            return Open(file);
        }
        static void RejectArgs(string[] args, string reason)
        {
            try
            {
                DesktopViewer.FromArgs(args);
            }
            catch (Exception ex) when (DesktopViewer.IsLaunchError(ex))
            {
                Assert(ex.Message.Contains(reason, StringComparison.OrdinalIgnoreCase), $"Expected {reason}: {ex.Message}");
                return;
            }
            throw new InvalidOperationException($"Expected rejection: {reason}");
        }
        static void Reject(string path, string reason) => RejectArgs(["--desktop", path], reason);
        void Invalid(string yaml, string reason)
        {
            File.WriteAllText(file, yaml);
            Reject(file, reason);
        }

        const string minimal = "spaces: [{root: product/docs}, {root: releases/docs}]\nversion: 2";
        const string legacy = "title: Team\nversion: 1\nspaces: [{id: docs, root: product/docs, title: Old}]";
        const string single = "version: 2\nspaces: [{root: .}]";
        RejectArgs(["--desktop"], ".spaces file, or .smartdocs-spaces file");
        RejectArgs(["--desktop", team, product], "one local folder");
        Assert(!DesktopViewer.FromArgs(["--desktop", team]).RbacEnabled &&
            !DesktopViewer.FromArgs(["--desktop", "--rbacenabled", "False", team]).RbacEnabled &&
            !DesktopViewer.FromArgs(["--desktop", "--rbacenabled", "$false", team]).RbacEnabled &&
            DesktopViewer.FromArgs(["--desktop", "--rbacenabled", "True", team]).RbacEnabled &&
            DesktopViewer.FromArgs(["--desktop", "--rbacenabled", "$true", team]).RbacEnabled,
            "RBAC defaults off and accepts native PowerShell booleans and literal forms.");
        RejectArgs(["--desktop", "--rbacenabled"], "true|false");
        RejectArgs(["--desktop", "--rbacenabled", "true"], "true|false");
        RejectArgs(["--desktop", "--rbacenabled", "unknown", team], "true|false");
        RejectArgs(["--desktop", "--rbacenabled", "1", team], "true|false");
        RejectArgs(["--desktop", "--rbacenabled", "true", "--rbacenabled", "false", team], "true|false");
        RejectArgs(["--desktop", team, "--rbacenabled", "true"], "true|false");
        Invalid(single + "\nrbacEnabled: true", "rbacEnabled");
        Invalid("version: 2\nspaces: [{root: ., rbacEnabled: false}]", "rbacEnabled");
        string localMetadata = Path.Combine(team, "metadata.yml");
        File.WriteAllText(localMetadata, "schema: smartdocs-metadata/v1\nrbacEnabled: true\nspace: {access: authenticated}\n");
        Assert(!DesktopViewer.FromArgs(["--desktop", team]).RbacEnabled &&
            Open(team, "true").Spaces.Single() is { Id: "local", Access: "authenticated" },
            "Folder metadata supplies access requirements, not the launch setting.");
        File.Delete(localMetadata);
        File.Delete(file);
        Reject(Path.Combine(team, "collection.yml"), ".spaces file, or .smartdocs-spaces file");
        Reject(file, "existing file");
        File.WriteAllText(Path.Combine(root, "default.spaces"), single);
        File.WriteAllText(Path.Combine(product, "default.spaces"), "invalid");
        File.WriteAllText(file, minimal);
        Directory.CreateDirectory(Path.Combine(team, "default.smartdocs-spaces"));
        Assert(Open(team).Spaces.Single().Id == "local", "Ignore parents, descendants, ordinary directories and non-default files.");
        Directory.Delete(Path.Combine(team, "default.smartdocs-spaces"));
        SiteOptions bare = Open(file);
        Assert(bare.Title == "team" && bare.Spaces.Select(s => s.RouteBase).SequenceEqual(["/space-1", "/space-2"]),
            "Repeated unnamed folders receive position-based routes.");
        Assert(Load("version: 2\nspaces: [{root: '日本語 notes'}]").Spaces.Single() is
            { Title: "日本語 notes", Id: "space-1" }, "Unsuitable names still open.");
        Assert(Load(single).Spaces.Single().FileSystem.RootPath == team, "A dot root selects its own directory.");
        Assert(Load($"version: 2\nspaces: [{{root: '{manual}'}}]").Spaces.Single().FileSystem.RootPath == manual,
            "Accept a fully qualified local root.");
        Assert(Load("version: 2\nspaces: [{root: product/../manual}]").Spaces.Single().FileSystem.RootPath == manual,
            "Resolve parent segments against the manifest, not the process working directory.");
        string metadata = Path.Combine(product, MetadataParser.FileName);
        File.WriteAllText(metadata, """
            schema: smartdocs-metadata/v1
            space:
              id: product.docs
              route-base: /
              title: Product
              icon-path: logo.svg
              future-setting: safe
              access: authenticated
              access-file-required: true
              role-scope: Product
              search: {enabled: true, client-enabled: false}
              prerender: {min-source-bytes: 100}
            access: {}
            """);

        File.WriteAllText(file, legacy);
        foreach (string rbac in new[] { "true", "false" })
        {
            Assert(Open(file, rbac).Spaces.Single() is
                { Id: "docs", Access: "authenticated", AccessFileRequired: true, RoleScope: "Product" },
                "Explicit v1 previews retain the launch identity and apply root access settings.");
        }

        foreach (string name in new[] { "Default.SPACES", "default.smartdocs-spaces", "defaut.spaces", "defaut.smartdocs-spaces" })
        {
            string manifest = Path.Combine(team, name);
            foreach (string yaml in new[] { legacy, minimal, single })
            {
                File.WriteAllText(manifest, yaml);
                SiteOptions direct = Open(manifest);
                SiteOptions discovered = Open(team);
                Assert(direct.Title == discovered.Title &&
                    System.Text.Json.JsonSerializer.Serialize(direct.Spaces) == System.Text.Json.JsonSerializer.Serialize(discovered.Spaces),
                    "Default and explicit launches must match without expanding child defaults.");
                if (yaml == legacy)
                    Assert(direct.Spaces.Single() is { Id: "docs", Title: "Product", RouteBase: "/docs", Access: "authenticated" },
                        "Version 1 keeps the configured identity and inherits display and policy fields.");
                if (yaml == minimal)
                    Assert(direct.Spaces.Count == 2 && direct.Spaces[0] is
                        { Id: "product.docs", RouteBase: "/product.docs", Access: "authenticated", AccessFileRequired: true,
                          Search.ClientEnabled: false } && direct.Spaces[1].RouteBase == "/docs",
                        "Inherited '/' yields to the index and unnamed siblings use their basename.");
            }
            File.WriteAllText(manifest, "version: [");
            Reject(team, "YAML");
            File.WriteAllText(manifest, "version: 2\nspaces: [{root: missing}]");
            Reject(team, "Entry 1");
            using (File.Open(manifest, FileMode.Open, FileAccess.Read, FileShare.None))
                Reject(team, Path.GetFileName(manifest));
            string conflict = Path.Combine(team, name.EndsWith(".spaces", StringComparison.OrdinalIgnoreCase)
                ? "default.smartdocs-spaces" : "default.spaces");
            File.WriteAllText(conflict, single);
            Reject(team, "Conflicting defaults");
            Assert(Open(conflict).Spaces.Count == 1, "An explicit selection bypasses conflicting defaults.");
            File.Delete(conflict);
            File.Delete(manifest);
        }

        string previous = Directory.CreateDirectory(Path.Combine(team, "previous release", "docs")).FullName;
        File.Copy(metadata, Path.Combine(previous, MetadataParser.FileName));
        const string comparison = """
            version: 2
            spaces:
              - root: product/docs
              - root: previous release/docs
                id: product.previous
                routeBase: /previous
            """;
        const string full = """
            version: 2
            title: Library
            spaces:
              - root: manual
                id: example.manual
                routeBase: /manual
                title: Equipment
                icon: Book
                iconPath: images/logo.svg
                stylesheetPath: styles/manual.css
                headerColor: "#234567"
                bodyColor: "#eef"
                bodyColorDark: "#112233"
                description: Help
                repositoryUrl: https://example.org/manual
                defaultTheme: cosmo
                access: authenticated
                accessFileRequired: true
                roleScope: manual
                allowGptBot: true
                search: {enabled: true, clientEnabled: false, immutableFileSystem: true}
                prerender: {enabled: true, writeBack: true, minSourceBytes: 45}
                x-category: reference
            """;
        const string mixed = full + "\n  - {root: releases/docs}\n  - root: product/docs\n    title: Override\n" +
            "    iconPath: ''\n    access: ''\n    accessFileRequired: false\n    search: {enabled: false}\n    prerender: {minSourceBytes: 0}";
        string? expected = null;
        foreach (string suffix in new[] { ".spaces", ".smartdocs-spaces" })
        {
            file = Path.Combine(team, "team" + suffix);
            SiteOptions aliases = Load(comparison);
            Assert(aliases.Spaces[0].Id == "product.docs" && aliases.Spaces[1] is
                { Id: "product.previous", RouteBase: "/previous", Title: "Product", Access: "authenticated" },
                "Aliases distinguish copies without changing either checkout or dropping its floor.");
            Assert(Load(full).Spaces.Single() is
                { Id: "example.manual", RouteBase: "/manual", Title: "Equipment", Icon: "Book", IconPath: "images/logo.svg",
                  StylesheetPath: "styles/manual.css", HeaderColor: "#234567", Description: "Help", RepositoryUrl: "https://example.org/manual",
                  BodyColor: "#eef", BodyColorDark: "#112233",
                  DefaultTheme: "cosmo", Access: "authenticated", AccessFileRequired: true, RoleScope: "manual", AllowGptBot: false,
                  Search: { Enabled: true, ClientEnabled: false, ImmutableFileSystem: false },
                  Prerender: { Enabled: false, WriteBack: false, MinSourceBytes: 45 },
                  Source: "FileSystem", FileSystem: { WatchForChanges: true, SkipReparsePoints: true } },
                "Full inline settings bind without metadata and cannot enable writes or disable watching.");
            SiteOptions result = Load(mixed);
            string actual = System.Text.Json.JsonSerializer.Serialize(result.Spaces);
            expected ??= actual;
            Assert(expected == actual, "Renaming only the suffix preserves every ordered space option.");
            Assert(result.Spaces.Count == 3 && result.Spaces[2] is
                { Title: "Override", IconPath: "", RoleScope: "Product", Access: "authenticated", AccessFileRequired: true,
                  Search: { Enabled: false, ClientEnabled: false }, Prerender.MinSourceBytes: 0 },
                "Individual overrides, sibling inheritance, and restrictive access compose.");
            Assert(Load("version: 2\nspaces: [{root: product/docs}]").Spaces.Single() is
                { Title: "Product", RouteBase: "/", IconPath: "logo.svg", Prerender.MinSourceBytes: 100 },
                "Omitting an override reveals the root value on reopen.");
            Invalid(mixed.Replace("title: Override", "roleScope: another"), "roleScope");
            Invalid(mixed.Replace("title: Override", "routeBase: /MANUAL"), "routeBase");
            Invalid(mixed.Replace("title: Override", "id: EXAMPLE.manual"), "distinct IDs");
            Invalid(mixed.Replace("title: Override", "routeBase: /"), "index");
            Assert(!Directory.EnumerateFileSystemEntries(manual).Any(), "No source artifacts or synthesized metadata.");
            string missing = Path.Combine(manual, "metadata.yml");
            File.WriteAllText(missing, "schema: smartdocs-metadata/v1\naccess: {invalid: true}");
            Invalid(full, "metadata.yml");
            File.WriteAllBytes(missing, new byte[MetadataParser.MaxBytes + 1]);
            Invalid(full, "bytes");
            using (File.Open(missing, FileMode.Open, FileAccess.Read, FileShare.None))
                Invalid(full, "Entry 1");
            File.Move(missing, Path.Combine(manual, "access.metadata.yml"));
            Invalid(full, "Convert");
            string misnamed = Path.Combine(manual, "Metadata.yml");
            File.Move(Path.Combine(manual, "access.metadata.yml"), misnamed);
            Invalid(full, "Metadata.yml");
            File.Delete(misnamed);
            File.WriteAllText(missing, "schema: smartdocs-metadata/v1\nlabel: Manual");
            Assert(Load(full).Spaces.Single().Title == "Equipment", "Valid metadata without space allows inline settings.");
            File.Delete(missing);
        }

        Invalid(minimal.Replace("releases/docs", "product"), "overlaps");
        Invalid(minimal.Replace("releases/docs", "product/../product/docs"), "overlaps");
        Invalid("version: 2\nspaces: []", "32");
        Invalid("version: 3\nspaces: []", "version");
        Invalid("spaces: [{root: manual}]", "version");
        Invalid(single + "\n---\nversion: 2", "mapping");
        Invalid("version: 2\nspaces: [&entry {root: manual}, *entry]", "aliases");
        Invalid("version: 2\nspaces: [{root: manual, title: !!null Book}]", "tags");
        Invalid(single + "\nextra: " + new string('[', 65) + new string(']', 65), "nesting");
        File.WriteAllBytes(file, [.. Encoding.UTF8.GetBytes(single + "\n# "), 0xff]);
        Reject(file, "UTF-8");
        File.WriteAllText(file, single, Encoding.Unicode);
        Reject(file, "UTF-8");
        Invalid(single + "\nversion: 2", "YAML");
        Invalid(single + "\nsource: Blob", "source");
        foreach (string bad in new[] { "id: null", "routeBase: relative", "title: ''", "access: {requires: []}",
            "root: another", "search: {client: true}", "prerender: {minSourceBytes: -1}", "blob: {}",
            "fileSystem: {}", "iconPath: ../escape", "stylesheetPath: https://example.org/a.css",
            "defaultTheme: nonexistent", "repositoryUrl: file:///manual", "accessFileRequired: 'false'",
            "title: null", "description: ~", "search: []", "search: {enabled: 1}", "routeBase: /a/b" })
            Invalid($"version: 2\nspaces: [{{root: manual, {bad}}}]", bad == "root: another" ? "YAML" : "Entry 1");
        if (OperatingSystem.IsWindows())
            foreach (string bad in new[] { @"C:manual", @"\manual", @"\\server\share", @"\\?\C:\manual", @"C:\" })
                Invalid($"version: 2\nspaces: [{{root: '{bad}'}}]", "Entry 1");
        string prefix = single + "\n# 日本語";
        string limit = prefix + new string('x', 65536 - Encoding.UTF8.GetByteCount(prefix));
        Assert(Load(limit).Spaces.Count == 1, "The UTF-8 byte limit is inclusive.");
        Invalid(limit + "x", "65536");
        for (int i = 1; i <= 32; i++)
            Directory.CreateDirectory(Path.Combine(team, "root" + i));
        string max = "version: 2\nspaces:\n" + string.Concat(Enumerable.Range(1, 32).Select(i => $"  - root: root{i}\n"));
        Assert(Load(max).Spaces.Count == 32, "All 32 roots open in manifest order.");
        Invalid(max + "  - root: manual", "32");
        File.WriteAllText(file, mixed);
        string moved = Path.Combine(root, "Moved team");
        Directory.Move(team, moved);
        Assert(Open(Path.Combine(moved, Path.GetFileName(file))).Spaces[0].FileSystem.RootPath == Path.Combine(moved, "manual"),
            "A relocated collection still resolves its relative roots.");
    }
}
