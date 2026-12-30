---
title: "Navigation rules"
author: "Dario Airoldi"
date: "2026-08-18"
description: "How a folder tree becomes a menu: labels, ordering, exclusions and classification."
source_sets:
  - domain-model
  - composition-root
  - authn-authz-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.70-doc-reference-entry@1.3.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Navigation rules

Read this page when a menu entry has a label, position or icon you didn't expect, or a file doesn't appear at all. It lists the rules that turn a folder tree into the menu, each with an example; [the shared library](../03.00-architecture/04-shared-library.md) explains the idea behind them.

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [📋 Members](#members)
- [🔑 Keys and constraints](#keys-and-constraints)
- [🔗 Used by](#used-by)
- [🔗 Related](#related)

## 🎯 Purpose

- **Kind**: rule set
- **Component**: `smartdocs-web-shared`
- **Declared in**: `Navigation/NavRules.cs`, applied by `Navigation/DynamicNavBuilder.cs`

Pure functions in a Razor Class Library referenced by both the host and the client, <!-- ^[smartdocs-web-shared/code-01] --> which declares no server-only dependency <!-- ^[smartdocs-web-shared/code-02] --> — so the server's tree and the browser's tree are labelled and ordered by the same code.

## 📋 Members

This is how the rules work together. In the picture, the number in front of a folder name sets its position and isn't shown (1, 2). A folder with a single article appears as that article (3). A folder that starts with `_`, or that only holds pictures, is left out (4). <!-- ^[smartdocs-web/environment-menu-samples] -->

![A folder tree in an editor, beside the menu that SmartDocs builds from it](./images/sl-menu-from-folders.png)
<!-- capture: slot=sl-menu-from-folders; asset=images/sl-menu-from-folders.png; date=2026-12-30 -->

*A sample folder and the menu that the [navigation builder](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Navigation/DynamicNavBuilder.cs) makes of it (as of 30/12/2026).*

### Labels

`NavRules.Label` normalises a name. <!-- ^[smartdocs-web-shared/code-13] -->

| Name shape, pattern and example | Label |
|---|---|
| Dated<br>`20\d{2}(0[1-9]\|1[0-2])(\d{2})?(\.\d+)?` prefix<br>Example: `20261229.02-release-notes` shows **20261229 - Release Notes** <!-- ^[smartdocs-web-shared/configuration-nav-labels] --> | date, then ` - ` and the titleized remainder; the `.NN` sub-index isn't shown <!-- ^[smartdocs-web-shared/code-13,smartdocs-web-shared/configuration-nav-labels] --> |
| Numeric-prefixed<br>`\d+(\.\d+)?[-_\s]+` prefix<br>Example: `02.00-getting-started` shows **Getting Started** <!-- ^[smartdocs-web-shared/code-13] --> | prefix dropped, remainder titleized <!-- ^[smartdocs-web-shared/code-13] --> |
| Anything else<br>Example: `user_guides` shows **User Guides** <!-- ^[smartdocs-web-shared/configuration-nav-labels] --> | titleized <!-- ^[smartdocs-web-shared/code-13] --> |

The name is only the fallback. An article uses its front matter title or first H1, a folder uses its metadata `label`, and a folder collapsed to one article uses `label`, else the article's title with any folder date prefix. <!-- ^[smartdocs-web-shared/code-nav-labels] -->

### Ordering

`NavRules.SortKey` assigns three groups. <!-- ^[smartdocs-web-shared/code-14] -->

| Group | Contains | Ordered | Example, first one first |
|---|---|---|---|
| 0 | Names with a numeric prefix | ascending <!-- ^[smartdocs-web-shared/code-14] --> | `02-setup`, `10-reference` <!-- ^[smartdocs-web-shared/code-14] --> |
| 1 | Names with a date prefix | newest first; every month-only `YYYYMM` name follows all `YYYYMMDD` names <!-- ^[smartdocs-web-shared/code-14] --> | `20261229-notes`, `20260815-plan` <!-- ^[smartdocs-web-shared/code-14] --> |
| 2 | Everything else | alphabetically <!-- ^[smartdocs-web-shared/code-14] --> | `alpha`, `beta` <!-- ^[smartdocs-web-shared/code-14] --> |

The group comes from the name alone — the function is given no folder or depth context — so a date-prefixed name is ordered newest-first wherever in the tree it sits. <!-- ^[smartdocs-web-shared/code-28] -->

At the root, and only at the root, a Home entry is inserted at index 0. <!-- ^[smartdocs-web/code-31] -->

### Space mount identity and live updates

At the site root, a space's mount point is always a section labelled with the space title, listed first in configuration order. <!-- ^[smartdocs-web/code-nav-mount-nodes] --> For example, two spaces titled **Guides** and **Manuals** appear in the order configuration lists them. <!-- ^[smartdocs-web/code-nav-mount-nodes] --> The entry is emitted from configuration, not scored from its folder. <!-- ^[smartdocs-web/code-42] --> The space's title can reach configuration from the root file's `space` section at startup. <!-- ^[smartdocs-web/code-space-compose-precedence] -->

A folder lookup for a hidden folder returns the same record as for an unknown one. <!-- ^[smartdocs-web/code-61] -->

The browser applies pushed folder records in place, so a push can replace labels and icons as well as counts. <!-- ^[smartdocs-web/code-nav-client-updates,smartdocs-web-shared/code-51] -->

The navigation regressions are part of the metadata checker's full test run: <!-- ^[metadata-checks/code-group-test] -->

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- test
```

### Optional startup work and lean debugging

Three settings control optional startup and background work. None of the optional work is a content rule: the labels, order and exclusions on this page stay the same.

| Setting and example | Default | Effect |
|---|---|---|
| `Site:Rendering:WarmupOnStart`<br>Example: `Site__Rendering__WarmupOnStart=true` <!-- ^[smartdocs-web/code-render-warmup] --> | off <!-- ^[smartdocs-web/code-render-warmup] --> | Renders one built-in sample document once after startup; a failure only logs a warning <!-- ^[smartdocs-web/code-render-warmup] --> |
| `Site:NavigationPrefetch`<br>Example: `Site__NavigationPrefetch=true` <!-- ^[smartdocs-web/code-nav-prefetch-queue] --> | off <!-- ^[smartdocs-web/code-nav-prefetch-queue] --> | Also queues child section levels for building when their parent is served <!-- ^[smartdocs-web/code-nav-prefetch-queue] --> |
| `Site:NavigationWarmupEnabled`<br>Example: `Site__NavigationWarmupEnabled=false` <!-- ^[smartdocs-web/code-36] --> | on <!-- ^[smartdocs-web/code-36] --> | `false` skips the startup crawl and the queued rebuilds, including prefetch <!-- ^[smartdocs-web/code-36,smartdocs-web/configuration-navigation-switches] --> |

Set the last one to `false` for lean debugging. Changes still evict stale entries, but counts are discarded instead of rebuilt and may remain unavailable. <!-- ^[smartdocs-web/code-nav-change-publication,smartdocs-web/code-nav-count-folding] --> The sample render warmup has its own switch. <!-- ^[smartdocs-web/code-render-warmup] -->

Focused checks for navigation, including disabled warmup: <!-- ^[metadata-checks/code-group-navigation] -->

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- test-navigation
```

### Exclusions

| Rule | Excludes | Example |
|---|---|---|
| `IsExcludedName` | names beginning `_`, names beginning `.`, and names ending `.changelog.md` <!-- ^[smartdocs-web-shared/code-15] --> | `_validation`, `guide.changelog.md` <!-- ^[smartdocs-web-shared/code-15] --> |
| Build output, any depth | `bin`, `obj` and `node_modules` folders <!-- ^[smartdocs-web/code-nav-infrastructure-names] --> | `guides/node_modules` <!-- ^[smartdocs-web/code-nav-infrastructure-names] --> |
| Space root only | `src`, `deploy`, `docs`, `scripts`, `readme_files`, `99.00-temp` <!-- ^[smartdocs-web/code-nav-infrastructure-names] --> | `scripts` at the root is left out; `guides/scripts` isn't <!-- ^[smartdocs-web/code-nav-infrastructure-names] --> |
| Asset folders | the folders listed under [recognised kinds](#recognised-kinds), plus any named in `Site:AssetFolders` <!-- ^[smartdocs-web/code-24] --> | `guides/images` <!-- ^[smartdocs-web/code-24] --> |
| Folder metadata | folders whose `metadata.yml` declares `hidden` <!-- ^[smartdocs-web/code-26] --> | `hidden: true` <!-- ^[smartdocs-web/code-26] --> |
| Document front matter | documents whose `Hidden` is true, except [a folder's only index or readme](#keys-and-constraints) <!-- ^[smartdocs-web/code-22] --> | `publish: false` or `draft: true` <!-- ^[smartdocs-web/code-22] --> |
| Metadata files | `metadata.yml` and retired metadata filenames are never served as content <!-- ^[smartdocs-content/security-metadata-not-served] --> | `guides/metadata.yml` <!-- ^[smartdocs-content/security-metadata-not-served] --> |

A section whose article count is completely known to be zero is also left out of menus. <!-- ^[smartdocs-web/code-nav-infrastructure-names] -->

### Recognised kinds

| Function | Recognises | Example |
|---|---|---|
| `IsMarkdown` | `.md`, `.qmd` <!-- ^[smartdocs-web-shared/code-16] --> | `setup.md` <!-- ^[smartdocs-web-shared/code-16] --> |
| `IsIndexName` | `index`, `readme` <!-- ^[smartdocs-web-shared/code-29] --> | `guides/index.md` represents `guides` <!-- ^[smartdocs-web-shared/code-29] --> |
| `IsAssetFolder` | `images`, `img`, `assets`, `asset`, `media`, `attachments`, `files` <!-- ^[smartdocs-web-shared/code-16] --> | `guides/media` <!-- ^[smartdocs-web-shared/code-16] --> |
| `IconFor` | for sections, an icon for the first [listed keyword](#icon-keywords) found anywhere in the name, else `folder2`; collapsed folders get none <!-- ^[smartdocs-web-shared/code-16,smartdocs-web/code-30] --> | `shows` contains `how`, so it gets the `tools` icon <!-- ^[smartdocs-web-shared/code-16] --> |

#### Icon keywords

In matching order: `news`, `event`, `build`, `ignite`, `auth`, `azure`, `data`, `program`, `blazor`, `web`, `github`, `devops`, `prompt`, `markdown`, `feed`, `http`, `diginsight`, `hardware`, `writing`, `tech`, `how`, `guide`, `issue`, `idea`, `tune`, `travel`. <!-- ^[smartdocs-web-shared/code-16] -->

Which files make a menu entry for a folder and which files answer the folder's address are two different rules. In the menu, those two names are the only index names, and a name beginning `_` is removed before the index test is ever reached. <!-- ^[smartdocs-web-shared/code-29] --> A folder with exactly one article is represented by that article instead. <!-- ^[smartdocs-web/code-43] --> At the address `guides`, the host tries `guides.md`, then `index.md`, `overview.md`, `readme.md` and `README.md` inside `guides/`, so `overview.md` can answer the address without being an index name. <!-- ^[smartdocs-web/code-render-page-candidate-order] -->

## 🔑 Keys and constraints

**Classification decides what a child becomes.** <!-- ^[smartdocs-web/code-25] -->

| Condition | Result | Example |
|---|---|---|
| The folder has at least one subfolder that isn't excluded by name, or more than one article | a section <!-- ^[smartdocs-web/code-25] --> | `guides/` with `a.md` and `b.md`; an `images/` subfolder alone doesn't count <!-- ^[smartdocs-web/code-25] --> |
| The folder holds exactly one article, or only an index or readme | a collapsed leaf <!-- ^[smartdocs-web/code-25] --> | `about/` with only `index.md` <!-- ^[smartdocs-web/code-25] --> |
| Neither | nothing — the folder does not appear <!-- ^[smartdocs-web/code-25] --> | `drafts/` with no article <!-- ^[smartdocs-web/code-25] --> |

**A declared folder `order` joins the numeric group.** When a folder's `metadata.yml` declares `order`, that value replaces the name-derived key and lands in group 0, alongside the numerically prefixed names; ties break on the lowercased folder name. <!-- ^[smartdocs-web/code-39] --> For example, `order: 2` on `overview/` places it where a `02-` prefix would. <!-- ^[smartdocs-web/code-39] --> Articles are ordered by file name alone. <!-- ^[smartdocs-web-shared/code-nav-order] -->

**The exclusion tests run in a fixed order.** <!-- ^[smartdocs-web/code-42] -->

| Step | Applies to | Discards | Example |
|---|---|---|---|
| 1 | every child | an excluded or infrastructure name <!-- ^[smartdocs-web/code-42,smartdocs-web/code-24] --> | `_old/` <!-- ^[smartdocs-web-shared/code-15] --> |
| 2 | folders | an asset folder, then a folder whose `metadata.yml` declares `hidden` <!-- ^[smartdocs-web/code-42] --> | `images/` <!-- ^[smartdocs-web-shared/code-16] --> |
| 3 | folders | a folder that classifies as nothing <!-- ^[smartdocs-web/code-42,smartdocs-web/code-25] --> | an empty `drafts/` <!-- ^[smartdocs-web/code-25] --> |
| 4 | files | a non-Markdown file, and an index or readme, which represents its folder instead <!-- ^[smartdocs-web/code-42] --> | `logo.png`, `index.md` <!-- ^[smartdocs-web/code-42] --> |
| 5 | files | a document whose front matter is hidden <!-- ^[smartdocs-web/code-42] --> | `draft: true` <!-- ^[smartdocs-web/code-22] --> |

A name excluded at step 1 is never read, so neither its metadata nor its front matter can bring it back. <!-- ^[smartdocs-web/code-42] -->

**A single sibling article displaces the folder's index.** A collapsed folder is represented by its one article whenever it has exactly one, and by its index or readme only when it has none — so a folder holding both an index and one other article does not surface that index in the level. <!-- ^[smartdocs-web/code-43] -->

**A collapsed folder's link follows its representative.** The emitted route is the folder's own path when the index or readme represents it, and the article's path with the extension stripped when an article does. <!-- ^[smartdocs-web/code-44] -->

**Authorization follows provenance, not that link.** `NavChild` and `NavLeaf` retain nonserialized `SourceFolder`; the server uses it to find the owning space and removes unplaceable entries when filtering is required. The shared unfiltered tree remains reusable, but every reader response filters its level/index and composes visible counts. <!-- ^[smartdocs-web-shared/code-30,smartdocs-web/code-49,smartdocs-web/code-50] -->

**The root's Home entry follows the root-mounted space.** When filtering is required, the generated Home entry is kept whenever the reader can see the space mounted at the root, or entries outside any space are visible. A hidden root-mounted space therefore yields the same root level as a site with none, and its presence can't be inferred from a missing Home entry. Every other entry is still decided by its `SourceFolder`. <!-- ^[smartdocs-web/code-62] -->

**A hidden single article falls back to the index.** When the one article is hidden by front matter, the folder still yields a link to the folder path if an index or readme exists, and yields nothing otherwise. <!-- ^[smartdocs-web/code-45] -->

**An index or readme can't hide its folder.** A folder whose only article is `index.md` (or `readme.md`) with `draft: true` or `publish: false` still appears in the menu. To remove it, set `hidden: true` in the folder's [`metadata.yml`](04-folder-metadata-schema.md). <!-- ^[smartdocs-web/code-43,smartdocs-web/code-45] -->

**Scoring is concurrent.** A level's children are scored at the medium concurrency tier rather than one at a time. <!-- ^[smartdocs-web/code-23] -->

## 🔗 Used by

`DynamicNavBuilder` on the server, when it builds a level. <!-- ^[smartdocs-web/code-23] --> The same rules are available to the client through the shared library, which both sides reference. <!-- ^[smartdocs-web-shared/code-01] -->

## 🔗 Related

- [Folder metadata schema](04-folder-metadata-schema.md) — how a folder overrides these rules
- [Article front matter](05-article-front-matter.md) — how a document overrides them
- [Browsing the navigation tree](../04.00-use-cases/02-browsing-the-navigation-tree.md) — these rules in the context of a request
