---
title: "Configuration settings"
author: "Dario Airoldi"
date: "2026-08-18"
description: "Every configuration key this application declares, with its declared value and its effect."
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
  generated: "2026-12-27"
  verified: "2026-11-17"
  gate_outcome: "pass-with-gaps"
  evidence:
    - dossier: "_evidence/smartdocs-web/configuration.md"
      observed: "2026-11-17"
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-11-17"
    - dossier: "_evidence/smartdocs-web/devops.md"
      observed: "2026-08-18"
    - dossier: "_evidence/smartdocs-web/environment.md"
      observed: "2026-08-18"
    - dossier: "_evidence/smartdocs-web/security.md"
      observed: "2026-11-02"
  open_gaps: 8
-->

# Configuration settings

## 📚 Table of contents

- [🎯 Purpose](#-purpose)
- [🗂️ Where settings come from](#-where-settings-come-from)
- [📋 Members](#-members)
- [🔑 Keys and constraints](#-keys-and-constraints)
- [⚠️ Usage constraints](#-usage-constraints)
- [🔗 Used by](#-used-by)
- [🕳️ Open questions](#-open-questions)
- [🔗 Related](#-related)
## 🎯 Purpose

- **Kind**: configuration surface
- **Component**: `smartdocs-web`
- **Declared in**: `appsettings.json`, `appsettings.Development.json`, and an out-of-tree overlay

Values below are those declared **in this repository**. An empty value is not a missing value — it is a deliberate placeholder for something the overlay supplies. ^[configuration-26]

## 🗂️ Where settings come from

| Source | Selected by | Note |
|---|---|---|
| `appsettings.json` | always | declares base defaults, but an empty space array isn't a standalone content configuration ^[configuration-01] |
| `appsettings.Development.json` | the standard ASP.NET Core environment mechanism | ^[configuration-02] |
| `appsettings.local.json` | present for developer-machine overrides | ^[configuration-03] |
| Out-of-tree overlay | `ExternalConfigurationFolder` + `AppsettingsEnvironmentName` | read by `ConfigureAppConfiguration2` ^[configuration-04] ^[code-03] |
| Environment variables | always | how the pipeline writes App Service settings, using `__` as the separator ^[devops-18] |

## 📋 Members

### `Site`

| Key | Declared value | Effect |
|---|---|---|
| `Site:Title` | `Diginsight SmartDocs` | site title ^[configuration-05] |
| `Site:NotFoundPath` | `404.html` | declared; what consumes it is not established — see below ^[configuration-05] |
| `Site:InvalidateApiKey` | *(deployment-specific)* | Opt-in management guard: when set, `POST /_nav/invalidate` requires a matching `X-Invalidate-Key` header and answers 401 otherwise; when empty, the endpoint is open ^[security-05,security-06] |
| `Site:MetricsSnapshotPath` | *(not declared in the public base file)* | falls back to `nav-metrics-snapshot.json` beside the application binaries ^[code-37] |
| `Site:NavigationWarmupEnabled` | `true` when absent | Set `Site__NavigationWarmupEnabled=false` for lean debugging: skip the startup navigation crawl, metrics snapshot load/save, queued navigation prefetch/refresh, automatic metrics folding, whole-site rediscovery and background metadata fingerprint scans, all in [NavigationWarmupService](../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs) and its collaborators. Content changes still evict caches, discard derived metrics and notify affected readers; authorization remains active. Content and requested menu levels load on demand, while recursive counts may be unavailable. It does not change `Site:Rendering:WarmupOnStart` (sample rendering warmup, off by default), which is set separately. |
| `Site:NavigationListingProbeEnabled` | `false` | Experimental storage lookahead for visible menu classification. Allows an early stop only after the folder metadata file and enough evidence of a section are found. Expanding the section still requires a complete listing. Enable separately from warmup for controlled comparisons. |
| `Site:ArticlePreviewEnabled` | `true` when absent | When a reader returns to an article this browser tab already loaded and confirmed, the interactive client shows the saved copy at once, labeled **Checking for updates…**, and asks the server for the current version only after the reader has stayed on it for one second. An unchanged answer clears the label, a changed one replaces the article, and a denial or a missing article reloads the route's normal entry page. Set `Site__ArticlePreviewEnabled=false` to restore blocking navigation, where every selection waits for the server. Server rendering, authorization and HTTP caching are unchanged either way. |
| `Site:Search:Enabled` | `true` | The top-bar box searches article text using the existing host. Watched filesystem spaces build their index on first search; managed Blob spaces receive it on their next verified content publication. The host and publisher inherit this setting unless a site or space overrides it. The `cpucost` and `scale` benchmark profiles explicitly disable search. The sidebar title filter is independent. |
| `Site:Search:ClientEnabled` | `false` | Allows a small **public** space to be searched in a dedicated browser worker. Per-space override supported. Requires compressed static assets and a gzip-capable client. In a development/build run, set `ReloadStaticAssetsAtRuntime: false` to use these bytes instead of the SDK's uncompressed hot-reload representation. Restricted or larger spaces and All visible spaces always use the host. A client reporting data-saver, a slow connection (3G or below), or under 2 GiB device memory also uses the host without downloading the index. |
| `Site:Search:MaxIndexBytes` / `CacheBudgetBytes` | 536870912 / 2147483648 | Per-file byte ceiling and per-replica private disk budget. Reserve at least three times the file ceiling for staging and compaction. The cache is created on demand under the process's temporary directory, outside the content tree. |
| `Site:Branding:ProductName` | `Diginsight SmartDocs` | ^[configuration-06] |
| `Site:Branding:IconClass` | `bi-lightbulb-fill` | ^[configuration-06] |
| `Site:Branding:ThemesSelectionEnabled` | `true` | Set to `false` to hide the palette list and **Reset theme** in **About**. With the switch enabled, SmartDocs restores only the saved light or dark mode, not a previously selected palette. <!-- ^[gap] --> |
| `Site:Branding:ThemesSwitchEnabled` | `true` | Shows the light/dark button independently of the picker. Set both flags to `false` to use the configured default and ignore saved choices. <!-- ^[gap] --> |
| `Site:Branding:LogoPath` | *(empty)* | ^[configuration-06] Resolved once at startup and served at `/_branding/logo` to every caller with public caching, even from a protected space; a path naming an access file is refused with an `Error` log entry and the built-in icon is shown ^[security-44] |

### `Site:Spaces`

The base file declares an **empty array**; array binding is by index, so don't depend on a partial element inheriting a usable space. ^[configuration-07] An environment entry needs only `Source` and its `Blob` or `FileSystem` settings. At startup, each other key below that the entry omits is filled from the `space:` block of the space's root `metadata.yml`; a key the entry declares wins, even when empty. For example, `{ "Source": "Blob", "Blob": { "AccountUri": "https://<account>.blob.core.windows.net", "ContainerName": "product-guide" } }` mounts the space that the container's root file names with `space: {id: product-guide, route-base: /guides}`. The [unified metadata contract](08-unified-metadata-contract.md#-space-identity-and-presentation) lists every `space:` key and the merge rules.

| Key | Model/configuration contract |
|---|---|
| `Id` | Required space identifier, from the entry or `space.id`; an entry with neither isn't mounted ^[configuration-17] |
| `RouteBase` | Mount used by the registry; `space.route-base` fills it when the entry omits it ^[configuration-08] |
| `IconPath` | Optional image path inside the space's content, shown instead of the emoji `Icon`; served through `/_content/` |
| `AccentColor` | Optional `#rgb` or `#rrggbb` colour from `space.accent-color` in the content root's `metadata.yml`. It sets the link, selection, and default header colours without tinting the page or index card. <!-- ^[gap] --> |
| `AccentColorDark` | Optional `#rgb` or `#rrggbb` dark-theme colour from `space.accent-color-dark` in `metadata.yml`. It replaces the repository accent in dark themes and defaults to `AccentColor` when omitted |
| `HeaderColor` | Optional `#rgb` or `#rrggbb` colour from `space.header-color`. It sets the title bar and a darker navigation bar in both themes without changing the page or index card. Choose a dark colour with at least 4.5:1 contrast against white text |
| `BodyColor` | Optional light background from `space.body-color`. The article, side panes and repository card share this colour, even without an accent. <!-- ^[gap] --> |
| `BodyColorDark` | Optional dark background from `space.body-color-dark`. Omit either background to leave that mode untinted. With a fixed palette, the default is white in light mode and black in dark mode. <!-- ^[gap] --> |
| `StylesheetPath` | Optional stylesheet path inside the space's content, linked in the head of that space's pages only and served through `/_content/` with the space's access rules. It lets the documentation repository own its presentation, for example screenshot frames; other spaces and the shell are unaffected, and an empty value links nothing |
| `Source` and physical-source options | Supplied by the environment ^[configuration-07,configuration-17] |
| `Search:ImmutableFileSystem` | `false`. Use `FileSystem:WatchForChanges` for editable sources. Set this only for a genuinely immutable directory updated through explicit invalidation or host restart; an unwatched mutable space cannot offer verified search. |
| `Access` | Empty by default; only empty or `authenticated`, additive to file requirements; `space.access` fills a blank value ^[configuration-36] |
| `AccessFileRequired` | `false` by default; when true a missing root file hides the space; `space.access-file-required: true` also turns it on ^[configuration-37] |
| `RoleScope` | Optional explicit scope for provider assignments; trimmed, case-insensitive matching. No scope means only global roles apply. Scopes aren't derived from `Id` or `RouteBase`; `space.role-scope` supplies one only when the entry omits it ^[configuration-45,code-108] |

The settings file states that a space's mount point is stated by `RouteBase` and nothing else, that at most one space may claim `/`, and that every other space reserves the first segment of its route base. ^[configuration-08] `SpaceRegistry` enforces that at least one space exists, that every space declares an id and that every route base is a single segment, and resolves a request path by longest matching route base. ^[code-07]

`SiteOptions` and `SpaceOptions` provide the shared model; startup eagerly binds and validates it. ^[configuration-17]

The `Development` overlay replaces the source for this space with `FileSystem`, a root path of `..\docs`, and `WatchForChanges: true`. ^[environment-11]

### Reader identity and authorization

| Key | Base/model default | Contract |
|---|---|---|
| `AzureAd:Instance` | `https://login.microsoftonline.com/` | Bound to Microsoft Identity Web ^[configuration-29] |
| `AzureAd:TenantId` | Empty | Environment must supply usable identity configuration ^[configuration-30] |
| `AzureAd:ClientId` | Empty | Nonblank enables sign-in; blank disables the auth registration, middleware, and routes ^[configuration-28] |
| `AzureAd:CallbackPath` | `/signin-oidc` | Identity callback, not the sign-in initiation route ^[configuration-31] |
| `AzureAd:SignedOutCallbackPath` | `/signout-callback-oidc` | Identity sign-out callback ^[configuration-32] |
| `Site:Authorization:DefaultRequirement` | Empty | Only empty or case-insensitive `authenticated`; additive to every space ^[configuration-34] |
| `Site:Authorization:SessionLifetime` | `08:00:00` | Positive duration; fixed, non-sliding cookie lifetime, not replaced by token lifetime ^[configuration-35] An open session keeps its roles until this lifetime ends; the hub then closes the connection ^[security-38] |
| `Diginsight:SmartCache:SmartDocs:Access` | `00:00:30` | Parsed access-file freshness, not a proven end-to-end revocation deadline ^[configuration-38] |

The host retains token claim names and reads its configured roles/name claims. ^[configuration-40] Base settings don't explicitly select a response type or declare a client secret/certificate. ^[configuration-41] Local sequence 03 observed an ID-token development flow, and the 2026-11-02 local end-to-end run used the same kind of development registration; neither validates a deployed certificate-backed code flow. ^[code-59,code-63] Follow the [provisioning guide](../90.00-issues/202610/20261027.01-smartdocs-authentication/02-reader-access-provisioning.md) rather than putting credentials in public settings.

### Desktop sign-in

> **Evidence gap — desktop registration.** The dossier doesn't cover the [desktop client](../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Access.cs) or a live registration. **Sign in** reads the following settings in either view, not at launch. They default to absent in the installed `appsettings.json`. Web `AzureAd` settings, environment variables, and content files don't configure desktop sign-in.
>
> `--desktop --rbacenabled true "D:\Team"` filters by the current reader. Omit the switch or pass `false` to show all valid local content regardless of identity. This is a launch option, not a configuration key.
>
> | Key | Example | Purpose |
> |---|---|---|
> | `Desktop:SignIn:ClientId` | `"<desktop-application-guid>"` | Separate public client registered with the `http://localhost` loopback redirect. |
> | `Desktop:SignIn:TenantId` | `"<directory-guid>"` | Single tenant for the public client. |
> | `Desktop:SignIn:Scopes` | `["api://<resource-guid>/reader.read"]` | Delegated scopes for one resource. Supply at least one explicitly for RBAC off. With RBAC on, the viewer adds the configured plugin's declared scopes and requires at least one scope in total. |
>
> Never package a client secret. See [provisioning](../90.00-issues/202610/20261027.01-smartdocs-authentication/02-reader-access-provisioning.md#optional-desktop-registration) and [launch examples](../../../devops/client/README.md#choose-reader-access).

### `Site:Authorization:RoleProvider`

**Entra ID remains the default.** An absent, empty, or whitespace-only effective `Assembly` selects `EntraIdRoleProvider` without the plugin sign-in hook. Supplying `Type`, `Settings`, or `RoleScope` alone doesn't activate a plugin. Both modes retain the existing reader sign-in configuration. ^[configuration-42,configuration-43,code-106]

| Key under `Site:Authorization:RoleProvider` | Model default | Contract |
|---|---|---|
| `Assembly` | Null | Existing relative DLL path inside the running host's `plugins` directory; rooted paths, parent traversal, colon-containing segments, and symbolic links/junctions are rejected ^[configuration-44] |
| `Type` | Null | Required for a plugin; fully qualified name of a public concrete `IRoleProviderModule` with a public parameterless constructor, **not** the resolver class ^[configuration-43,configuration-44] |
| `Settings` | Module-defined | Child configuration passed unchanged to the module, which owns its schema and validation ^[configuration-42] |
| `TimeoutSeconds` | `10` | Plugin mode requires an integer from 1 to 30; the sign-in hook enforces cancellation and an await deadline ^[configuration-43,code-107] |
| `MaxScopedRoles` | `100` | Positive count limit, applied after scoped-role deduplication and deterministic sorting; not a cookie-byte limit ^[configuration-43,configuration-46] |
| `DegradedSessionLifetime` | `00:05:00` | Positive, no longer than `SessionLifetime`; resolution failure shortens expiry without extending an earlier expiry ^[configuration-43,configuration-46] |

For example, after deploying a compatible provider and its dependencies, the private environment JSON can contain this **illustrative fragment**. Replace the sample assembly, module, and scopes with your own; it isn't a complete site configuration. The existing overlay mechanism supplies environment settings, so provider-specific App Service environment-variable duplicates aren't required. Exact precedence inside the external configuration extension remains unestablished. ^[configuration-04,configuration-42,configuration-44,configuration-45]

```json
{
  "Site": {
    "Authorization": {
      "RoleProvider": {
        "Assembly": "plugins\\example-roles\\Example.Roles.dll",
        "Type": "Example.Roles.RoleProviderModule",
        "TimeoutSeconds": 10,
        "MaxScopedRoles": 100,
        "DegradedSessionLifetime": "00:05:00",
        "Settings": {}
      }
    },
    "Spaces": [
      { "Id": "guide", "RoleScope": "product-guide" },
      { "Id": "reference", "RoleScope": "product-reference" }
    ]
  }
}
```

The host loads one module at startup and requires exactly one resolver registration. An invalid configured module stops startup; it never silently falls back to Entra. The provider is trusted code running inside the host, not a sandbox. Keep its artifacts and configuration under deployment control. ^[code-106]

On fresh sign-in, plugin roles **replace**, rather than augment, prior role claims across identities. Only valid roles and configured scopes survive. A resolver error or timeout logs a warning and leaves an authenticated-only, shortened session; it doesn't restore the old roles. Resolution isn't refreshed per request. After changing selection or assignments, restart when necessary and sign out/sign in again; don't use an old cookie to test a new provider. ^[code-107]

**SmartDocs policies are the sole permission authority.** Each space evaluates global roles plus roles matching its explicit `RoleScope`, then unions only the grants in its own root policy. An external permission catalog or mapping isn't consulted by that evaluator. `authenticated` still allows a signed-in reader with no documentation roles when that is all the policy requires. See the [space access policy](08-unified-metadata-contract.md#-space-access-policy). ^[code-108]

### `Diginsight:SmartCache`

| Key | Declared value | Effect |
|---|---|---|
| `SizeLimit` | `64000000` | Positive limit applied by startup; no `Enabled: false` declaration ^[configuration-09] |
| `AbsoluteExpiration` | `31.00:00:00` | 31 days ^[configuration-09] |
| `MaxAge` | `7.00:00:00` | 7 days ^[configuration-09] |
| `SlidingExpiration` | `7.00:00:00` | 7 days ^[configuration-09] |
| `Redis:Configuration` | *(empty)* | the Redis passive backing store is registered only when this is non-empty ^[configuration-10] ^[configuration-20] |
| `Redis:KeyPrefix` | `smartdocs-content:` | ^[configuration-10] |
| `ServiceBus:TopicName` | `smartcache-learnweb` | ^[configuration-11] |
| `ServiceBus:ConnectionString` | *(no key declared — a comment states it comes from a key vault)* | the Service Bus companion is registered only when **both** this and the topic name are non-empty; the subscription name is a per-process GUID ^[configuration-11] ^[configuration-19] |

These options are bound class-aware from `Diginsight:SmartCache` before `AddSmartCache(...).AddHttp()` is called. ^[configuration-18]

### `Diginsight:Components`

Concurrency tiers used by the parallel service. ^[configuration-12]

| Key | Declared value | Intended for |
|---|---|---|
| `LowConcurrency` | `2` | heavy or fragile per-item work |
| `MediumConcurrency` | `8` | ordinary non-heavy I/O — the tier navigation scoring uses ^[code-23] |
| `HighConcurrency` | `16` | cheap work against a robust downstream |

### `Diginsight:Activities`

| Key | Declared value |
|---|---|
| `ActivitySources` | `Diginsight.*` on, `Diginsight.SmartDocs.Web` on, `Microsoft.AspNetCore` on, `System.Net.Http` on, `Experimental.*` off ^[configuration-13] |
| Hidden activities | the ASP.NET Core request-in and the HTTP request-out activities ^[configuration-13] |
| `LogLevel` | `Debug` ^[configuration-13] |
| `MeterName` | `Diginsight.SmartDocs.Web` ^[configuration-13] |
| `Metrics` | `diginsight.span_duration`, `diginsight.query_cost` ^[configuration-13] |
| `RecordSpanDuration` | `true` ^[configuration-13] |

### `Observability`

| Key | Declared value |
|---|---|
| `ConsoleEnabled` | `true` ^[configuration-15] |
| `DebugEnabled` | `false` ^[configuration-15] |
| `Log4NetEnabled` | `true` ^[configuration-15] |
| `DocumentRetrievalEnabled` | not declared (off by default); requires `OpenTelemetry:EnableTraces` |

`Observability:DocumentRetrievalEnabled` switches on the `Smartdocs.Document.Retrieve` activity of the `Diginsight.SmartDocs.Documents` source, which records one trace per document retrieval with the failure codes `SOURCE_READ_FAILED`, `RENDER_FAILED`, `SERIALIZE_FAILED` and `DOCUMENT_RETRIEVAL_FAILED`. Host startup fails with an `InvalidOperationException` when the switch is on and traces are off. The Azure Monitor connection string falls back to `APPLICATIONINSIGHTS_CONNECTION_STRING`, and a warning is logged when neither is set. The deployed overlay of an operating repository decides whether to enable it.

The log4net sink writes to `%USERPROFILE%\LogFiles\Diginsight\Diginsight.SmartDocs.Web.<date>.log`. ^[environment-13]

### `OpenTelemetry`

| Key | Declared value |
|---|---|
| `ActivitySources` | `Diginsight.*`, `Diginsight.SmartDocs.Web`, `Microsoft.AspNetCore` ^[configuration-14] |
| `Meters` | `Diginsight.SmartDocs.Web` ^[configuration-14] |
| `EnableTraces`, `EnableMetrics` | `true` ^[configuration-14] |
| `AzureMonitorConnectionString` | *(empty)* ^[configuration-14] |
| `ExcludedHttpHosts` | `.applicationinsights.azure.com`, `.monitor.azure.com` ^[configuration-14] |

### Other keys

| Key | Declared value | Effect |
|---|---|---|
| `Testing:ContentMutationEnabled` | *(not declared in any settings file)* | gates whether the content-mutation and nav-metrics diagnostic endpoints are mapped at all ^[configuration-21] ^[code-17] |
| `Logging:LogLevel:Default` | `Warning` | ^[configuration-16] |
| `Logging:LogLevel:Microsoft` | `Warning` | ^[configuration-16] |
| `Logging:LogLevel:Microsoft.Hosting.Lifetime` | `Information` | ^[configuration-16] |
| `Logging:LogLevel:Diginsight.SmartCache.Externalization.ServiceBus` | `Warning` | ^[configuration-16] |

### Run profiles

| Profile | Sets |
|---|---|
| `http`, `https` | `ASPNETCORE_ENVIRONMENT=Development` and `AppsettingsEnvironmentName=Development` ^[configuration-23] |
| `https - Testmc` | `Development`, `AppsettingsEnvironmentName=Testmc`, and the private peer root ^[configuration-24] |
| `https - access` | `Development`, `AppsettingsEnvironmentName=access`, and the private peer root; profile alone doesn't enable sign-in ^[configuration-39] |

## 🔑 Keys and constraints

- `Site` is bound **and eagerly resolved** at startup. A missing section throws `InvalidOperationException("Missing 'Site' configuration section.")` rather than starting with defaults. ^[code-06]
- At least one space must be declared, every space must have an identifier, and every route base must be a single segment. ^[code-07]
- The inspected host base file contains no populated credential; this isn't a repository-wide secret scan. ^[configuration-25]
- The overlay's `Deployment` section is read by the pipeline, masked, and then **removed** before the settings file is staged into the published output, so it is never visible to the running application. ^[devops-15]

## ⚠️ Usage constraints

Management protection is deployment-specific and separate from reader roles. Verify its effective configuration before exposing an instance. ^[security-05,security-06]

## 🔗 Used by

The composition root, for every service registration decision it makes. ^[code-01] The deployment workflow, for the four application settings it writes. ^[devops-18]

## 🕳️ Open questions

> **Not established in the dossier:** The theme controls and space colours postdate the last evidence capture. Their descriptions follow [the options model](../../Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs) and [the shell stylesheet](../../Diginsight.SmartDocs.Web/wwwroot/app.css). <!-- ^[gap] -->

> **Not established**: the navigation warm-up, listing-probe, article-preview and full-text search settings (`Site:NavigationWarmupEnabled`, `Site:NavigationListingProbeEnabled`, `Site:ArticlePreviewEnabled`, `Site:Search:*`, `Search:ImmutableFileSystem`, `Observability:DocumentRetrievalEnabled`) were added after the last evidence capture and are described from the code that reads them, not from a dossier record. Re-run the repository-documentation update so each row gains its anchor. ^[gap]

> **Not established**: the storage-only `Site:Spaces` entries and their startup fill from the root `metadata.yml` `space:` block ([SpaceMetadataComposer](../../Diginsight.SmartDocs.Web/Sites/SpaceMetadataComposer.cs)) were added after the last evidence capture. The `Site:Spaces` paragraph and the metadata clauses of the `Id`, `RouteBase`, `Access`, `AccessFileRequired` and `RoleScope` rows are described from that code, not from a dossier record. Re-run the repository-documentation update so they gain their anchors. ^[gap]

> **Not established**: no consumer of `AzureKeyVault:Uri` was found in this repository. The key is declared, empty, in the settings file; the source tree was searched for `AzureKeyVault`, `SecretClient` and key-vault configuration extensions and none appeared. It may be consumed by the external Diginsight configuration extension, which was not read. ^[gap]

> **Not established**: what consumes `Site:NotFoundPath`. The key and its `404.html` value are declared, but no record establishes the code path that serves it. ^[gap]

> **Not established**: the effective configuration of either deployed environment. Space declarations, optional cache companions and telemetry settings depend on external overlays; this refresh isn't a deployed-configuration observation. ^[gap]

> **Not established**: certificate-based code-flow sign-in in a deployed environment. Every recorded run used a development sign-in registration on a local host, and whether the sign-in registrations are deployed to production isn't established. ^[gap]

## 🔗 Related

- [Running against the private overlay](../04.00-use-cases/05-running-against-the-private-overlay.md) — how the overlay is layered on locally
- [HTTP and hub endpoints](02-http-endpoints.md) — the two keys that gate that surface
- [Infrastructure](../05.00-infrastructure/index.md) — the settings the pipeline writes per environment
