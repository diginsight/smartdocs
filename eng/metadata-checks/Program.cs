using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Caching;
using Diginsight.SmartDocs.Web.Metadata;
using Diginsight.SmartDocs.Web.Shared.Navigation;

return await MetadataChecks.RunAsync(args);

internal static class MetadataChecks
{
    private static readonly MetadataParser Parser = new();
    private static int assertions;

    public static async Task<int> RunAsync(string[] args)
    {
        try
        {
            if (args is ["measure-document-telemetry"])
            {
                await DocumentTelemetryChecks.MeasureAsync();
                return 0;
            }

            if (args is ["test-document-telemetry"])
            {
                await DocumentTelemetryChecks.RunAsync();
                await MetadataRegressionChecks.RunAsync();
                return 0;
            }

            if (args is ["test"])
            {
                await TestAsync();
                await MetadataRegressionChecks.RunAsync();
                await SearchIndexChecks.RunAsync();
                await SearchHostChecks.RunAsync();
                Console.WriteLine($"PASS: {assertions} metadata assertions.");
                return 0;
            }

            if (args is ["test-authorization"])
            {
                await ProviderChecks.RunAsync(Assert);
                await RoleProviderChecks.RunAsync(Assert);
                Console.WriteLine($"PASS: {assertions} authorization/provider assertions.");
                return 0;
            }

            if (args is ["test-login"])
            {
                await ProviderChecks.LoginEntryAsync(Assert);
                Console.WriteLine($"PASS: {assertions} login assertions.");
                return 0;
            }

            if (args is ["test-navigation"])
            {
                await NavigationChecks.RunAsync(Assert);
                Console.WriteLine($"PASS: {assertions} navigation assertions.");
                await NavigationRegressionChecks.RunAsync();
                return 0;
            }

            if (args is ["test-blob-recovery", "--releases", var packet])
            {
                await BlobReleaseReplicaChecks.RunAsync(packet);
                return 0;
            }

            if (args is ["test-blob-recovery"] or ["test-blob-recovery", "--serve"])
            {
                await BlobReplicaChecks.RunAsync(Assert, args.Length == 2);
                Console.WriteLine($"PASS: {assertions} Blob replica assertions.");
                return 0;
            }

            if (args is ["validate-tree", _] or ["validate-tree", _, "--require-access"])
            {
                return await ValidateTreeAsync(args[1], requireAccess: args.Length == 3);
            }

            if (args is ["validate-file", _] or ["validate-file", _, "--root"])
            {
                string file = args[1];
                MetadataOutcome outcome = Parser.Parse(await File.ReadAllBytesAsync(file), args.Length == 3);
                if (Path.GetFileName(file) != MetadataParser.FileName || outcome.Status != MetadataStatus.Valid)
                {
                    Console.Error.WriteLine($"{file}: {outcome.Problem ?? "Use the exact lowercase filename metadata.yml."}");
                    return 1;
                }

                Console.WriteLine($"PASS: canonical metadata validated at '{Path.GetFullPath(file)}'.");
                return 0;
            }

            if (args is ["describe-space", _, ..])
            {
                return await DescribeSpaceAsync(args[1..]);
            }

            if (args is ["test-metadata"])
            {
                await MetadataRegressionChecks.RunAsync(metadataOnly: true);
                return 0;
            }

            if (args is ["test-prerender"])
            {
                await PrerenderChecks.RunAsync();
                return 0;
            }

            if (args is ["test-search"])
            {
                await SearchIndexChecks.RunAsync();
                await SearchHostChecks.RunAsync();
                return 0;
            }

            if (args is ["measure-search", var size] && int.TryParse(size, out int count) && count is > 0 and <= 100_000)
            {
                await SearchCapacityCheck.RunAsync(count);
                return 0;
            }

            Console.Error.WriteLine("Usage: MetadataChecks test | test-document-telemetry | measure-document-telemetry | test-authorization | test-login | test-navigation | test-blob-recovery [--serve | --releases <packet.json>] | test-metadata | test-prerender | test-search | measure-search <articles:1..100000> | validate-tree <content-root> [--require-access] | validate-file <metadata.yml> [--root] | describe-space <metadata.yml>...");
            return 2;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or JsonException)
        {
            Console.Error.WriteLine($"Metadata checks failed: {ex.Message}");
            return 1;
        }
    }

    private static async Task TestAsync()
    {
        string fixtures = Path.Combine("eng", "metadata-checks", "fixtures");
        MetadataDocument combined = await ValidFileAsync(Path.Combine(fixtures, "combined-root", "metadata.yml"), true);
        Assert(combined.Navigation.Label == "Example documentation", "navigation label");
        Assert(combined.Repository?.Id == "example/docs", "repository identity");
        Assert(combined.Repository?.InternalPeer["path_env"] == "EXAMPLE_INTERNAL_FOLDER", "peer data");
        Assert(combined.Repository?.DeliberatelyPublic.Length == 1, "public exceptions");
        Assert(combined.Access?.PermissionDescriptions["Read"] == "Read documentation", "permission descriptions retained");
        Assert(combined.Access?.Grants("reader").Contains("READ") == true, "case-insensitive role grants");
        Assert(combined.Navigation.Values?.ContainsKey("access") == false, "access omitted from navigation");
        Assert(combined.Navigation.Values?.ContainsKey("repository") == false, "repository omitted from navigation");

        MetadataDocument separateRepository = await ValidFileAsync(Path.Combine(fixtures, "separate-roots", "metadata.yml"), true);
        MetadataDocument separateContent = await ValidFileAsync(Path.Combine(fixtures, "separate-roots", "content", "metadata.yml"), true);
        Assert(separateRepository.Repository is not null && separateRepository.Access is null, "repository-only root");
        Assert(separateContent.Repository is null && separateContent.Access?.Requires.Contains("authenticated") == true, "separate content root");

        Assert(Parse("schema: smartdocs-metadata/v1\naccess: {}").Document?.Access is not null, "explicit empty policy");
        Assert(Parse("schema: smartdocs-metadata/v1\nlabel: Navigation").Document?.Access is null, "missing policy");
        Invalid("schema: smartdocs-metadata/v1\naccess: null", true, "null access");
        Invalid("schema: smartdocs-metadata/v1\naccess:", true, "bare access");
        Invalid("schema: smartdocs-metadata/v2\naccess: {}", true, "unsupported version");
        Invalid("schema: smartdocs-metadata/v1\naccess: {requires: [Unknown]}", true, "unknown required permission");
        Invalid("schema: smartdocs-metadata/v1\naccess: {permissions: {authenticated: reserved}}", true, "reserved permission");
        Invalid("schema: smartdocs-metadata/v1\naccess: {roles: {Reader: [Unknown]}}", true, "unknown grant");
        Invalid("schema: smartdocs-metadata/v1\naccess: {permissions: {Read: x, read: y}}", true, "case-insensitive duplicate permission");
        Invalid("schema: smartdocs-metadata/v1\naccess: {roles: {Reader: [], reader: []}}", true, "case-insensitive duplicate role");
        Invalid("schema: smartdocs-metadata/v1\naccess: {unexpected: true}", true, "unknown policy field");
        Invalid("schema: smartdocs-metadata/v1\nrepository: null", true, "null repository");
        Invalid("schema: smartdocs-metadata/v1\nlabel: A\nnav-label: B", true, "conflicting aliases");
        Invalid("schema: smartdocs-metadata/v1\nlabel: A\nlabel: B", true, "duplicate YAML key");
        Invalid("label: A\nlabel: B\nschema: smartdocs-metadata/v1", true, "versioned duplicate before schema");
        Invalid("label: A\nlabel: B\naccess: {requires: [authenticated]}", true, "duplicate with structured legacy policy");
        Invalid("  label: A\n  label: B\n  schema: smartdocs-metadata/v1", true, "indented versioned duplicate before schema");
        Invalid("  label: A\n  label: B\n  access: {requires: [authenticated]}", true, "indented duplicate with structured legacy policy");
        Invalid("schema: smartdocs-metadata/v1\nhidden: perhaps", true, "invalid navigation value");
        MetadataDocument? unknown = Parse("schema: smartdocs-metadata/v1\nunknown: value\nlabel: Kept").Document;
        Assert(unknown?.Navigation.Values is { Count: 1 } unknownValues && unknownValues["label"] == "Kept", "unknown versioned key is ignored");
        Invalid("schema: smartdocs-metadata/v1\nrequires: [authenticated]", true, "misplaced top-level policy key");
        Invalid("schema: smartdocs-metadata/v1\nLabel: wrong case", true, "versioned key casing");
        Invalid("access: {requires: [authenticated]}", true, "unversioned structured policy");
        Invalid("schema: smartdocs-metadata/v1\naccess: {}", false, "nested access");
        Invalid("schema: smartdocs-metadata/v1\nrepository: {id: example}", false, "nested repository");
        Invalid("schema: smartdocs-metadata/v1\n---\nlabel: another", true, "multiple YAML documents");
        Assert(Parser.Parse([0xff], true).Status == MetadataStatus.Invalid, "invalid UTF-8");
        Assert(Parse("# no overrides\n").Status == MetadataStatus.Invalid, "schema-less metadata is rejected");
        Invalid("label: first\n---\nlabel: second", false, "multiple YAML documents without a final fence");
        Invalid("schema: smartdocs-metadata/v1\naccess: {}\n---", true, "versioned trailing document marker");

        string beyondHead = "schema: smartdocs-metadata/v1\n" + string.Concat(Enumerable.Repeat("# padding\n", 900))
            + "access: {requires: [authenticated]}\n";
        Assert(Encoding.UTF8.GetByteCount(beyondHead) > 8192 &&
            Parse(beyondHead).Document?.Access?.Requires.Contains("authenticated") == true, "policy after 8 KiB");
        Assert(Parser.Parse(new byte[MetadataParser.MaxBytes + 1], true).Status == MetadataStatus.Invalid, "oversized input");
        await ExistingMetadataIsValidAsync();
        string describeRoot = Directory.CreateTempSubdirectory("smartdocs-describe-").FullName;
        try
        {
            string describeFile = Path.Combine(describeRoot, MetadataParser.FileName);
            await File.WriteAllTextAsync(describeFile, """
                schema: smartdocs-metadata/v1
                space:
                  id: example.docs
                  route-base: docs
                  access-file-required: true
                  prerender: {enabled: true, min-source-bytes: 4294967296}
                  search: {enabled: false}
                """);
            string missingFile = Path.Combine(describeRoot, "absent", MetadataParser.FileName);
            using var described = new StringWriter();
            Assert(await DescribeSpaceAsync([describeFile], described) == 0, "describe-space accepts a valid root");
            using JsonDocument describedJson = JsonDocument.Parse(described.ToString());
            Assert(describedJson.RootElement.GetProperty("id").GetString() == "example.docs" &&
                describedJson.RootElement.GetProperty("routeBase").GetString() == "/docs" &&
                describedJson.RootElement.GetProperty("accessFileRequired").GetBoolean(), "describe-space reports id, normalized route and access requirement");
            Assert(describedJson.RootElement.GetProperty("prerender").GetProperty("enabled").GetBoolean() &&
                describedJson.RootElement.GetProperty("prerender").GetProperty("minSourceBytes").GetInt64() == 4294967296 &&
                !describedJson.RootElement.GetProperty("search").GetProperty("enabled").GetBoolean(),
                "describe-space reports publisher overrides without truncating the byte threshold");
            using var batch = new StringWriter();
            Assert(await DescribeSpaceAsync([missingFile, describeFile], batch) == 1, "describe-space fails a batch with a missing root");
            string[] batchLines = batch.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            Assert(batchLines.Length == 2 &&
                JsonDocument.Parse(batchLines[0]).RootElement.GetProperty("status").GetString() == "Missing" &&
                JsonDocument.Parse(batchLines[1]).RootElement.GetProperty("id").GetString() == "example.docs",
                "describe-space describes every file in argument order");
            Assert(await ValidateTreeAsync(describeRoot, quiet: true) != 0, "space.access-file-required requires a root access policy");
            await File.WriteAllTextAsync(describeFile, "schema: smartdocs-metadata/v1\nspace:\n  access-file-required: true\naccess: {requires: [authenticated]}\n");
            Assert(await ValidateTreeAsync(describeRoot, quiet: true) == 0, "space.access-file-required is satisfied by a root access policy");
            await File.WriteAllTextAsync(describeFile, "schema: smartdocs-metadata/v1\nspace:\n  source: Blob\n");
            Assert(await DescribeSpaceAsync([describeFile], TextWriter.Null) == 1, "describe-space fails on an invalid root");
        }
        finally
        {
            Directory.Delete(describeRoot, recursive: true);
        }

        Assert(await ValidateTreeAsync(Path.Combine(fixtures, "combined-root")) == 0, "valid tree");
        Assert(await ValidateTreeAsync(Path.Combine(fixtures, "invalid-alias"), quiet: true) != 0, "invalid alias tree");
        Assert(await ValidateTreeAsync(Path.Combine(fixtures, "invalid-policy"), quiet: true) != 0, "invalid policy tree");
        Assert(await ValidateTreeAsync(Path.Combine(fixtures, "nested-policy"), quiet: true) != 0, "nested policy tree");

        using JsonDocument schema = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(
            "src", "Diginsight.SmartDocs.Web", "Metadata", "metadata.schema.json")));
        Assert(schema.RootElement.GetProperty("$defs").GetProperty("access").GetProperty("type").GetString() == "object", "machine schema");
        SchemaStringPatterns(schema.RootElement);
        await ProviderChecks.RunAsync(Assert);
        await RoleProviderChecks.RunAsync(Assert);
    }

    private static void SchemaStringPatterns(JsonElement schema)
    {
        JsonElement definitions = schema.GetProperty("$defs");
        (string Definition, string Key, string Value, bool Valid)[] cases =
        [
            ("number", "order", " 1.5e+2\t", true),
            ("number", "order", "1\0", true),
            ("number", "order", "\u00a01\u00a0", false),
            ("number", "order", "1\0 ", false),
            ("integer", "article-count", "\t-12 \0", true),
            ("integer", "article-count", "\u00a03\u00a0", false),
            ("integer", "article-count", "1.5", false),
            ("boolean", "hidden", " \tTRUE\r", true),
            ("boolean", "hidden", "\u00a0true\u0085", true),
            ("boolean", "hidden", "\0 false\0", true),
            ("boolean", "hidden", "\u200btrue\u200b", false),
            ("boolean", "hidden", "perhaps", false),
        ];

        void Check(string definition, string key, string value, bool valid, string label)
        {
            string pattern = definitions.GetProperty(definition).GetProperty("anyOf")[1].GetProperty("pattern").GetString()
                ?? throw new InvalidOperationException($"Missing schema string pattern for '{definition}'.");
            bool matches = Regex.IsMatch(value, pattern, RegexOptions.CultureInvariant | RegexOptions.ECMAScript, TimeSpan.FromSeconds(1));
            bool parsed = Parse($"schema: smartdocs-metadata/v1\n{key}: {JsonSerializer.Serialize(value)}").Status == MetadataStatus.Valid;
            Assert(parsed == valid, $"parser string value for {key}: {label}");
            Assert(matches == parsed, $"schema string pattern agrees with parser for {key}: {label}");
        }

        foreach (var (definition, key, value, valid) in cases)
        {
            Check(definition, key, value, valid, "representative case");
        }

        foreach (char whitespace in Enumerable.Range(char.MinValue, char.MaxValue + 1)
                     .Select(static value => (char)value)
                     .Where(char.IsWhiteSpace))
        {
            Check("boolean", "hidden", $"{whitespace}true{whitespace}", true, $"U+{(int)whitespace:X4}");
        }

        foreach (char whitespace in "\t\n\v\f\r ")
        {
            Check("number", "order", $"{whitespace}1.5{whitespace}", true, $"U+{(int)whitespace:X4}");
            Check("integer", "article-count", $"{whitespace}12{whitespace}", true, $"U+{(int)whitespace:X4}");
        }
    }

    private static async Task ExistingMetadataIsValidAsync()
    {
        string root = Path.GetFullPath(Path.Combine("src", "docs"));
        Assert(Directory.GetFiles(root, MetadataParser.FileName, SearchOption.AllDirectories).Length > 0,
            "documentation metadata inventory is not empty");
        IReadOnlyList<string> problems = await MetadataTreeChecks.ValidateAsync(root, requireAccess: false);
        Assert(problems.Count == 0, $"existing metadata is valid: {string.Join(" | ", problems)}");
    }

    // One JSON line per root metadata file, in argument order, for deployment scripts: the space each content
    // root declares, as the host reads it at startup. A missing file is reported as Missing. Exit 0 only when
    // every file is Valid; the lines are written either way.
    internal static async Task<int> DescribeSpaceAsync(IReadOnlyList<string> paths, TextWriter? output = null)
    {
        bool allValid = true;
        foreach (string path in paths)
        {
            byte[]? bytes = File.Exists(path) ? await File.ReadAllBytesAsync(path) : null;
            MetadataOutcome outcome = bytes is null ? MetadataOutcome.Missing : Parser.Parse(bytes, isContentRoot: true);
            SpacePresentation? space = outcome.Document?.Space;
            allValid &= outcome.Status == MetadataStatus.Valid;
            (output ?? Console.Out).WriteLine(JsonSerializer.Serialize(new
            {
                file = path,
                status = outcome.Status.ToString(),
                id = space?.Id,
                routeBase = space?.RouteBase,
                startupSha256 = BlobRelease.StartupDigest(space),
                metadataSha256 = bytes is null ? null : BlobRelease.Digest(bytes),
                accessFileRequired = space?.AccessFileRequired == true,
                prerender = space?.Prerender,
                search = space?.Search,
                problem = outcome.Problem,
            }, JsonSerializerOptions.Web));
        }

        return allValid ? 0 : 1;
    }

    private static async Task<int> ValidateTreeAsync(string path, bool quiet = false, bool requireAccess = false)
    {
        IReadOnlyList<string> problems = await MetadataTreeChecks.ValidateAsync(path, requireAccess);
        if (!quiet)
        {
            foreach (string problem in problems)
            {
                Console.Error.WriteLine(problem);
            }

            if (problems.Count == 0)
            {
                Console.WriteLine($"PASS: canonical metadata validated under '{Path.GetFullPath(path)}'.");
            }
        }

        return problems.Count == 0 ? 0 : 1;
    }

    private static async Task<MetadataDocument> ValidFileAsync(string path, bool root)
    {
        MetadataOutcome result = Parser.Parse(await File.ReadAllBytesAsync(path), root);
        Assert(result.Status == MetadataStatus.Valid && result.Document is not null, $"{path}: {result.Problem}");
        return result.Document!;
    }

    private static MetadataOutcome Parse(string text, bool root = true) => Parser.Parse(Encoding.UTF8.GetBytes(text), root);

    private static void Invalid(string text, bool root, string scenario) =>
        Assert(Parse(text, root).Status == MetadataStatus.Invalid, scenario);

    private static void Assert(bool condition, string scenario)
    {
        assertions++;
        if (!condition)
        {
            throw new InvalidOperationException($"Assertion failed: {scenario}.");
        }
    }
}
