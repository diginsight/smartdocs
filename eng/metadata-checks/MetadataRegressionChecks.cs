using System.Text;
using Diginsight.SmartDocs.Web.Desktop;
using Diginsight.SmartDocs.Web.Metadata;
using Microsoft.AspNetCore.Builder;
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

        foreach (string legacy in new[] {
            "", "# empty legacy file", "label: Old", "---\nlabel: Old\n---",
            "schema: 1\nrequires: [authenticated]", "access: {requires: [authenticated]}",
            "label: First\nlabel: Last", "repository: {id: example/docs}" })
            Invalid(legacy, "Schema-less and retired formats must be rejected.");
        foreach (string invalid in new[] {
            "schema: smartdocs-metadata/v2", "schema: smartdocs-metadata/v1\n---",
            "schema: smartdocs-metadata/v1\nLabel: Wrong", "schema: smartdocs-metadata/v1\ncustom-value: old",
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
                """);
            WebApplicationBuilder builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = Path.GetFullPath("src/Diginsight.SmartDocs.Web")
            });
            DesktopViewer.FromArgs(["--desktop", root]).Configure(builder, NullLoggerFactory.Instance);
            Assert(builder.Configuration["Site:Title"] == "Local guides" &&
                builder.Configuration["Site:Spaces:0:Icon"] == "📚" &&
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
                multi.Configuration["Site:Spaces:0:RouteBase"] == "/guides",
                "Root metadata overrides manifest presentation but not routing or site branding.");
            await File.WriteAllTextAsync(metadata, "schema: smartdocs-metadata/v1\nspace: {source: Blob}");
            try
            {
                DesktopViewer.FromArgs(["--desktop", root]);
                throw new InvalidOperationException("The viewer must reject invalid root metadata.");
            }
            catch (InvalidDataException) { }
            await File.WriteAllTextAsync(metadata, "schema: smartdocs-metadata/v1\nlabel: Navigation only");
            Assert((await MetadataTreeChecks.ValidateAsync(root, true)).Count != 0, "Required policy cannot be replaced by navigation.");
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

        await MetadataProviderChecks.RunAsync();
        if (!metadataOnly) await PrerenderChecks.RunAsync();
        if (!metadataOnly) await NavigationRegressionChecks.RunAsync();
        Console.WriteLine("PASS: strict metadata parser, policy, tree and provider regression checks.");
    }

    internal static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
