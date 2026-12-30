---
title: "Content sources, storage and dependencies"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, architecture]
description: "Where SmartDocs content comes from, what is stored where, and which services are external."
source_sets: [composition-root, entry-points, domain-model, infrastructure-definition]
---

# Content sources, storage and dependencies

SmartDocs reads your documentation from a folder or from Azure Blob Storage, with no database server holding it. <!-- ^[smartdocs-web/data-01,smartdocs-web/data-content-ingress] --> Use this page to see how content reaches the site, what gets stored along the way and which services you might need.

## 📚 Table of contents

- [🎯 Purpose and context](#purpose-and-context)
- [📥 How content reaches the host](#how-content-reaches-the-host)
- [🧱 Entities and ownership](#entities-and-ownership)
- [🔗 Relationships and ownership](#relationships-and-ownership)
- [🧭 Data boundaries](#data-boundaries)
- [📦 Reserved storage folder](#reserved-storage-folder)
- [🌐 External dependencies](#external-dependencies)
- [🔀 Access paths](#access-paths)
- [♻️ Lifecycle](#lifecycle)
- [🕳️ Open questions](#open-questions)
- [🔗 Related](#related)

## 🎯 Purpose and context

The authored data is a tree of Markdown files, assets and `metadata.yml` files, each reached by a content key such as `guides/setup.md`. <!-- ^[smartdocs-web/data-01] --> Search indexes and stored renderings are derived from that tree. <!-- ^[smartdocs-web/data-01] -->

Each space, which is one set of documentation, has its own source: `FileSystem` or `Blob`. The host joins them into one address space. <!-- ^[smartdocs-web/data-mounted-namespace] -->

| Space setting | Where its pages appear | Example |
|---|---|---|
| Route base `/example` | Under that first segment <!-- ^[smartdocs-web/data-mounted-namespace,smartdocs-content/data-key-space-route-base] --> | `example/setup` <!-- ^[smartdocs-content/data-key-space-route-base] --> |
| Route base `/` (at most one space) | All remaining addresses <!-- ^[smartdocs-web/data-mounted-namespace,smartdocs-web/code-space-registry-validation] --> | `setup` <!-- ^[smartdocs-web/data-mounted-namespace] --> |

For example, these settings join a storage account and a folder in one site:

```json
{
  "Site": {
    "Spaces": [
      {
        "Id": "product-docs",
        "RouteBase": "/product",
        "Source": "Blob",
        "Blob": {
          "AccountUri": "<storage-account-uri>",
          "ContainerName": "product-docs"
        }
      },
      {
        "Id": "team-handbook",
        "RouteBase": "/handbook",
        "Source": "FileSystem",
        "FileSystem": {
          "RootPath": "<folder>",
          "WatchForChanges": true
        }
      }
    ]
  }
}
```

The start page of such a site lists its spaces (1), and the footer counts all their articles together (2). The picture comes from a local run over three folders.

![The start page of a site that lists three spaces, with the total number of articles](../images/sl-several-sources.png)

*The [start page](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Shared/Components/SpaceIndex.razor) of a site with three spaces (as of 30/12/2026).*

The deployment always decides where a space is stored. Its root `metadata.yml` can supply other settings the deployment leaves out. <!-- ^[smartdocs-web/data-metadata-space-bootstrap] -->

## 📥 How content reaches the host

For a folder, you edit files where the host can read them. For blob storage, a publisher uploads them and the host downloads what it needs. <!-- ^[smartdocs-web/data-content-ingress] -->

```mermaid
flowchart TB
    Author["<i class='bi bi-person'></i> Author"] -->|"edits files"| Folder["<i class='bi bi-folder2-open'></i> Local folder"]
    Author -->|"changes content"| Publisher["<i class='bi bi-github'></i> Publish workflow or publisher"]
    Publisher -->|"uploads"| Blob["<i class='bi bi-cloud'></i> Blob container"]
    Folder -->|"is read and can be watched by"| Host["<i class='bi bi-server'></i> SmartDocs host"]
    Blob -->|"is downloaded by"| Host
    Publisher -->|"reports changed paths to"| Host
```

*How content reaches the host: directly from a folder, or through a publication into a blob container.*

The host learns about changes in three ways: <!-- ^[smartdocs-web/data-content-ingress] -->

| Signal | How it works |
|---|---|
| File watcher | Notices saves in folder spaces that set `FileSystem:WatchForChanges` <!-- ^[smartdocs-web/code-nav-file-watcher] --> |
| Publication marker | A small `revision.json` file that the host checks on demand, once per space per request <!-- ^[smartdocs-web/data-publication-detection] --> |
| Invalidation request | `POST /_nav/invalidate` carries changed paths, not file contents <!-- ^[smartdocs-web/data-invalidation-request] --> |

The repository's publish workflow sends that request after it publishes. <!-- ^[smartdocs-content/data-16] --> Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[smartdocs-web/data-invalidation-request] --> The key is `Site:InvalidateApiKey`. <!-- ^[smartdocs-web/data-invalidation-request] --> For what happens next, see [Caching and invalidation](05-caching-and-invalidation.md).

## 🧱 Entities and ownership

| Entity or store | Owning component | Purpose |
|---|---|---|
| Content tree | Content set, written by authors | Markdown, assets and metadata <!-- ^[smartdocs-web/data-01] --> |
| Publication marker and release manifest | Publisher | Record which revision is current and what a release contains <!-- ^[smartdocs-web/data-publication-writers,smartdocs-web/data-release-manifest] --> |
| Stored renderings | Prerender tool (local output) or host | Ready-made page responses <!-- ^[smartdocs-web/data-local-artifact-generator,smartdocs-web/data-rendering-writeback] --> |
| Search index | Publisher for blob spaces, host for folder spaces | Section search <!-- ^[smartdocs-web/code-search-blob-artifacts,smartdocs-web/data-search-filesystem-build] --> |
| Folder metrics snapshot | Host | Article counts kept between restarts <!-- ^[smartdocs-web/data-10,smartdocs-web/data-metrics-snapshot-format] --> |
| Cache entries | Host | Articles, listings, menus and metadata <!-- ^[smartdocs-web/data-11,smartdocs-web/data-14] --> |
| Sign-in cookie | Host, held by the browser | Reader session, when sign-in is on <!-- ^[smartdocs-web/data-reader-session-state] --> |
| Layout and theme preferences | Browser | Sidebar width, contents width and theme <!-- ^[smartdocs-web/data-browser-layout-preferences,smartdocs-web/data-browser-theme-preference] --> |

The publish workflow's own steps build no search index and no stored renderings. For search on a blob space, another publisher has to supply the index. <!-- ^[prerender-tool/code-publication-public,smartdocs-web/code-search-blob-artifacts] -->

The only value in the content model that identifies a person is an article's `author` text. <!-- ^[smartdocs-web/data-15] -->

## 🔗 Relationships and ownership

| Entity or part | Relationship | Entity or part | Identity and source |
|---|---|---|---|
| Stored rendering | Application reference | Article source | Renderer identity and source key: `{render root}/{pipeline id}/{source key}.render`; `ContentSources/RenderedArtifacts.cs` <!-- ^[smartdocs-web/data-rendering-location] --> |
| Publication marker (schema 2) | Application reference, checked by digest | Release manifest | Content revision and manifest digest; `Caching/BlobPublication.cs` <!-- ^[smartdocs-web/data-publication-marker,smartdocs-web/data-release-integrity] --> |
| Release manifest | Application reference, checked by length and digest | Source and rendering files | Path, length, MD5 and SHA-256 per file; `Caching/BlobRelease.cs` <!-- ^[smartdocs-web/data-release-manifest] --> |
| Search descriptor | Application reference, checked by digest | Compressed index | SHA-256 in `search/v1/objects/{sha256}.sqlite.gz`; `Search/SearchIndexStore.cs` <!-- ^[smartdocs-web/data-search-descriptor] --> |
| Cache entry | Application reference | Content path | Entry kind, mounted path and, for blob content, publication version; `Caching/ContentPathCacheKey.cs` <!-- ^[smartdocs-web/data-12] --> |

The source files are under `src/Diginsight.SmartDocs.Web/`. MD5 and Secure Hash Algorithm 256-bit (SHA-256) are content fingerprints. <!-- ^[smartdocs-web/data-rendering-location,smartdocs-web/data-release-manifest] -->

## 🧭 Data boundaries

Content stays in its source. The host keeps working copies, the browser keeps a few settings, and the other services are optional or used only when configured. <!-- ^[smartdocs-web/data-01,smartdocs-web/data-cache-store,smartdocs-web/data-browser-layout-preferences,smartdocs-web/code-54] -->

```mermaid
flowchart TB
    Browser["<i class='bi bi-browser-edge'></i> Browser<br/>preferences, saved pages"]
    subgraph HostBox["SmartDocs host"]
        Memory[("<i class='bi bi-database'></i> Cache in memory")]
        Disk[("<i class='bi bi-database'></i> Index copies, count snapshot")]
    end
    subgraph Content["Content root: folder or blob container"]
        Tree["<i class='bi bi-filetype-md'></i> Authored files"]
        Reserved["<i class='bi bi-folder2-open'></i> .smartdocs folder"]
    end
    subgraph External["External services, when configured"]
        Redis[("<i class='bi bi-database'></i> Redis")]
        Bus["<i class='bi bi-broadcast'></i> Service Bus"]
        Identity["<i class='bi bi-key'></i> Identity provider"]
        Monitor["<i class='bi bi-clock-history'></i> Azure Monitor"]
    end
    Browser -->|"asks for pages"| HostBox
    HostBox -->|"reads"| Content
    HostBox -->|"uses"| External
```

*What is stored where, and what is external. The host's arrows summarize the access paths listed below.*

## 📦 Reserved storage folder

Each content root reserves `.smartdocs/`. It never appears as content. <!-- ^[smartdocs-web/data-reserved-folder] -->

| Inside `.smartdocs/` | Holds |
|---|---|
| `revision.json` | The publication marker <!-- ^[smartdocs-web/data-reserved-folder] --> |
| `search/v1/` | Search objects <!-- ^[smartdocs-web/data-reserved-folder] --> |
| `render/` or `renders/{revision}/` | Stored renderings <!-- ^[smartdocs-web/data-reserved-folder] --> |
| `releases/{revision}/manifest.json` | The inventory of one release <!-- ^[smartdocs-web/data-reserved-folder] --> |
| `content/{revision}/` | Content that doesn't change once released <!-- ^[smartdocs-web/data-reserved-folder] --> |

The marker has two forms. Schema 1 lists changed paths and a state of `publishing` or `ready`. Schema 2 points to a release manifest that's checked by digest. <!-- ^[smartdocs-web/data-publication-marker] --> While a publication can't be verified, the host answers with status 503 rather than serving cached content. <!-- ^[smartdocs-web/data-publication-detection,smartdocs-web/code-cache-blob-revision-check] -->

**Which layout the publish workflow writes today:** for any container with nothing under `.smartdocs/`, new ones included, it writes the marker `_smartdocs/revision.json`. A container that holds `.smartdocs/` content goes to a publisher script kept outside this repository. <!-- ^[smartdocs-content/devops-layout-selection,smartdocs-content/devops-reserved-folder-writers] --> A reader falls back to `_smartdocs/` and `.render` only when there's no `.smartdocs/` marker and it hasn't last read a release. <!-- ^[smartdocs-web/data-legacy-layout] -->

## 🌐 External dependencies

A folder-based site needs no cloud content store. <!-- ^[smartdocs-web/data-03] --> The services below come into play according to your configuration.

| Service | Needed when | What it's for |
|---|---|---|
| Azure Blob Storage | A space uses `Blob` <!-- ^[smartdocs-web/data-05] --> | Content and publication files, accessed with an Azure identity rather than an account key <!-- ^[smartdocs-web/data-06] --> |
| Redis | `Diginsight:SmartCache:Redis:Configuration` is set <!-- ^[smartdocs-web/data-cache-store,smartdocs-web/configuration-cache-keys] --> | A backing store behind the memory cache <!-- ^[smartdocs-web/data-cache-store] --> |
| Azure Service Bus | A connection setting and a topic name are both set <!-- ^[smartdocs-web/data-cache-message-bus] --> | Sends cache invalidations between host copies <!-- ^[smartdocs-web/data-cache-message-bus] --> |
| Identity provider | `AzureAd:ClientId` is set <!-- ^[smartdocs-web/code-54] --> | Reader sign-in <!-- ^[smartdocs-web/code-54] --> |
| Azure Monitor | A connection string is configured <!-- ^[smartdocs-web/configuration-telemetry-keys,smartdocs-web/code-obs-document-sampling] --> | Receives telemetry <!-- ^[smartdocs-web/configuration-telemetry-keys] --> |

A role provider can add its own way of finding a reader's roles at sign-in. <!-- ^[smartdocs-web/code-106] --> See [Authentication and access](08-authentication-and-access.md). SmartDocs Desktop also needs Microsoft Edge; see [Desktop viewer](09-desktop-viewer.md). <!-- ^[smartdocs-web/code-desktop-window] -->

## 🔀 Access paths

| Component | Operation | Store or entity |
|---|---|---|
| Host | Read | Content tree, through one cached view over all spaces <!-- ^[smartdocs-web/data-02,smartdocs-web/data-11] --> |
| Host | Read | Publication marker and search objects, directly from the blob container <!-- ^[smartdocs-web/data-02] --> |
| Host | Optional write | Stored renderings, never into an immutable release <!-- ^[smartdocs-web/data-rendering-writeback] --> |
| Host | Write | Temporary index copies and the metrics snapshot <!-- ^[smartdocs-web/data-search-local-cache,smartdocs-web/data-10] --> |
| Publisher | Write | Content files and the publication marker <!-- ^[smartdocs-web/data-content-ingress,smartdocs-web/data-publication-writers] --> |
| Deployment check | Read; later `main` can also write | Publication marker <!-- ^[smartdocs-content/devops-host-deploy-publication-check,smartdocs-web/devops-web-deploy-job] --> |
| Prerender tool | Write | A local output folder only; it uploads nothing <!-- ^[smartdocs-web/data-local-artifact-generator] --> |
| Browser | Read and write | Its own preferences in `localStorage` <!-- ^[smartdocs-web/data-browser-layout-preferences,smartdocs-web/data-browser-theme-preference] --> |

At commit `5f1ba91` the deployment check only checks. <!-- ^[smartdocs-content/devops-host-deploy-publication-check] --> On `main` as of 30 December 2026 (`935f970`), it also creates a missing marker when the stored content validates. <!-- ^[smartdocs-web/devops-web-deploy-job] -->

Test routes that create and delete articles exist only when `Testing:ContentMutationEnabled` is `true`. It's `false` by default, and you should leave it off outside testing. <!-- ^[smartdocs-web/data-test-content-writes] -->

## ♻️ Lifecycle

| Data | How long it lives |
|---|---|
| Cache entries | Change notices remove them; base settings also set a 31-day maximum age and 7-day sliding expiry <!-- ^[smartdocs-web/data-13,smartdocs-web/data-14] --> |
| Index copies | Within a disk budget; retired copies are deleted once unused <!-- ^[smartdocs-web/data-search-local-cache] --> |
| Metrics snapshot | Written to `Site:MetricsSnapshotPath`, or beside the application, and reloaded as a starting value <!-- ^[smartdocs-web/data-10,smartdocs-web/data-metrics-snapshot-format] --> |
| Sign-in cookie | A fixed lifetime that doesn't extend with use <!-- ^[smartdocs-web/data-reader-session-state] --> |
| Saved pages in the browser | Only in the tab's memory, up to 32 entries or 8 mebibytes (MiB) <!-- ^[smartdocs-web/data-browser-article-preview] --> |
| SmartDocs Desktop browser profile | Temporary; the viewer tries to delete it on close <!-- ^[smartdocs-web/data-desktop-local-state] --> |

Publication removes stored files that are no longer in the source, on both storage layouts. <!-- ^[smartdocs-content/data-14,smartdocs-content/devops-current-publish-observed] --> For a container without a `.smartdocs/` folder, the publish workflow mirrors the source: it removes remote files that are no longer staged, outside the reserved folders. <!-- ^[smartdocs-content/data-14] --> The included `Publish-ContentRevision.ps1` script handles only the `_smartdocs/` layout and removes no files itself. <!-- ^[smartdocs-web/data-legacy-marker-publisher] -->

On 30 December 2026, one run of the outside publisher script, from a later commit than this page describes, logged these steps: mark `publishing`, upload, prune stale files and empty folders, verify the source files, mark `ready`. <!-- ^[smartdocs-content/devops-current-publish-observed] -->

For storage retention, versioning and soft delete, [Physical architecture](../05.00-infrastructure/03-physical-architecture.md) lists the settings observed in the two reference environments. <!-- ^[smartdocs-web/environment-learning-storage-observed,smartdocs-web/environment-docs-storage-observed] -->

## 🕳️ Open questions

> **Not established**: as of 30 December 2026, whether the private publisher, which handles `.smartdocs/` containers, writes immutable releases, stored renderings and search indexes, and how many old releases it keeps. Its script isn't part of this repository. <!-- ^[gap] -->

## 🔗 Related

- Next: [Caching and invalidation](05-caching-and-invalidation.md)
- [Rendering](06-rendering.md) and [Search](07-search.md)
- Reference: [Spaces and site settings](../06.00-reference/10-spaces-and-site.md) and [Folder metadata schema](../06.00-reference/04-folder-metadata-schema.md)
- Infrastructure: [Physical architecture](../05.00-infrastructure/03-physical-architecture.md)
- Use case: [Publishing content](../04.00-use-cases/03-publishing-content.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.22-doc-data-architecture@1.2.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/code.md", observed: "2026-12-30"}
  gates: "pass-with-gaps"
  open_gaps: 1
-->
