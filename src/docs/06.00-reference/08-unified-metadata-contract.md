---
title: "Unified metadata contract"
author: "SmartDocs contributors"
date: "2026-11-06"
type: reference
categories: [reference, metadata, authentication]
description: "The supported SmartDocs metadata contract, access semantics, cache boundaries, and migration procedure."
source_sets:
  - domain-model
  - authn-authz-surface
  - settings-sources
  - composition-root
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.70-doc-reference-entry@1.3.0"
  evidence:
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Unified metadata contract

Read this page when you write or check a `metadata.yml`, or when the host rejects one. It defines every block the file can hold, with examples; [the shared library](../03.00-architecture/04-shared-library.md) explains how folder metadata becomes navigation, and [authentication and access](../03.00-architecture/08-authentication-and-access.md) how a policy is applied.

## 🎯 Introduction

SmartDocs uses one canonical `metadata.yml` per directory. <!-- ^[smartdocs-content/data-metadata-document] --> Navigation fields describe that directory; a content-root `space` section names, mounts and presents the space; a content-root `access` section defines whole-space authorization; and a repository-root `repository` section guides documentation classification. <!-- ^[smartdocs-web/data-metadata-root-blocks,smartdocs-content/data-key-repository] --> These sections share a format, not a single scope or a common security meaning.

The [machine-readable schema](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/metadata.schema.json) describes the structural envelope. The host parser and policy validator also enforce the placement and semantic rules below. <!-- ^[smartdocs-content/data-metadata-reference-schema] -->

## 📚 Table of contents

- [🎯 Introduction](#introduction)
- [📍 Placement and version](#placement-and-version)
- [🧭 Navigation fields](#navigation-fields)
- [🪪 Space identity and presentation](#space-identity-and-presentation) · [Desktop collections](#desktop-collections-and-root-metadata)
- [🗂️ Repository classification](#repository-classification)
- [🔐 Space access policy](#space-access-policy)
- [🧪 Validation and failure](#validation-and-failure)
- [⚡ Loading and caching](#loading-and-caching)
- [🔄 Migration and rollback](#migration-and-rollback)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 📍 Placement and version

Use the exact lowercase filename `metadata.yml`. <!-- ^[smartdocs-content/data-metadata-document] --> Omit the file when a directory needs no overrides. Every file declares `schema`; which other blocks it can hold depends on where it sits. <!-- ^[smartdocs-web/data-metadata-envelope,smartdocs-web/data-metadata-root-blocks] -->

```mermaid
flowchart TB
    File["<i class='bi bi-gear'></i> metadata.yml"] -->|"must declare"| Schema["<i class='bi bi-patch-check'></i> schema"]
    File -->|"may hold in any folder"| Nav["<i class='bi bi-folder2-open'></i> Navigation keys"]
    File -->|"may hold only at a content root"| Root["<i class='bi bi-gear'></i> Root blocks"]
    Root -->|"names and mounts"| Space["<i class='bi bi-folder2-open'></i> space"]
    Root -->|"restricts readers"| Access["<i class='bi bi-shield-lock'></i> access"]
    Root -->|"classifies for authoring"| Repo["<i class='bi bi-github'></i> repository"]
```

*The blocks a metadata file can hold: navigation keys anywhere, and `space`, `access` and `repository` only at a content root.* <!-- ^[smartdocs-web/data-metadata-root-blocks] -->

| Placement | Supported content | Authority |
|---|---|---|
| Repository root | `repository`, with optional navigation and access when this is also a content root <!-- ^[smartdocs-content/data-key-repository] --> | Authoring classification comes only from this root <!-- ^[smartdocs-web/code-78] --> |
| Physical content root of a space | `access`, optional `space` identity and presentation, and navigation; a repository mapping is syntactically permitted but doesn't change the repository-root authoring authority <!-- ^[smartdocs-web/data-metadata-root-blocks,smartdocs-web/code-78] --> | Access applies to the whole space. Hosted sites and version 2 desktop collections can inherit `space` settings. <!-- ^[smartdocs-content/security-restriction-granularity,smartdocs-web/code-space-compose-precedence,smartdocs-web/code-desktop-collections] --> |
| A folder below the content root | Navigation fields only <!-- ^[smartdocs-web/data-metadata-root-blocks] --> | Applies to this folder's presentation; no folder access inheritance <!-- ^[smartdocs-web/code-76] --> |

Repository and content roots can be different physical directories. <!-- ^[smartdocs-content/configuration-repository-metadata] --> Don't copy the repository declaration into a content subtree merely to combine filenames. If both roots coincide, their sections can share the same file.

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

When the repository and content roots differ, put `repository` only at the repository root and put the `access` mapping at the content root. A subfolder can have its own navigation-only `metadata.yml`; the parent file's navigation values aren't inherited. <!-- ^[smartdocs-web/code-76] -->

Every metadata document must declare `schema: smartdocs-metadata/v1`. <!-- ^[smartdocs-web/code-71] --> The supported version is exact; missing or unknown versions, duplicate mapping keys, and multiple aliases for the same navigation field are invalid. <!-- ^[smartdocs-web/code-72,smartdocs-web/code-73] --> Known keys use their documented lowercase spellings. <!-- ^[smartdocs-web/code-73] --> All files must be UTF-8 and no more than 65,536 bytes. A file must contain one YAML mapping; even a trailing empty YAML document is invalid. <!-- ^[smartdocs-web/code-72] --> Omit a file instead of supplying an empty or schema-less document.

### Forward-compatible fields

The parser ignores unknown top-level fields, including entire mappings and sequences, and unknown fields inside `space`. <!-- ^[smartdocs-web/data-metadata-validation,smartdocs-content/data-metadata-unknown-and-reserved] --> An ignored field doesn't reach navigation or authorization, so a file with newer fields is still read. <!-- ^[smartdocs-web/code-71,smartdocs-web/code-73] -->

Anything that can restrict access or change where a space is mounted stays closed. Unknown fields inside `access` and `repository` are invalid, and so are misplaced top-level policy names and incorrectly cased known keys. <!-- ^[smartdocs-web/data-metadata-validation] --> Inside `space`, the storage names `source`, `blob` and `file-system` belong to the deployment and are rejected. <!-- ^[smartdocs-content/data-space-composition] --> Misspelled security-relevant keys, such as `routeBase` or `role_scope`, make the file invalid instead of being ignored. <!-- ^[smartdocs-web/code-space-metadata-keys] -->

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
| `future-section: {enabled: true}` | Valid; the section is ignored <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> |
| `space: {title: Guides, future-field: x}` | Valid; `future-field` is ignored <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> |
| `Label: Guides` | Invalid; a known key must use its lowercase spelling <!-- ^[smartdocs-web/code-73] --> |
| `requires: [authenticated]` at the top level | Invalid; policy belongs under `access` <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> |
| `access: {unexpected: true}` | Invalid; the policy section is closed <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> |
| `repository: {unexpected: true}` | Invalid; the classification section is closed <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> |
| `space: {Source: Blob}` | Invalid; the content source belongs to the deployment <!-- ^[smartdocs-content/data-space-composition] --> |
| `space: {routeBase: /guides}` | Invalid; spell the key `route-base` <!-- ^[smartdocs-web/code-space-metadata-keys] --> |
| `future: {access: {requires: [authenticated]}}` | Valid, but the nested policy is ignored and doesn't satisfy `AccessFileRequired` <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved,smartdocs-web/code-81] --> |

A misspelled top-level name such as `lable` is ignored rather than rejected, so check the rendered navigation after editing metadata. <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] -->

Unversioned flat navigation and separate access or repository files are retired and aren't read through a fallback parser. <!-- ^[smartdocs-content/data-retired-metadata-forms] --> Recognition and conversion examples live in the [legacy conversion appendix](../11.00-appendix/02-legacy-metadata-conversion.md); article front matter is unaffected.

## 🧭 Navigation fields

Fields are local overrides; an omitted or null value uses the existing navigation defaults. <!-- ^[smartdocs-web/code-75] --> Text fields accept scalar values. <!-- ^[smartdocs-content/data-metadata-document] --> Numeric, Boolean, and date fields must have valid values. Don't supply more than one alias for a field. <!-- ^[smartdocs-web/code-73] -->

In the picture, the folder `troubleshooting` (1) has its own `metadata.yml` (2). So the menu shows it as **Solve problems**, with a tools icon, after the articles numbered `01` and `02` (3). <!-- ^[smartdocs-web/environment-menu-samples] -->

![A folder and its metadata file in an editor, above the menu entry they produce](./images/sl-folder-metadata.png)

*A folder's `metadata.yml` and the [menu](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor) entry it shapes (as of 30/12/2026).*

Numeric and Boolean strings may contain surrounding whitespace, though unpadded values are easier to read. <!-- ^[smartdocs-content/data-metadata-reference-schema] -->

| Field | Aliases | Type and effect | Example |
|---|---|---|---|
| `label` | `nav-label` | Scalar sidebar label <!-- ^[smartdocs-content/data-key-label] --> | `label: User Guides` <!-- ^[smartdocs-content/data-key-label] --> |
| `short` | `nav-short` | Scalar compact or top-bar label <!-- ^[smartdocs-content/data-key-short] --> | `short: Guides` <!-- ^[smartdocs-content/data-key-short] --> |
| `icon` | `nav-icon` | Scalar icon identifier <!-- ^[smartdocs-content/data-key-icon] --> | `icon: book` <!-- ^[smartdocs-content/data-key-icon] --> |
| `order` | `nav-order` | Finite number or numeric string; overrides name-derived ordering <!-- ^[smartdocs-content/data-key-order] --> | `order: 2` <!-- ^[smartdocs-content/data-key-order] --> |
| `hidden` | `nav-hidden` | Boolean or `true`/`false` string; default `false`, excludes the folder from navigation <!-- ^[smartdocs-content/data-key-hidden] --> | `hidden: true` <!-- ^[smartdocs-content/data-key-hidden] --> |
| `topbar-hidden` | `nav-topbar-hidden`, `hidden-topbar` | Boolean or `true`/`false` string; default `false`, hides only the top-bar entry <!-- ^[smartdocs-content/data-key-topbar-hidden] --> | `topbar-hidden: true` <!-- ^[smartdocs-content/data-key-topbar-hidden] --> |
| `topbar-align` | `nav-topbar-align` | `left` or `right`, case-insensitive; folders default to right <!-- ^[smartdocs-content/data-key-topbar-align] --> | `topbar-align: left` <!-- ^[smartdocs-content/data-key-topbar-align] --> |
| `article-count` | `nav-article-count`, `articles` | 32-bit integer or integer string; a seed superseded by computed counts <!-- ^[smartdocs-content/data-key-article-count] --> | `article-count: 12` <!-- ^[smartdocs-content/data-key-article-count] --> |
| `latest-article` | `nav-latest-article`, `updated` | Parseable date or date-time; a seed superseded by computed data <!-- ^[smartdocs-content/data-key-latest-article] --> | `latest-article: 2026-12-01` <!-- ^[smartdocs-content/data-key-latest-article] --> |

This complete navigation-only file is valid. <!-- ^[smartdocs-content/data-metadata-document] -->

```yaml
schema: smartdocs-metadata/v1
label: User Guides
short: Guides
icon: book
order: 2
hidden: false
topbar-hidden: false
topbar-align: left
article-count: 12
latest-article: 2026-12-01
```

The server projects only navigation values to folder responses and hub records. <!-- ^[smartdocs-web/code-90] --> Navigation visibility isn't an authorization policy: don't use `hidden` to protect content.

## 🪪 Space identity and presentation

The optional `space` mapping at the physical content root defines the space's identifier, mount, presentation, access floor, search and prerender settings. <!-- ^[smartdocs-web/data-metadata-root-blocks] --> The deployment only needs to specify where the content is stored. <!-- ^[smartdocs-web/data-metadata-space-bootstrap] --> For example, this configuration entry and root file together mount a searchable space at `/guides`:

```jsonc
// appsettings.<environment>.json: storage only
"Site": {
  "Spaces": [
    {
      "Source": "Blob",
      "Blob": {
        "AccountUri": "https://<account>.blob.core.windows.net",
        "ContainerName": "product-guide"
      }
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

| Key, example and filled setting | Value and effect |
|---|---|
| `id`<br>Example: `id: product-guide`<br>Fills: `Id` | Non-empty identifier without control characters. Required when configuration doesn't name the space; the publish workflow's `space-id` input can select the space by it <!-- ^[smartdocs-content/data-key-space-id,smartdocs-content/devops-destination-resolution] --> |
| `route-base`<br>Example: `route-base: /guides`<br>Fills: `RouteBase` | `/`, or one path segment that starts with a letter or digit. Omitted means `/` <!-- ^[smartdocs-content/data-key-space-route-base] --> |
| `title`<br>Example: `title: Product guide`<br>Fills: `Title` | Display name of the space; defaults to the space id <!-- ^[smartdocs-content/data-key-space-presentation] --> |
| `icon`<br>Example: `icon: "📘"`<br>Fills: `Icon` | Emoji or icon for the space <!-- ^[smartdocs-content/data-key-space-presentation] --> |
| `icon-path`<br>Example: `icon-path: images/logo.svg`<br>Fills: `IconPath` | Image inside the space's content, preferred over `icon` <!-- ^[smartdocs-content/data-key-space-presentation] --> |
| `stylesheet-path`<br>Example: `stylesheet-path: styles/space.css`<br>Fills: `StylesheetPath` | Stylesheet inside the space's content <!-- ^[smartdocs-content/data-key-space-presentation] --> |
| `accent-color`<br>Example: `accent-color: "#2563eb"`<br>Fills: `AccentColor` | Colour of links and selections, and of the title bar when `header-color` is absent <!-- ^[smartdocs-content/data-key-space-colours] --> |
| `accent-color-dark`<br>Example: `accent-color-dark: "#60a5fa"`<br>Fills: `AccentColorDark` | The accent in dark themes; it needs `accent-color`, which is used there when this key is absent <!-- ^[smartdocs-content/data-key-space-colours] --> |
| `header-color`<br>Example: `header-color: "#1d4ed8"`<br>Fills: `HeaderColor` | Colour of the title bar, behind white text <!-- ^[smartdocs-content/data-key-space-colours] --> |
| `body-color`<br>Example: `body-color: "#f1f5fe"`<br>Fills: `BodyColor` | Light background of the article, the side panes and the space's card on the list of spaces <!-- ^[smartdocs-content/data-key-space-colours] --> |
| `body-color-dark`<br>Example: `body-color-dark: "#161f31"`<br>Fills: `BodyColorDark` | The same background in dark themes; when absent, the theme keeps its own <!-- ^[smartdocs-content/data-key-space-colours] --> |
| `description`<br>Example: `description: Guides for the product.`<br>Fills: `Description` | Summary of the space <!-- ^[smartdocs-content/data-key-space-presentation] --> |
| `repository-url`<br>Example: `repository-url: https://github.com/example/product`<br>Fills: `RepositoryUrl` | Absolute HTTP or HTTPS address of the source repository <!-- ^[smartdocs-content/data-key-space-presentation] --> |
| `default-theme`<br>Example: `default-theme: cosmo`<br>Fills: `DefaultTheme` | Theme ID from the site's catalog; an ID the catalog doesn't contain is ignored with a warning <!-- ^[smartdocs-content/data-key-space-default-theme] --> |
| `allow-gpt-bot`<br>Example: `allow-gpt-bot: true`<br>Fills: `AllowGptBot` | Boolean, default `false`; the space's crawler policy for GPTBot <!-- ^[smartdocs-content/data-key-space-policy] --> |
| `access`<br>Example: `access: authenticated`<br>Fills: `Access` | Empty or `authenticated`; a space floor added to the file's own requirements <!-- ^[smartdocs-content/security-space-access-keys,smartdocs-content/security-restriction-granularity] --> |
| `access-file-required`<br>Example: `access-file-required: true`<br>Fills: `AccessFileRequired` | Boolean; when `true`, a root file without an `access` section hides the space <!-- ^[smartdocs-content/data-key-space-policy] --> |
| `role-scope`<br>Example: `role-scope: product-guide`<br>Fills: `RoleScope` | Scope that selects matching scoped provider roles, as described in [role sources](#role-sources-and-explicit-space-scopes) <!-- ^[smartdocs-content/data-key-space-policy] --> |
| `search.enabled`<br>Example: `search: {enabled: true}`<br>Fills: `Search:Enabled` | Includes the space in article search <!-- ^[smartdocs-content/data-key-space-search] --> |
| `search.client-enabled`<br>Example: `search: {client-enabled: false}`<br>Fills: `Search:ClientEnabled` | Allows eligible public content to be searched in the browser <!-- ^[smartdocs-web/data-search-browser-delivery] --> |
| `search.immutable-file-system`<br>Example: `search: {immutable-file-system: true}`<br>Fills: `Search:ImmutableFileSystem` | An operator's promise that an unwatched folder doesn't change. Use `FileSystem:WatchForChanges` for editable folders <!-- ^[smartdocs-content/data-key-space-search] --> |
| `prerender.enabled`<br>Example: `prerender: {enabled: true}`<br>Fills: `Prerender:Enabled` | Reads stored renderings when available <!-- ^[smartdocs-content/data-key-space-prerender] --> |
| `prerender.write-back`<br>Example: `prerender: {write-back: false}`<br>Fills: `Prerender:WriteBack` | Stores renderings the host produces <!-- ^[smartdocs-web/code-render-write-back] --> |
| `prerender.min-source-bytes`<br>Example: `prerender: {min-source-bytes: 4096}`<br>Fills: `Prerender:MinSourceBytes` | Minimum source size for storing a rendering, a nonnegative 64-bit integer; default 0 <!-- ^[smartdocs-content/data-key-space-prerender] --> |

**Put colours in quotes.** Write them as `#rgb` or `#rrggbb`. Without quotes, YAML reads the `#` as the start of a comment, so the file passes validation but the colour isn't applied. <!-- ^[smartdocs-content/data-key-space-colours] -->

This complete root file is valid and uses every `space` key. <!-- ^[smartdocs-content/data-metadata-reference-schema] -->

```yaml
schema: smartdocs-metadata/v1
space:
  id: product-guide
  route-base: /guides
  title: Product guide
  icon: "📘"
  icon-path: images/logo.svg
  stylesheet-path: styles/space.css
  accent-color: "#2563eb"
  accent-color-dark: "#60a5fa"
  header-color: "#1d4ed8"
  body-color: "#f1f5fe"
  body-color-dark: "#161f31"
  description: Guides for the product.
  repository-url: https://github.com/example/product
  default-theme: cosmo
  allow-gpt-bot: false
  access: authenticated
  access-file-required: false
  role-scope: product-guide
  search: {enabled: true, client-enabled: false, immutable-file-system: false}
  prerender: {enabled: true, write-back: false, min-source-bytes: 4096}
```

The host combines configuration and the root file once, at startup. In the picture, both files give a title: the configured one is used (1), and the crossed-out one isn't. The description is only in `metadata.yml`, so it comes from there (2). <!-- ^[smartdocs-web/environment-space-samples] -->

![Two files that set a space's properties, and the site showing a value from each](../02.00-getting-started/images/sl-space-properties.png)

*A space as the [host](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Sites/SpaceMetadataComposer.cs) composes it from both files (as of 30/12/2026).*

These rules decide which value is used:

- **Configuration wins.** The file fills the keys a `Site:Spaces[]` entry omits. A key that is present is kept, even when empty, except that a blank `Id`, `Access` or `RoleScope` is filled from the file. <!-- ^[smartdocs-content/data-space-composition] --> For example, an entry that configures `"RouteBase": "/docs"` stays at `/docs` whatever `route-base` says.
- **Search and prerender settings inherit individually.** An unset value falls back to the site setting, except `immutable-file-system`, which defaults to `false`. <!-- ^[smartdocs-content/data-key-space-search,smartdocs-content/data-key-space-prerender] --> With the file above, `"Prerender": {"MinSourceBytes": 0}` in the entry overrides `4096` without replacing `enabled` or `write-back`. <!-- ^[smartdocs-web/code-space-compose-precedence] -->
- **Access only tightens.** Access requirements combine toward the stricter value. <!-- ^[smartdocs-content/data-space-composition] --> The `space` section never grants a permission; use the `access` section for that. <!-- ^[smartdocs-content/security-restriction-granularity] -->
- **No identifier, no space.** A space left without an `Id` after the merge isn't mounted. The root file is read with three attempts, and an entry whose file is invalid or unreadable mounts from configuration alone when it names its `Id`. <!-- ^[smartdocs-web/code-space-compose-failures] -->
- **Content can't displace another space.** A space whose metadata-supplied identifier or route base collides with another space is skipped. <!-- ^[smartdocs-web/code-space-compose-failures] --> Collisions created by configuration alone fail validation. <!-- ^[smartdocs-web/code-space-registry-validation] -->
- **Changes need a restart.** The host reads the `space` section once, at startup. <!-- ^[smartdocs-content/data-space-composition] --> After you publish changes to this section, restart the host to apply them.

### Desktop collections and root metadata

The [desktop role-based access control (RBAC) switch](https://github.com/diginsight/smartdocs/blob/main/devops/client/README.md#choose-reader-access) isn't a metadata key. By default, `--desktop "D:\Team"` shows all files in the folder. `--desktop --rbacenabled true "D:\Team"` applies the policy first to a guest and then to the signed-in reader. <!-- ^[smartdocs-web/code-desktop-launch-switches,smartdocs-web/code-desktop-reader-access] --> Either way it is a preview: anyone who can read the files can open them by other means. <!-- ^[smartdocs-web/security-desktop-sign-in] -->

Desktop recognizes `.spaces` and `.smartdocs-spaces` interchangeably, and the file's `version` selects the rules. A folder with one `default.spaces` or `default.smartdocs-spaces` opens that file instead; the spellings `defaut.spaces` and `defaut.smartdocs-spaces` also match. <!-- ^[desktop-installer/configuration-collection-settings,smartdocs-web/code-desktop-target-folder] --> Inspect paths before opening unfamiliar collections: they can point outside the folder. Several defaults stop the launch. <!-- ^[smartdocs-web/code-desktop-target-folder] --> Rename the only default to `team.spaces` and reopen the folder to restore single-folder behavior.

**Direct folder without a default, or version 1.** A direct folder opens as one space mounted at the root and named after the folder. <!-- ^[smartdocs-web/code-desktop-target-folder] --> A version 1 file states its own titles, IDs, and roots. <!-- ^[smartdocs-web/code-desktop-collections] --> In both, a `space` title and presentation in the folder's root file replace the folder's or file's naming; IDs and routes stay. <!-- ^[smartdocs-web/code-desktop-collections] --> For example, this file mounts `guides` at `/guide`, even if the folder declares `/product`:

```yaml
version: 1
title: Project library
spaces:
  - {root: guides, id: guide, title: Guide}
```

**Version 2.** Only `root` is required per entry. <!-- ^[smartdocs-web/code-desktop-collections] --> The following collection mixes a folder-only selection, a partial override and a complete definition for a read-only folder without metadata. Write camelCase keys directly on entries, not under `space`. For example, `clientEnabled` corresponds to `client-enabled` in the table above.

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
    accentColor: "#2563eb"
    accentColorDark: "#60a5fa"
    headerColor: "#1d4ed8"
    bodyColor: "#f1f5fe"
    bodyColorDark: "#161f31"
    description: Installation and maintenance instructions.
    repositoryUrl: https://example.org/manual
    defaultTheme: cosmo
    allowGptBot: false
    access: ""
    accessFileRequired: false
    roleScope: manuals
    search: {enabled: true, clientEnabled: false, immutableFileSystem: false}
    prerender: {enabled: false, writeBack: false, minSourceBytes: 0}
```

- Each explicit entry setting wins over the folder's root value, with two exceptions: access requirements only tighten, and a `roleScope` that differs from the folder's stops the launch. <!-- ^[desktop-installer/configuration-collection-settings] --> Keep explicit IDs and routes for stable links, and retain the version 1 original for rollback.
- Relative roots resolve from the collection file, missing IDs and routes are derived, and duplicate or overlapping roots are rejected. <!-- ^[smartdocs-web/code-desktop-collections] -->
- The viewer only filters by permissions with RBAC on. <!-- ^[smartdocs-web/code-desktop-reader-access] --> Folders below a content root can't set `space`. <!-- ^[smartdocs-web/data-metadata-root-blocks] -->
- Desktop uses watched local folders and disables immutable snapshots, prerendering and GPTBot access. <!-- ^[smartdocs-web/code-desktop-host-configuration] --> The example uses host search for the manual and excludes notes. See the [desktop guide](https://github.com/diginsight/smartdocs/blob/main/devops/client/README.md) for launch options and limits.

## 🗂️ Repository classification

Before choosing content or storage, identify the repository that will receive each file or host message, and read policy from that repository root's `metadata.yml`. <!-- ^[smartdocs-web/code-78] --> The fields below are optional authoring classification. They never grant runtime access. <!-- ^[smartdocs-content/data-key-repository] -->

| Field | Type | Meaning | Example |
|---|---|---|---|
| `id` | Scalar <!-- ^[smartdocs-content/data-key-repository] --> | Repository identity used by authoring guidance | `id: example/docs` |
| `visibility` | Scalar <!-- ^[smartdocs-content/data-key-repository] --> | Declared visibility. Absent, invalid, conflicting or unverified policy is treated as public-safe. <!-- ^[smartdocs-web/code-78] --> | `visibility: public` <!-- ^[smartdocs-content/data-key-repository] --> |
| `internal_peer` | Mapping <!-- ^[smartdocs-content/data-key-repository] --> | Describes the companion repository | `internal_peer: {id: example/docs-internal}` |
| `deliberately_public` | List of strings <!-- ^[smartdocs-content/data-key-repository] --> | Values explicitly allowed in public text | `deliberately_public: [example-site]` |

The optional `internal_peer` mapping accepts only the fields below; the authoring procedure, not the web host, interprets them. <!-- ^[smartdocs-web/code-77,smartdocs-content/data-key-repository] -->

| Field | Meaning | Example |
|---|---|---|
| `id` | Identity of the companion repository | `id: example/docs-internal` |
| `path_env` | Name of an environment variable that can supply the peer path | `path_env: EXAMPLE_PEER_PATH` |
| `default_relative_path` | Fallback path resolved from the repository root | `default_relative_path: ../docs-internal` |
| `mirror_strategy` | Companion placement convention | `mirror_strategy: path-parallel` |
| `suffix` | Suffix used for companion files | `suffix: .internal.md` |
| `on_missing` | Missing-peer policy | `on_missing: fail-closed` |
| `alias_registry` | Location or template for the alias registry | `alias_registry: aliases.yml` |

This complete repository-root file is valid. <!-- ^[smartdocs-web/code-77,smartdocs-content/data-metadata-reference-schema] -->

```yaml
schema: smartdocs-metadata/v1
repository:
  id: example/docs
  visibility: public
  internal_peer:
    id: example/docs-internal
    path_env: EXAMPLE_PEER_PATH
    default_relative_path: ../docs-internal
    mirror_strategy: path-parallel
    suffix: .internal.md
    on_missing: fail-closed
    alias_registry: aliases.yml
  deliberately_public: [example-site]
```

Unknown mapping keys are invalid. <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> A separate repository metadata file isn't read. <!-- ^[smartdocs-content/data-retired-metadata-forms] --> Preserve tool-specific authoring settings outside the SmartDocs metadata schema.

## 🔐 Space access policy

The `access` section at a space's content root says who may read that space. <!-- ^[smartdocs-content/security-access-carrier] --> In the picture, the space **Release notes** only asks its readers to sign in (1). This reader hasn't (2), so only the other two spaces are shown (3). <!-- ^[smartdocs-web/environment-access-sample] -->

![An access section that requires sign-in, beside the two spaces a signed-out reader sees](./images/sl-access-policy.png)

*An access policy and its effect in the [desktop viewer](../03.00-architecture/09-desktop-viewer.md#previewing-reader-access) (as of 30/12/2026).*

At a space's physical content root, `access` must be a mapping with these optional fields. <!-- ^[smartdocs-content/data-key-access] -->

| Field | Type and default | Meaning | Example |
|---|---|---|---|
| `permissions` | Mapping of names to scalar descriptions, or null; omitted, null or empty declares none <!-- ^[smartdocs-web/code-79] --> | Declares names that requirements and role mappings may use; descriptions don't grant access <!-- ^[smartdocs-web/security-48] --> | `permissions: {Read: Read the documentation}` |
| `requires` | Sequence of permission names, or null; omitted, null or empty requires none from this section <!-- ^[smartdocs-web/code-79] --> | Every listed requirement must be satisfied <!-- ^[smartdocs-content/security-access-requires] --> | `requires: [Read]` <!-- ^[smartdocs-content/data-key-access-requires] --> |
| `roles` | Mapping of role values to permission-name sequences, or null; omitted, null or empty maps none <!-- ^[smartdocs-web/code-79] --> | Grants from all of the signed-in reader's mapped roles are combined within this space <!-- ^[smartdocs-web/security-24] --> | `roles: {Reader: [Read]}` <!-- ^[smartdocs-content/data-key-access-roles] --> |

This complete file is valid. <!-- ^[smartdocs-content/security-access-example] -->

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

Permission and role names begin with an ASCII letter and contain only ASCII letters, digits, `.`, `_`, or `-`. <!-- ^[smartdocs-content/security-access-names] --> Matching is case-insensitive. Case-only duplicate names are invalid. Requirements and grants must name declared permissions, except that `authenticated` may be required as a built-in; it can't be declared or granted by a role. <!-- ^[smartdocs-web/code-80] --> For example, `requires: [Raed]` is invalid when only `Read` is declared. <!-- ^[smartdocs-web/code-80] -->

The deployment's site default and space floor are additive to file requirements. <!-- ^[smartdocs-content/security-restriction-granularity] --> They accept only an empty value or `authenticated`. <!-- ^[smartdocs-authorization/security-space-policy-settings] --> Grants are scoped to one space, even when two spaces use the same permission name. <!-- ^[smartdocs-web/security-24] -->

### Role sources and explicit space scopes

The role source doesn't change this policy format. Without a configured provider, the host reads role values from the signed-in reader's claims; an opt-in provider replaces them with its own result. <!-- ^[smartdocs-authorization/security-role-source-selection] --> A provider can supply global roles and `(role, scope)` assignments. <!-- ^[smartdocs-authorization/security-role-provider-contract] --> Each space's effective roles are the global roles **plus** scoped roles matching the space's role scope, without regard to case. <!-- ^[smartdocs-authorization/security-role-scope-filtering] --> The scope comes from `Site:Spaces[]:RoleScope` or, when configuration leaves it unset, from `space.role-scope` in the root file. <!-- ^[smartdocs-authorization/security-space-policy-settings] -->

For example, a `Contributor` assignment scoped to `product-guide` participates only in spaces whose role scope is `product-guide`. It doesn't participate in a space scoped to `product-reference`. A global `Reader` participates in either space. <!-- ^[smartdocs-authorization/security-role-scope-filtering] -->

**SmartDocs remains the only role-to-permission authority.** Providers supply roles, not effective permissions, and a role that this policy doesn't map grants nothing here. <!-- ^[smartdocs-authorization/security-role-provider-contract,smartdocs-authorization/security-role-provider-authority] --> A signed-in reader holds `authenticated` even without any mapped role. <!-- ^[smartdocs-web/security-24] --> Require a declared, role-mapped permission such as `Read` when a space needs more than sign-in.

See [provider configuration](01-configuration-settings.md#siteauthorizationroleprovider) for the provider settings. Role claims are held in the session cookie for a fixed lifetime. <!-- ^[smartdocs-web/data-reader-session-state] -->

`access: {}` is a valid, explicit policy with no additional requirements. It satisfies `AccessFileRequired`. A missing `access` section doesn't satisfy that setting; `access: null` and a bare `access:` are invalid. <!-- ^[smartdocs-web/security-48] --> An `access` section below a content root is rejected and doesn't protect a folder. <!-- ^[smartdocs-authorization/security-access-file-location,smartdocs-content/security-restriction-granularity] -->

## 🧪 Validation and failure

| State | Runtime result | Example |
|---|---|---|
| Policy missing and `AccessFileRequired: false` | Apply the site and space floors <!-- ^[smartdocs-web/security-25] --> | a root file with only `label` |
| Policy missing and `AccessFileRequired: true` | Hide the space <!-- ^[smartdocs-web/security-25] --> | the same file with the setting on |
| Invalid or unreadable canonical root metadata | Hide the space and log the change <!-- ^[smartdocs-web/security-25,smartdocs-authorization/security-access-logging] --> | `access: null` <!-- ^[smartdocs-web/security-48] --> |
| Valid policy | Evaluate its requirements together with the configured floors <!-- ^[smartdocs-web/security-24] --> | the complete file above |
| Unreadable source | Don't cache the failure; retry on a later request <!-- ^[smartdocs-web/code-84] --> | a file that can't be opened |

Metadata files are excluded from public raw and head delivery, including recognized filesystem aliases and branding paths. <!-- ^[smartdocs-web/code-56,smartdocs-web/code-91] --> These application guards don't make data private if it is independently published in a public repository or storage endpoint. <!-- ^[smartdocs-web/security-29] --> Never put credentials in metadata.

The following configuration controls how the host selects and evaluates policies:

| Setting | Default | Effect | Example |
|---|---|---|---|
| `Site:Spaces[]:AccessFileRequired` | `false` <!-- ^[smartdocs-web/code-81] --> | Requires a valid logical access policy when `true`, not merely a navigation file <!-- ^[smartdocs-web/code-81] --> | `true` |
| `Site:Authorization:DefaultRequirement` | Empty <!-- ^[smartdocs-authorization/security-space-policy-settings] --> | Adds a site-wide floor; only empty or `authenticated` is accepted <!-- ^[smartdocs-authorization/security-space-policy-settings] --> | `authenticated` |
| `Site:Spaces[]:Access` | Empty <!-- ^[smartdocs-authorization/security-space-policy-settings] --> | Adds a space-specific floor; only empty or `authenticated` is accepted <!-- ^[smartdocs-authorization/security-space-policy-settings] --> | `authenticated` |
| `Site:Spaces[]:RoleScope` | Unset <!-- ^[smartdocs-content/data-key-space-policy] --> | Selects matching scoped roles in addition to global roles <!-- ^[smartdocs-authorization/security-role-scope-filtering] --> | `product-guide` |
| `Diginsight:SmartCache:SmartDocs:Access` | `31.00:00:00` <!-- ^[smartdocs-authorization/security-policy-freshness] --> | Sets the root metadata read tolerance; invalidation is authoritative <!-- ^[smartdocs-authorization/security-policy-freshness] --> | `01:00:00` |

When configuration leaves `AccessFileRequired`, `Access` or `RoleScope` unset, the root file's `space.access-file-required`, `space.access` and `space.role-scope` supply them at startup, as described in [space identity and presentation](#space-identity-and-presentation). <!-- ^[smartdocs-web/code-space-compose-precedence] --> For example, `space: {access-file-required: true}` makes a missing `access` section hide the space even when the entry is storage-only. <!-- ^[smartdocs-content/data-key-space-policy] -->

Run the same parser and publication checks from the repository root:

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -c Debug -- test-metadata
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -c Debug -- `
  validate-tree src\docs
```

`validate-tree` rejects invalid metadata files, including nested `access` or `repository` blocks, and retired or wrongly cased filenames. It also requires a root `access` section when the root file declares `space.access-file-required: true`. Add `--require-access` for spaces configured with `AccessFileRequired`. <!-- ^[metadata-checks/code-command-validate] --> It checks the tree you give it, not content already published. The publish workflow runs this validation before uploading. <!-- ^[smartdocs-content/devops-metadata-gate] -->

## ⚡ Loading and caching

The host keeps a shared snapshot of each metadata file. Navigation receives its navigation projection, and authorization evaluates the policy from the same snapshot. <!-- ^[smartdocs-web/code-48,smartdocs-web/security-49] --> The snapshot namespace is `metadata-v5`, and racing cold reads are coalesced. <!-- ^[smartdocs-web/code-83] --> Unsupported schema versions are rejected. <!-- ^[smartdocs-web/code-72] -->

Content-root snapshots use the access freshness setting, `Diginsight:SmartCache:SmartDocs:Access`, and ordinary folder snapshots use the structural freshness setting. Both default to a 31-day read tolerance. <!-- ^[smartdocs-web/code-83] --> A read tolerance isn't a promise that an existing sign-in receives newly assigned roles.

Publish invalidation evicts affected branches and sends changes to open browsers by role. <!-- ^[smartdocs-web/code-nav-change-publication,smartdocs-web/code-92] --> The host learns of content changes from the publication marker, the invalidation endpoint or a local file watcher. <!-- ^[smartdocs-web/data-content-ingress] --> Invalidation can also make a metadata fill retry when a local or foreign snapshot is no longer suitable. <!-- ^[smartdocs-web/code-89] -->

To decide which browsers need a refresh, a host compares a fingerprint of each space's folder metadata with what each role group last saw. <!-- ^[smartdocs-web/code-nav-metadata-reconciliation] -->

## 🔄 Migration and rollback

Use the [legacy conversion appendix](../11.00-appendix/02-legacy-metadata-conversion.md) for all retired file shapes, literal-value pitfalls, policy/classification conversion, validation and rollback instructions.

Convert every participating source before deploying a host that reads only `metadata.yml`, because retired files aren't read or converted. <!-- ^[smartdocs-content/data-retired-metadata-forms] --> Preserve effective policy and navigation, update authoring consumers, validate each physical content root, and publish so that retired remote files are removed.

Rollback means restoring a matched host, content and configuration revision, not placing old files beside the current host.

### Moving space settings into metadata

Roll the change out in this order, so that no host has to read settings it doesn't support:

1. Deploy the new host and publishing scripts while the environment still configures complete `Site:Spaces[]` entries. Configured values win, so nothing changes yet.
2. Add the `space` block to each space's root `metadata.yml` and republish every container. Run `validate-tree` on each root first.
3. Strip each `Site:Spaces[]` entry to `Source` plus its `Blob` or `FileSystem` settings, then restart the host.

For example, step 3 turns `{ "Id": "product-guide", "RouteBase": "/guides", "Title": "Product guide", "Source": "Blob", "Blob": { … } }` into `{ "Source": "Blob", "Blob": { … } }`, with `id`, `route-base` and `title` now in the container's root file. To roll back, restore the complete entries; configured values win again without a content change. <!-- ^[smartdocs-content/data-space-composition] -->

The publish workflow selects a storage-only entry by the `space.id` its container's root file declares. <!-- ^[smartdocs-content/devops-destination-resolution] --> A first publication into a container that doesn't declare one yet needs `space-index`, the entry's position in `Site:Spaces`: <!-- ^[smartdocs-content/devops-operator-run] -->

```powershell
gh workflow run 03.PublishDocsContent.yml -f space-id=product-guide -f space-index=0
```

## 💡 Conclusion

The canonical filename and mandatory versioned format provide one metadata acquisition path. Scope boundaries, forward-compatible navigation and presentation fields, strict policy validation and pre-publication conversion preserve the separation between navigation, classification and authorization. <!-- ^[smartdocs-web/data-metadata-validation,smartdocs-web/data-metadata-root-blocks] -->

## 📚 References

- **[Structural JSON Schema](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/metadata.schema.json)** 📘 [Repository source]. Defines versioned fields and structural shapes; the parser adds file, scope, and policy checks.
- **[Metadata parser](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs)** and **[metadata provider](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs)** 📘 [Repository source]. Define parsing, acquisition, and freshness behavior.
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
