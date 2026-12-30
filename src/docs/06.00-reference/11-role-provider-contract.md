---
title: "Role provider extension contract"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, reference]
description: "The interfaces, loading settings and host behaviour you rely on to supply reader roles from your own .NET assembly."
source_sets:
  - domain-model
  - composition-root
  - authn-authz-surface
---

# Role provider extension contract

Read this page when your readers' roles live outside their sign-in token and you want to supply them from your own .NET code. It gives the interfaces, the settings and the host's behaviour, and [Authentication and access](../03.00-architecture/08-authentication-and-access.md) explains where roles fit.

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [🔀 How a provider is loaded and called](#how-a-provider-is-loaded-and-called)
- [🧪 The smallest working provider](#the-smallest-working-provider)
- [📋 Interfaces](#interfaces)
- [🔑 Loading settings](#loading-settings)
- [⚖️ Host and provider responsibilities](#host-and-provider-responsibilities)
- [🔗 Used by](#used-by)
- [🔗 Related](#related)

## 🎯 Purpose

A role provider is a separately built .NET assembly that the SmartDocs host loads to resolve a reader's role names. It returns roles only; each space's [access policy](07-access-file-schema.md) decides what those roles permit. <!-- ^[smartdocs-authorization/code-provider-selection,smartdocs-authorization/code-permission-authority] -->

- **Kind**: extension contract
- **Component**: `smartdocs-authorization`, hosted by `smartdocs-web`
- **Declared in**: `src/Diginsight.SmartDocs.Authorization.Abstractions/IRoleProvider.cs` <!-- ^[smartdocs-authorization/code-contracts-project] -->
- **Loaded by**: `src/Diginsight.SmartDocs.Web/Authorization/RoleProviderLoader.cs` <!-- ^[smartdocs-authorization/code-module-activation] -->

## 🔀 How a provider is loaded and called

The host loads the module once, while it registers its services at startup. It then calls the provider when a reader signs in, not on later requests. <!-- ^[smartdocs-authorization/code-provider-registration-order,smartdocs-authorization/code-signin-hook,smartdocs-authorization/code-provider-no-result-cache] -->

```mermaid
sequenceDiagram
    participant Host as SmartDocs host
    participant Module as Your module
    participant Provider as Your provider
    Host->>Module: load the assembly, create the type
    opt delegated module
        Host->>Module: GetDelegatedScopes(settings)
    end
    Host->>Module: Register(services, settings)
    Note over Host,Provider: later, at each reader sign-in
    Host->>Provider: ResolveAsync(user, cancellationToken)
    Provider-->>Host: ResolvedRoles
    Host->>Host: filter the roles, add them to the session
```

*At startup the host creates the module and lets it register a provider; at sign-in it asks that provider for roles.* <!-- ^[smartdocs-authorization/code-module-activation,smartdocs-authorization/code-role-claims] -->

## 🧪 The smallest working provider

The repository's [sample role provider](../11.00-appendix/04-sample-role-provider.md) is one module and one provider. It ignores the signed-in user and gives everyone the role `Reader` in scope `repo-a`, so use it to learn the shape and never on a real site. <!-- ^[sample-role-provider/code-sample-module,sample-role-provider/security-sample-replaces-roles] -->

This part of `eng/sample-role-provider/SampleModule.cs` is copied with line breaks added; the file holds further types used by the repository's checks. <!-- ^[sample-role-provider/code-sample-module,sample-role-provider/code-invalid-modules] -->

```csharp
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
    public Task<ResolvedRoles> ResolveAsync(
        ClaimsPrincipal user, CancellationToken cancellationToken) =>
        Task.FromResult(new ResolvedRoles(
            new HashSet<string>(), [new("Reader", "repo-a")]));
}
```

Its project file, `eng/sample-role-provider/SampleRoleProvider.csproj`, makes a dynamically loadable library and keeps the contracts assembly out of the output, because the host supplies it. Here line breaks were added and the long project name moved into a property. <!-- ^[sample-role-provider/code-project-shape,smartdocs-authorization/code-module-load-context] -->

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <EnableDynamicLoading>true</EnableDynamicLoading>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <Contracts>Diginsight.SmartDocs.Authorization.Abstractions</Contracts>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <ProjectReference Include="..\..\src\$(Contracts)\$(Contracts).csproj"
                      Private="false" ExcludeAssets="runtime" />
  </ItemGroup>
</Project>
```

To try your own build, copy its output into a folder under the host's `plugins` folder and name it in the [loading settings](#loading-settings). The scoped `Reader` role counts only in a space whose `RoleScope` is `repo-a`. <!-- ^[smartdocs-authorization/code-module-path-rules,smartdocs-authorization/code-role-filtering] -->

## 📋 Interfaces

All types are in the `Diginsight.SmartDocs.Authorization` namespace. <!-- ^[smartdocs-authorization/code-contracts-project] -->

| Type | Members | Who implements it |
|---|---|---|
| `IRoleProvider` | `ResolveAsync` | Your provider <!-- ^[smartdocs-authorization/code-role-provider-interface] --> |
| `IRoleProviderModule` | `Register` | Your module <!-- ^[smartdocs-authorization/code-module-interface] --> |
| `IUserDelegatedRoleProviderModule` | Adds `GetDelegatedScopes` | Your module, when it calls an application programming interface (API) for the reader <!-- ^[smartdocs-authorization/code-delegated-module-interface] --> |
| `IDelegatedTokenSource` | `GetAccessTokenAsync` | The host <!-- ^[smartdocs-authorization/code-delegated-token-source-interface] --> |
| `ResolvedRoles` | `IReadOnlySet<string> Global`, `IReadOnlyList<ScopedRole> Scoped` | Result record <!-- ^[smartdocs-authorization/code-resolved-roles-shape] --> |
| `ScopedRole` | `string Role`, `string Scope` | Entry of the result <!-- ^[smartdocs-authorization/code-resolved-roles-shape] --> |

The full method signatures are:

```csharp
// IRoleProvider
Task<ResolvedRoles> ResolveAsync(
    ClaimsPrincipal user, CancellationToken cancellationToken)

// IRoleProviderModule
void Register(IServiceCollection services, IConfiguration settings)

// IUserDelegatedRoleProviderModule
IReadOnlyList<string> GetDelegatedScopes(IConfiguration settings)

// IDelegatedTokenSource
Task<string> GetAccessTokenAsync(
    IReadOnlyCollection<string> scopes, CancellationToken cancellationToken)
```

The [sample code](#the-smallest-working-provider) is a complete example of the module, the provider and the result. A delegated module's provider takes `IDelegatedTokenSource` in its constructor and asks it for the declared scopes; the sample file's `DelegatedModule` shows that shape with a test value, not real token handling. <!-- ^[sample-role-provider/code-delegated-module,sample-role-provider/security-sample-delegated-fixture] -->

Take tokens from `IDelegatedTokenSource`, which works on a hosted site and in SmartDocs Desktop. A module that asks for `ITokenAcquisition` directly works only on a hosted site, because the viewer registers only `IDelegatedTokenSource`, so change such a module before you use it there. When a token request fails, let the exception reach the host, which [handles the failed lookup](#host-and-provider-responsibilities), and don't fall back from one token source to the other. <!-- ^[smartdocs-web/code-access-provider-delegated] -->

The host accepts token requests only for scopes the module declared, and on a hosted site only while it resolves roles during sign-in. Declaring no scopes means no token source is registered. <!-- ^[smartdocs-authorization/code-delegated-token-guard,smartdocs-authorization/code-delegated-scopes-host] -->

## 🔑 Loading settings

The keys below are relative to `Site:Authorization:RoleProvider`. The host reads them once at startup, so a change needs a restart. <!-- ^[smartdocs-authorization/configuration-role-provider-section] -->

| Key and example | Meaning, type and default |
|---|---|
| `IsEnabled`<br>Example: `false` | `false` uses the token's roles even when `Assembly` is set <!-- ^[smartdocs-authorization/configuration-role-provider-is-enabled] --><br>Type and default: Boolean, `true` |
| `Assembly`<br>Example: `plugins/sample/SampleRoleProvider.dll` | The module file under the application's `plugins` folder; blank keeps the built-in token roles <!-- ^[smartdocs-authorization/configuration-role-provider-module-path] --><br>Type and default: Relative path, none |
| `Type`<br>Example: `SampleRoleProvider.SampleModule` | The module class; required when a module is active <!-- ^[smartdocs-authorization/configuration-role-provider-module-type] --><br>Type and default: Type name, none |
| `TimeoutSeconds`<br>Example: `5` | Longest wait for role resolution <!-- ^[smartdocs-authorization/configuration-role-provider-timeout] --><br>Type and default: Integer 1–30, `10` |
| `MaxScopedRoles`<br>Example: `50` | Most scoped roles kept from one result <!-- ^[smartdocs-authorization/configuration-role-provider-max-scoped-roles] --><br>Type and default: Positive integer, `100` |
| `DegradedSessionLifetime`<br>Example: `00:02:00` | Session length when resolution fails; no longer than `Site:Authorization:SessionLifetime` <!-- ^[smartdocs-authorization/configuration-role-provider-degraded-lifetime] --><br>Type and default: Time span, `00:05:00` |
| `Settings`<br>Example: `{ "SampleEndpointName": "sample-directory" }` | Your own keys, passed to `Register` and `GetDelegatedScopes` <!-- ^[smartdocs-authorization/configuration-role-provider-settings] --><br>Type and default: Section, empty |

This complete fragment turns the sample on; replace the placeholders with your own sign-in registration. <!-- ^[smartdocs-authorization/configuration-role-provider-section,smartdocs-authorization/configuration-sign-in-client-id] -->

```json
{
  "AzureAd": {
    "TenantId": "<directory-id>",
    "ClientId": "<application-id>"
  },
  "Site": {
    "Authorization": {
      "SessionLifetime": "08:00:00",
      "RoleProvider": {
        "IsEnabled": true,
        "Assembly": "plugins/sample/SampleRoleProvider.dll",
        "Type": "SampleRoleProvider.SampleModule",
        "TimeoutSeconds": 10,
        "MaxScopedRoles": 100,
        "DegradedSessionLifetime": "00:05:00",
        "Settings": {}
      }
    }
  }
}
```

A role provider needs reader sign-in: on a hosted site a non-blank `AzureAd:ClientId` turns it on, and the Desktop viewer uses its `Desktop:SignIn` settings. A space takes its scope from `Site:Spaces:{index}:RoleScope`, or from `space.role-scope` in its root metadata; the deployment value wins. <!-- ^[smartdocs-authorization/configuration-sign-in-client-id,smartdocs-authorization/configuration-space-role-scope] -->

In the Desktop viewer, a role provider loads only with the launch argument `--rbacenabled true`. [Configuration settings](01-configuration-settings.md) covers the other keys. <!-- ^[smartdocs-authorization/configuration-desktop-rbac-switch] -->

## ⚖️ Host and provider responsibilities

### What your assembly must satisfy

The host checks these points at startup. Any failure stops the host; it never falls back to token roles. <!-- ^[smartdocs-authorization/code-load-failure] -->

| Requirement | Detail |
|---|---|
| Path | Relative, inside `plugins` under the application folder, with no `..`, rooted segment, symbolic link or junction <!-- ^[smartdocs-authorization/code-module-path-rules] --> |
| Module type | Public, concrete, implements `IRoleProviderModule`, has a public parameterless constructor <!-- ^[smartdocs-authorization/code-module-activation] --> |
| Registration | Exactly one `IRoleProvider` after `Register` <!-- ^[smartdocs-authorization/code-module-registration-rule] --> |
| Dependencies | Any assembly the host already ships, including the contracts, comes from the host; only others come from the module's own layout <!-- ^[smartdocs-authorization/code-module-load-context] --> |

Your module runs inside the host process and receives the host's service collection, so install only code you trust. It should validate its own `Settings`, because the loader doesn't. <!-- ^[smartdocs-authorization/code-module-trust-boundary,smartdocs-authorization/configuration-role-provider-settings] -->

The repository's automation publishes no package, including the role provider contracts, so build your module against the source of the host you deploy. <!-- ^[smartdocs-web/devops-no-package-publication] -->

### What the host does at sign-in

Your provider receives a copy of the signed-in user with the original claims. In the session the host keeps, the roles you return **replace** the roles from the token. <!-- ^[smartdocs-authorization/code-provider-input] -->

| Situation | What happens |
|---|---|
| A role name doesn't start with an ASCII letter, or holds characters other than ASCII letters, digits, `.`, `-` and `_` | The role is dropped <!-- ^[smartdocs-authorization/code-role-filtering] --> |
| A scoped role matches no space's `RoleScope` | The role is dropped <!-- ^[smartdocs-authorization/code-role-filtering] --> |
| More scoped roles than `MaxScopedRoles` | The extra ones are dropped <!-- ^[smartdocs-authorization/code-role-filtering] --> |
| The provider throws or times out on a hosted site | The reader is signed in without roles, for at most `DegradedSessionLifetime` <!-- ^[smartdocs-authorization/code-provider-failure-degraded] --> |
| The provider throws or times out in the Desktop viewer | The sign-in fails <!-- ^[smartdocs-authorization/code-desktop-resolution] --> |

The host passes a cancellation token that is cancelled after `TimeoutSeconds`, so pass it to every call you make. It keeps no cache of your results: roles change only when the reader signs in again. <!-- ^[smartdocs-authorization/code-provider-timeout,smartdocs-authorization/code-provider-no-result-cache,smartdocs-authorization/code-session-lifetime] -->

## 🔗 Used by

| Consumer | How |
|---|---|
| Hosted site | Loads the module at startup and calls the provider during sign-in <!-- ^[smartdocs-authorization/code-provider-registration-order,smartdocs-authorization/code-signin-hook] --> |
| Desktop viewer | Loads it when role filtering is on and calls it during its own sign-in <!-- ^[smartdocs-authorization/code-desktop-loading,smartdocs-authorization/code-desktop-resolution] --> |
| Repository checks | Build the sample and use it as a test assembly <!-- ^[sample-role-provider/security-sample-build-use] --> |

## 🔗 Related

- [Authentication and access](../03.00-architecture/08-authentication-and-access.md): how sign-in, roles and permissions work together
- [Access policy schema](07-access-file-schema.md): how role names map to permissions
- [Sample role provider](../11.00-appendix/04-sample-role-provider.md): where the sample lives

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.70-doc-reference-entry@1.3.0"
  evidence:
    - {dossier: "_evidence/smartdocs-authorization/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/sample-role-provider/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/sample-role-provider/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
