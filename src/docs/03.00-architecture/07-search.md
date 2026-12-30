---
title: "Search"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, architecture]
description: "How SmartDocs builds a search index, ranks passages and answers queries in the browser or on the host."
source_sets: [composition-root, entry-points, domain-model]
---

# Search

SmartDocs finds passages, not only pages. Select **Search** in the top bar, type a word and open the section that mentions it. <!-- ^[smartdocs-web-client/code-search-shortcut,smartdocs-web-client/code-search-results] -->

## 📚 Table of contents

- [🎯 Purpose and context](#purpose-and-context)
- [🧱 Structure](#structure)
- [🔀 Key flows](#key-flows)
- [⏳ While the index is unavailable](#while-the-index-is-unavailable)
- [🔗 Dependencies](#dependencies)
- [🧭 Design decisions](#design-decisions)
- [🏗️ Physical placement](#physical-placement)
- [🔗 Related](#related)

## 🎯 Purpose and context

Each space, which is one mounted set of documentation, has its own search index. A query covers one space or all the search-enabled spaces you can see. <!-- ^[smartdocs-web-shared/code-search-types,smartdocs-web/code-search-route-query] -->

The **Search** button is disabled when no space enables search, and no keyboard shortcut opens it. <!-- ^[smartdocs-web-client/code-search-shortcut] -->

```mermaid
flowchart TB
    File["<i class='bi bi-filetype-md'></i> Markdown article"] -->|"is rendered and split"| Index[("<i class='bi bi-database'></i> Search index")]
    Reader["<i class='bi bi-person'></i> Reader"] -->|"types a query"| Overlay["<i class='bi bi-search'></i> Search overlay"]
    Overlay -->|"sends the query"| Host["<i class='bi bi-server'></i> SmartDocs host"]
    Overlay -->|"or queries locally"| Worker["<i class='bi bi-browser-edge'></i> Browser search worker"]
    Host -->|"looks up"| Index
    Worker -->|"uses a downloaded copy"| Index
    Index -->|"returns ranked passages"| Result["<i class='bi bi-search'></i> Article and section links"]
```

*How a query reaches results: the host or the browser searches the same index.*

## 🧱 Structure

| Part | Responsibility |
|---|---|
| Index builder | Creates a SQLite database of articles, sections and full-text entries <!-- ^[smartdocs-web/code-search-database] --> |
| Index store | Keeps checked indexes in a temporary folder of each host process <!-- ^[smartdocs-web/code-search-store] --> |
| `/_search` routes | Serve the manifest (which describes how to search a space), the index file and queries <!-- ^[smartdocs-web/code-search-route-manifest,smartdocs-web/code-search-route-index,smartdocs-web/code-search-route-query] --> |
| Search overlay | Takes the query, picks the scope and lists results <!-- ^[smartdocs-web-client/code-search-dialog,smartdocs-web-client/code-search-results] --> |
| Browser worker | Searches a downloaded index in memory <!-- ^[smartdocs-web-client/code-search-local] --> |

### Turning search on

Search is on for a space when the space's `Search:Enabled` or the site's `Site:Search:Enabled` says so; the space value wins. <!-- ^[smartdocs-web/configuration-search-keys] --> The code default is off, and the base settings file sets the site value to `true`. <!-- ^[smartdocs-web/code-search-enablement,smartdocs-web/configuration-search-keys] -->

```yaml
space:
  search:
    enabled: true
```

*The `space` block of a space's root `metadata.yml` can also turn search on, unless the deployment already sets it.* <!-- ^[smartdocs-content/data-key-space-search,smartdocs-content/data-space-composition] -->

A folder-based space also needs file watching, or a declaration that the folder doesn't change (`Search:ImmutableFileSystem`). <!-- ^[smartdocs-web/code-search-filesystem-freshness] -->

## 🔀 Key flows

### How an article gets into the index

The builder renders each Markdown article, or reuses a matching stored rendering. <!-- ^[smartdocs-web/code-search-database] --> It splits the text into an introduction and one entry per level 2 or 3 section. Text inside Mermaid diagrams isn't indexed. <!-- ^[smartdocs-web-shared/code-search-projection] -->

| Left out of the index | Example |
|---|---|
| Folders hidden by metadata | `hidden: true` <!-- ^[smartdocs-web/code-search-corpus,smartdocs-content/data-key-hidden] --> |
| Hidden articles | `draft: true` in front matter <!-- ^[smartdocs-web/code-search-corpus,smartdocs-content/data-front-matter-publish-draft] --> |
| `.qmd` files | `report.qmd` <!-- ^[smartdocs-web/code-search-corpus] --> |
| Asset, infrastructure and linked folders | `images/` <!-- ^[smartdocs-web/code-search-corpus,smartdocs-content/data-navigation-classification] --> |

Unreadable or invalid metadata makes the whole build fail. <!-- ^[smartdocs-web/code-search-corpus] -->

Who builds the index depends on where the content lives:

| Content source | Who builds | When the host gets it |
|---|---|---|
| Folder | The host <!-- ^[smartdocs-web/data-search-filesystem-build] --> | On a search request that needs it <!-- ^[smartdocs-web/code-search-store] --> |
| Blob storage | A publisher, never the host <!-- ^[smartdocs-web/code-search-blob-artifacts] --> | Downloaded from the publication and checked before use <!-- ^[smartdocs-web/code-search-blob-artifacts] --> |

The prerender tool's `search` command builds `index.sqlite` and a compressed copy for a publisher, for example `search --source <root> --list <names-file> --out <dir> --settings <settings.json>`. <!-- ^[prerender-tool/code-command-line,prerender-tool/code-search] --> The public publish workflow doesn't run the tool itself. <!-- ^[prerender-tool/code-publication-public] --> For what remains unknown about publication, see [open questions on storage](10-sources-and-storage.md#open-questions).

### How a query is answered

The overlay waits until you pause for 250 milliseconds, and needs at least two characters. <!-- ^[smartdocs-web-client/code-search-server] --> For one space it first reads the manifest, which says whether to search in the browser (`local`) or on the host (`server`). <!-- ^[smartdocs-web-client/code-search-local,smartdocs-web/code-search-route-manifest] -->

| Path | Used when |
|---|---|
| Browser | The space is public, client search is on (`Site:Search:ClientEnabled`, off by default) and the download is small enough: at most 1 MiB compressed, including the search scripts, and 8 MiB unpacked <!-- ^[smartdocs-web/code-search-client-delivery,smartdocs-web/configuration-search-keys] --> |
| Host | You search all spaces, the manifest says `server`, or the browser search fails <!-- ^[smartdocs-web/code-search-client-flow] --> |

The browser also leaves the work to the host when it's saving data, on a 2G or 3G network, or reports under 2 gigabytes of memory. <!-- ^[smartdocs-web-client/code-search-local] --> While the browser is offline, search is unavailable. <!-- ^[smartdocs-web-client/code-search-reset] --> In a development run, the host offers only the server path. <!-- ^[smartdocs-web/code-search-client-delivery] -->

For a query over several spaces, the host first checks which ones you can see, then searches them and merges the results. <!-- ^[smartdocs-web/code-search-query-order] -->

### What you can type

| Input | Meaning |
|---|---|
| `cache invalidation` | Both words must match <!-- ^[smartdocs-web/code-search-query-syntax] --> |
| `"access policy"` | The quoted words stay together <!-- ^[smartdocs-web/code-search-query-syntax] --> |
| `naviga` | The last unquoted word matches as a beginning, unless a space follows it <!-- ^[smartdocs-web/code-search-query-syntax] --> |
| `.net` or `c#` | Also matches `dotnet` or `csharp` <!-- ^[smartdocs-web/code-search-query-syntax] --> |

A query has 2 to 128 characters and at most eight words. <!-- ^[smartdocs-web-shared/code-search-expression] --> Accents are ignored for exact matching. <!-- ^[smartdocs-web-shared/code-search-expression] -->

### How results are ranked

Each article takes the group of its best passage. The groups come in this order: <!-- ^[smartdocs-web/code-search-ranking] -->

1. The exact article title. <!-- ^[smartdocs-web/code-search-ranking] -->
2. An exact heading. <!-- ^[smartdocs-web/code-search-ranking] -->
3. All your terms in a title field. <!-- ^[smartdocs-web/code-search-ranking] -->
4. Every other match. <!-- ^[smartdocs-web/code-search-ranking] -->

Within a group, a text relevance score called Best Match 25 (BM25) counts title matches most (weight 12), then headings (6), then body text (1). Articles earlier in the menu get a boost. <!-- ^[smartdocs-web/code-search-ranking] --> A response holds up to 20 articles with two passages each, and **Show more** fetches further ones. <!-- ^[smartdocs-web/code-search-ranking,smartdocs-web-client/code-search-results] -->

## ⏳ While the index is unavailable

The host answers only from a current index. For a folder-based space, a detected change means the existing index is no longer current. <!-- ^[smartdocs-web/code-search-manifest-unavailable,smartdocs-web/code-search-filesystem-freshness] --> A search request waits 200 milliseconds for a folder-based index to be built. The host builds one index at a time and retries a failed build after five seconds. <!-- ^[smartdocs-web/code-search-store] -->

| Situation | What the host answers |
|---|---|
| Manifest requested, but no current index yet | 503 with `Retry-After: 2` <!-- ^[smartdocs-web/code-search-manifest-unavailable] --> |
| Publication can't be read, so visibility is unknown | Manifest answers 404 <!-- ^[smartdocs-web/code-search-manifest-unavailable] --> |
| No visible space has a current index | Query answers 503 <!-- ^[smartdocs-web/code-search-route-query] --> |
| Only some spaces could answer | `complete: false`, with no further page <!-- ^[smartdocs-web/code-search-query-order] --> |
| The index changed before **Show more** | 409 <!-- ^[smartdocs-web/code-search-route-query] --> |
| Too many requests from one address | 429 with `Retry-After: 5` <!-- ^[smartdocs-web/code-search-request-limits] --> |

The overlay shows these outcomes as status text. The **Retry** button works once the `Retry-After` time has passed; only after a 409 does the search start again by itself. <!-- ^[smartdocs-web-client/code-search-server,smartdocs-web/code-search-client-flow] --> It discards its results and manifest when, for example, you move to another space, the live connection drops or the page is hidden. <!-- ^[smartdocs-web-client/code-search-reset] -->

## 🔗 Dependencies

| Depends on | Direction | Protocol |
|---|---|---|
| SQLite, on the host and in the browser | Inside each process | In-process database <!-- ^[smartdocs-web/code-deps-web-packages,smartdocs-web-client/code-search-local] --> |
| Blob storage, for blob-based spaces | Outbound | Download of the manifest and compressed index <!-- ^[smartdocs-web/code-search-blob-artifacts] --> |
| Browser | Inbound | Hypertext Transfer Protocol (HTTP) requests to `/_search` <!-- ^[smartdocs-web-client/code-search-server] --> |

## 🧭 Design decisions

| Decision | Consequence |
|---|---|
| Host and browser run the same query statement <!-- ^[smartdocs-web-shared/code-search-ranking] --> | Both paths rank by the same rules <!-- ^[smartdocs-web-shared/code-search-ranking] --> |
| A blob-based index is prepared at publication <!-- ^[smartdocs-web/code-search-blob-artifacts] --> | Publication must supply an index, or search has none to use <!-- ^[smartdocs-web/code-search-manifest-unavailable] --> |
| Large indexes precompute frequent answers <!-- ^[smartdocs-web/code-search-rank-materialization] --> | This applies from 4,096 sections up <!-- ^[smartdocs-web/code-search-rank-materialization] --> |

## 🏗️ Physical placement

Index copies sit in a temporary folder of each host process, by default up to 2 gibibytes (GiB) overall and 512 mebibytes (MiB) per index. <!-- ^[smartdocs-web/data-search-local-cache] --> A browser copy stays in memory, and search writes nothing to browser storage. <!-- ^[smartdocs-web-client/code-local-state] -->

## 🔗 Related

- Next: [Authentication and access](08-authentication-and-access.md)
- [Content sources, storage and dependencies](10-sources-and-storage.md)
- Reference: [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md) and [Configuration settings](../06.00-reference/01-configuration-settings.md)
- Use case: [Searching content](../04.00-use-cases/06-searching-content.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
