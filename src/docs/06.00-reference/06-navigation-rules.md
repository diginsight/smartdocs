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
  generated: "2026-11-02"
  verified: "2026-11-02"
  gate_outcome: "pass-with-gaps"
  evidence:
    - dossier: "_evidence/smartdocs-web-shared/code.md"
      observed: "2026-10-28"
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-11-02"
  open_gaps: 3
-->

# Navigation rules

## 📚 Table of contents

- [🎯 Purpose](#-purpose)
- [📋 Members](#-members)
- [🔑 Keys and constraints](#-keys-and-constraints)
- [🔗 Used by](#-used-by)
- [🕳️ Open questions](#-open-questions)
- [🔗 Related](#-related)
## 🎯 Purpose

- **Kind**: rule set
- **Component**: `smartdocs-web-shared`
- **Declared in**: `Navigation/NavRules.cs`, applied by `Navigation/DynamicNavBuilder.cs`

Pure functions in a Razor Class Library referenced by both the host and the client ^[smartdocs-web-shared/code-01], which declares no server-only dependency ^[smartdocs-web-shared/code-02] — so the server's tree and the browser's tree are labelled and ordered by the same code.

## 📋 Members

### Labels

`NavRules.Label` normalises a name. ^[smartdocs-web-shared/code-13]

| Name shape | Pattern | Label |
|---|---|---|
| Dated | `20\d{2}(0[1-9]\|1[0-2])(\d{2})?(\.\d+)?` prefix | `YYYYMMDD - REST` ^[smartdocs-web-shared/code-13] |
| Numeric-prefixed | `\d+(\.\d+)?[-_\s]+` prefix | prefix dropped, remainder titleized ^[smartdocs-web-shared/code-13] |
| Anything else | — | titleized ^[smartdocs-web-shared/code-13] |

### Ordering

`NavRules.SortKey` assigns three groups. ^[smartdocs-web-shared/code-14]

| Group | Contains | Ordered |
|---|---|---|
| 0 | Names with a numeric prefix | ascending ^[smartdocs-web-shared/code-14] |
| 1 | Names with a date prefix | newest first ^[smartdocs-web-shared/code-14] |
| 2 | Everything else | alphabetically ^[smartdocs-web-shared/code-14] |

The group comes from the name alone — the function is given no folder or depth context — so a date-prefixed name is ordered newest-first wherever in the tree it sits. ^[smartdocs-web-shared/code-28]

At the root, and only at the root, a Home entry is inserted at index 0. ^[smartdocs-web/code-31]

### Space mount identity and live updates

> **Not established**: this section describes behaviour added after the last evidence capture and has no dossier records yet. The focused regression checks named below are the only verification. ^[gap]

At the generated site index, each prefixed space is a section whose label comes from
`Site:Spaces[].Title` (or its route segment when the title is blank). Its route and default
icon also come from the mount projection, not the content root's metadata.

The same mount projection is used for individual folder records and navigation-level
responses. It does not depend on finding a matching node in a cached parent level.
Ordinary folders still use their authored metadata; inaccessible-folder responses remain
indistinguishable from missing folders.

The browser caches complete folder records, not just counts. A `CountsReady` or
`MetadataChanged` push can replace labels and icons as well as aggregates. The sidebar
materializes these records again on an update or a return to Home, so a generic content
label such as "Documentation" must never replace a configured mount title.

Regression checks covering unavailable/stale parent nodes, metadata fallback and the
client return-to-Home path run with:

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- test
```

### Optional startup work and lean debugging

> **Not established**: this subsection describes behaviour added after the last evidence capture and has no dossier records yet. The disabled-warmup regression check named below is the only verification. ^[gap]

The sample renderer warmup renders one small built-in Markdown document and round-trips
its JSON once, so the first reader does not pay pipeline/serializer initialization.
It is not a content crawl and is optional (`Site:Rendering:WarmupOnStart`, off by default).
Speculative navigation prefetch (`Site:NavigationPrefetch`, off by default) caches child
section levels before the reader expands them. Neither is required for correctness.

Setting `Site__NavigationWarmupEnabled=false` for lean debugging disables the full startup
navigation/metrics crawl, queued navigation refresh and prefetch, automatic metrics folding,
whole-site rediscovery and background metadata fingerprint reconciliation. It does not turn
off the sample renderer warmup; set `Site__Rendering__WarmupOnStart=false` as well when that
is wanted. Cache invalidation and access checks remain active: edits evict stale entries and
notify affected readers rather than eagerly rebuilding the tree. Derived counts are discarded
on change and may remain unavailable in this mode.

The host still loads configuration, prepares services and resolves the branding asset.
Filesystem change watching still establishes file stamps to distinguish real edits.
Requested pages, visible menu levels and active branches still load normally.
Sidebar search and Expand All can still traverse the tree when explicitly used;
content search retains its existing on-demand behavior.

Focused checks for normal navigation and disabled-warmup behavior:

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- test-navigation
```

### Exclusions

| Rule | Excludes |
|---|---|
| `IsExcludedName` | names beginning `_`, names beginning `.`, and names ending `.changelog.md` ^[smartdocs-web-shared/code-15] |
| Root level only | `99.00-temp` ^[smartdocs-web/code-24] |
| Folder metadata | folders whose `metadata.yml` declares `hidden` ^[smartdocs-web/code-26] |
| Document front matter | documents whose `Hidden` is true, that is `publish: false` or `draft: true` ^[smartdocs-web/code-22] |
| Access files | `access.metadata.yml` omitted from mounted reads and listings at every depth ^[smartdocs-web/code-56] |

### Recognised kinds

| Function | Recognises |
|---|---|
| `IsMarkdown` | `.md`, `.qmd` ^[smartdocs-web-shared/code-16] |
| `IsIndexName` | `index.md`, `readme.md` ^[smartdocs-web/code-30] |
| `IsAssetFolder` | `images`, `img`, `assets`, `media`, `attachments`, `files` ^[smartdocs-web-shared/code-16] |
| `IconFor` | a Bootstrap icon per keyword, falling back to `folder2` ^[smartdocs-web-shared/code-16] ^[smartdocs-web/code-30] |

Those two index names are the whole set: nothing else represents a folder, and a name beginning `_` is removed before the index test is ever reached. ^[smartdocs-web-shared/code-29]

## 🔑 Keys and constraints

**Classification decides what a child becomes.** ^[smartdocs-web/code-25]

| Condition | Result |
|---|---|
| The folder has at least one subfolder, or more than one article | a section |
| The folder holds exactly one article, or only an index or readme | a collapsed leaf |
| Neither | nothing — the folder does not appear |

**A declared folder `order` joins the numeric group.** When a folder's `metadata.yml` declares `order`, that value replaces the name-derived key and lands in group 0, alongside the numerically prefixed names; ties break on the lowercased folder name. ^[smartdocs-web/code-39]

**The three exclusion mechanisms run in a fixed order.** ^[smartdocs-web/code-42]

| Step | Applies to | Discards |
|---|---|---|
| 1 | every child | an excluded name, and at the root only an infrastructure name |
| 2 | folders | a folder whose `metadata.yml` declares `hidden` |
| 3 | folders | a folder that classifies as nothing |
| 4 | files | a non-Markdown file, and an index or readme, which represents its folder instead |
| 5 | files | a document whose front matter is hidden |

A name excluded at step 1 is never read, so neither its metadata nor its front matter can bring it back.

**A single sibling article displaces the folder's index.** A collapsed folder is represented by its one article whenever it has exactly one, and by its index or readme only when it has none — so a folder holding both an index and one other article does not surface that index in the level. ^[smartdocs-web/code-43]

**A collapsed folder's link follows its representative.** The emitted route is the folder's own path when the index or readme represents it, and the article's path with the extension stripped when an article does. ^[smartdocs-web/code-44]

**Authorization follows provenance, not that link.** `NavChild` and `NavLeaf` retain nonserialized `SourceFolder`; the server uses it to find the owning space and removes unplaceable entries when filtering is required. The shared unfiltered tree remains reusable, but every reader response filters its level/index and composes visible counts. ^[smartdocs-web-shared/code-30,smartdocs-web/code-49,smartdocs-web/code-50]

**The root's Home entry follows the root-mounted space.** When filtering is required, the generated Home entry is kept whenever the reader can see the space mounted at the root, or entries outside any space are visible. A hidden root-mounted space therefore yields the same root level as a site with none, and its presence can't be inferred from a missing Home entry. Every other entry is still decided by its `SourceFolder`. ^[smartdocs-web/code-62] A manual run on a local host on 2026-11-02 confirmed the equivalence after this rule was added. ^[smartdocs-web/code-68]

**A hidden single article falls back to the index.** When the one article is hidden by front matter, the folder still yields a link to the folder path if an index or readme exists, and yields nothing otherwise. ^[smartdocs-web/code-45]

**Scoring is concurrent.** A level's children are scored at the medium concurrency tier rather than one at a time. ^[smartdocs-web/code-23]

## 🔗 Used by

`DynamicNavBuilder` on the server, when it builds a level. ^[smartdocs-web/code-23] The same rules are available to the client through the shared library, which both sides reference. ^[smartdocs-web-shared/code-01]

## 🕳️ Open questions

> **Coverage gap**: the focused regression checks above cover space mount identity, ordinary-folder metadata fallback and client record updates when returning Home. They do not establish comprehensive coverage for `NavRules`, `FrontMatter`, `PageLoader` or `SpaceRegistry`; the other label, ordering and classification behaviours above remain documented primarily from source. ^[gap]

## 🔗 Related

- [Folder metadata schema](04-folder-metadata-schema.md) — how a folder overrides these rules
- [Article front matter](05-article-front-matter.md) — how a document overrides them
- [Browsing the navigation tree](../04.00-use-cases/02-browsing-the-navigation-tree.md) — these rules in the context of a request
