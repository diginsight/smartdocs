using System.Security.Claims;

namespace Diginsight.SmartDocs.Web.Authorization;

public interface IReaderRoleSource
{
    RoleSet Resolve(ClaimsPrincipal? user);
}

internal sealed class PrincipalRoleSource : IReaderRoleSource
{
    public RoleSet Resolve(ClaimsPrincipal? user) => RoleSet.FromPrincipal(user);
}
