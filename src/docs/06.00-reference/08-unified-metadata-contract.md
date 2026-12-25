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

SmartDocs uses one canonical `metadata.yml` per directory. Navigation fields describe that directory; a content-root `access` section defines whole-space authorization; and a repository-root `repository` section guides documentation classification. These sections share a format, not a single scope or a common security meaning.

The [machine-readable schema](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/metadata.schema.json) describes the structural envelope. The host parser and policy validator also enforce the placement and semantic rules below. Use this hand-written reference for the current contract while evidence-backed pages are regenerated and verified; the older configuration and architecture descriptions still include parts of the previous implementation.

## 📚 Table of contents

- [🎯 Introduction](#-introduction)
- [📍 Placement and version](#-placement-and-version)
- [🧭 Navigation fields](#-navigation-fields)
- [🖥️ Desktop space presentation](#-desktop-space-presentation)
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
| Physical content root of a space | `access`, optional `space` presentation, and navigation; a repository mapping is syntactically permitted but doesn't change the repository-root authoring authority | Access applies to the whole space; `space` affects the local desktop viewer's display only |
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

Every metadata document must declare `schema: smartdocs-metadata/v1`. The supported version is exact; missing/unknown versions, unknown keys, duplicate mapping keys, and multiple aliases for the same navigation field are invalid. Keys use their documented lowercase spellings. All files must be UTF-8 and no more than 65,536 bytes. A file must contain one YAML mapping; even a trailing empty YAML document is invalid. Omit a file instead of supplying an empty or schema-less document.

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

## 🖥️ Desktop space presentation

The optional `space` mapping at a space's physical content root supplies display values when you open that folder with SmartDocs Desktop. For example:

```yaml
schema: smartdocs-metadata/v1
space:
  title: Project guides
  icon: "📚"
  description: Guides for the project.
  repository-url: https://github.com/example/project
```

Supported keys are `title`, `icon`, `icon-path`, `stylesheet-path`, `description`, `repository-url` (an HTTP(S) URL), and `default-theme`. The folder's values take precedence over the same display values in a `.smartdocs-spaces` manifest. For a single folder, `space.title` also becomes the desktop shell title; without it, the folder name is used. Desktop routes, IDs, and sources still come from the selected folder or manifest, not from metadata. The `space` section can't grant access: use the separate `access` section at the content root for permissions. Nested folders can't set `space`.

## 🗂️ Repository classification

The `repository` value is a mapping with these optional fields. Omitted scalar fields have no declared value. It is authoring metadata, not a grant or runtime space-visibility rule.

| Field | Type | Meaning |
|---|---|---|
| `id` | Scalar | Repository identity used by authoring guidance |
| `visibility` | Scalar | `private` skips the public/internal split; `public` applies it. Missing or unrecognized values are diagnosed and treated as public |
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

The role source doesn't change this policy format. With the default Entra ID path, roles are global. An opt-in provider can instead supply global roles and `(role, scope)` assignments. Each space's effective roles are its reader's global roles **plus** scoped roles matching `Site:Spaces[]:RoleScope`, using trimmed, case-insensitive scope matching. A space without `RoleScope` receives only global roles; its ID, route, and metadata don't supply an implicit scope.

For example, a `Contributor` assignment scoped to `product-guide` participates only in spaces configured with `RoleScope: product-guide`. It doesn't participate in a space scoped to `product-reference`. A global `Reader` participates in either space. Two spaces sharing one scope receive the same scoped roles but still compute grants independently from their own policies.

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

Run the same parser and publication checks from the repository root:

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -c Debug -- test-metadata
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -c Debug -- validate-tree src\docs
```

`validate-tree` rejects invalid canonical metadata, retired carriers, noncanonical names, and nested access/repository declarations. Add `--require-access` for spaces configured with `AccessFileRequired`. The tool references this checkout's application projects. It does not prove that remote content has been migrated. The publisher runs this validation before uploading and validates downloaded metadata before adopting existing Blob content.

## ⚡ Loading and caching

The host reads and parses a complete canonical file once into a shared snapshot per mounted scope. Navigation receives a safe projection; authorization evaluates the policy from the same snapshot. There is one parser and no compatibility mode. The document and snapshot retain the explicit schema identifier for future versioning; unsupported versions are rejected. The strict snapshot namespace is `metadata-v3`, so old lenient snapshots cannot bypass validation. A warm snapshot adds no physical read or YAML parse. Cold fills are coalesced on one host, not globally across hosts.

Content-root snapshots use `Diginsight:SmartCache:SmartDocs:Access`, even when no access section exists. Ordinary folder snapshots use the structural freshness setting. Both default to a 31-day read tolerance, with invalidation providing the authoritative change signal. These are read tolerances, not a promise that an existing sign-in cookie receives newly assigned roles.

Publish invalidation evicts affected content, navigation, and metadata branches. It also triggers role-filtered browser refreshes. The host doesn't watch content-store changes automatically, and a remote host can react only after it receives a companion event. After a relevant remote invalidation, a foreign-origin metadata snapshot is revalidated at the physical source to avoid accepting an older policy; this can reduce cross-host cache reuse.

For hub refresh filtering, a host computes a derived fingerprint of each visible space's navigable metadata tree. That cold walk uses cached listings where available; its local fingerprint is coalesced and retained no longer than the shorter access or structure freshness. Invalidation forces a new fingerprint, and unreadable outcomes aren't retained. A synthetic 67-folder harness run checks that 100 warm fingerprint requests add no listings, metadata reads, or parses; it isn't a production latency measurement.

## 🔄 Migration and rollback

Use the [legacy conversion appendix](../11.00-appendix/02-legacy-metadata-conversion.md) for all retired file shapes, literal-value pitfalls, policy/classification conversion, validation and rollback instructions.

Convert every participating source before deploying the strict host. Preserve effective policy and navigation, update authoring consumers, validate each physical content root, and publish with pruning to remove retired remote carriers. The former `Site:LegacyMetadataCompatibility` option has been removed; setting it cannot restore fallback behavior.

Rollback means restoring a matched host/content/configuration revision, not placing old carriers beside a strict host. Local migration and automated checks do not establish hosted authentication or live distributed-service acceptance.

## 💡 Conclusion

The canonical filename and mandatory versioned format provide one metadata acquisition path. Scope boundaries, strict validation and pre-publication conversion preserve the separation between navigation, classification and authorization.

## 📚 References

- **[Structural JSON Schema](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/metadata.schema.json)** 📘 [Repository source]. Defines versioned fields and structural shapes; the parser adds file, scope, and policy checks.
- **[Metadata parser](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs)** and **[metadata provider](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs)** 📘 [Repository source]. Define parsing, acquisition, freshness, and compatibility behavior.
- **[Access policy validator](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Authorization/AccessFile.cs)** 📘 [Repository source]. Defines permission, role, and reserved-name validation.
- **[Role selection](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Authorization/RoleSet.cs)** and **[space evaluation](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Authorization/SpaceVisibilityEvaluator.cs)** 📘 [Repository source]. Define global-plus-matching-scoped roles and policy-owned permission expansion.
- **[Classification procedure](https://github.com/diginsight/smartdocs/blob/main/.github/prompt-snippets/content-classification-and-split.md)** 📘 [Repository authority]. Defines repository declaration resolution and companion handling.

<!--
validations:
  structure: {status: "passed", last_run: "2026-11-17", notes: "Local links/anchors and scope-configuration cross-reference checked. Existing policy YAML examples unchanged; their production-validator result remains the November7 observation."}
  sources: {status: "reviewed", last_run: "2026-11-17", notes: "Added global-plus-matching-scoped role selection and SmartDocs policy authority from RoleSet.RolesIn and SpaceVisibilityEvaluator; reconciled later local provider validation without claiming hosted or distributed acceptance."}
  rendering: {status: "passed", last_run: "2026-11-07", notes: "A rebuilt local host rendered the contract in a visible browser; the authentication overview link opened it."}
article_metadata:
  filename: "08-unified-metadata-contract.md"
  created: "2026-11-06"
  last_updated: "2026-11-17"
-->
