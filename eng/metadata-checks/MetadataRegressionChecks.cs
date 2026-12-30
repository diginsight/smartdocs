using System.Text;
using Diginsight.SmartDocs.Web.ContentSources;
using Diginsight.SmartDocs.Web.Desktop;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Diginsight.SmartDocs.Web.Sites;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

internal static class MetadataRegressionChecks
{
    public static async Task RunAsync(bool metadataOnly = false)
    {
        var parser = new MetadataParser();
        MetadataOutcome Parse(string text, bool root = true) => parser.Parse(Encoding.UTF8.GetBytes(text), root);
        void Invalid(string text, string description, bool root = true) =>
            Assert(Parse(text, root).Status == MetadataStatus.Invalid, description);

        MetadataDocument combined = Parse("""
            schema: smartdocs-metadata/v1
            label: "Example # literal"
            short: "null"
            order: 2
            repository:
              id: example/docs
              visibility: private
            access:
              permissions: {Read: Read documentation, Write: Contribute}
              requires: [Read, authenticated]
              roles: {Reader: [Read], Contributor: [Read, Write]}
            future-section:
              nested: {enabled: true}
              items: [one, two]
            """).Document ?? throw new InvalidOperationException("Combined canonical metadata must parse.");
        Assert(combined.Navigation.Label == "Example # literal" && combined.Navigation.Short == "null",
            "Quoted legacy literals survive conversion.");
        Assert(combined.Schema == MetadataParser.Schema, "The parsed document retains its explicit schema version.");
        Assert(combined.Repository?.Id == "example/docs", "Repository declaration survives.");
        Assert(combined.Access?.Requires.SetEquals(["read", "authenticated"]) == true &&
            combined.Access.Grants("contributor").SetEquals(["read", "write"]),
            "Canonical policy retains case-insensitive requirements and grants.");
        Assert(combined.Navigation.Values?.Keys.All(key => !MetadataParser.IsReservedNavigationKey(key)) == true,
            "Policies and classification never enter navigation projections.");
        Assert(combined.Navigation.Values?.ContainsKey("future-section") == false,
            "A future top-level section is ignored and never projected.");
        MetadataDocument folderFields = Parse("""
            schema: smartdocs-metadata/v1
            custom-value: old
            futureItems: [one, two]
            nav-label: Alias
            """, false).Document ?? throw new InvalidOperationException("Unknown folder fields must be ignored.");
        Assert(folderFields.Navigation.Label == "Alias" && folderFields.Navigation.Values?.Count == 1,
            "Unknown folder fields are ignored while known fields still apply.");
        Assert(Parse("schema: smartdocs-metadata/v1\naccess: {}").Document?.Access is not null,
            "An explicit empty policy remains valid.");
        Assert(Parse("schema: smartdocs-metadata/v1\nnav-label: Alias", false).Document?.Navigation.Label == "Alias",
            "Documented versioned aliases remain supported.");
        MetadataDocument withSpace = Parse("""
            schema: smartdocs-metadata/v1
            space:
              title: Local documentation
              icon: "📚"
              description: Reads from disk
              repository-url: https://github.com/diginsight/smartdocs
            """).Document ?? throw new InvalidOperationException("Space presentation metadata must parse.");
        Assert(withSpace.Space?.Title == "Local documentation" &&
            withSpace.Space.RepositoryUrl == "https://github.com/diginsight/smartdocs" &&
            !withSpace.Navigation.Values!.ContainsKey("space"),
            "Root-only presentation remains separate from navigation.");
        Assert(MetadataSnapshotEnvelope.From(MetadataOutcome.Valid(withSpace), "test", 0).ToOutcome()
            .Document?.Space?.Title == "Local documentation", "Snapshots retain space presentation.");
        Assert(Parse("schema: smartdocs-metadata/v1\nspace: {title: Future, future-field: y, future-map: {a: 1}}")
            .Document?.Space?.Title == "Future", "Unknown presentation fields are ignored.");
        MetadataDocument described = Parse("""
            schema: smartdocs-metadata/v1
            space:
              id: " team.guides "
              route-base: guides/
              allow-gpt-bot: true
              access: Authenticated
              access-file-required: false
              role-scope: " guides "
              prerender: {enabled: true, write-back: false, min-source-bytes: 0, future: [1, 2]}
              search: {enabled: false, client-enabled: true, immutable-file-system: false, future: {x: y}}
            """).Document ?? throw new InvalidOperationException("Space identity metadata must parse.");
        Assert(described.Space is { Id: "team.guides", RouteBase: "/guides", AllowGptBot: true, Access: "authenticated",
            AccessFileRequired: false, RoleScope: "guides" }, "Space identity, mount and access fields are normalized.");
        Assert(described.Space is
            {
                Prerender: { Enabled: true, WriteBack: false, MinSourceBytes: 0 },
                Search: { Enabled: false, ClientEnabled: true, ImmutableFileSystem: false }
            }, "Space overrides retain false and zero and ignore future fields.");
        Assert(MetadataSnapshotEnvelope.From(MetadataOutcome.Valid(described), "test", 0).ToOutcome().Document?.Space
            == described.Space, "Snapshots retain space identity, mount, access and feature overrides.");
        Assert(Parse("schema: smartdocs-metadata/v1\nspace: {route-base: ''}").Document?.Space?.RouteBase == "/" &&
            Parse("schema: smartdocs-metadata/v1\nspace: {route-base: /}").Document?.Space?.RouteBase == "/" &&
            Parse("schema: smartdocs-metadata/v1\nspace: {route-base: null, access: ''}").Document?.Space is
                { RouteBase: null, Access: "" },
            "An empty route base claims the root, null leaves it unset, and an empty access is kept as empty.");
        foreach (string invalid in new[] {
            "space: {id: ''}", "space: {id: }", "space: {route-base: a/b}", "space: {route-base: _x}",
            "space: {allow-gpt-bot: maybe}", "space: {access: admin}", "space: {role-scope: \"a\\x01\"}",
            "space: {routeBase: x}", "space: {role_scope: x}", "space: {allowGptBot: true}", "space: {Id: x}",
            "space: {prerender: true}", "space: {search: []}", "space: {search: {Enabled: true}}",
            "space: {prerender: {min-source-bytes: -1}}", "space: {prerender: {min-source-bytes: 1.5}}",
            "space: {prerender: {min-source-bytes: 9223372036854775808}}", "space: {prerender: {write-back: yes}}",
            "space: {search: {client-enabled: maybe}}", "space: {search: {immutable-file-system: 1}}" })
            Invalid($"schema: smartdocs-metadata/v1\n{invalid}", $"Malformed space settings must fail: {invalid}");

        foreach (string legacy in new[] {
            "", "# empty legacy file", "label: Old", "---\nlabel: Old\n---",
            "schema: 1\nrequires: [authenticated]", "access: {requires: [authenticated]}",
            "label: First\nlabel: Last", "repository: {id: example/docs}" })
            Invalid(legacy, "Schema-less and retired formats must be rejected.");
        foreach (string invalid in new[] {
            "schema: smartdocs-metadata/v2", "schema: smartdocs-metadata/v1\n---",
            "schema: smartdocs-metadata/v1\nLabel: Wrong", "schema: smartdocs-metadata/v1\nrequires: [authenticated]",
            "schema: smartdocs-metadata/v1\nAccess: {}", "schema: smartdocs-metadata/v1\nrepository: {unexpected: true}",
            "schema: smartdocs-metadata/v1\nSpace: {title: X}", "schema: smartdocs-metadata/v1\nspace: {Title: X}",
            "schema: smartdocs-metadata/v1\nspace: {Source: Blob}",
            "schema: smartdocs-metadata/v1\nspace: {file-system: {root-path: x}}",
            "schema: smartdocs-metadata/v1\nspace: {access: {requires: [authenticated]}}",
            "schema: smartdocs-metadata/v1\nspace: {access_file_required: false}",
            "schema: smartdocs-metadata/v1\nlabel: A\nnav-label: B",
            "schema: smartdocs-metadata/v1\nhidden: perhaps", "schema: smartdocs-metadata/v1\norder: .inf",
            "schema: smartdocs-metadata/v1\naccess: null",
            "schema: smartdocs-metadata/v1\naccess: {requires: [Unknown]}",
            "schema: smartdocs-metadata/v1\naccess: {permissions: {Read: x, read: y}}",
            "schema: smartdocs-metadata/v1\naccess: {roles: {Reader: [Unknown]}}",
            "schema: smartdocs-metadata/v1\naccess: {permissions: {authenticated: reserved}}",
            "schema: smartdocs-metadata/v1\naccess: {unexpected: true}" })
            Invalid(invalid, "Strict schema and policy validation must remain enforced.");
        Invalid("schema: smartdocs-metadata/v1\naccess: {}", "Nested access must fail.", false);
        Invalid("schema: smartdocs-metadata/v1\nrepository: {id: example/docs}", "Nested classification must fail.", false);
        Invalid("schema: smartdocs-metadata/v1\nspace: {title: Nested}", "Nested presentation must fail.", false);
        Invalid("schema: smartdocs-metadata/v1\nspace: {source: Blob}", "Space metadata cannot change its content source.");
        Invalid("schema: smartdocs-metadata/v1\nspace: {header-color: '#123; color: red'}",
            "The header colour must contain only a hex colour.");
        Invalid("schema: smartdocs-metadata/v1\nspace: {body-color: '#fff; color: red'}",
            "The body colour cannot introduce another style declaration.");
        Invalid("schema: smartdocs-metadata/v1\nspace: {body-color-dark: '#12345'}",
            "The dark body colour must be a three- or six-digit hex colour.");
        Invalid("schema: smartdocs-metadata/v1\nspace: {repository-url: 'javascript:alert(1)'}",
            "Untrusted repository links cannot use executable schemes.");
        Assert(parser.Parse([0xff], true).Status == MetadataStatus.Invalid, "Invalid UTF-8 must fail.");
        Assert(parser.Parse(new byte[MetadataParser.MaxBytes + 1], true).Status == MetadataStatus.Invalid,
            "Oversize metadata must fail.");
        MetadataOutcome restored = MetadataSnapshotEnvelope.From(MetadataOutcome.Valid(combined), "test", 0).ToOutcome();
        Assert(restored.Document?.Access?.Grants("READER").Contains("read") == true,
            "Strict snapshots preserve policy comparers.");
        Assert(restored.Document?.Schema == MetadataParser.Schema &&
            (MetadataSnapshotEnvelope.From(MetadataOutcome.Valid(combined), "test", 0) with
                { Schema = "smartdocs-metadata/v999" }).ToOutcome().Status == MetadataStatus.Invalid,
            "Snapshots retain version identity and reject versions this host cannot interpret.");
        foreach (string name in new[] { "access.metadata.yml", "repository.metadata.yml", "ACCESS.METADATA.YML.",
            "nested/repository.metadata.yml::$DATA", "metadata.yml.", "METADATA.YML" })
            Assert(MetadataFiles.IsCarrierKey(name), "Retired names and aliases must stay private.");

        string root = Path.Combine(Path.GetTempPath(), $"smartdocs-metadata-checks-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            string metadata = Path.Combine(root, "metadata.yml");
            await File.WriteAllTextAsync(metadata, "schema: smartdocs-metadata/v1\naccess: {}");
            Assert((await MetadataTreeChecks.ValidateAsync(root, true)).Count == 0, "A canonical root passes publication.");
            await File.WriteAllTextAsync(metadata, """
                schema: smartdocs-metadata/v1
                space:
                  title: Local guides
                  icon: "📚"
                  description: From disk
                  icon-path: images/book.svg
                  stylesheet-path: styles/books.css
                  header-color: "#246"
                  body-color: "#eef"
                  body-color-dark: "#112233"
                  repository-url: https://example.org/books
                  default-theme: cosmo
                  future-presentation: ignored
                future-section: {enabled: true}
                """);
            WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = Path.GetFullPath("src/Diginsight.SmartDocs.Web")
            });
            DesktopViewer.FromArgs(["--desktop", root]).Configure(builder, NullLoggerFactory.Instance);
            Assert(builder.Configuration["Site:Title"] == "Local guides" &&
                builder.Configuration["Site:Spaces:0:Id"] == "local" &&
                builder.Configuration["Site:Spaces:0:RouteBase"] == "/" &&
                builder.Configuration["Site:Spaces:0:Icon"] == "📚" &&
                builder.Configuration["Site:Spaces:0:HeaderColor"] == "#246" &&
                builder.Configuration["Site:Spaces:0:BodyColor"] == "#eef" &&
                builder.Configuration["Site:Spaces:0:BodyColorDark"] == "#112233" &&
                builder.Configuration["Site:Spaces:0:Description"] == "From disk",
                "The local viewer applies root presentation to its site and space.");
            string manifest = Path.Combine(root, "team.smartdocs-spaces");
            await File.WriteAllTextAsync(manifest, """
                version: 1
                title: Team library
                spaces:
                  - id: guides
                    title: Manifest guides
                    root: .
                """);
            WebApplicationBuilder multi = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = Path.GetFullPath("src/Diginsight.SmartDocs.Web")
            });
            DesktopViewer.FromArgs(["--desktop", manifest]).Configure(multi, NullLoggerFactory.Instance);
            Assert(multi.Configuration["Site:Title"] == "Team library" &&
                multi.Configuration["Site:Spaces:0:Title"] == "Local guides" &&
                multi.Configuration["Site:Spaces:0:Icon"] == "📚" &&
                multi.Configuration["Site:Spaces:0:Description"] == "From disk" &&
                multi.Configuration["Site:Spaces:0:IconPath"] == "images/book.svg" &&
                multi.Configuration["Site:Spaces:0:StylesheetPath"] == "styles/books.css" &&
                multi.Configuration["Site:Spaces:0:HeaderColor"] == "#246" &&
                multi.Configuration["Site:Spaces:0:BodyColor"] == "#eef" &&
                multi.Configuration["Site:Spaces:0:BodyColorDark"] == "#112233" &&
                multi.Configuration["Site:Spaces:0:RepositoryUrl"] == "https://example.org/books" &&
                multi.Configuration["Site:Spaces:0:DefaultTheme"] == "cosmo" &&
                multi.Configuration["Site:Spaces:0:RouteBase"] == "/guides",
                "Root metadata overrides manifest presentation but not routing or site branding.");
            string namedDirectory = Directory.CreateDirectory(Path.Combine(root, "demo.spaces")).FullName;
            Assert(DesktopViewer.FromArgs(["--desktop", namedDirectory]) is not null, "A directory wins over its suffix.");
            const string legacy = "version: 1\ntitle: Team\nspaces: [{id: guides, title: Guides, root: ., routeBase: /other}]";
            await File.WriteAllTextAsync(manifest, legacy);
            DesktopViewer.FromArgs(["--desktop", manifest]).Configure(multi, NullLoggerFactory.Instance);
            Assert(multi.Configuration["Site:Spaces:0:RouteBase"] == "/other", "Version 1 honors explicit routes.");
            await File.WriteAllTextAsync(manifest, legacy.Replace("id: guides", "id: example.guides"));
            try
            {
                DesktopViewer.FromArgs(["--desktop", manifest]);
                throw new InvalidOperationException("Version 1 must reject dotted IDs.");
            }
            catch (InvalidDataException) { }
            await File.WriteAllTextAsync(metadata, "schema: smartdocs-metadata/v1\nspace: {source: Blob}");
            try
            {
                DesktopViewer.FromArgs(["--desktop", root]);
                throw new InvalidOperationException("The viewer must reject invalid root metadata.");
            }
            catch (InvalidDataException) { }
            await File.WriteAllTextAsync(metadata, "schema: smartdocs-metadata/v1\nlabel: Navigation only");
            Assert((await MetadataTreeChecks.ValidateAsync(root, true)).Count != 0, "Required policy cannot be replaced by navigation.");
            await File.WriteAllTextAsync(metadata, """
                schema: smartdocs-metadata/v1
                label: Navigation only
                future:
                  access: {requires: [authenticated]}
                """);
            Assert((await MetadataTreeChecks.ValidateAsync(root, true)).Count != 0,
                "A policy inside an ignored section cannot satisfy a required policy.");
            Assert((await MetadataTreeChecks.ValidateAsync(root, false)).Count == 0, "Optional policy preserves its floor-only behavior.");
            string retired = Path.Combine(root, "access.metadata.yml");
            await File.WriteAllTextAsync(retired, "schema: 1\nrequires: [authenticated]");
            Assert((await MetadataTreeChecks.ValidateAsync(root, false)).Count != 0, "Retired carriers fail even for optional policies.");
            File.Delete(retired);
            string folder = Path.Combine(root, "chapter");
            Directory.CreateDirectory(folder);
            await File.WriteAllTextAsync(Path.Combine(folder, "metadata.yml"), "label: Legacy");
            Assert((await MetadataTreeChecks.ValidateAsync(root, false)).Count != 0, "Nested flat metadata cannot be published.");
            await File.WriteAllTextAsync(Path.Combine(folder, "metadata.yml"), "schema: smartdocs-metadata/v1\naccess: {}");
            Assert((await MetadataTreeChecks.ValidateAsync(root, false)).Count != 0, "Nested access cannot be published.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }

        DesktopCollectionChecks.Run();
        await SpaceCompositionChecksAsync();
        await MetadataProviderChecks.RunAsync();
        if (!metadataOnly) await PrerenderChecks.RunAsync();
        if (!metadataOnly) await NavigationRegressionChecks.RunAsync();
        Console.WriteLine("PASS: strict metadata parser, policy, tree and provider regression checks.");
    }

    private static async Task SpaceCompositionChecksAsync()
    {
        var parser = new MetadataParser();
        MetadataOutcome Meta(string space) =>
            parser.Parse(Encoding.UTF8.GetBytes($"schema: smartdocs-metadata/v1\nspace: {space}"), true);
        List<SpaceOptions> Compose(Dictionary<string, string?> settings, Func<SpaceOptions, MetadataOutcome> read) =>
            SpaceMetadataComposer.Compose(
                new ConfigurationBuilder().AddInMemoryCollection(settings).Build().GetSection("Site:Spaces"),
                (space, _) => Task.FromResult(read(space)), theme => theme == "cosmo", NullLogger.Instance);

        int unreadableReads = 0;
        var metadata = new Dictionary<string, MetadataOutcome>
        {
            ["a"] = Meta("{id: alpha, route-base: alpha, title: Alpha, access: authenticated, access-file-required: true, role-scope: alpha, allow-gpt-bot: true, default-theme: unknown}"),
            ["b"] = Meta("{id: other, route-base: b, title: Meta, access: '', access-file-required: true, allow-gpt-bot: true, role-scope: meta}"),
            ["c"] = MetadataOutcome.Missing,
            ["d"] = Meta("{id: alpha, route-base: delta}"),
            ["e"] = Meta("{id: epsilon, route-base: /}"),
            ["g"] = Meta("{id: gamma, default-theme: cosmo, accent-color: '#abc', header-color: '#234567', body-color: '#eef', body-color-dark: '#123'}"),
        };
        List<SpaceOptions> spaces = Compose(new()
        {
            ["Site:Spaces:0:Blob:ContainerName"] = "a",
            ["Site:Spaces:1:Blob:ContainerName"] = "b",
            ["Site:Spaces:1:Id"] = "beta",
            ["Site:Spaces:1:RouteBase"] = "",
            ["Site:Spaces:1:Title"] = "Configured",
            ["Site:Spaces:1:Access"] = "authenticated",
            ["Site:Spaces:1:AccessFileRequired"] = "false",
            ["Site:Spaces:1:AllowGptBot"] = "false",
            ["Site:Spaces:2:Blob:ContainerName"] = "c",
            ["Site:Spaces:3:Blob:ContainerName"] = "d",
            ["Site:Spaces:4:Blob:ContainerName"] = "e",
            ["Site:Spaces:5:Blob:ContainerName"] = "f",
            ["Site:Spaces:5:Id"] = "zeta",
            ["Site:Spaces:5:RouteBase"] = "/zeta",
            ["Site:Spaces:6:Blob:ContainerName"] = "g",
            ["Site:Spaces:6:RouteBase"] = "/gamma",
            ["Site:Spaces:6:BodyColorDark"] = "#222",
        }, space => space.Blob.ContainerName == "f"
            ? throw new IOException($"read {++unreadableReads}")
            : metadata[space.Blob.ContainerName]);

        Assert(string.Join(",", spaces.Select(static s => s.Id)) == "alpha,beta,zeta,gamma",
            "Spaces without an id or with a colliding id or route from content are skipped; configured ones keep their order.");
        Assert(spaces[0] is { RouteBase: "/alpha", Title: "Alpha", Access: "authenticated", AccessFileRequired: true,
            RoleScope: "alpha", AllowGptBot: true, DefaultTheme: "" }, "Metadata fills everything configuration leaves out, except an unknown theme.");
        Assert(spaces[1] is { RouteBase: "", Title: "Configured", Access: "authenticated", AccessFileRequired: true,
            AllowGptBot: false, RoleScope: "meta" },
            "Configured values win even when empty or false; access settings take the stricter value.");
        Assert(spaces[2] is { RouteBase: "/zeta", Title: "" } && unreadableReads == 3,
            "Unreadable metadata is retried, then a configured space mounts from configuration alone.");
        Assert(spaces[3] is { RouteBase: "/gamma", DefaultTheme: "cosmo" }, "A configured route base wins over the default.");
        var shell = SpaceShellInfo.From(spaces[3]);
        Assert(shell.PageStyle?.Contains("--space-header: #234567") == true &&
            shell.SurfaceStyle?.Contains("#abc") == true && !shell.SurfaceStyle.Contains("#234567") &&
            shell.SurfaceStyle.Contains("--space-body: #eef") && shell.SurfaceStyle.Contains("--space-body-dark: #222") &&
            shell.PageStyle.Contains(shell.SurfaceStyle),
            "The card and page share the root body colour and dark override, but only the page gets the header.");
        new SpaceRegistry(spaces);

        List<SpaceOptions> features = Compose(new()
        {
            ["Site:Spaces:0:Source"] = "FileSystem",
            ["Site:Spaces:0:FileSystem:RootPath"] = "a",
            ["Site:Spaces:1:Source"] = "FileSystem",
            ["Site:Spaces:1:FileSystem:RootPath"] = "b",
            ["Site:Spaces:1:Prerender:WriteBack"] = "false",
            ["Site:Spaces:1:Prerender:MinSourceBytes"] = "0",
            ["Site:Spaces:1:Search:ClientEnabled"] = "false",
            ["Site:Spaces:1:Search:ImmutableFileSystem"] = "false",
        }, s => s.FileSystem.RootPath == "a"
            ? Meta("{id: a, route-base: a, prerender: {enabled: true, min-source-bytes: 123}, search: {enabled: false, immutable-file-system: true}}")
            : Meta("{id: b, route-base: b, prerender: {enabled: true, write-back: true, min-source-bytes: 321}, search: {enabled: true, client-enabled: true, immutable-file-system: true}}"));
        var site = new SiteOptions { Spaces = features, Prerender = { WriteBack = true }, Search = { Enabled = true } };
        var policy = new PrerenderPolicy(site, new SpaceRegistry(features));
        Assert(policy.For("a/index.md") is { Read: true, WriteBack: true, MinSourceBytes: 123 } &&
            features[0].Search is { ImmutableFileSystem: true, ClientEnabled: null } &&
            !SiteShellOptions.From(site).Spaces[0].SearchEnabled,
            "Metadata overrides site defaults and omitted nested keys still inherit.");
        Assert(policy.For("b/index.md") is { Read: true, WriteBack: false, MinSourceBytes: 0 } &&
            features[1].Search is { Enabled: true, ClientEnabled: false, ImmutableFileSystem: false },
            "Explicit configuration wins per leaf, including false and zero, without replacing sibling metadata.");

        List<SpaceOptions> legacy = Compose(new()
        {
            ["Site:Spaces:0:Id"] = "one",
            ["Site:Spaces:0:Blob:ContainerName"] = "one",
            ["Site:Spaces:1:Id"] = "two",
            ["Site:Spaces:1:Blob:ContainerName"] = "two",
        }, _ => MetadataOutcome.Missing);
        Assert(legacy.Count == 2, "Two configured spaces that both default to the root are both kept.");
        try
        {
            new SpaceRegistry(legacy);
            throw new IOException("The registry must still reject two configured root claims.");
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("site root")) { }

        string root = Path.Combine(Path.GetTempPath(), $"smartdocs-space-compose-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "metadata.yml"),
                "schema: smartdocs-metadata/v1\nspace: {id: from.disk, route-base: disk}");
            var read = SpaceMetadataComposer.CreateReader(Path.GetTempPath(), NullLoggerFactory.Instance);
            MetadataOutcome fromDisk = await read(new SpaceOptions { Source = "FileSystem", FileSystem = { RootPath = root } }, default);
            Assert(fromDisk.Document?.Space is { Id: "from.disk", RouteBase: "/disk" }, "The startup reader parses a FileSystem root.");
            MetadataOutcome absent = await read(
                new SpaceOptions { Source = "FileSystem", FileSystem = { RootPath = Path.Combine(root, "missing") } }, default);
            Assert(absent.Status is MetadataStatus.Missing or MetadataStatus.Unreadable && absent.Document is null,
                "A missing FileSystem root yields no metadata.");
            Assert((await read(new SpaceOptions { Source = "Blob" }, default)).Status == MetadataStatus.Unreadable,
                "A Blob space without a location is unreadable rather than throwing.");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    internal static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
