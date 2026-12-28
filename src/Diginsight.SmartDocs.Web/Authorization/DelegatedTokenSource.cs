using System.Security.Claims;
using Diginsight.SmartDocs.Authorization;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Identity.Web;

namespace Diginsight.SmartDocs.Web.Authorization;

internal sealed class DelegatedTokenSource(
    IReadOnlyList<string> declared,
    Func<IReadOnlyCollection<string>, CancellationToken, Task<string>> acquire) : IDelegatedTokenSource
{
    public Task<string> GetAccessTokenAsync(IReadOnlyCollection<string> scopes, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (scopes.Count == 0 || scopes.Except(declared, StringComparer.Ordinal).Any())
            throw new InvalidOperationException("Request only delegated scopes declared by the role provider.");

        return acquire(scopes, cancellationToken);
    }

    // TicketReceived precedes establishment of the cookie principal on HttpContext.User.
    internal static readonly object TicketReader = new();

    public static DelegatedTokenSource Hosted(IReadOnlyList<string> scopes, IHttpContextAccessor accessor) =>
        new(scopes, (requested, ct) =>
        {
            HttpContext? http = accessor.HttpContext;
            if (http?.Items[TicketReader] is not ClaimsPrincipal reader)
                throw new InvalidOperationException("Delegated role tokens require an active sign-in ticket.");
            return http.RequestServices.GetRequiredService<ITokenAcquisition>().GetAccessTokenForUserAsync(
                requested, authenticationScheme: OpenIdConnectDefaults.AuthenticationScheme, user: reader,
                tokenAcquisitionOptions: new TokenAcquisitionOptions { CancellationToken = ct });
        });
}
