---
title: "Unified metadata contract"
author: "SmartDocs contributors"
date: "2026-11-06"
type: reference
categories: [reference, metadata, authentication]
description: "The supported SmartDocs metadata contract, access semantics, cache boundaries, and migration procedure."
---

# Unified metadata contract

## 🎯 Introduction

SmartDocs uses one canonical `metadata.yml` per directory. Navigation fields describe that directory; a content-root `space` section names, mounts and presents the space; a content-root `access` section defines whole-space authorization; and a repository-root `repository` section guides documentation classification. These sections share a format, not a single scope or a common security meaning.

The [machine-readable schema](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/metadata.schema.json) describes the structural envelope. The host parser and policy validator also enforce the placement and semantic rules below. Use this hand-written reference for the current contract while evidence-backed pages are regenerated and verified; the older configuration and architecture descriptions still include parts of the previous implementation.

## 📚 Table of contents

- [🎯 Introduction](#-introduction)
- [📍 Placement and version](#-placement-and-version)
- [🧭 Navigation fields](#-navigation-fields)
- [🪪 Space identity and presentation](#space-identity-and-presentation) · [Desktop collections](#desktop-collections-and-root-metadata)
- [🗂️ Repository classification](#-repository-classification)
- [🔐 Space access policy](#-space-access-policy)
- [🧪 Validation and failure](#-validation-and-failure)
- [⚡ Loading and caching](#-loading-and-caching)
- [🔄 Migration and rollback](#-migration-and-rollback)
- [💡 Conclusion](#-conclusion)
- [📚 References](#-references)

## 📍 Placement and version

Use the exact lowercase filename `metadata.yml`. Omit the file when a directory needs no overrides.

| Placement | Supported content | Authority |
|---|---|---|
| Repository root | `repository`, with optional navigation and access when this is also a content root | Authoring classification comes only from this root |
| Physical content root of a space | `access`, optional `space` identity and presentation, and navigation; a repository mapping is syntactically permitted but doesn't change the repository-root authoring authority | Access applies to the whole space. Hosted sites and version 2 desktop collections can inherit `space` settings. Direct folders and version 1 collections inherit display, access, and role-scope fields. |
| A folder below the content root | Navigation fields only | Applies to this folder's presentation; no folder access inheritance |

Repository and content roots can be different physical directories. Don't copy the repository declaration into a content subtree merely to combine filenames. If both roots coincide, their sections can share the same file.

For example, a combined root can describe its navigation, repository classification, and space policy together:

```yaml
schema: smartdocs-metadata/v1
label: Example documentation
repository:
  id: example/docs
  visibility: private
access:
  permissions:
    Read: Read the documentation
  requires: [Read]
  roles:
    Reader: [Read]
```

When the repository and content roots differ, put `repository` only at the repository root and put the `access` mapping at the content root. A subfolder can have its own navigation-only `metadata.yml`; the parent file's navigation values aren't inherited.

Every metadata document must declare `schema: smartdocs-metadata/v1`. The supported version is exact; missing/unknown versions, duplicate mapping keys, and multiple aliases for the same navigation field are invalid. Known keys use their documented lowercase spellings. All files must be UTF-8 and no more than 65,536 bytes. A file must contain one YAML mapping; even a trailing empty YAML document is invalid. Omit a file instead of supplying an empty or schema-less document.

### Forward-compatible fields

The host and publisher ignore unknown top-level fields, including entire mappings and sequences, and unknown fields inside `space`. An ignored field never reaches navigation, presentation, or authorization. As a result, a host keeps serving a space whose metadata was written for a newer SmartDocs release instead of hiding it.

Anything that can restrict access or change where a space is mounted stays closed. Unknown fields inside `access` and `repository` are invalid, and so are misplaced top-level policy names and incorrectly cased known keys. Inside `space`, the storage names `source`, `blob` and `file-system` belong to the deployment; they're rejected in any case and with or without `-` or `_`. The identity and access keys `id`, `route-base`, `allow-gpt-bot`, `access`, `access-file-required` and `role-scope` must use exactly that spelling. A variant such as `routeBase` or `role_scope` makes the file invalid instead of being ignored, because ignoring it would mount or expose the space differently.

```yaml
schema: smartdocs-metadata/v1
label: Example documentation
space:
  title: Project guides
  future-presentation: compact   # ignored by a host that doesn't know it
future-section:                  # ignored, including its nested values
  enabled: true
```

| Input | Outcome |
|---|---|
| `future-section: {enabled: true}` | Valid; the section is ignored |
| `space: {title: Guides, future-field: x}` | Valid; `future-field` is ignored |
| `Label: Guides` | Invalid; a known key must use its lowercase spelling |
| `requires: [authenticated]` at the top level | Invalid; policy belongs under `access` |
| `access: {unexpected: true}` | Invalid; the policy section is closed |
| `repository: {unexpected: true}` | Invalid; the classification section is closed |
| `space: {Source: Blob}` | Invalid; the content source belongs to the deployment |
| `space: {routeBase: /guides}` | Invalid; spell the key `route-base` |
| `future: {access: {requires: [authenticated]}}` | Valid, but the nested policy is ignored and doesn't satisfy `AccessFileRequired` |

When a future release adds a restriction, place it under `access`. An older host then rejects the unknown `access` field and hides the space instead of failing open. A misspelled field name such as `lable` is ignored rather than rejected, so check the rendered navigation after editing metadata.

Unversioned flat navigation and separate access/repository carriers are retired. They are not read through a fallback parser. Recognition and conversion examples live in the [legacy conversion appendix](../11.00-appendix/02-legacy-metadata-conversion.md); article frontmatter is unaffected.

## 🧭 Navigation fields

Fields are local overrides; an omitted or null value uses the existing navigation defaults. Text fields accept scalar values. Numeric, Boolean, and date fields must have valid values in a versioned document. Don't supply more than one alias for a field.

Numeric and Boolean strings may contain parser-accepted surrounding whitespace, though unpadded values are easier to read. Numeric parsing uses invariant formatting.

| Field | Aliases | Type and effect |
|---|---|---|
| `label` | `nav-label` | Scalar sidebar label; empty means no override |
| `short` | `nav-short` | Scalar compact/top-bar label; empty means no override |
| `icon` | `nav-icon` | Scalar icon identifier; empty means no override |
| `order` | `nav-order` | Finite number or numeric string; overrides name-derived ordering |
| `hidden` | `nav-hidden` | Boolean or `true`/`false` string; default `false`, excludes the folder from navigation |
| `topbar-hidden` | `nav-topbar-hidden`, `hidden-topbar` | Boolean or `true`/`false` string; default `false`, hides only the top-bar entry |
| `topbar-align` | `nav-topbar-align` | `left` or `right`, case-insensitive; otherwise the navigation default applies when omitted |
| `article-count` | `nav-article-count`, `articles` | 32-bit integer or integer string; a seed superseded by computed counts |
| `latest-article` | `nav-latest-article`, `updated` | Parseable date/time scalar; a seed superseded by computed data |

The server projects only navigation values to folder responses and hub records. Navigation visibility isn't an authorization policy: don't use `hidden` to protect content.

## 🪪 Space identity and presentation

The optional `space` mapping at the physical content root defines the space's identifier, mount, presentation, access floor, search and prerender settings. The deployment only needs to specify where the content is stored. For example, this configuration entry and root file together mount a searchable space at `/guides`:

```jsonc
// appsettings.<environment>.json: storage only
"Site": {
  "Spaces": [
    {
      "Source": "Blob",
      "Blob": { "AccountUri": "https://<account>.blob.core.windows.net", "ContainerName": "product-guide" }
    }
  ]
}
```

```yaml
# metadata.yml at the root of the product-guide container
schema: smartdocs-metadata/v1
space:
  id: product-guide
  route-base: /guides
  title: Product guide
  icon: "📘"
  description: Guides for the product.
  search:
    enabled: true
    client-enabled: false
  prerender:
    enabled: true
    write-back: false
    min-source-bytes: 4096
```

Each key fills the `Site:Spaces[]` setting of the same name:

| Key | Value and effect | Example | Fills |
|---|---|---|---|
| `id` | Non-empty identifier without control characters. Required when configuration doesn't name the space; the publish workflow's `space-id` input selects the space by it | `id: product-guide` | `Id` |
| `route-base` | `/`, or one path segment of letters, digits, `.`, `-` or `_` that starts with a letter or digit; surrounding slashes are optional. Omitted means `/` | `route-base: /guides` | `RouteBase` |
| `title` | Display name in the space switcher and the generated index | `title: Product guide` | `Title` |
| `icon` | Emoji or icon shown beside the title | `icon: "📘"` | `Icon` |
| `icon-path` | Image inside the space's content, shown instead of `icon` | `icon-path: images/logo.svg` | `IconPath` |
| `stylesheet-path` | Stylesheet inside the space's content, linked only on this space's pages | `stylesheet-path: styles/space.css` | `StylesheetPath` |
| `description` | One-line summary on the space's index card | `description: Guides for the product.` | `Description` |
| `repository-url` | HTTP(S) URL of the source repository, linked from the index | `repository-url: https://github.com/example/product` | `RepositoryUrl` |
| `default-theme` | Theme ID from the site's catalog; an ID the catalog doesn't contain is ignored with a warning | `default-theme: cosmo` | `DefaultTheme` |
| `accent-color` | Quoted `#rgb` or `#rrggbb` accent for links, selections and the default header. It doesn't tint the background | `accent-color: "#5384ed"` | `AccentColor` |
| `accent-color-dark` | Dark-theme accent in the same format. Defaults to `accent-color` | `accent-color-dark: "#4b73d4"` | `AccentColorDark` |
| `header-color` | Optional title bar colour in the same format for both themes. The navigation bar uses a darker shade. Choose a colour with at least 4.5:1 contrast against white text | `header-color: "#2563eb"` | `HeaderColor` |
| `body-color` | Optional light-mode background for the article, both side panes and the repository card. Use a quoted `#rgb` or `#rrggbb` value | `body-color: "#f0f4fd"` | `BodyColor` |
| `body-color-dark` | Optional dark-mode background for the same surfaces. It doesn't inherit the light colour | `body-color-dark: "#161f31"` | `BodyColorDark` |
| `allow-gpt-bot` | Boolean; lets GPTBot crawl the space's published content. Denied by default | `allow-gpt-bot: true` | `AllowGptBot` |
| `access` | Empty or `authenticated`; a space floor added to the file's own requirements | `access: authenticated` | `Access` |
| `access-file-required` | Boolean; when `true`, a root file without an `access` section hides the space | `access-file-required: true` | `AccessFileRequired` |
| `role-scope` | Scope that selects matching scoped provider roles, as described in [role sources](#role-sources-and-explicit-space-scopes) | `role-scope: product-guide` | `RoleScope` |
| `search.enabled` | Includes the space in article search | `search: {enabled: true}` | `Search:Enabled` |
| `search.client-enabled` | Allows eligible public content to be searched in the browser | `search: {client-enabled: false}` | `Search:ClientEnabled` |
| `search.immutable-file-system` | Allows search without a watcher only for a snapshot that won't change before invalidation or restart. Use `FileSystem:WatchForChanges` for editable folders | `search: {immutable-file-system: true}` | `Search:ImmutableFileSystem` |
| `prerender.enabled` | Reads stored renderings when available | `prerender: {enabled: true}` | `Prerender:Enabled` |
| `prerender.write-back` | Stores missing or stale renderings after serving them. Requires prerendering and write access to storage | `prerender: {write-back: false}` | `Prerender:WriteBack` |
| `prerender.min-source-bytes` | Minimum source size for storing a rendering, a nonnegative 64-bit integer. Zero includes every article | `prerender: {min-source-bytes: 4096}` | `Prerender:MinSourceBytes` |

Omit a background to let the theme show through the repository card in that mode. To keep the palette fixed but allow light/dark switching, set `Site:Branding:ThemesSelectionEnabled` to `false` and leave `Site:Branding:ThemesSwitchEnabled` at `true`. The fixed background defaults to white in light mode and black in dark mode. The switch uses the configured default theme and the first theme of the opposite mode in the site's catalog.

The host combines configuration and the root file once, at startup:

- **Configuration wins.** A key present in a `Site:Spaces[]` entry is kept, even when its value is empty, and the file fills only the keys the entry omits. For example, an entry that configures `"RouteBase": "/docs"` stays at `/docs` whatever `route-base` says. A blank configured `Id` is filled from the file.
- **Search and prerender settings inherit individually.** The host checks the space's configuration first, then its root metadata, then the site default. With the file above, `"Prerender": {"MinSourceBytes": 0}` overrides `4096` without replacing `enabled` or `write-back`. Explicit `false` also wins. `immutable-file-system` defaults to `false` and has no site-wide setting. Search index size and cache budgets remain site-wide.
- **Access only tightens.** `access` fills a blank floor, `access-file-required: true` turns the requirement on, and `role-scope` fills a blank scope. The file can't lower a floor the deployment set, and the `space` section never grants a permission; use the `access` section for that.
- **No identifier, no space.** An entry that has no `Id` after the merge isn't mounted, and the host logs an error. This also happens when the root file is missing, invalid or unreadable after three attempts. An entry that configures its `Id` still mounts from configuration alone, with a warning when its root file is invalid or unreadable.
- **Content can't displace another space.** An identifier or route base supplied by the file that collides with another space skips this space with an error; the other space keeps its mount. Collisions created by configuration alone still stop the host, as before.
- **Changes need a restart.** The host reads the `space` section at startup. After you publish changes to this section, restart the host to apply them.

### Desktop collections and root metadata

The [desktop RBAC switch](../../../devops/client/README.md#choose-reader-access) isn't a metadata key. Sign-in is available either way. By default, `--desktop "D:\Team"` shows all valid local content regardless of identity. `--desktop --rbacenabled true "D:\Team"` applies the same policy first to a guest and then to the signed-in reader. Neither setting repairs invalid metadata or prevents reading local files outside the viewer.

Desktop recognizes `.spaces` and `.smartdocs-spaces` interchangeably. The YAML `version`, not the extension, selects the rules. A folder with one `default.spaces` or `default.smartdocs-spaces` opens that file instead. The spellings `defaut.spaces` and `defaut.smartdocs-spaces` also match, ignoring case. Inspect paths before opening unfamiliar collections: they can point outside the folder. Conflicting or invalid defaults stop the launch. An explicit file bypasses discovery. Rename the only default to `team.spaces` and reopen the folder to restore single-folder behavior.

**Direct folder without a default or version 1.** Both read `title`, `icon`, `icon-path`, `stylesheet-path`, `description`, `repository-url`, `default-theme`, `accent-color`, `accent-color-dark`, `header-color`, `body-color`, `body-color-dark`, `access`, `access-file-required`, and `role-scope` from `space`. The root wins for display settings. A direct folder opens as `local` at `/`, with `space.title` or the folder name as the shell title. A version 1 file owns the collection title, IDs, and routes. For example, this file mounts `guides` at `/guide`, even if the folder declares `/product`:

```yaml
version: 1
title: Project library
spaces:
  - {root: guides, id: guide, title: Guide}
```

**Version 2.** Only `root` is required per entry. The following collection mixes a folder-only selection, a partial override and a complete definition for a read-only folder without metadata. Write camelCase keys directly on entries, not under `space`. For example, `clientEnabled` corresponds to `client-enabled` in the table above.

```yaml
version: 2
spaces:
  - root: guides
  - root: notes
    title: Local changes
    search: {enabled: false}
  - root: 'vendor\manual'
    id: example.manual
    routeBase: /manual
    title: Equipment manual
    icon: "📘"
    iconPath: images/logo.svg
    stylesheetPath: styles/manual.css
    description: Installation and maintenance instructions.
    repositoryUrl: https://example.org/manual
    defaultTheme: cosmo
    accentColor: "#5384ed"
    accentColorDark: "#4b73d4"
    headerColor: "#2563eb"
    bodyColor: "#f0f4fd"
    bodyColorDark: "#161f31"
    allowGptBot: false
    access: ""
    accessFileRequired: false
    roleScope: manuals
    search: {enabled: true, clientEnabled: false, immutableFileSystem: false}
    prerender: {enabled: false, writeBack: false, minSourceBytes: 0}
```

- Each explicit setting wins over the corresponding root value, then desktop defaults apply. Omit duplicate display values to keep version 1's folder preference when converting a copy. Keep explicit IDs and routes for stable links. Retain the version 1 original for rollback.
- Resolve relative roots from the collection file and assets from the selected root. A missing ID defaults to a unique usable folder name or `space-<position>`. The default route is `/<id>`. With multiple roots, an inherited `/` becomes `/<id>` and an explicit `/` is invalid. Duplicate IDs, duplicate routes and overlapping folders stop the launch.
- The viewer resolves the top-level `access` policy in both views, but only filters by permissions with RBAC on. Version 2 combines `access` and `accessFileRequired` using the stricter values and rejects conflicting nonblank role scopes. A full entry can't override invalid or unreadable metadata. Nested folders can't set `space`.
- Desktop uses watched local folders only. It disables crawling, immutable snapshots, stored rendering and write-back. The example uses host search for the manual and excludes notes. Reopen the selection to change mounts or settings. Windows default-app choices affect double-click, not folder discovery. See the [desktop guide](https://github.com/diginsight/smartdocs/blob/main/devops/client/README.md) for launch options and limits.

## 🗂️ Repository classification

Before choosing content or storage, identify the repository that will receive each file or host message. Check its root `repository` mapping against current evidence for that identity. Repeat this check independently for a companion repository. The fields below are optional authoring policy. They don't determine host visibility, change runtime space access, or grant permission to write or publish.

| Field | Type | Meaning |
|---|---|---|
| `id` | Scalar | Repository identity used by authoring guidance |
| `visibility` | Scalar | An established, uncontested `private` declaration skips the sensitivity split. Confirm new, changed, stale, or disputed private claims with the owner, host, or an authoritative record. Use public-safe content for `public`, missing, invalid, unknown, conflicting, or unverified policy. That fallback doesn't prove the repository is public. |
| `internal_peer` | Mapping; omitted means no peer settings | Describes the path-parallel companion repository; null isn't a valid mapping |
| `deliberately_public` | Sequence of non-null scalars; omitted means no declared exceptions | Classification exceptions explicitly allowed in public text; null isn't a valid sequence |

The optional `internal_peer` mapping accepts the scalar or null fields below. Omitted fields supply no value; the authoring procedure, not the web host, interprets them.

| Field | Meaning |
|---|---|
| `id` | Identity of the companion repository |
| `path_env` | Name of an environment variable that can supply the peer path |
| `default_relative_path` | Fallback path resolved from the repository root |
| `mirror_strategy` | Companion placement convention, such as `path-parallel` |
| `suffix` | Suffix used for companion files, such as `.internal.md` |
| `on_missing` | Missing-peer policy; `fail-closed` stops authoring when the peer can't be resolved |
| `alias_registry` | Location or template for the role-to-resource alias registry |

The classification procedure resolves the configured environment variable first and then the relative path. Unknown mapping keys are invalid.

Only the canonical repository-root declaration is supported. There is no separate-carrier fallback. A nested directory cannot override classification. Preserve tool-specific authoring settings outside the SmartDocs metadata schema.

## 🔐 Space access policy

At a space's physical content root, `access` must be a mapping:

```yaml
schema: smartdocs-metadata/v1
label: Example documentation
access:
  permissions:
    Read: Read the documentation
    Write: Contributor capability
  requires: [Read]
  roles:
    Reader: [Read]
    Contributor: [Read, Write]
```

| Field | Type and default | Meaning |
|---|---|---|
| `permissions` | Mapping of names to scalar descriptions, or null; omitted/null/empty declares none | Declares names that requirements and role mappings may use; descriptions don't grant access |
| `requires` | Sequence of permission names, or null; omitted/null/empty requires none from this section | Every listed requirement must be satisfied |
| `roles` | Mapping of role values to permission-name sequences, or null; omitted/null/empty maps none | Grants from all of the signed-in reader's mapped roles are unioned within this space; a null or empty grant list grants nothing |

Permission and role names begin with an ASCII letter and contain only ASCII letters, digits, `.`, `_`, or `-`. Matching is case-insensitive. Case-only duplicate permission or role names are invalid. Requirements and grants must name declared permissions, except that `authenticated` may be required as a built-in; it can't be declared or granted by a role. Empty or null sequence entries are invalid.

The deployment's site default and space floor are additive to file requirements. They accept only an empty value or `authenticated`. A permission named `Write` doesn't create an editing API. Grants are scoped to one space, even when two spaces use the same permission name.

### Role sources and explicit space scopes

The role source doesn't change this policy format. With the default Entra ID path, roles are global. An opt-in provider can instead supply global roles and `(role, scope)` assignments. Each space's effective roles are its reader's global roles **plus** scoped roles matching the space's role scope, using trimmed, case-insensitive scope matching. The scope comes from `Site:Spaces[]:RoleScope` or, when configuration omits it, from `space.role-scope` in the root file. A space without either receives only global roles; its ID and route don't supply an implicit scope.

For example, a `Contributor` assignment scoped to `product-guide` participates only in spaces whose role scope is `product-guide`. It doesn't participate in a space scoped to `product-reference`. A global `Reader` participates in either space. Two spaces sharing one scope receive the same scoped roles but still compute grants independently from their own policies.

**SmartDocs remains the only role-to-permission authority.** Providers supply roles, not effective permissions; an external catalog or external mapping doesn't override this `access` section. A scoped role whose name this policy doesn't map grants nothing here. Removing all roles still leaves a signed-in reader with the built-in `authenticated` permission, so removal alone won't block a space requiring only `authenticated`. Require a declared, role-mapped permission such as `Read` when that distinction is intended.

See [provider configuration](01-configuration-settings.md#siteauthorizationroleprovider) for the trusted `plugins` directory, module selection, scope validation, and sign-in failure behavior. Provider roles are captured at fresh sign-in; metadata invalidation doesn't rewrite existing session cookies.

`access: {}` is a valid, explicit policy with no additional requirements. It satisfies `AccessFileRequired`. A missing `access` section doesn't satisfy that setting; `access: null` and a bare `access:` are invalid. Versioned access below a content root is rejected by staged-tree validation and doesn't protect a folder at runtime.

## 🧪 Validation and failure

| State | Runtime result |
|---|---|
| Policy missing and `AccessFileRequired: false` | Apply the site and space floors |
| Policy missing and `AccessFileRequired: true` | Hide the space |
| Invalid or unreadable canonical root metadata | Hide the space and log a diagnostic |
| Valid policy | Evaluate its requirements together with the configured floors |
| Unreadable source | Don't cache the failure as a successful absence; retry on a subsequent request |

Canonical and legacy metadata carriers are excluded from public raw and head delivery, including recognized filesystem aliases and branding paths. The internal provider still reads canonical files directly. These application guards don't make data private if it is independently published in a public repository or storage endpoint. Never put credentials in metadata.

The following configuration controls how the host selects and evaluates policies:

| Setting | Default | Effect |
|---|---|---|
| `Site:Spaces[]:AccessFileRequired` | `false` | Requires a valid logical access policy when `true`, not merely a navigation file |
| `Site:Authorization:DefaultRequirement` | Empty | Adds a site-wide floor; only empty or `authenticated` is accepted |
| `Site:Spaces[]:Access` | Empty | Adds a space-specific floor; only empty or `authenticated` is accepted |
| `Site:Spaces[]:RoleScope` | Null | Selects matching scoped roles in addition to global roles; doesn't itself grant a permission or require a role |
| `Diginsight:SmartCache:SmartDocs:Access` | `31.00:00:00` | Sets the root metadata read tolerance; invalidation is authoritative |

When configuration omits `AccessFileRequired`, `Access` or `RoleScope`, the root file's `space.access-file-required`, `space.access` and `space.role-scope` supply them at startup, as described in [space identity and presentation](#space-identity-and-presentation). For example, `space: {access-file-required: true}` makes a missing `access` section hide the space even when the entry is storage-only.

Run the same parser and publication checks from the repository root:

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -c Debug -- test-metadata
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -c Debug -- validate-tree src\docs
```

`validate-tree` rejects invalid canonical metadata, retired carriers, noncanonical names, and nested access/repository declarations. It also requires a root `access` section when the root file declares `space.access-file-required: true`. Add `--require-access` for spaces configured with `AccessFileRequired`. The tool references this checkout's application projects. It does not prove that remote content has been migrated. The publisher runs this validation before uploading and validates downloaded metadata before adopting existing Blob content.

## ⚡ Loading and caching

The host reads and parses a complete canonical file once into a shared snapshot per mounted scope. Navigation receives a safe projection; authorization evaluates the policy from the same snapshot. There is one parser and no compatibility mode. The document and snapshot retain the explicit schema identifier for future versioning; unsupported versions are rejected. The snapshot namespace is `metadata-v5`, so snapshots built by earlier parsers aren't reused. This includes invalid outcomes that rejected unknown top-level fields and could otherwise persist for the read tolerance, and snapshots without the space identity and access fields. A warm snapshot adds no physical read or YAML parse. Cold fills are coalesced on one host, not globally across hosts.

Content-root snapshots use `Diginsight:SmartCache:SmartDocs:Access`, even when no access section exists. Ordinary folder snapshots use the structural freshness setting. Both default to a 31-day read tolerance, with invalidation providing the authoritative change signal. These are read tolerances, not a promise that an existing sign-in cookie receives newly assigned roles.

Publish invalidation evicts affected content, navigation, and metadata branches. It also triggers role-filtered browser refreshes. The host doesn't watch content-store changes automatically, and a remote host can react only after it receives a companion event. After a relevant remote invalidation, a foreign-origin metadata snapshot is revalidated at the physical source to avoid accepting an older policy; this can reduce cross-host cache reuse.

For hub refresh filtering, a host computes a derived fingerprint of each visible space's navigable metadata tree. That cold walk uses cached listings where available; its local fingerprint is coalesced and retained no longer than the shorter access or structure freshness. Invalidation forces a new fingerprint, and unreadable outcomes aren't retained. A synthetic 67-folder harness run checks that 100 warm fingerprint requests add no listings, metadata reads, or parses; it isn't a production latency measurement.

## 🔄 Migration and rollback

Use the [legacy conversion appendix](../11.00-appendix/02-legacy-metadata-conversion.md) for all retired file shapes, literal-value pitfalls, policy/classification conversion, validation and rollback instructions.

Convert every participating source before deploying the strict host. Preserve effective policy and navigation, update authoring consumers, validate each physical content root, and publish with pruning to remove retired remote carriers. The former `Site:LegacyMetadataCompatibility` option has been removed; setting it cannot restore fallback behavior.

Rollback means restoring a matched host/content/configuration revision, not placing old carriers beside a strict host. Local migration and automated checks do not establish hosted authentication or live distributed-service acceptance.

### Moving space settings into metadata

Hosts that predate the `space` identity keys treat a root file containing them as invalid and hide the space. Roll the change out in this order:

1. Deploy the new host and publishing scripts while the environment still configures complete `Site:Spaces[]` entries. Configured values win, so nothing changes yet.
2. Add the `space` block to each space's root `metadata.yml` and republish every container. Run `validate-tree` on each root first.
3. Strip each `Site:Spaces[]` entry to `Source` plus its `Blob` or `FileSystem` settings, then restart the host.

For example, step 3 turns `{ "Id": "product-guide", "RouteBase": "/guides", "Title": "Product guide", "Source": "Blob", "Blob": { … } }` into `{ "Source": "Blob", "Blob": { … } }`, with `id`, `route-base` and `title` now in the container's root file. To roll back, restore the complete entries; configured values win again without a content change.

The publish workflow selects a storage-only entry by the `space.id` its container's root file declares. A container that doesn't declare one yet, such as on a first publication, is selected by its position in `Site:Spaces` instead, and the staged root file must declare the requested ID:

```powershell
gh workflow run 03.PublishDocsContent.yml -f space-id=product-guide -f space-index=0
```

## 💡 Conclusion

The canonical filename and mandatory versioned format provide one metadata acquisition path. Scope boundaries, forward-compatible navigation and presentation fields, strict policy validation and pre-publication conversion preserve the separation between navigation, classification and authorization.

## 📚 References

- **[Structural JSON Schema](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/metadata.schema.json)** 📘 [Repository source]. Defines versioned fields and structural shapes; the parser adds file, scope, and policy checks.
- **[Metadata parser](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs)** and **[metadata provider](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs)** 📘 [Repository source]. Define parsing, acquisition, freshness, and compatibility behavior.
- **[Access policy validator](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Authorization/AccessFile.cs)** 📘 [Repository source]. Defines permission, role, and reserved-name validation.
- **[Role selection](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Authorization/RoleSet.cs)** and **[space evaluation](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Authorization/SpaceVisibilityEvaluator.cs)** 📘 [Repository source]. Define global-plus-matching-scoped roles and policy-owned permission expansion.
- **[Classification procedure](https://github.com/diginsight/smartdocs/blob/main/.github/prompt-snippets/content-classification-and-split.md)** 📘 [Repository authority]. Defines repository declaration resolution and companion handling.

<!--
validations:
  structure: {status: "passed", last_run: "2026-11-17", notes: "Local links/anchors and scope-configuration cross-reference checked. Existing policy YAML examples unchanged; their production-validator result remains the November7 observation."}
  sources: {status: "reviewed", last_run: "2026-12-24", notes: "Checked forward-compatible fields, space identity, access, search and prerender settings against MetadataParser, metadata.schema.json, SpaceMetadataComposer, PrerenderPolicy, MetadataTreeChecks and 03.PublishDocsContent.yml; metadata-v5 namespace from ContentMetadataProvider; the metadata harness passed 455 assertions."}
  desktop: {status: "passed", last_run: "2026-12-27", notes: "DesktopCollectionChecks covered both versions and root policy. Visible Edge covered default and filtered visibility before and after synthetic sign-in, a protected folder, and missing registration. No installed Explorer or live identity checks."}
  rendering: {status: "passed", last_run: "2026-11-07", notes: "A rebuilt local host rendered the contract in a visible browser; the authentication overview link opened it."}
article_metadata:
  filename: "08-unified-metadata-contract.md"
  created: "2026-11-06"
  last_updated: "2026-12-27"
-->
