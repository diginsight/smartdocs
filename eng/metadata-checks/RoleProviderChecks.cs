using System.Diagnostics;
using System.Runtime.Loader;
using System.Security.Claims;
using Diginsight.SmartDocs.Authorization;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Desktop;
using Diginsight.SmartDocs.Web.Endpoints;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

internal static class RoleProviderChecks
{
    public static async Task RunAsync(Action<bool, string> assert)
    {
        await DesktopAsync(assert);
        assert(RoleSet.Anonymous.Id == "anonymous", "anonymous role-set identifier pin");
        assert(RoleSet.SignedIn([]).Id == "s-314bc2162f251895cd4ac6a1b2eb6e07", "empty signed-in identifier pin");
        assert(RoleSet.SignedIn(["Reader"]).Id == "s-1206c16b28958ac3c90a1103468b0afc", "reader identifier pin");
        assert(RoleSet.SignedIn(["Reader", "Contributor"]).Id == "s-0789f10ec87b89ec74b84cfdacc0b8a3", "two-role identifier pin");
        RoleSet scoped = RoleSet.SignedIn(["Reader"], [new("Contributor", "repo-a"), new("Reader", "repo-b")]);
        assert(scoped.Id != RoleSet.SignedIn(["Reader"]).Id &&
            scoped.Id == RoleSet.SignedIn(["reader"], [new("reader", "REPO-B"), new("CONTRIBUTOR", " REPO-A ")]).Id,
            "scoped identifiers are order/case independent and separate from global sets");
        assert(scoped.RolesIn(null).SetEquals(["Reader"]) && scoped.RolesIn("repo-b").SetEquals(["Reader"]) &&
            scoped.RolesIn(" REPO-A ").SetEquals(["Reader", "Contributor"]), "scope lookup includes globals only where applicable");
        var extra = new ClaimsIdentity([new Claim(RoleSet.ScopedRolesClaimType, "Contributor@repo-a")], "second");
        ClaimsPrincipal principal = Principal();
        principal.AddIdentity(extra);
        principal.Identities.First().AddClaims([
            new(RoleSet.ScopedRolesClaimType, "bad"),
            new(RoleSet.ScopedRolesClaimType, "Reader@"),
            new(RoleSet.ScopedRolesClaimType, "invalid role@repo-b"),
            new(RoleSet.ScopedRolesClaimType, "Reader@repo-b\nrepo-c"),
            new(RoleSet.ScopedRolesClaimType, "Reader@repo-b\n"),
        ]);
        assert(RoleSet.FromPrincipal(principal).RolesIn("repo-a").Contains("Contributor") &&
            RoleSet.FromPrincipal(principal).ScopedRoles.Count == 2 &&
            !RoleSet.FromPrincipal(principal).RolesIn("repo-b").Contains("Reader"),
            "principal reads scoped claims across identities and ignores malformed values");
        var site = Site();
        assert(!System.Text.Json.JsonSerializer.Serialize(SpaceShellInfo.From(site.Spaces[0])).Contains("RoleScope"),
            "shell projection does not disclose RoleScope");
        assert(SpaceShellInfo.From(new() { Id = "a", RouteBase = "/docs", StylesheetPath = @" assets\my styles.css " }).StylesheetUrl == "/_content/docs/assets/my%20styles.css" &&
            SpaceShellInfo.From(new() { Id = "b", StylesheetPath = "site.css" }).StylesheetUrl == "/_content/site.css" &&
            SpaceShellInfo.From(new() { Id = "c", RouteBase = "/docs", StylesheetPath = " " }).StylesheetUrl.Length == 0,
            "shell projection maps StylesheetPath to a mounted content URL, empty when unset");
        await LoaderAsync(assert);
        await HookAsync(assert);
        await EnrichmentParityAsync(assert);
    }

    private static async Task EnrichmentParityAsync(Action<bool, string> assert)
    {
        var options = new RoleProviderOptions { TimeoutSeconds = 1, MaxScopedRoles = 1 };
        var site = Options.Create(Site());
        foreach (string scenario in new[] { "success", "overflow", "failure", "timeout" })
        {
            var provider = new Fake(async (_, ct) =>
            {
                if (scenario == "timeout") await Task.Delay(Timeout.Infinite, ct);
                if (scenario == "failure") throw new InvalidOperationException("fixture");
                return new ResolvedRoles(new HashSet<string> { "Reader" }, scenario == "overflow"
                    ? [new("Writer", "repo-b"), new("Editor", "repo-a")] : [new("Editor", "repo-a")]);
            });
            var logger = new Warnings();
            var oidc = new OpenIdConnectOptions();
            new RoleProviderSignInHook(provider, options, site, logger).Configure(oidc);
            var context = Context(oidc);
            var direct = new ReaderRoleEnricher(provider, options, site, logger, logRoleValues: false);
            var result = await direct.ResolveAsync(context.Principal!, default);
            await oidc.Events.OnTicketReceived(context);
            assert(context.Principal!.Claims.Select(c => (c.Type, c.Value))
                    .SequenceEqual(result.Principal.Claims.Select(c => (c.Type, c.Value))) &&
                RoleSet.FromPrincipal(context.Principal).Equals(RoleSet.FromPrincipal(result.Principal)) &&
                result.Degraded == (scenario is "failure" or "timeout") &&
                result.Degraded == context.Properties!.ExpiresUtc.HasValue &&
                !context.HttpContext.Items.ContainsKey(DelegatedTokenSource.TicketReader),
                $"Shared enrichment matches the hosted ticket and clears its reader after {scenario}.");
        }
    }

    internal sealed class AllFilesSource : IReaderRoleSource
    {
        public RoleSet Resolve(ClaimsPrincipal? user) => RoleSet.AllFiles;
    }

    private static async Task DesktopAsync(Action<bool, string> assert)
    {
        DirectoryInfo root = Directory.CreateTempSubdirectory("smartdocs-reader-");
        try
        {
            DesktopViewer Open(bool rbac) => DesktopViewer.FromArgs(["--desktop", "--rbacenabled", rbac.ToString(), root.FullName]);
            var claims = new ClaimsPrincipal(new ClaimsIdentity([new("sub", "fixture"), new("roles", "Editor")]));
            var reader = DesktopSignInClient.ReaderFromResult(claims);
            assert(reader.Identity!.IsAuthenticated && RoleSet.FromPrincipal(reader).Roles.SetEquals(["Editor"]),
                "The successful MSAL result supplies raw claims, not a cookie authentication type.");
            var missing = Config(assembly: @"plugins\missing.dll");
            var unfiltered = new TestClient(failSilent: true);
            var author = await Launch(missing, unfiltered, rbac: false);
            assert(author.IsAllFiles && unfiltered.Calls == 1 && unfiltered.SilentCalls == 0,
                "RBAC off allows sign-in without loading even a missing role provider or trimming by token roles.");

            var empty = new ConfigurationBuilder().Build();
            await ExpectFailure(empty, null, "Desktop:SignIn:ClientId", rbac: false);
            await ExpectFailure(empty, null, "Desktop:SignIn:ClientId");
            await ExpectFailure(missing, new TestClient(), "failed to load");
            await ExpectFailure(empty, new TestClient(new OperationCanceledException()), "cancelled");
            await ExpectFailure(empty, new TestClient(new HttpRequestException("private details")), "sign-in failed");

            var client = new TestClient();
            var builtin = await Launch(empty, client);
            assert(client.Calls == 1 && builtin.Roles.Contains("Legacy"), "Built-in desktop sign-in snapshots token roles once.");
            var plugin = await Launch(Config(), new TestClient());
            assert(plugin.IsSignedIn && plugin.Roles.Count == 0 && plugin.RolesIn("repo-a").SetEquals(["Reader"]) &&
                plugin.RolesIn("repo-b").Count == 0, "Desktop plugin replaces token roles and respects scope.");
            var delegated = Config(type: "SampleRoleProvider.DelegatedModule");
            var delegatedClient = new TestClient();
            var editor = await Launch(delegated, delegatedClient);
            assert(editor.Roles.SetEquals(["Editor"]) && delegatedClient.SilentCalls == 1,
                "The delegated plugin acquired only its declared scope for the signed-in reader.");
            await ExpectFailure(delegated, new TestClient(failSilent: true), "role lookup failed");
            await ExpectFailure(Config(type: "SampleRoleProvider.DelegatedModule", extra: new("TimeoutSeconds", "1")),
                new TestClient(timeout: true), "role lookup failed");

            async Task<RoleSet> Launch(IConfiguration config, TestClient? fake, bool rbac = true)
            {
                var viewer = Open(rbac);
                var services = new ServiceCollection();
                services.AddSingleton(Options.Create(Site()));
                viewer.AddReader(services, config, Site(), NullLogger.Instance);
                if (fake is not null) services.AddSingleton<IDesktopSignInClient>(fake);
                await using var container = services.BuildServiceProvider();
                assert(container.GetService<IPostConfigureOptions<OpenIdConnectOptions>>() is null,
                    "Desktop never wires the hosted ticket hook.");
                var before = rbac ? RoleSet.Anonymous : RoleSet.AllFiles;
                assert(!viewer.IsSignedIn && viewer.Resolve(Principal()).Equals(before) && (fake?.Calls ?? 0) == 0,
                    "Desktop opens signed out and ignores hosted principals in either view.");
                try
                {
                    await Task.WhenAll(viewer.SignInAsync(container, default), viewer.SignInAsync(container, default));
                }
                catch (DesktopSignInException)
                {
                    assert(!viewer.IsSignedIn && viewer.Resolve(null).Equals(before),
                        "A failed sign-in leaves the original visibility intact.");
                    throw;
                }
                assert(viewer.IsSignedIn && fake?.Calls == 1, "Concurrent sign-ins publish one reader.");
                if (container.GetService<IDelegatedTokenSource>() is { } tokens)
                {
                    try
                    {
                        await tokens.GetAccessTokenAsync(["other"], default);
                        assert(false, "Undeclared delegation must fail.");
                    }
                    catch (InvalidOperationException ex) when (ex.Message.Contains("declared")) { }
                }
                return container.GetRequiredService<IReaderRoleSource>().Resolve(null);
            }

            async Task ExpectFailure(IConfiguration config, TestClient? fake, string reason, bool rbac = true)
            {
                try
                {
                    await Launch(config, fake, rbac);
                }
                catch (Exception ex) when (DesktopViewer.IsLaunchError(ex))
                {
                    assert(ex.Message.Contains(reason) && !ex.ToString().Contains("private details"),
                        $"Expected sanitized desktop error: {reason}, got {ex.Message}");
                    return;
                }
                throw new InvalidOperationException("Desktop sign-in continued after " + reason);
            }
        }
        finally
        {
            root.Delete();
        }
    }

    private sealed class TestClient(Exception? failure = null, bool failSilent = false, bool timeout = false) : IDesktopSignInClient
    {
        public int Calls { get; private set; }
        public int SilentCalls { get; private set; }
        public async Task<ClaimsPrincipal> SignInAsync(CancellationToken ct)
        {
            Calls++;
            await Task.Yield();
            return failure is null ? Principal() : throw failure;
        }

        public async Task<string> AcquireSilentAsync(IReadOnlyCollection<string> scopes, CancellationToken ct)
        {
            SilentCalls++;
            if (timeout) await Task.Delay(Timeout.Infinite, ct);
            if (failSilent || !scopes.SequenceEqual(["fixture.read"])) throw new InvalidOperationException("private details");
            return "synthetic";
        }
    }

    private static async Task LoaderAsync(Action<bool, string> assert)
    {
        var defaults = new ServiceCollection();
        defaults.AddRoleProvider(new ConfigurationBuilder().Build(), Site(), new(true), NullLogger.Instance);
        using (ServiceProvider provider = defaults.BuildServiceProvider())
        {
            assert(provider.GetRequiredService<IRoleProvider>() is EntraIdRoleProvider &&
                defaults.All(static d => d.ServiceType != typeof(IPostConfigureOptions<OpenIdConnectOptions>)),
                "default registers Entra provider without OIDC hook");
            ResolvedRoles roles = await provider.GetRequiredService<IRoleProvider>().ResolveAsync(Principal(), default);
            assert(roles.Global.SetEquals(["Legacy"]) && roles.Scoped.Count == 0, "Entra provider mirrors existing global role claims");
        }

        var services = new ServiceCollection();
        services.AddRoleProvider(Config(), Site(), new(true), NullLogger.Instance);
        using (ServiceProvider provider = services.BuildServiceProvider())
        {
            IRoleProvider loaded = provider.GetRequiredService<IRoleProvider>();
            assert(AssemblyLoadContext.GetLoadContext(loaded.GetType().Assembly) != AssemblyLoadContext.Default &&
                (await loaded.ResolveAsync(Principal(), default)).Scoped.Count == 1,
                "sample plugin loads outside default context with shared contract identity");
        }
        const string enabledVariable = "Site__Authorization__RoleProvider__IsEnabled";
        string? previous = Environment.GetEnvironmentVariable(enabledVariable);
        try
        {
            Environment.SetEnvironmentVariable(enabledVariable, "false");
            IConfiguration disabled = new ConfigurationBuilder()
                .AddConfiguration(Config(assembly: @"plugins\not-installed\missing.dll", type: "",
                    extra: new("TimeoutSeconds", "0")))
                .AddEnvironmentVariables().Build();
            var disabledServices = new ServiceCollection();
            disabledServices.AddRoleProvider(disabled, Site(), new(false), NullLogger.Instance);
            using (ServiceProvider provider = disabledServices.BuildServiceProvider())
            {
                assert(provider.GetRequiredService<IRoleProvider>() is EntraIdRoleProvider &&
                    disabledServices.All(static d => d.ServiceType != typeof(IPostConfigureOptions<OpenIdConnectOptions>)),
                    "single environment switch disables plugin loading, validation and OIDC hook even with retained plugin settings");
                ResolvedRoles roles = await provider.GetRequiredService<IRoleProvider>().ResolveAsync(Principal(), default);
                assert(roles.Global.SetEquals(["Legacy"]) && roles.Scoped.Count == 0,
                    "disabled external provider preserves Entra roles, not an authorization bypass");
            }

            Environment.SetEnvironmentVariable(enabledVariable, "true");
            IConfiguration reenabled = new ConfigurationBuilder()
                .AddConfiguration(Config(assembly: @"plugins\not-installed\missing.dll", extra: new("IsEnabled", "false")))
                .AddEnvironmentVariables().Build();
            Reject(reenabled, "environment switch re-enables plugin and fails closed when its assembly is missing");
        }
        finally
        {
            Environment.SetEnvironmentVariable(enabledVariable, previous);
        }
        foreach (string path in new[] { @"C:\provider.dll", @"\\host\share\x.dll", @"\plugins\x.dll", @"plugins\..\x.dll",
            "outside.dll", @"plugins\missing.dll" })
        {
            Reject(Config(assembly: path), path);
        }
        foreach (string type in new[] { "Missing", "AbstractModule", "NotAModule", "EmptyModule", "DuplicateModule" })
        {
            Reject(Config(type: "SampleRoleProvider." + type), type);
        }
        foreach ((string key, string value) in new[]
        {
            ("Type", ""), ("TimeoutSeconds", "0"), ("TimeoutSeconds", "31"), ("MaxScopedRoles", "0"),
            ("DegradedSessionLifetime", "00:00:00"), ("DegradedSessionLifetime", "09:00:00"),
        })
        {
            Reject(Config(extra: new(key, value)), key);
        }
        try
        {
            new ServiceCollection().AddRoleProvider(Config(), Site(), new(false), NullLogger.Instance);
            assert(false, "plugin without sign-in must fail");
        }
        catch (InvalidOperationException ex)
        {
            assert(ex.Message.Contains("AzureAd:ClientId"), "plugin requires reader sign-in");
        }

        void Reject(IConfiguration config, string label)
        {
            try
            {
                new ServiceCollection().AddRoleProvider(config, Site(), new(true), NullLogger.Instance);
                assert(false, $"invalid provider setting must fail: {label}");
            }
            catch (InvalidOperationException ex)
            {
                assert(ex.Message.Contains(RoleProviderOptions.Section), $"startup rejects invalid provider setting: {label}");
            }
        }
    }

    private static async Task HookAsync(Action<bool, string> assert)
    {
        int previous = 0;
        var oidc = new OpenIdConnectOptions();
        oidc.Events.OnTicketReceived = context =>
        {
            previous++;
            context.Principal!.Identities.First().AddClaim(new("previous", "yes"));
            return Task.CompletedTask;
        };
        var logger = new Warnings();
        var options = new RoleProviderOptions { TimeoutSeconds = 1, MaxScopedRoles = 1 };
        var hook = new RoleProviderSignInHook(new Fake((user, _) =>
        {
            assert(previous == 1 && user.HasClaim("previous", "yes"), "previous OIDC handler runs once before provider");
            return Task.FromResult(new ResolvedRoles(new HashSet<string> { "Reader", "invalid role" },
                [new("Reader", "repo-b"), new("Contributor", "repo-a"), new("contributor", "REPO-A"), new("Admin", "unknown")]));
        }), options, Options.Create(Site()), logger);
        hook.Configure(oidc);
        TicketReceivedContext success = Context(oidc);
        await oidc.Events.OnTicketReceived(success);
        RoleSet roles = RoleSet.FromPrincipal(success.Principal);
        assert(!roles.Roles.Contains("Legacy") && roles.Roles.SetEquals(["Reader"]) &&
            roles.ScopedRoles.Count == 1 && roles.RolesIn("repo-a").Contains("Contributor") &&
            !roles.RolesIn("repo-b").Contains("OldScoped"), "hook replaces all old role types across identities and deterministically caps unique scoped roles");
        assert(logger.Count >= 3 && success.Properties!.ExpiresUtc is null, "successful hook logs dropped values and preserves full session");

        var malformed = new OpenIdConnectOptions();
        new RoleProviderSignInHook(new Fake((_, _) => Task.FromResult(
            new ResolvedRoles(new HashSet<string> { "Admin" }, null!))),
            options, Options.Create(Site()), logger).Configure(malformed);
        TicketReceivedContext partial = Context(malformed);
        partial.Principal!.AddIdentity(new ClaimsIdentity([new Claim("secondary-role", "Admin")],
            "secondary", "name", "secondary-role"));
        DateTimeOffset earlier = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 30);
        partial.Properties!.ExpiresUtc = earlier;
        await malformed.Events.OnTicketReceived(partial);
        assert(RoleSet.FromPrincipal(partial.Principal).Roles.Count == 0 &&
            RoleSet.FromPrincipal(partial.Principal).ScopedRoles.Count == 0 &&
            !partial.Principal.HasClaim("secondary-role", "Admin"),
            "a malformed result after global validation grants nothing, across all identities");
        assert(partial.Properties.ExpiresUtc == earlier, "failure never extends an already shorter ticket");

        foreach (bool timeout in new[] { false, true })
        {
            var pending = new TaskCompletionSource<ResolvedRoles>(TaskCreationOptions.RunContinuationsAsynchronously);
            var failed = new OpenIdConnectOptions();
            new RoleProviderSignInHook(new Fake((_, _) => timeout ? pending.Task :
                Task.FromException<ResolvedRoles>(new InvalidOperationException("synthetic"))), options, Options.Create(Site()), logger).Configure(failed);
            TicketReceivedContext context = Context(failed);
            var watch = Stopwatch.StartNew();
            await failed.Events.OnTicketReceived(context);
            pending.TrySetException(new InvalidOperationException("late synthetic failure"));
            assert(context.Principal!.Claims.All(static c => c.Type != RoleSet.RolesClaimType &&
                c.Type != ClaimTypes.Role && c.Type != RoleSet.ScopedRolesClaimType && c.Type != "custom-role"),
                $"provider {(timeout ? "timeout" : "failure")} strips every prior role claim");
            assert(context.Properties!.ExpiresUtc is { } expiry &&
                Math.Abs((expiry - DateTimeOffset.UtcNow - options.DegradedSessionLifetime).TotalSeconds) < 1 &&
                watch.Elapsed < TimeSpan.FromSeconds(3), "failure issues short session and enforces deadline even without cooperative cancellation");
        }

        var shortCircuit = new OpenIdConnectOptions();
        shortCircuit.Events.OnTicketReceived = context => { context.SkipHandler(); return Task.CompletedTask; };
        new RoleProviderSignInHook(new Fake((_, _) => throw new InvalidOperationException("must not run")),
            options, Options.Create(Site()), logger).Configure(shortCircuit);
        TicketReceivedContext skipped = Context(shortCircuit);
        await shortCircuit.Events.OnTicketReceived(skipped);
        assert(skipped.Result?.Skipped == true, "previous handler result short-circuits role resolution");
    }

    private static IConfiguration Config(string assembly = @"plugins\sample\SampleRoleProvider.dll",
        string type = "SampleRoleProvider.SampleModule", KeyValuePair<string, string>? extra = null)
    {
        var values = new Dictionary<string, string?>
        {
            [$"{RoleProviderOptions.Section}:Assembly"] = assembly,
            [$"{RoleProviderOptions.Section}:Type"] = type,
        };
        if (extra is { } entry)
        {
            values[$"{RoleProviderOptions.Section}:{entry.Key}"] = entry.Value;
        }
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static SiteOptions Site() => new()
    {
        Spaces = [new() { Id = "a", RoleScope = "repo-a" }, new() { Id = "b", RoleScope = "repo-b" }],
    };

    private static ClaimsPrincipal Principal() => new(new ClaimsIdentity([
        new(RoleSet.RolesClaimType, "Legacy"), new(ClaimTypes.Role, "Legacy"),
        new("custom-role", "Legacy"), new(RoleSet.ScopedRolesClaimType, "OldScoped@repo-b"),
    ], "synthetic", "name", "custom-role"));

    private static TicketReceivedContext Context(OpenIdConnectOptions options)
    {
        var http = new DefaultHttpContext();
        var scheme = new AuthenticationScheme("synthetic", null, typeof(OpenIdConnectHandler));
        return new TicketReceivedContext(http, scheme, options, new AuthenticationTicket(Principal(), new(), "synthetic"));
    }

    private sealed class Fake(Func<ClaimsPrincipal, CancellationToken, Task<ResolvedRoles>> resolve) : IRoleProvider
    {
        public Task<ResolvedRoles> ResolveAsync(ClaimsPrincipal user, CancellationToken cancellationToken) => resolve(user, cancellationToken);
    }

    private sealed class Warnings : ILogger<RoleProviderSignInHook>
    {
        public int Count { get; private set; }
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;
        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (logLevel == LogLevel.Warning) { Count++; }
        }
    }
}
