---
title: "Configuration settings"
author: "Dario Airoldi"
date: "2026-08-18"
description: "Settings keys, grouped by task, with defaults, restart needs, safe examples and which source wins."
categories: [repository-documentation, reference]
source_sets:
  - settings-sources
  - composition-root
  - entry-points
  - options-model
  - authn-authz-surface
  - domain-model
  - test-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.72-doc-configuration-sources@1.0.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-08-18"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-08-18"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/configuration.md", observed: "2026-12-30"}
  gates: "pass-with-gaps"
  open_gaps: 2
-->

# Configuration settings

Read this page when you set up a SmartDocs host and need to know which key to change, what it defaults to and whether a restart is needed. Come back when a value you set has no effect, because another source may be overriding it; [the host architecture](../03.00-architecture/02-host-application.md) explains where configuration fits in startup. <!-- ^[smartdocs-web/code-startup-order,smartdocs-web/configuration-precedence-hosted] -->

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [🗂️ Where settings come from](#where-settings-come-from)
- [📋 Members](#members)
- [🔑 Keys and constraints](#keys-and-constraints)
- [⚠️ Usage constraints](#usage-constraints)
- [🔗 Used by](#used-by)
- [🕳️ Open questions](#open-questions)
- [🔗 Related](#related)
## 🎯 Purpose

- **Kind**: configuration surface
- **Component**: `smartdocs-web`
- **Declared in**: `appsettings.json`, `appsettings.Development.json`, other overlay files, and an overlay held outside this repository <!-- ^[smartdocs-web/configuration-overlay-files,smartdocs-web/configuration-04] -->

The values here are the ones declared in this repository or in its code. Storage identity is deliberately absent from the public repository and arrives from an external overlay. <!-- ^[smartdocs-web/configuration-26] -->

## 🗂️ Where settings come from

When two sources set the same key, the one higher in the diagram wins. The order was observed on local runs in the `Development` environment on 30 December 2026. <!-- ^[smartdocs-web/configuration-precedence-hosted] -->

```mermaid
flowchart TB
    Cli["<i class='bi bi-terminal'></i> Command line"] -->|"overrides"| Env["<i class='bi bi-gear'></i> Environment variables"]
    Env -->|"overrides"| Secrets["<i class='bi bi-gear'></i> User secrets"]
    Secrets -->|"overrides"| Local["<i class='bi bi-filetype-md'></i> Local overlay files"]
    Local -->|"overrides"| Named["<i class='bi bi-gear'></i> Environment overlay files"]
    Named -->|"overrides"| Base["<i class='bi bi-gear'></i> Base appsettings.json"]
    Base -->|"overrides"| Code["<i class='bi bi-file-code'></i> Default in code"]
```

*Which source wins for a setting: each box overrides the ones below it.*

The table gives the full ranking. `<name>` is the overlay name, rank 1 wins, and the *mirror* is the `src/Diginsight.SmartDocs.Web` subfolder under the external overlay folder.

| Rank | Source | Read when |
|---|---|---|
| 1 | Command line, `--Site:Title=...` | always <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 2 | Environment variable, `Site__Title` | always <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 3 | User secrets | in `Development`, not in `Production` <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 4 | Mirror `appsettings.<name>.local.json` | the mirror also holds `appsettings.<name>.json` and `appsettings.local.json` <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 5 | External folder `appsettings.<name>.local.json` | the external folder is set <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 6 | Project `appsettings.<name>.local.json` | not in `Production` <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 7 | Mirror `appsettings.local.json` | the mirror also holds `appsettings.<name>.json` <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 8 | External folder `appsettings.local.json` | the external folder is set <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 9 | Project `appsettings.local.json` | not in `Production` <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 10 | Mirror `appsettings.<name>.json` | the external folder is set <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 11 | External folder `appsettings.<name>.json` | the external folder is set <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 12 | Project `appsettings.<name>.json` | always <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| 13 | Project `appsettings.json` | always; it overrides the default in code <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |

An `appsettings.json` placed in the external folder or its mirror is not read. <!-- ^[smartdocs-web/configuration-precedence-hosted] --> SmartDocs Desktop is different: it reads only the installed `appsettings.json` and the values it builds from the folder or collection you open, which win. Environment variables, command-line settings and overlay files don't apply. <!-- ^[smartdocs-web/configuration-precedence-desktop] --> A space can also take omitted keys from its content's `metadata.yml`; see [how a space is composed](10-spaces-and-site.md#which-value-wins). <!-- ^[smartdocs-web/configuration-space-composition] -->

### Settings held outside this repository

Three variables select what the host reads. Set them in the shell, the launch profile or the hosting platform. All take effect at startup.

| Variable and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT`<br>Example: `Development` | Standard environment name; controls `.local` files, user secrets, error handling and HTTPS redirection <!-- ^[smartdocs-web/configuration-precedence-hosted] --> | string; framework default<br>Depends on: also the fallback overlay name<br>Restart: Yes |
| `AppsettingsEnvironmentName`<br>Example: `Development` | Names the environment overlay <!-- ^[smartdocs-web/configuration-precedence-hosted] --> | string; `ASPNETCORE_ENVIRONMENT`<br>Depends on: `ExternalConfigurationFolder`<br>Restart: Yes |
| `ExternalConfigurationFolder`<br>Example: `<path-to-overlay-root>` | Root of an overlay held outside this repository <!-- ^[smartdocs-web/configuration-precedence-hosted] --> | path; unset in the default profiles<br>Depends on: `AppsettingsEnvironmentName`<br>Restart: Yes |

The composition root reads these sources through the Diginsight extension `ConfigureAppConfiguration2`. <!-- ^[smartdocs-web/code-03] --> A launch profile that names an external folder doesn't show that the folder exists on your machine. <!-- ^[smartdocs-web/configuration-launch-profile-roles] -->

## 📋 Members

### Name and shape the site

These `Site` keys control the shell around your content. Branding and theme keys are with [spaces and site settings](10-spaces-and-site.md#brand-the-site).

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Site:Title`<br>Example: `Example Docs` | Shell and page-title fallback <!-- ^[smartdocs-web/configuration-site-shell-keys] --> | string; `Diginsight SmartDocs`<br>Depends on: `Site:Branding:ProductName`<br>Restart: Yes |
| `Site:IndexIntro`<br>Example: `Documentation for our projects:` | Intro line of the generated space index <!-- ^[smartdocs-web/configuration-site-shell-keys] --> | string; built-in sentence<br>Depends on: Desktop overrides it<br>Restart: Yes |
| `Site:UseRootFolderLanding`<br>Example: `false` | Selects root-folder landing in the shell <!-- ^[smartdocs-web/configuration-site-shell-keys] --> | Boolean; `false`<br>Depends on: Desktop sets `true`<br>Restart: Yes |
| `Site:AssetFolders`<br>Example: `["diagrams"]` | Extra folder names kept out of navigation <!-- ^[smartdocs-web/configuration-site-shell-keys] --> | string list; empty<br>Depends on: adds to the built-in set<br>Restart: Yes |
| `Site:NotFoundPath`<br>Example: `404.html` | Declared as the not-found page path; no code reads it, so changing it has no effect <!-- ^[smartdocs-web/configuration-site-shell-keys] --> | string; `404.html`<br>Depends on: nothing<br>Restart: Yes |

### `Site:Spaces`

A space is one set of content mounted in the site. The base file declares an empty list, so your overlay must say where each space's content lives. <!-- ^[smartdocs-web/configuration-07] --> [Spaces and site settings](10-spaces-and-site.md) lists every space key. This complete overlay mounts one local folder:

```json
{
  "Site": {
    "Spaces": [
      {
        "Id": "guides",
        "RouteBase": "/",
        "Source": "FileSystem",
        "FileSystem": { "RootPath": "../docs", "WatchForChanges": true }
      }
    ]
  }
}
```

In this repository, the `Development` overlay serves the local documentation folder in the same way, with change watching on. <!-- ^[smartdocs-web/environment-11] -->

### Change reading features

These keys control previews, search, stored renderings and how the menu is loaded. Start with the two search switches.

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Site:Search:Enabled`<br>Example: `true` | Section search per space <!-- ^[smartdocs-web/configuration-search-keys] --> | Boolean; `false` in code, `true` in the base file<br>Depends on: space `Search:Enabled`<br>Restart: Yes |
| `Site:Search:ClientEnabled`<br>Example: `false` | Lets the browser search eligible public content itself <!-- ^[smartdocs-web/configuration-search-keys] --> | Boolean; `false`<br>Depends on: space `Search:ClientEnabled`; Desktop sets `true`<br>Restart: Yes |
| `Site:Search:MaxIndexBytes`<br>Example: `536870912` | Index size limit, from 4096 to 2147483647 <!-- ^[smartdocs-web/configuration-search-keys] --> | integer; 536870912<br>Depends on: `CacheBudgetBytes`<br>Restart: Yes |
| `Site:Search:CacheBudgetBytes`<br>Example: `2147483648` | Budget for resident indexes <!-- ^[smartdocs-web/configuration-search-keys] --> | integer; 2147483648<br>Depends on: at least three times the index limit, or startup fails<br>Restart: Yes |
| `Site:Spaces:<index>:Search:ImmutableFileSystem`<br>Example: `false`<br>Depends on: `FileSystem:WatchForChanges` | Declares an unwatched folder unchanging <!-- ^[smartdocs-web/configuration-search-keys] --> | Boolean; `false`<br>Restart: Yes |
| `ReloadStaticAssetsAtRuntime`<br>Example: `false` | Overrides detection of editable assets when budgeting browser search <!-- ^[smartdocs-web/configuration-host-keys] --> | Boolean; inferred from environment and build output<br>Depends on: browser search<br>Restart: Yes |
| `Site:ArticlePreviewEnabled`<br>Example: `true` | Shows a saved article on a revisit while the server is checked <!-- ^[smartdocs-web/configuration-site-shell-keys] --> | Boolean; `true`<br>Depends on: nothing<br>Restart: Yes |
| `Site:Rendering:WarmupOnStart`<br>Example: `false` | Renders a built-in document after start <!-- ^[smartdocs-web/configuration-authorization-keys] --> | Boolean; `false`<br>Depends on: nothing<br>Restart: Yes |

A search-enabled file-system space that neither watches its folder nor declares it unchanging logs that search is unavailable. <!-- ^[smartdocs-web/configuration-search-keys] --> Stored renderings and menu loading have their own keys.

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Site:Prerender:Enabled`<br>Example: `false` | Reads stored renderings; a space can override it <!-- ^[smartdocs-web/configuration-prerender-keys] --> | Boolean; `false`<br>Depends on: nothing<br>Restart: Yes |
| `Site:Prerender:WriteBack`<br>Example: `false` | Stores a missing or stale rendering after serving <!-- ^[smartdocs-web/configuration-prerender-keys] --> | Boolean; `false`<br>Depends on: `Enabled` and storage write permission<br>Restart: Yes |
| `Site:Prerender:MinSourceBytes`<br>Example: `4096` | Smallest source worth storing; a negative value stops startup <!-- ^[smartdocs-web/configuration-prerender-keys] --> | integer; 0<br>Depends on: `WriteBack` and publishing<br>Restart: Yes |
| `Site:NavigationWarmupEnabled`<br>Example: `true` | Startup and queued menu warm-up; set `false` for lean debugging <!-- ^[smartdocs-web/configuration-navigation-switches] --> | Boolean; `true`<br>Depends on: the snapshot file<br>Restart: Yes |
| `Site:NavigationPrefetch`<br>Example: `false` | Queues one level of child sections <!-- ^[smartdocs-web/configuration-navigation-switches] --> | Boolean; `false`<br>Depends on: warm-up<br>Restart: Yes |
| `Site:NavigationListingProbeEnabled`<br>Example: `false` | Passes the experimental listing-probe option to the menu builder <!-- ^[smartdocs-web/configuration-navigation-switches] --> | Boolean; `false`<br>Depends on: menu builder<br>Restart: Yes |
| `Site:MetricsSnapshotPath`<br>Example: `<writable-folder>/nav-metrics.json` | File that keeps menu counts between starts <!-- ^[smartdocs-web/configuration-navigation-switches] --> | path; `nav-metrics-snapshot.json` beside the binaries<br>Depends on: warm-up<br>Restart: Yes |

This complete `Site` section combines search, stored-rendering and warm-up settings, and turns search off for one space:

```json
{
  "Site": {
    "Search": { "Enabled": true, "ClientEnabled": false },
    "Prerender": { "Enabled": true, "WriteBack": false, "MinSourceBytes": 4096 },
    "NavigationWarmupEnabled": false,
    "Spaces": [
      {
        "Id": "guides",
        "Source": "FileSystem",
        "FileSystem": { "RootPath": "../docs", "WatchForChanges": true },
        "Search": { "Enabled": false }
      }
    ]
  }
}
```

### Reader identity and authorization

Set these to require sign-in. A non-empty `AzureAd:ClientId` turns sign-in on; a blank one disables the sign-in registration, middleware and routes. <!-- ^[smartdocs-web/configuration-28] -->

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `AzureAd:ClientId`<br>Example: `<client-id>` | Application registration and sign-in switch <!-- ^[smartdocs-web/configuration-azuread-keys] --> | string; empty<br>Depends on: role providers require it<br>Restart: Yes |
| `AzureAd:TenantId`<br>Example: `<tenant-id>` | Directory of the registration <!-- ^[smartdocs-web/configuration-30] --> | string; empty<br>Depends on: `ClientId`<br>Restart: Yes |
| `AzureAd:Instance`<br>Example: `<authority-base-uri>`<br>Default: `https://login.microsoftonline.com/` | Identity authority base <!-- ^[smartdocs-web/configuration-29] --> | string<br>Depends on: `TenantId`<br>Restart: Yes |
| `AzureAd:CallbackPath`<br>Example: `/signin-oidc` | Sign-in callback, not the address that starts sign-in <!-- ^[smartdocs-web/configuration-31] --> | path; `/signin-oidc`<br>Depends on: app registration<br>Restart: Yes |
| `AzureAd:SignedOutCallbackPath`<br>Example: `/signout-callback-oidc` | Sign-out callback <!-- ^[smartdocs-web/configuration-32] --> | path; `/signout-callback-oidc`<br>Depends on: app registration<br>Restart: Yes |
| `Site:Authorization:DefaultRequirement`<br>Example: `authenticated` | Requirement added to every space; only empty or `authenticated` <!-- ^[smartdocs-web/configuration-34] --> | string; empty<br>Depends on: space access floors<br>Restart: Yes |
| `Site:Authorization:SessionLifetime`<br>Example: `04:00:00` | Fixed sign-in duration; an open session keeps its roles until it ends <!-- ^[smartdocs-web/configuration-35,smartdocs-web/security-38] --> | positive duration; `08:00:00`<br>Depends on: degraded lifetime can't exceed it<br>Restart: Yes |
| `Site:Authorization:AutoRedirectToSignIn`<br>Example: `false` | Starts sign-in at once instead of showing the landing page <!-- ^[smartdocs-web/configuration-authorization-keys] --> | Boolean; `false`<br>Depends on: `AzureAd:ClientId`<br>Restart: Yes |

The base settings declare no OpenID Connect response type, client secret or certificate, so choose the sign-in flow for your own registration and keep any credential out of public settings. <!-- ^[smartdocs-web/configuration-41] --> Per-space `Access`, `AccessFileRequired` and `RoleScope` are [space keys](10-spaces-and-site.md#restrict-a-space). This complete sign-in section uses placeholders:

```json
{
  "AzureAd": { "TenantId": "<tenant-id>", "ClientId": "<client-id>" },
  "Site": {
    "Authorization": {
      "DefaultRequirement": "authenticated",
      "SessionLifetime": "04:00:00"
    }
  }
}
```

### Desktop sign-in

SmartDocs Desktop loads `Desktop:SignIn` from the installed `appsettings.json` at launch and checks it at first sign-in, so restart the viewer after editing it. The keys are absent as shipped, and a missing or invalid value produces a corrective sign-in error. <!-- ^[smartdocs-web/configuration-desktop-signin-keys] --> Web `AzureAd` settings and environment variables don't configure it. <!-- ^[smartdocs-web/configuration-azuread-keys,smartdocs-web/configuration-precedence-desktop] --> Reinstalling or updating replaces the installed file, so reapply your edits afterwards. <!-- ^[desktop-installer/configuration-upgrade-overwrites-settings] -->

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Desktop:SignIn:ClientId`<br>Example: `<desktop-client-id>` | Public-client registration <!-- ^[smartdocs-web/configuration-desktop-signin-keys] --> | GUID (globally unique identifier); none<br>Depends on: interactive browser sign-in<br>Restart: Yes |
| `Desktop:SignIn:TenantId`<br>Example: `<tenant-id>` | Directory <!-- ^[smartdocs-web/configuration-desktop-signin-keys] --> | GUID; none<br>Depends on: same registration<br>Restart: Yes |
| `Desktop:SignIn:Scopes`<br>Example: `["<scope>"]` | Requested scopes <!-- ^[smartdocs-web/configuration-desktop-signin-keys] --> | string list; none<br>Depends on: joined with a role provider's scopes; the result can't be empty<br>Restart: Yes |

Add this complete section to the installed file, and never put a client secret in it:

```json
{
  "Desktop": {
    "SignIn": {
      "ClientId": "<desktop-client-id>",
      "TenantId": "<tenant-id>",
      "Scopes": ["<scope>"]
    }
  }
}
```

Two launch switches select Desktop mode. `--desktop` must be the first argument. <!-- ^[smartdocs-web/configuration-desktop-switches] -->

| Switch and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `--desktop <target>`<br>Example: `--desktop <folder>` | Opens a local folder or collection file <!-- ^[smartdocs-web/configuration-desktop-switches] --> | path; hosted mode when absent<br>Depends on: builds the spaces<br>Restart: Per launch |
| `--rbacenabled`<br>Example: `--desktop --rbacenabled true <folder>` | Applies role-based access control (RBAC) filtering <!-- ^[smartdocs-web/configuration-desktop-switches] --> | `true` or `false`; `false`<br>Depends on: `Desktop:SignIn`<br>Restart: Per launch |

The [installer guide](https://github.com/diginsight/smartdocs/blob/main/devops/client/README.md#choose-reader-access) has launch examples.

### `Site:Authorization:RoleProvider`

**Entra ID remains the default.** An absent or blank `Assembly`, or `IsEnabled: false`, selects `EntraIdRoleProvider` without the role provider sign-in hook. Supplying `Type`, `Settings` or `RoleScope` alone doesn't activate a role provider. <!-- ^[smartdocs-web/configuration-42,smartdocs-web/code-106] --> The keys below sit under `Site:Authorization:RoleProvider`. The [role provider extension contract](11-role-provider-contract.md) describes the role provider itself.

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `IsEnabled`<br>Example: `false` | Turns a role provider off without removing its settings <!-- ^[smartdocs-web/configuration-role-provider-keys] --> | Boolean; `true`<br>Depends on: `Assembly`<br>Restart: Yes |
| `Assembly`<br>Example: `plugins/sample/SampleRoleProvider.dll` | Existing relative file under the host's `plugins` folder; rooted paths, parent traversal, colons and links are rejected <!-- ^[smartdocs-web/configuration-44] --> | path; unset<br>Depends on: sign-in and `Type`<br>Restart: Yes |
| `Type`<br>Example: `SampleRoleProvider.SampleModule` | Public module class implementing `IRoleProviderModule`, not the resolver class <!-- ^[smartdocs-web/configuration-44] --> | string; required with a role provider<br>Depends on: `Assembly`<br>Restart: Yes |
| `Settings`<br>Example: `{}` | Child section passed unchanged to the module, which owns its schema <!-- ^[smartdocs-web/configuration-42] --> | section; module-defined<br>Depends on: the module<br>Restart: Yes |
| `TimeoutSeconds`<br>Example: `10` | Deadline for the role lookup <!-- ^[smartdocs-web/configuration-43] --> | integer 1 to 30; 10<br>Depends on: degraded session<br>Restart: Yes |
| `MaxScopedRoles`<br>Example: `100` | Cap on scoped roles, applied after removing duplicates and sorting <!-- ^[smartdocs-web/configuration-46] --> | positive integer; 100<br>Depends on: space `RoleScope`<br>Restart: Yes |
| `DegradedSessionLifetime`<br>Example: `00:05:00` | Shortened session after the lookup fails <!-- ^[smartdocs-web/configuration-43,smartdocs-web/configuration-46] --> | positive duration; `00:05:00`<br>Depends on: at most `SessionLifetime`<br>Restart: Yes |

This complete overlay selects a sample provider for two spaces; replace the assembly, module and scopes with your own. <!-- ^[smartdocs-web/configuration-44,smartdocs-web/configuration-45] -->

```json
{
  "AzureAd": { "TenantId": "<tenant-id>", "ClientId": "<client-id>" },
  "Site": {
    "Authorization": {
      "RoleProvider": {
        "Assembly": "plugins/sample/SampleRoleProvider.dll",
        "Type": "SampleRoleProvider.SampleModule",
        "TimeoutSeconds": 10,
        "MaxScopedRoles": 100,
        "DegradedSessionLifetime": "00:05:00",
        "Settings": {}
      }
    },
    "Spaces": [
      {
        "Id": "guide",
        "Source": "FileSystem",
        "FileSystem": { "RootPath": "../guide" },
        "RoleScope": "product-guide"
      },
      {
        "Id": "reference",
        "RouteBase": "/reference",
        "Source": "FileSystem",
        "FileSystem": { "RootPath": "../reference" },
        "RoleScope": "product-reference"
      }
    ]
  }
}
```

The host loads one module at startup and requires exactly one resolver registration. An invalid configured module stops startup; it never silently falls back to Entra. <!-- ^[smartdocs-web/code-106] --> The provider runs inside the host, so keep its files and configuration under deployment control. <!-- ^[smartdocs-web/code-106] -->

On a fresh sign-in, a role provider's roles **replace** earlier role claims. A resolver error or timeout leaves a signed-in session without roles and with a shortened lifetime. Roles aren't refreshed per request, so sign out and in again after changing the provider or assignments. <!-- ^[smartdocs-web/code-107] -->

**SmartDocs policies are the sole permission authority.** Each space evaluates global roles plus roles matching its `RoleScope` against its own root policy. See the [space access policy](08-unified-metadata-contract.md#space-access-policy). <!-- ^[smartdocs-web/code-108] -->

### Caching and scale-out

Change these to size the memory cache or to share invalidation between replicas. SmartCache is always registered; Redis and Service Bus are opt-in. Keys in this table are under `Diginsight:SmartCache`. Where **Restart** says *Not established*, restart the host after changing the key.

| Setting and safe example | Purpose | Type, base value and conditions |
|---|---|---|
| `SizeLimit`<br>Example: `64000000` | Memory cache size units per replica, not a process memory cap <!-- ^[smartdocs-web/configuration-cache-keys] --> | integer; 64000000<br>Depends on: nothing<br>Restart: Yes |
| `AbsoluteExpiration`<br>Example: `31.00:00:00` | Entry retention ceiling <!-- ^[smartdocs-web/configuration-cache-keys] --> | duration; 31 days<br>Depends on: `MaxAge`<br>Restart: [Not established](#open-questions) |
| `SlidingExpiration`<br>Example: `7.00:00:00` | Idle expiry <!-- ^[smartdocs-web/configuration-cache-keys] --> | duration; 7 days<br>Depends on: absolute expiry<br>Restart: [Not established](#open-questions) |
| `MaxAge`<br>Example: `31.00:00:00` | Default read tolerance <!-- ^[smartdocs-web/configuration-cache-keys] --> | duration; 31 days<br>Depends on: `NavIndex` inherits it<br>Restart: [Not established](#open-questions) |
| `Redis:Configuration`<br>Example: `localhost:6379` | Turns on the Redis passive store when not empty <!-- ^[smartdocs-web/configuration-cache-keys] --> | string; empty; may carry a password<br>Depends on: `Redis:KeyPrefix`<br>Restart: Yes |
| `Redis:KeyPrefix`<br>Example: `example-content:` | Redis key namespace <!-- ^[smartdocs-web/configuration-cache-keys] --> | string; `smartdocs-content:`<br>Depends on: Redis enabled<br>Restart: Yes |
| `ServiceBus:ConnectionString`<br>Example: `<secret-reference>` | Credential for invalidation between replicas <!-- ^[smartdocs-web/configuration-cache-keys] --> | secret; absent<br>Depends on: both this and `TopicName`<br>Restart: Yes |
| `ServiceBus:TopicName`<br>Example: `<topic-name>` | Invalidation topic <!-- ^[smartdocs-web/configuration-cache-keys] --> | string; `smartcache-learnweb`<br>Depends on: connection string<br>Restart: Yes |

Freshness keys under `Diginsight:SmartCache:SmartDocs` are fallbacks behind change invalidation. Shorten them where invalidations can't reach the host. <!-- ^[smartdocs-web/configuration-freshness-keys] -->

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `PublicAssetMaxAgeSeconds`<br>Example: `300` | Browser freshness of public assets and branding <!-- ^[smartdocs-web/configuration-freshness-keys] --> | seconds; 300<br>Depends on: the server can't evict browsers<br>Restart: Yes |
| `Content`<br>Example: `31.00:00:00` | Found article <!-- ^[smartdocs-web/configuration-freshness-keys] --> | duration; 31 days<br>Depends on: `Missing`<br>Restart: Yes |
| `Missing`<br>Example: `00:05:00` | Cached not-found answer <!-- ^[smartdocs-web/configuration-freshness-keys] --> | duration; 31 days<br>Depends on: extra check only when shorter than `Content`<br>Restart: Yes |
| `NavLevel`<br>Example: `31.00:00:00` | One menu level <!-- ^[smartdocs-web/configuration-freshness-keys] --> | duration; 31 days<br>Depends on: `Structure`<br>Restart: Yes |
| `Structure`<br>Example: `31.00:00:00` | Folder listings and file heads <!-- ^[smartdocs-web/configuration-freshness-keys] --> | duration; 31 days<br>Depends on: `NavLevel`<br>Restart: Yes |
| `NavIndex`<br>Example: `31.00:00:00` | Flattened menu index <!-- ^[smartdocs-web/configuration-freshness-keys] --> | duration; unset<br>Depends on: inherits `MaxAge`<br>Restart: Yes |
| `Access`<br>Example: `00:05:00` | Space-root metadata snapshot, including any access policy <!-- ^[smartdocs-web/configuration-38] --> | duration; 31 days<br>Depends on: change invalidation<br>Restart: Yes |

The parallel service takes its concurrency tiers from `Diginsight:Components`. Restart the host after changing one.

| Setting and safe example | Purpose | Type, base value and conditions |
|---|---|---|
| `LowConcurrency`<br>Example: `2` | Heavy or fragile work per item <!-- ^[smartdocs-web/configuration-12] --> | integer; 2<br>Depends on: parallel service<br>Restart: [Not established](#open-questions) |
| `MediumConcurrency`<br>Example: `8` | Ordinary input and output, including menu scoring <!-- ^[smartdocs-web/configuration-12,smartdocs-web/code-23] --> | integer; 8<br>Depends on: parallel service<br>Restart: [Not established](#open-questions) |
| `HighConcurrency`<br>Example: `16` | Cheap work against a robust service <!-- ^[smartdocs-web/configuration-12] --> | integer; 16<br>Depends on: parallel service<br>Restart: [Not established](#open-questions) |

This complete section turns on both companions with placeholders:

```json
{
  "Diginsight": {
    "SmartCache": {
      "SizeLimit": 64000000,
      "SmartDocs": { "Missing": "00:05:00" },
      "Redis": { "Configuration": "localhost:6379", "KeyPrefix": "example-content:" },
      "ServiceBus": {
        "ConnectionString": "<secret-reference>",
        "TopicName": "<topic-name>"
      }
    },
    "Components": { "LowConcurrency": 2, "MediumConcurrency": 8, "HighConcurrency": 16 }
  }
}
```

### Logging and telemetry

Log sinks, log levels, activities, traces and metrics are listed with examples in [Logging and telemetry settings](09-observability.md).

### Management and host keys

These keys protect the invalidation endpoint, filter host names and map test endpoints. Where **Restart** says *Not established*, restart the host after changing the key.

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Site:InvalidateApiKey`<br>Example: `<secret-reference>` | Set a notification key for every hosted site; requests to refresh its content must then present it. `POST /_nav/invalidate` takes it in `X-Invalidate-Key` and answers 401 without a match; an empty key leaves the endpoint open. <!-- ^[smartdocs-web/security-05,smartdocs-web/security-06] --> The workflows take it from `SMARTDOCS_INVALIDATE_KEY`. <!-- ^[smartdocs-web/devops-18,smartdocs-web/devops-26] --> | secret; empty<br>Depends on: publishing must send it<br>Restart: Yes |
| `AllowedHosts`<br>Example: `docs.example.com` | Framework host filtering <!-- ^[smartdocs-web/configuration-host-keys] --> | string; `*` in the base file<br>Depends on: Desktop restricts it to loopback<br>Restart: [Not established](#open-questions) |
| `Testing:ContentMutationEnabled`<br>Example: `false` | Maps test article and menu-metrics endpoints, for local tests only <!-- ^[smartdocs-web/configuration-host-keys,smartdocs-web/code-17] --> | Boolean; `false`<br>Depends on: nothing<br>Restart: Yes |
| `AzureKeyVault:Uri`<br>Example: `<vault-uri>` | Vault location; no code in this repository reads it <!-- ^[smartdocs-web/configuration-host-keys] --> | string; empty<br>Depends on: [open question](#open-questions)<br>Restart: [Not established](#open-questions) |

A complete overlay section for these keys is:

```json
{
  "AllowedHosts": "docs.example.com",
  "Site": { "InvalidateApiKey": "<secret-reference>" },
  "Testing": { "ContentMutationEnabled": false }
}
```

### Deployment target

The `Deployment` section says which App Service runs the site. The [deployment script](https://github.com/diginsight/smartdocs/blob/main/devops/scripts/00.00-deploy-smartdocs.ps1) and the deployment workflow read it, and both leave it out of the site they deploy. <!-- ^[smartdocs-web/devops-deploy-script,smartdocs-web/devops-deploy-script-content,smartdocs-web/devops-15] --> The workflow reads only the name.

| Key and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Deployment:WebAppName`<br>Example: `contoso-docs` | The App Service to deploy to <!-- ^[smartdocs-web/devops-deploy-script,smartdocs-web/devops-16] --> | string; none<br>Required to deploy |
| `Deployment:ResourceGroup`<br>Example: `contoso-docs-rg` | Its resource group <!-- ^[smartdocs-web/devops-deploy-script] --> | string; empty, and the script looks for the App Service by name |
| `Deployment:SubscriptionId`<br>Example: `<subscription-id>` | Its Azure subscription <!-- ^[smartdocs-web/devops-deploy-script] --> | string; the current subscription of the Azure CLI |
| `Deployment:RuntimeIdentifier`<br>Example: `win-x86` | A 64-bit or a 32-bit build <!-- ^[smartdocs-web/devops-deploy-script] --> | `win-x64` or `win-x86`; `win-x64` |

This section deploys to one App Service:

```json
"Deployment": {
  "WebAppName": "contoso-docs",
  "ResourceGroup": "contoso-docs-rg"
}
```

[Host a site and publish to it](../02.00-getting-started/05-host-and-publish.md#step-3-configure-the-target-app-service) shows it in use.

### Run profiles

Launch profiles are a quick way to select an overlay on a developer machine.

| Profile group | Sets |
|---|---|
| `http`, `https` | `ASPNETCORE_ENVIRONMENT` and `AppsettingsEnvironmentName` as `Development` <!-- ^[smartdocs-web/configuration-23] --> |
| Six other HTTPS developer profiles | `Development`, a named overlay and a relative external folder <!-- ^[smartdocs-web/configuration-launch-profile-roles] --> |
| Authorization fixture profile | an external overlay; it doesn't supply `AzureAd:ClientId`, so by itself it doesn't enable sign-in <!-- ^[smartdocs-web/configuration-39] --> |

## 🔑 Keys and constraints

- A missing `Site` section stops startup instead of starting with defaults. <!-- ^[smartdocs-web/code-06] -->
- At least one space must be declared, every space needs an identifier, and every route base is a single segment. <!-- ^[smartdocs-web/code-07] -->
- The inspected base file holds no populated credential; this isn't a repository-wide secret scan. <!-- ^[smartdocs-web/configuration-25] -->

## ⚠️ Usage constraints

Protection of management endpoints is separate from reader roles. Check the effective configuration before you expose an instance. <!-- ^[smartdocs-web/security-05,smartdocs-web/security-06] -->

## 🔗 Used by

The composition root reads these settings to decide what to register. <!-- ^[smartdocs-web/code-01] --> The deployment workflow writes some of them as application settings. <!-- ^[smartdocs-web/devops-18] -->

## 🕳️ Open questions

> **Not established**: whether a change to the cache retention, concurrency tier, `AllowedHosts` or `AzureKeyVault:Uri` keys applies without a restart; they're read by libraries outside this repository. Restart the host after changing them. <!-- ^[gap] -->

> **Not established**: where a Key Vault source ranks among the configuration sources, and the full order outside `Development`. No code in this repository reads `AzureKeyVault:Uri`, so don't rely on setting it until you've confirmed its effect. <!-- ^[gap] -->

## 🔗 Related

- [Running against the private overlay](../04.00-use-cases/05-running-against-the-private-overlay.md) — how the overlay is layered on locally
- [Spaces and site settings](10-spaces-and-site.md) — space keys, composition and branding
- [Logging and telemetry settings](09-observability.md) — sinks, levels, traces and metrics
- [HTTP and hub endpoints](02-http-endpoints.md) — the endpoints some keys control
- [Physical architecture](../05.00-infrastructure/03-physical-architecture.md) — how hosted environments are set up
