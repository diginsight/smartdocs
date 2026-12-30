---
title: "The shared library — Diginsight.SmartDocs.Web.Shared"
author: "Dario Airoldi"
date: "2026-08-18"
description: "The abstractions, models and rules that both the host and the browser depend on."
source_sets:
  - domain-model
  - composition-root
  - options-model
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - dossier: "_evidence/smartdocs-web-shared/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-content/data.md"
      observed: "2026-12-30"
  gates: "pass"
  open_gaps: 0
-->

# The shared library — Diginsight.SmartDocs.Web.Shared

The shared library is the code that the host and the browser client have in common. This page shows how folder names and settings become the menu you see, and which other rules both sides share. <!-- ^[smartdocs-web-shared/code-01] -->

## 📚 Table of contents

- [🎯 Purpose and context](#purpose-and-context)
- [🧱 Structure](#structure)
- [🔀 Key flows](#key-flows)
- [🔗 Dependencies](#dependencies)
- [🧭 Design decisions](#design-decisions)
- [🏗️ Physical placement](#physical-placement)
- [🔗 Related](#related)

## 🎯 Purpose and context

The shared library holds the rules and types that the host and the browser client both need: how Markdown becomes a page, how names become menu labels and order, and what search, spaces and saved previews look like. <!-- ^[smartdocs-web-shared/code-07,smartdocs-web-shared/code-13,smartdocs-web-shared/code-search-types,smartdocs-web-shared/code-22,smartdocs-web-shared/code-preview-cache] --> It's a Razor class library referenced by both, so one component and type set runs on both sides. <!-- ^[smartdocs-web-shared/code-01] --> It declares no dependency on server hosting, Azure Storage or SignalR server types. <!-- ^[smartdocs-web-shared/code-02] -->

The host builds the menu, using this library's naming rules on what it finds in each folder. <!-- ^[smartdocs-web/code-23,smartdocs-web-shared/code-nav-labels] -->

```mermaid
flowchart TB
    Folder["<i class='bi bi-folder2-open'></i> Folder listing"]
    Meta["<i class='bi bi-gear'></i> Folder metadata"]
    Front["<i class='bi bi-filetype-md'></i> Article title settings"]
    Rules["<i class='bi bi-box-seam'></i> Shared naming rules"]
    Builder["<i class='bi bi-server'></i> Host menu builder"]
    Level["<i class='bi bi-database'></i> Sorted menu level"]
    Filter["<i class='bi bi-shield-lock'></i> Reader filter"]
    Menu["<i class='bi bi-browser-edge'></i> Menu in the browser"]

    Folder -->|"lists children"| Builder
    Meta -->|"overrides label and order"| Builder
    Front -->|"gives titles, hides drafts"| Builder
    Rules -->|"label, sort, exclude"| Builder
    Builder -->|"produces"| Level
    Level -->|"passes through"| Filter
    Filter -->|"sends visible entries"| Menu
```

*How folder metadata becomes the navigation tree.*

### A worked example

Take this made-up space mounted at the site root:

```text
index.md
02.00-guides/
    metadata.yml          (below)
    01-install.md         front matter: title: Install
    02-configure.md       first heading: # Configure the app
    images/
03.00-faq/
    index.md
    01-questions.md       front matter: title: Common questions
04.00-drafts/
    metadata.yml          hidden: true
    01-idea.md
_notes/
    scratch.md
```

```yaml
# 02.00-guides/metadata.yml
schema: smartdocs-metadata/v1
label: User guides
order: 2
```

The menu reads:

```text
Home
User guides
    Install
    Configure the app
Common questions
```

| What you see | Why |
|---|---|
| **Home** comes first | The site root gets a leading Home link <!-- ^[smartdocs-web-shared/code-nav-order] --> |
| **User guides** is a section | It holds more than one article, and `label` replaces the folder name <!-- ^[smartdocs-web/code-25,smartdocs-web-shared/code-nav-labels] --> |
| **Install**, then **Configure the app** | Articles take their title or first heading and are ordered by file name <!-- ^[smartdocs-web-shared/code-nav-labels,smartdocs-web-shared/code-nav-order] --> |
| **Common questions** is a direct link | A folder with an index and exactly one other article collapses to that article, labelled with its title <!-- ^[smartdocs-web/code-43,smartdocs-web-shared/code-nav-labels] --> |
| The guides precede the questions | `order: 2` and the prefix `03.00` are compared in the same numeric group <!-- ^[smartdocs-web/code-39,smartdocs-web-shared/code-14] --> |
| No drafts, notes or `images` | The folder is hidden, names starting `_` are excluded and `images` holds assets <!-- ^[smartdocs-web/code-26,smartdocs-web-shared/code-15,smartdocs-web-shared/code-16] --> |

A metadata file must declare the `schema` line, or its settings aren't applied. <!-- ^[smartdocs-content/data-metadata-document,smartdocs-content/data-metadata-failure-effect] -->

## 🧱 Structure

| Part | Responsibility |
|---|---|
| `IContentSource`, `IContentLister` | Where documents and folder listings come from <!-- ^[smartdocs-web-shared/code-04,smartdocs-web-shared/code-05] --> |
| `IMarkdownRenderer`, `MarkdigMarkdownRenderer` | Markdown to HyperText Markup Language (HTML) <!-- ^[smartdocs-web-shared/code-07] --> |
| `PageLoader` | From an address to a document <!-- ^[smartdocs-web-shared/code-21] --> |
| `Navigation/` | Menu provider, hub names, folder records, naming rules, coverage <!-- ^[smartdocs-web-shared/code-06,smartdocs-web-shared/code-08,smartdocs-web-shared/code-51,smartdocs-web-shared/code-13,smartdocs-web-shared/code-11] --> |
| `Search/` | Query parsing, ranking statement and result contracts <!-- ^[smartdocs-web-shared/code-search-expression,smartdocs-web-shared/code-search-ranking,smartdocs-web-shared/code-search-types] --> |
| Article preview types | An in-memory page store and its update checks <!-- ^[smartdocs-web-shared/code-preview-cache,smartdocs-web-shared/code-preview-types] --> |
| `Sites/` | Site and space settings, and which space owns an address <!-- ^[smartdocs-web-shared/code-22,smartdocs-web-shared/code-23] --> |

## 🔀 Key flows

### Rendering

The renderer uses one Markdig pipeline: advanced extensions, automatic heading identifiers, front matter and Mermaid. <!-- ^[smartdocs-web-shared/code-17] --> In practice, you can write tables, task lists and footnotes. <!-- ^[smartdocs-web-shared/code-markdown-syntax] --> `> [!NOTE]` alerts are recognised, but the product's stylesheet gives them no box. <!-- ^[smartdocs-web-shared/code-markdown-syntax,smartdocs-web-shared/code-unstyled-syntax] --> A `mermaid` block is kept as source for the browser to draw, relative links and images are rewritten for the site, and second- and third-level headings form the contents list. <!-- ^[smartdocs-web-shared/code-mermaid-render,smartdocs-web-shared/code-link-rewrite,smartdocs-web-shared/code-toc-wordcount] --> A stored rendering is reused only under the pipeline identity that produced it. <!-- ^[smartdocs-web-shared/code-pipeline-id] -->

SmartDocs trusts the content it publishes, so give publishing rights only to people you trust. <!-- ^[smartdocs-web-shared/code-html-unsanitized] --> [Rendering](06-rendering.md) covers the lifecycle.

### Finding the document

`PageLoader` accepts an already handled rendered result before it looks at raw files. A hidden or missing result ends there, with no other file tried. <!-- ^[smartdocs-web-shared/code-21,smartdocs-web-shared/code-33] --> Otherwise it tries names in a fixed order, for example `guides.md`, then `guides/index.md`. <!-- ^[smartdocs-web-shared/code-21] -->

### The naming rules

- **Labels.** A date prefix becomes `YYYYMMDD - REST`, a numeric prefix is dropped and the rest is title-cased: `02-release-notes` reads *Release Notes*. <!-- ^[smartdocs-web-shared/code-13] -->
- **Order.** Numbered names come first, ascending; dated names next, newest first; the rest alphabetically. <!-- ^[smartdocs-web-shared/code-14] -->
- **Exclusions.** Names starting `_` or `.`, and `*.changelog.md` files, are left out. `bin`, `obj` and `node_modules` are left out at any depth, and names such as `src` or `scripts` at a space's root. <!-- ^[smartdocs-web-shared/code-15,smartdocs-web-shared/code-nav-exclusions] -->
- **Counts.** An unknown article count shows as `…`, a minimum as `≥ N` and a complete one as `N`, never as a false zero. <!-- ^[smartdocs-web-shared/code-11,smartdocs-web-shared/code-12] -->

Front matter (the block at the top of an article) is read up to 64 KB for `title`, `publish`, `draft`, `author` and `date`; `publish: false` or `draft: true` hides the article from menus. <!-- ^[smartdocs-web-shared/code-18,smartdocs-web-shared/code-19] -->

### Search and previews

A query has 2 to 128 characters and at most eight words; all words must match, and an unfinished last word matches as a prefix. <!-- ^[smartdocs-web-shared/code-search-expression] --> The host and the browser run the same ranking statement. <!-- ^[smartdocs-web-shared/code-search-ranking] --> Saved previews live in memory only, at most 32 pages or 8 MiB. <!-- ^[smartdocs-web-shared/code-preview-cache] --> See [Search](07-search.md).

### The site model

At least one space must be declared, each with an identifier, and a route base has a single segment. <!-- ^[smartdocs-web-shared/code-23] --> The longest matching route base wins, so a space mounted at `/guides` takes precedence over one at `/`. <!-- ^[smartdocs-web-shared/code-24] --> A space's minimum access can only be empty or `authenticated`. <!-- ^[smartdocs-web-shared/code-38] --> The browser receives display settings for spaces, not their storage or access settings. <!-- ^[smartdocs-web-shared/code-46] -->

## 🔗 Dependencies

| Depends on | Direction | Protocol or form |
|---|---|---|
| Markdig | Outbound | Library for rendering <!-- ^[smartdocs-web-shared/code-17] --> |
| [Host](02-host-application.md) and [browser client](03-browser-client.md) | Inbound | Project references <!-- ^[smartdocs-web-shared/code-01] --> |

## 🧭 Design decisions

**Keep the rules in the library.** Naming and ordering rules sit apart from the host's menu builder, where both sides can reference them. <!-- ^[smartdocs-web-shared/code-01,smartdocs-web-shared/code-13,smartdocs-web-shared/code-14] -->

**Say when a count is unknown.** The coverage state makes "not counted yet" representable. <!-- ^[smartdocs-web-shared/code-11,smartdocs-web-shared/code-12] -->

**Cap front-matter reading.** Reading at most 64 KB bounds the cost of a very large file. <!-- ^[smartdocs-web-shared/code-18] -->

## 🏗️ Physical placement

The library isn't deployed on its own; it travels with the host and the client that reference it. <!-- ^[smartdocs-web-shared/code-01] -->

## 🔗 Related

- Read next: [Rendering](06-rendering.md), or [Search](07-search.md)
- Reference: [Navigation rules](../06.00-reference/06-navigation-rules.md), [Folder metadata schema](../06.00-reference/04-folder-metadata-schema.md) and [Article front matter](../06.00-reference/05-article-front-matter.md)
- Use case: [Browsing the navigation tree](../04.00-use-cases/02-browsing-the-navigation-tree.md)
