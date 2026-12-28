using System.Security.Claims;
using Diginsight.SmartDocs.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace SampleRoleProvider;

public sealed class SampleModule : IRoleProviderModule
{
    public void Register(IServiceCollection services, IConfiguration settings) =>
        services.AddSingleton<IRoleProvider, SampleProvider>();
}

public sealed class SampleProvider : IRoleProvider
{
    public Task<ResolvedRoles> ResolveAsync(ClaimsPrincipal user, CancellationToken cancellationToken) =>
        Task.FromResult(new ResolvedRoles(new HashSet<string>(), [new("Reader", "repo-a")]));
}

public sealed class DelegatedModule : IUserDelegatedRoleProviderModule
{
    public IReadOnlyList<string> GetDelegatedScopes(IConfiguration settings) => ["fixture.read"];

    public void Register(IServiceCollection services, IConfiguration settings) =>
        services.AddSingleton<IRoleProvider, DelegatedProvider>();

    private sealed class DelegatedProvider(IDelegatedTokenSource tokens) : IRoleProvider
    {
        public async Task<ResolvedRoles> ResolveAsync(ClaimsPrincipal user, CancellationToken cancellationToken)
        {
            if (await tokens.GetAccessTokenAsync(["fixture.read"], cancellationToken) != "synthetic")
                throw new InvalidOperationException("Unexpected test token.");
            return new ResolvedRoles(new HashSet<string> { "Editor" }, []);
        }
    }
}

public abstract class AbstractModule : IRoleProviderModule
{
    public abstract void Register(IServiceCollection services, IConfiguration settings);
}

public sealed class NotAModule;

public sealed class EmptyModule : IRoleProviderModule
{
    public void Register(IServiceCollection services, IConfiguration settings) { }
}

public sealed class DuplicateModule : IRoleProviderModule
{
    public void Register(IServiceCollection services, IConfiguration settings)
    {
        services.AddSingleton<IRoleProvider, SampleProvider>();
        services.AddSingleton<IRoleProvider, SampleProvider>();
    }
}
