---
title: "Caching and invalidation"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, architecture]
description: "What a reader sees after an edit, what SmartDocs keeps in its caches, and what makes it drop them."
source_sets:
  - composition-root
  - settings-sources
  - options-model
  - entry-points
  - domain-model
  - authn-authz-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Caching and invalidation

SmartDocs keeps what it has already read and rendered, and drops it when it learns that the content changed. <!-- ^[smartdocs-web/code-render-on-demand,smartdocs-web/code-cache-freshness] --> This page shows what you see after an edit, what is cached and what makes it refresh.

## 📚 Table of contents

- [🎯 Purpose and context](#purpose-and-context)
- [🧱 Structure](#structure)
- [🔀 Key flows](#key-flows)
- [🔗 Dependencies](#dependencies)
- [🧭 Design decisions](#design-decisions)
- [🔗 Related](#related)

## 🎯 Purpose and context

Save an article, and the page you have open changes by itself and keeps your place where it can. <!-- ^[smartdocs-web-client/code-article-live-refresh] --> SmartDocs doesn't build a site ahead of time for this: it keeps what it has already read and rendered, and drops it when it learns that the content changed. <!-- ^[smartdocs-web/code-render-on-demand,smartdocs-web/code-cache-freshness] -->

What you see depends on what changed:

| You change | What an open page does |
|---|---|
| The text of a Markdown article, such as `guides/setup.md` | Checks the article at once and shows the new text. <!-- ^[smartdocs-web/code-nav-article-changed,smartdocs-web-client/code-article-live-refresh] --> |
| Something that changes a folder's counts, such as a new article | Updates the counts, including the total in the footer. <!-- ^[smartdocs-web/code-nav-count-folding,smartdocs-web-client/code-hub-events] --> |
| A folder's `metadata.yml`, such as its label or order | Reloads the whole page. <!-- ^[smartdocs-web/code-92,smartdocs-web-client/code-hub-events] --> |

These updates need SmartDocs to be told about the change. A watched local folder tells it on save; published content needs a notification or a new publication revision. <!-- ^[smartdocs-web/code-nav-change-publication,smartdocs-web/code-nav-file-watcher,smartdocs-web/code-nav-remote-invalidation] -->

## 🧱 Structure

### Cache layers

| Layer | What it holds | Example |
|---|---|---|
| Article records | Source, heading data, rendered page and response bytes, together <!-- ^[smartdocs-web/code-render-on-demand] --> | Kind `article-v2` for `guides/setup.md` <!-- ^[smartdocs-web/code-cache-keys] --> |
| Folder listings | What a folder contains <!-- ^[smartdocs-web/code-cache-listings-and-bypass] --> | Kind `children-v3` for `guides` <!-- ^[smartdocs-web/code-cache-keys] --> |
| Menus | Navigation levels and the flat article index <!-- ^[smartdocs-web/data-14] --> | Kinds `nav-level-v3` and `nav-index` <!-- ^[smartdocs-web/code-cache-keys] --> |
| Folder metadata | Parsed `metadata.yml` files, including a space's access policy <!-- ^[smartdocs-web/code-48,smartdocs-web/code-83] --> | Kind `metadata-v5` for `guides/metadata.yml` <!-- ^[smartdocs-web/code-cache-keys] --> |
| Folder counts | Article count, latest date and how complete they are, per folder <!-- ^[smartdocs-web/data-09,smartdocs-web/code-nav-count-folding] --> | 12 articles under `guides` |
| Search index | One database per space, in a temporary folder of each running instance <!-- ^[smartdocs-web/data-search-schema,smartdocs-web/data-search-local-cache] --> | The index of the `guides` space |
| Stored renderings (optional) | Pages rendered earlier and saved with the content <!-- ^[smartdocs-web/data-rendering-location] --> | `.smartdocs/render/<pipeline>/guides/setup.md.render` <!-- ^[smartdocs-web/code-render-artifact-format] --> |
| Browser memory | Up to 32 confirmed pages (8 MiB) and the menu levels already fetched <!-- ^[smartdocs-web/code-render-client-preview,smartdocs-web-client/code-06] --> | The article you just left |

The first four layers are entries in Diginsight SmartCache, held in the host's memory. <!-- ^[smartdocs-web/data-11,smartdocs-web/data-14,smartdocs-web/code-83,smartdocs-web/data-cache-store] --> Files other than Markdown pass through to their source. <!-- ^[smartdocs-web/code-cache-listings-and-bypass] -->

```mermaid
flowchart TB
    Watch["<i class='bi bi-folder2-open'></i> File watcher"] -->|"a file is saved"| Notify["<i class='bi bi-broadcast'></i> Change notification"]
    Call["<i class='bi bi-terminal'></i> Invalidation call"] -->|"names changed paths"| Notify
    Marker["<i class='bi bi-cloud'></i> Publication revision"] -->|"a new revision is found"| Notify
    Notify -->|"evicts the branch"| Cache[("<i class='bi bi-database'></i> Articles, listings, menus, metadata")]
    Notify -->|"recounts folders"| Counts[("<i class='bi bi-database'></i> Folder counts")]
    Notify -->|"outdates a folder's index"| Index[("<i class='bi bi-search'></i> Search index")]
    Notify -->|"sends messages"| Browser["<i class='bi bi-browser-edge'></i> Open browser tabs"]
```

*Three sources report a change; the host then drops what the change affects and tells open tabs.* <!-- ^[smartdocs-web/code-nav-change-publication,smartdocs-web/code-nav-remote-invalidation,smartdocs-web/code-cache-invalidation-rule,smartdocs-web/code-nav-count-folding,smartdocs-web/code-search-filesystem-freshness] -->

### Keys

A content cache key is the entry kind plus the mounted path, plus the publication revision for a space held in Azure Blob Storage. <!-- ^[smartdocs-web/code-cache-keys] --> The path starts with the space's mount segment, so two spaces holding `setup.md` don't collide. <!-- ^[smartdocs-web/data-12] -->

Entries hold facts about content, not answers for one reader. What a reader may see is decided on each request, and that verdict is remembered only until the request ends. <!-- ^[smartdocs-web/code-cache-reader-verdicts] -->

### Limits and expiry

Expiry is a backstop; change notification is the normal way an entry is refreshed. <!-- ^[smartdocs-web/code-cache-freshness] -->

| Setting | Base value |
|---|---|
| Read tolerance for content, missing paths, levels, structure and access policy | 31 days <!-- ^[smartdocs-web/data-13] --> |
| Sliding (idle) expiry | 7 days <!-- ^[smartdocs-web/configuration-09] --> |
| Cache size limit per instance | 64,000,000 estimated units <!-- ^[smartdocs-web/data-13] --> |
| Browser lifetime of public assets such as images | 300 seconds <!-- ^[smartdocs-web/code-route-content-status] --> |

## 🔀 Key flows

### What triggers invalidation

| Trigger | When it applies |
|---|---|
| File watcher | A space read from disk with `FileSystem:WatchForChanges`. Bursts of events are merged after 250 milliseconds. <!-- ^[smartdocs-web/code-nav-file-watcher] --> |
| `POST /_nav/invalidate` | A publisher names changed paths as JSON, for example `{"paths": ["guides/setup.md"]}`, with the header `Content-Type: application/json`; a body not declared as JSON is ignored, and with no paths everything is refreshed. <!-- ^[smartdocs-web/code-15] --> |
| Publication revision | A Blob space whose revision marker has changed. <!-- ^[smartdocs-web/data-publication-detection] --> |
| Message from another instance | Optional distributed invalidation is configured. <!-- ^[smartdocs-web/code-nav-remote-invalidation,smartdocs-web/configuration-19] --> |

A changed path drops the entries above and below it. A changed `metadata.yml` drops its whole folder. <!-- ^[smartdocs-web/code-cache-invalidation-rule] --> A call with no paths, an empty path or more than 1,000 paths flushes everything. <!-- ^[smartdocs-web/code-nav-change-publication] --> A rendering that was being read before the change is read again. <!-- ^[smartdocs-web/code-cache-invalidation-rule] -->

Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[smartdocs-web/code-15] --> The key is `Site:InvalidateApiKey`, and the publisher sends it in the `X-Invalidate-Key` header. <!-- ^[smartdocs-web/code-15] -->

### Folder indexing

Folder counts are built in the background, so a large tree doesn't hold up the first page. After the first response, or two seconds, the host seeds counts from a saved snapshot, walks the top-level folders one at a time and pushes counts to open tabs as it goes. <!-- ^[smartdocs-web/code-36] --> Later changes are folded in from the deepest folder upward, after a 400 millisecond pause. <!-- ^[smartdocs-web/code-nav-count-folding] -->

A count says how much is known: <!-- ^[smartdocs-web/code-32] -->

| Shown as | Meaning |
|---|---|
| `…` | Not known yet <!-- ^[smartdocs-web/code-32] --> |
| `≥ 12` | At least 12; part of the folder isn't counted <!-- ^[smartdocs-web/code-32] --> |
| `12` | Complete <!-- ^[smartdocs-web/code-32] --> |

The snapshot is a JavaScript Object Notation (JSON) file at `Site:MetricsSnapshotPath`, or `nav-metrics-snapshot.json` beside the application files. <!-- ^[smartdocs-web/code-37] --> It stores per-folder facts, not any reader's totals. <!-- ^[smartdocs-web/code-51,smartdocs-web/code-50] -->

### Publication revisions

A space held in Blob Storage has a `revision.json` marker that publishers write and hosts only read. <!-- ^[smartdocs-web/data-publication-marker,smartdocs-web/data-publication-writers] --> The host checks it when a request needs the space, once per space per request, so a missed notification is caught by a later request. <!-- ^[smartdocs-web/code-cache-blob-revision-check] -->

| The host finds | Result |
|---|---|
| The same revision | Cached answers stay in use. <!-- ^[smartdocs-web/code-cache-blob-revision-check] --> |
| A new revision | The listed paths, or the whole space, are dropped. <!-- ^[smartdocs-web/code-cache-blob-revision-check] --> |
| A gap in the chain of revisions | The whole space is dropped. <!-- ^[smartdocs-web/data-publication-detection] --> |
| A marker that says `publishing` or can't be read | The host answers 503 and asks the client to retry after five seconds. <!-- ^[smartdocs-web/code-cache-blob-revision-check,smartdocs-web/code-pipeline-publication-unavailable] --> |

A marker comes in two forms. The first lists changed paths. <!-- ^[smartdocs-content/data-publication-markers] --> The second (schema 2) points to a **release**: a sealed manifest that lists every source file and stored rendering with its length and digest. <!-- ^[smartdocs-web/data-release-manifest] --> Readers see only the listed files, and each download is checked against the manifest. <!-- ^[smartdocs-web/code-cache-immutable-release,smartdocs-web/data-release-integrity] -->

What publication writes, and what's still unknown about it, is covered in [Content sources, storage and dependencies](10-sources-and-storage.md#open-questions). For retention, versioning and soft delete, [Physical architecture](../05.00-infrastructure/03-physical-architecture.md) lists the storage settings observed in the two reference environments. <!-- ^[smartdocs-web/environment-learning-storage-observed,smartdocs-web/environment-docs-storage-observed] -->

### Stored renderings

With prerendering turned on for a space (it's off by default), a cold read first tries the saved rendering. It's used only when the renderer version, article and folder match; otherwise SmartDocs renders the Markdown. <!-- ^[smartdocs-web/code-render-stored-read] --> With write-back also on, a missing rendering is saved in the background, but never into a release. <!-- ^[smartdocs-web/code-render-write-back] -->

**Regenerate after an edit.** Outside a published release, a stored rendering isn't compared with the edited Markdown, so after an edit, regenerate or remove the stored rendering, then refresh the article with `POST /_nav/invalidate` or restart the host. <!-- ^[smartdocs-web/code-render-stored-read,smartdocs-web/code-15] -->

### What the browser keeps

When you return to an article, the saved copy shows at once and is checked after you stay for one second. <!-- ^[smartdocs-web-client/code-article-preview] --> Responses that depend on who you are must be rechecked, and restricted files aren't stored by the browser. <!-- ^[smartdocs-web/code-53] -->

## 🔗 Dependencies

| Depends on | Direction | Protocol |
|---|---|---|
| Diginsight SmartCache | Outbound | In-process library <!-- ^[smartdocs-web/code-cache-registration] --> |
| Azure Blob Storage, for Blob spaces | Outbound | Conditional download of the marker <!-- ^[smartdocs-web/data-publication-detection] --> |
| Redis (optional) | Outbound | Passive backing store, on when a Redis configuration is set <!-- ^[smartdocs-web/data-cache-store] --> |
| Azure Service Bus (optional) | Both | Topic messages, on when a connection string and topic are set; each process has its own subscription <!-- ^[smartdocs-web/configuration-19] --> |
| Publisher | Inbound | `POST /_nav/invalidate` <!-- ^[smartdocs-web/data-invalidation-request] --> |

## 🧭 Design decisions

| Decision | Consequence |
|---|---|
| Long tolerances with change-driven eviction <!-- ^[smartdocs-web/code-cache-freshness] --> | A folder that isn't watched and sends no notification can stay stale until expiry. <!-- ^[smartdocs-web/code-cache-freshness] --> |
| Cache content facts, then filter for each reader <!-- ^[smartdocs-web/code-cache-reader-verdicts,smartdocs-web/code-50] --> | Readers share entries, while menus and counts are composed for the reader asking. <!-- ^[smartdocs-web/code-49,smartdocs-web/code-50] --> |
| Refuse to serve a Blob space that can't be verified <!-- ^[smartdocs-web/code-cache-blob-revision-check] --> | A publication in progress shows as a short outage for that space rather than as old content. <!-- ^[smartdocs-web/code-pipeline-publication-unavailable] --> |

## 🔗 Related

- [Rendering](06-rendering.md): how Markdown becomes the page that gets cached
- [Search](07-search.md): how the search index is built and served
- [Sources and storage](10-sources-and-storage.md): where content comes from
- [Configuration settings](../06.00-reference/01-configuration-settings.md): cache and prerender keys
- [Hypertext Transfer Protocol (HTTP) endpoints](../06.00-reference/02-http-endpoints.md): the invalidation call
- [Seeing changes as they happen](../04.00-use-cases/08-seeing-live-changes.md): the live refresh from a reader's side
