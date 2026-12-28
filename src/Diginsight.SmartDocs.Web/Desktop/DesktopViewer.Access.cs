using System.Security.Claims;
using Diginsight.SmartDocs.Authorization;
using Diginsight.SmartDocs.Web.Authorization;
using Diginsight.SmartDocs.Web.Shared.Sites;
using Microsoft.Extensions.Options;
using Microsoft.Identity.Client;

namespace Diginsight.SmartDocs.Web.Desktop;

internal sealed partial class DesktopViewer : IReaderRoleSource
{
    private readonly SemaphoreSlim signInGate = new(1, 1);
    private volatile RoleSet? signedInRoles;

    internal bool IsSignedIn => signedInRoles is not null;

    public RoleSet Resolve(ClaimsPrincipal? user) =>
        RbacEnabled ? signedInRoles ?? RoleSet.Anonymous : RoleSet.AllFiles;

    internal void AddReader(IServiceCollection services, IConfiguration configuration, SiteOptions site, ILogger log)
    {
        services.AddSingleton<IReaderRoleSource>(this);
        IReadOnlyList<string> delegated = RbacEnabled ? services.AddDesktopRoleProvider(configuration, site, log) : [];
        services.AddSingleton<IDesktopSignInClient>(_ => new DesktopSignInClient(configuration, delegated));
        if (delegated.Count > 0)
        {
            services.AddSingleton<IDelegatedTokenSource>(sp =>
                new DelegatedTokenSource(delegated, sp.GetRequiredService<IDesktopSignInClient>().AcquireSilentAsync));
        }
    }

    internal async Task SignInAsync(IServiceProvider services, CancellationToken ct)
    {
        await signInGate.WaitAsync(ct);
        try
        {
            if (IsSignedIn) return;
            var client = services.GetRequiredService<IDesktopSignInClient>();
            ClaimsPrincipal principal = await AuthenticateAsync(client, ct);
            RoleSet roles = RbacEnabled ? await ResolveRolesAsync(services, principal, ct) : RoleSet.AllFiles;
            ct.ThrowIfCancellationRequested();
            signedInRoles = roles;
        }
        finally
        {
            signInGate.Release();
        }
    }

    private static async Task<ClaimsPrincipal> AuthenticateAsync(IDesktopSignInClient client, CancellationToken ct)
    {
        ClaimsPrincipal principal;
        try
        {
            principal = await client.SignInAsync(ct);
        }
        catch (Exception ex) when (ex is OperationCanceledException or MsalClientException { ErrorCode: MsalError.AuthenticationCanceledError })
        {
            throw new DesktopSignInException("Desktop sign-in was cancelled. Select Sign in to try again.");
        }
        catch (Exception ex) when (ex is MsalException or HttpRequestException or InvalidOperationException or ArgumentException)
        {
            throw new DesktopSignInException("Desktop sign-in failed. Check the connection, desktop registration, and consent.");
        }
        if (!principal.Identities.Any(static i => i.IsAuthenticated))
            throw new DesktopSignInException("Desktop sign-in returned no authenticated reader. Check the desktop registration.");
        return principal;
    }

    private static async Task<RoleSet> ResolveRolesAsync(IServiceProvider services, ClaimsPrincipal principal, CancellationToken ct)
    {
        var options = services.GetRequiredService<RoleProviderOptions>();
        if (options.IsPlugin)
        {
            await using var scope = services.CreateAsyncScope();
            IRoleProvider provider;
            try
            {
                provider = scope.ServiceProvider.GetRequiredService<IRoleProvider>();
            }
            catch (Exception ex) when (ex is InvalidOperationException or OptionsValidationException or ArgumentException or TypeLoadException or FileNotFoundException)
            {
                throw new DesktopSignInException("Could not start the desktop role provider. Check its installed dependencies and settings.");
            }
            var enricher = new ReaderRoleEnricher(provider, options,
                services.GetRequiredService<IOptions<SiteOptions>>(), logger, logRoleValues: false);
            var result = await enricher.ResolveAsync(principal, ct);
            if (result.Degraded)
                throw new DesktopSignInException("Desktop role lookup failed. Check the installed provider, permissions, and role service.");
            principal = result.Principal;
        }
        return RoleSet.FromPrincipal(principal);
    }
}

// Only these corrective messages may cross the loopback boundary, never MSAL or provider exceptions.
internal sealed class DesktopSignInException(string message) : InvalidOperationException(message);

internal interface IDesktopSignInClient
{
    Task<ClaimsPrincipal> SignInAsync(CancellationToken ct);
    Task<string> AcquireSilentAsync(IReadOnlyCollection<string> scopes, CancellationToken ct);
}

internal sealed class DesktopSignInClient : IDesktopSignInClient
{
    private readonly IPublicClientApplication client;
    private readonly string[] scopes;
    private IAccount? account;

    public DesktopSignInClient(IConfiguration configuration, IReadOnlyList<string> delegated)
    {
        IConfigurationSection settings = configuration.GetSection("Desktop:SignIn");
        if (!Guid.TryParse(settings["ClientId"], out var clientId) || clientId == Guid.Empty)
            throw new DesktopSignInException("Set Desktop:SignIn:ClientId in the installed appsettings.json.");
        if (!Guid.TryParse(settings["TenantId"], out var tenantId) || tenantId == Guid.Empty)
            throw new DesktopSignInException("Set Desktop:SignIn:TenantId in the installed appsettings.json.");
        scopes = (settings.GetSection("Scopes").Get<string[]>() ?? []).Union(delegated, StringComparer.Ordinal).ToArray();
        if (scopes.Length == 0 || scopes.Any(string.IsNullOrWhiteSpace))
            throw new DesktopSignInException("Set Desktop:SignIn:Scopes in the installed appsettings.json.");

        client = PublicClientApplicationBuilder.Create(clientId.ToString())
            .WithTenantId(tenantId.ToString()).WithRedirectUri("http://localhost").Build();
    }

    public async Task<ClaimsPrincipal> SignInAsync(CancellationToken ct)
    {
        AuthenticationResult result = await client.AcquireTokenInteractive(scopes)
            .WithUseEmbeddedWebView(false).ExecuteAsync(ct);
        account = result.Account ?? throw new InvalidOperationException("Missing desktop account.");
        return ReaderFromResult(result.ClaimsPrincipal);
    }

    internal static ClaimsPrincipal ReaderFromResult(ClaimsPrincipal? principal)
    {
        if (string.IsNullOrWhiteSpace(principal?.FindFirst("sub")?.Value))
            throw new InvalidOperationException("Missing desktop identity.");

        // MSAL supplies ID-token claims without an authentication type, even after successful acquisition.
        return new ClaimsPrincipal(new ClaimsIdentity(principal.Claims, "MSAL", "name", RoleSet.RolesClaimType));
    }

    public async Task<string> AcquireSilentAsync(IReadOnlyCollection<string> scopes, CancellationToken ct) =>
        (await client.AcquireTokenSilent(scopes, account ?? throw new InvalidOperationException("Sign in first."))
            .ExecuteAsync(ct)).AccessToken;
}
