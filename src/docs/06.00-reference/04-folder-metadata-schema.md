---
title: "Folder metadata schema"
author: "Dario Airoldi"
date: "2026-08-18"
description: "The navigation fields in a directory's unified metadata.yml."
source_sets:
  - domain-model
  - authn-authz-surface
  - test-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.70-doc-reference-entry@1.3.0"
  evidence:
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Folder metadata schema

Read this page when you want to rename, reorder, hide or restyle a folder in the menu. It lists every navigation key you can put in the folder's `metadata.yml`, with an example of each. [The shared library](../03.00-architecture/04-shared-library.md) explains how folder metadata becomes the navigation tree.

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [📋 Members](#members)
- [🔑 Keys and constraints](#keys-and-constraints)
- [⚠️ Usage constraints](#usage-constraints)
- [🔗 Used by](#used-by)
- [🔗 Related](#related)

## 🎯 Purpose

A directory's `metadata.yml` supplies local navigation overrides. The host reads it through the shared metadata provider; a content root can also contain a space policy, but navigation fields don't grant access. <!-- ^[smartdocs-web/code-26,smartdocs-web/code-76,smartdocs-web/security-49] -->

In the picture, the folder `troubleshooting` (1) has its own `metadata.yml` (2). So the menu shows it as **Solve problems**, with a tools icon, after the articles numbered `01` and `02` (3). <!-- ^[smartdocs-web/environment-menu-samples] -->

![A folder and its metadata file in an editor, above the menu entry they produce](./images/sl-folder-metadata.png)
<!-- capture: slot=sl-folder-metadata; asset=images/sl-folder-metadata.png; date=2026-12-30 -->

*A folder's `metadata.yml` and the [menu](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor) entry it shapes (as of 30/12/2026).*

- **Kind**: navigation fields in the unified file schema.
- **Component**: `smartdocs-web` and `smartdocs-web-shared`.
- **Declared in**: `Metadata/MetadataParser.cs`, `Metadata/metadata.schema.json` and `Navigation/FolderMeta.cs`. <!-- ^[smartdocs-web/code-71,smartdocs-web-shared/code-25] -->

## 📋 Members

Every navigation field is optional. An omitted field leaves the navigation default in place. <!-- ^[smartdocs-web/code-75] -->

| Key | Aliases | Value and default | Effect | Example |
|---|---|---|---|---|
| `label` | `nav-label` | Text. A section defaults to the title-cased folder name, a folder collapsed to one article to the article title. <!-- ^[smartdocs-content/data-key-label] --> | Menu label. <!-- ^[smartdocs-content/data-key-label] --> | `label: User Guides` <!-- ^[smartdocs-content/data-key-label] --> |
| `short` | `nav-short` | Text; none by default. <!-- ^[smartdocs-content/data-key-short] --> | Compact label a section carries for the top bar. <!-- ^[smartdocs-content/data-key-short] --> | `short: Guides` <!-- ^[smartdocs-content/data-key-short] --> |
| `icon` | `nav-icon` | Bootstrap icon name. By default a keyword in the folder name picks one, else `folder2` for sections and none for a collapsed folder. <!-- ^[smartdocs-content/data-key-icon] --> | Menu icon. <!-- ^[smartdocs-content/data-key-icon] --> | `icon: book` <!-- ^[smartdocs-content/data-key-icon] --> |
| `order` | `nav-order` | Finite number; by default the folder name decides. <!-- ^[smartdocs-content/data-key-order] --> | Places the folder among numeric-prefixed names at that weight. <!-- ^[smartdocs-content/data-key-order] --> | `order: 2` <!-- ^[smartdocs-content/data-key-order] --> |
| `hidden` | `nav-hidden` | `true` or `false`; default `false`. <!-- ^[smartdocs-content/data-key-hidden] --> | Removes the folder and its articles from navigation and search. <!-- ^[smartdocs-content/data-key-hidden] --> | `hidden: true` <!-- ^[smartdocs-content/data-key-hidden] --> |
| `topbar-hidden` | `nav-topbar-hidden`, `hidden-topbar` | `true` or `false`; default `false`. <!-- ^[smartdocs-content/data-key-topbar-hidden] --> | Keeps a section out of the top bar; the sidebar still shows it. <!-- ^[smartdocs-content/data-key-topbar-hidden] --> | `topbar-hidden: true` <!-- ^[smartdocs-content/data-key-topbar-hidden] --> |
| `topbar-align` | `nav-topbar-align` | `left` or `right`, in any case; folders default to right. <!-- ^[smartdocs-content/data-key-topbar-align] --> | Chooses the top-bar side. <!-- ^[smartdocs-content/data-key-topbar-align] --> | `topbar-align: left` <!-- ^[smartdocs-content/data-key-topbar-align] --> |
| `article-count` | `nav-article-count`, `articles` | 32-bit integer; unknown by default. <!-- ^[smartdocs-content/data-key-article-count] --> | A count shown as partial until the host computes its own. <!-- ^[smartdocs-content/data-key-article-count] --> | `article-count: 12` <!-- ^[smartdocs-content/data-key-article-count] --> |
| `latest-article` | `nav-latest-article`, `updated` | Date or date-time, Coordinated Universal Time (UTC) assumed; unknown by default. <!-- ^[smartdocs-content/data-key-latest-article] --> | Newest-article time, used only with an `article-count` value when no computed metrics exist. <!-- ^[smartdocs-content/data-key-latest-article] --> | `latest-article: 2026-12-01` <!-- ^[smartdocs-content/data-key-latest-article] --> |

This complete file is valid and uses every key once. <!-- ^[smartdocs-content/data-metadata-document,smartdocs-content/data-metadata-reference-schema] -->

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

## 🔑 Keys and constraints

Each rule below makes the file invalid when broken, except the tolerance for unknown keys.

| Rule | Example |
|---|---|
| The file is named exactly `metadata.yml`. <!-- ^[smartdocs-content/data-metadata-document] --> | `Metadata.yml` is reported as invalid. <!-- ^[smartdocs-content/data-retired-metadata-forms] --> |
| It is UTF-8 text of at most 65,536 bytes holding one YAML mapping. <!-- ^[smartdocs-web/code-72] --> | A second `---` document makes it invalid. <!-- ^[smartdocs-web/code-72] --> |
| It declares the supported schema. <!-- ^[smartdocs-web/code-72] --> | `schema: smartdocs-metadata/v1` <!-- ^[smartdocs-web/code-71] --> |
| Known keys are lowercase. <!-- ^[smartdocs-web/code-73] --> | `Label: Guides` is rejected. <!-- ^[smartdocs-web/code-73] --> |
| One setting uses one spelling, and no key repeats. <!-- ^[smartdocs-web/code-73] --> | `label` together with `nav-label` is rejected. <!-- ^[smartdocs-web/code-73] --> |
| A value has the type of its key. <!-- ^[smartdocs-web/code-73] --> | `order: first` is rejected. <!-- ^[smartdocs-web/code-73] --> |
| `permissions`, `requires`, `roles`, `id`, `visibility`, `internal_peer` and `deliberately_public` can't sit at the top level. <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> | A top-level `requires` is rejected. <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> |
| `access`, `space` and `repository` belong only in a content root's file. <!-- ^[smartdocs-web/data-metadata-root-blocks] --> | `access` in a subfolder file voids the whole file, including `hidden` and `label`. <!-- ^[smartdocs-web/data-metadata-root-blocks,smartdocs-content/data-metadata-failure-effect] --> |
| Unknown top-level keys are ignored. <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> | A misspelled `lable` has no effect. <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> |

An invalid folder file gives no overrides, so the folder shows with its defaults even if the file asked for `hidden`. <!-- ^[smartdocs-content/data-metadata-failure-effect] --> See the [unified contract](08-unified-metadata-contract.md#placement-and-version) for more placement examples.

Unversioned flat files aren't read or converted. <!-- ^[smartdocs-content/data-retired-metadata-forms] --> Every document requires the versioned schema. <!-- ^[smartdocs-web/code-72] --> See the [conversion appendix](../11.00-appendix/02-legacy-metadata-conversion.md) before converting literal legacy values.

The folder's own file supplies its navigation values; they aren't inherited from parent metadata. A declared `order` is compared on the same scale as a name-derived numeric prefix. Count and date seeds are superseded by the counting index when it has a value. <!-- ^[smartdocs-web/code-76,smartdocs-web/code-39,smartdocs-web/code-40] -->

## ⚠️ Usage constraints

`hidden` controls navigation, not authorization. There is no folder access policy; whole-space access belongs at the physical content root, as the [access policy schema](07-access-file-schema.md) describes. <!-- ^[smartdocs-web/code-26,smartdocs-web-shared/code-42] -->

The shared snapshot supplies navigation and authorization projections without a separate read by each consumer. <!-- ^[smartdocs-web/code-48,smartdocs-web/security-49] --> Retired metadata filenames aren't read. <!-- ^[smartdocs-content/data-retired-metadata-forms] -->

## 🔗 Used by

| Consumer | Use |
|---|---|
| `DynamicNavBuilder` | Reads the folder's navigation projection while building a level. <!-- ^[smartdocs-web/code-26] --> |
| `FolderRecordProvider` | Sends filtered navigation values in browser-facing folder records. <!-- ^[smartdocs-web/code-90] --> |
| `ContentMetadataProvider` | Loads and caches the shared metadata snapshot. <!-- ^[smartdocs-web/code-83] --> |

## 🔗 Related

- [Unified metadata contract](08-unified-metadata-contract.md) — complete fields, defaults, migration, and validation rules.
- [Navigation rules](06-navigation-rules.md) — behavior when no metadata is supplied.
- [Article front matter](05-article-front-matter.md) — metadata for individual articles.
