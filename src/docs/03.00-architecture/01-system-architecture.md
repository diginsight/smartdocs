---
title: "System architecture"
author: "Dario Airoldi"
date: "2026-08-18"
description: "The whole of Diginsight SmartDocs — who it talks to, which parts make it up, and the decisions that shaped them."
source_sets:
  - composition-root
  - entry-points
  - domain-model
  - settings-sources
  - deployment-descriptor
  - authn-authz-surface
  - options-model
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.21-doc-system-architecture@1.0.0"
  evidence:
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/configuration.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/data.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/environment.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/devops.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web-client/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web-shared/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-authorization/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-content/data.md"
      observed: "2026-12-30"
    - dossier: "_evidence/prerender-tool/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/desktop-installer/code.md"
      observed: "2026-12-30"
  gates: "pass"
  open_gaps: 0
-->

# System architecture

This page shows the whole of SmartDocs: who uses it, which parts make it up and how they work together. Read it first, so you can place any other page of this chapter.

## 📚 Table of contents

- [🎯 Purpose and context](#purpose-and-context)
- [🧭 System context](#system-context)
- [🧱 Structure](#structure)
- [🔀 Key flows](#key-flows)
- [📈 How it scales](#how-it-scales)
- [🔗 Dependencies](#dependencies)
- [🛡️ Cross-cutting structure](#cross-cutting-structure)
- [💡 Design decisions](#design-decisions)
- [🏗️ Physical placement](#physical-placement)
- [🔗 Related](#related)

## 🎯 Purpose and context

Diginsight SmartDocs renders Markdown files as documentation: dynamically, at hyper scale and from several sources. Readers browse a menu that mirrors the folders, read pages and search them; authors only save or publish files. <!-- ^[smartdocs-web/data-01,smartdocs-web/code-23,smartdocs-web/code-search-corpus] -->

The central design commitment is that a page doesn't need a site build: it can be turned into HyperText Markup Language (HTML) when it's first requested, and the menu is discovered level by level as it's browsed. <!-- ^[smartdocs-web/code-render-on-demand,smartdocs-web/code-23] --> Most of the architecture follows from doing that work on demand and then avoiding doing it twice. It's also what lets people write and read at the same time, and what keeps a [very large site](#how-it-scales) as quick to read as a small one.

## 🧭 System context

Readers use a web browser. Content lives in a local folder or in Azure Blob Storage, separately for each *space*, which is one independently configured set of content mounted in the site. <!-- ^[smartdocs-web/data-mounted-namespace,smartdocs-web/code-08] --> Sign-in, a shared cache store and a message service are optional. In the diagram, dashed arrows are optional connections.

```mermaid
flowchart TB
    Reader["<i class='bi bi-person'></i> Reader"]
    Publisher["<i class='bi bi-person'></i> Author or publisher"]
    System["<i class='bi bi-server'></i> SmartDocs"]
    Identity["<i class='bi bi-key'></i> Identity provider"]
    Store[("<i class='bi bi-cloud'></i> Content folder or Blob storage")]
    Companions[("<i class='bi bi-database'></i> Redis and Service Bus")]

    Reader -->|"reads and searches"| System
    Publisher -->|"publishes files"| Store
    Publisher -->|"reports changed paths"| System
    System -->|"reads content"| Store
    System -.->|"sends readers to sign in"| Identity
    System -.->|"shares cache changes"| Companions
```

*Who and what SmartDocs talks to.*

A publisher of Blob content can report changed paths to the running site, which then refreshes what it holds. <!-- ^[smartdocs-content/data-16,smartdocs-web/data-content-ingress] --> Sign-in uses Microsoft Entra when a client identifier is configured. <!-- ^[smartdocs-web/configuration-28,smartdocs-web/configuration-40] --> Redis and Azure Service Bus are used only when configured. <!-- ^[smartdocs-web/configuration-19,smartdocs-web/configuration-20] -->

## 🧱 Structure

The product is a server application (the *host*) and an application that runs in the reader's browser, with a library they both use. <!-- ^[_discovery:application-project-dependencies] --> A small contracts library lets a separately built role provider supply reader roles. <!-- ^[smartdocs-authorization/code-contracts-project,smartdocs-authorization/code-module-interface] --> The diagram shows only what passes between parts while the site runs; the two libraries are code the parts are built with, so only the first table lists them.

```mermaid
flowchart TB
    Client["<i class='bi bi-browser-edge'></i> Browser client"]
    Host["<i class='bi bi-server'></i> SmartDocs host"]
    Plugin["<i class='bi bi-people'></i> Role provider"]
    Store[("<i class='bi bi-cloud'></i> Content storage")]

    Client <-->|"requests, pages and live updates"| Host
    Host <-->|"reads Markdown, assets and settings"| Store
    Host <-.->|"sends the reader, gets role names"| Plugin
```

*What the parts exchange while SmartDocs runs; the dashed links apply only with a role provider, at sign-in.*

| Part | Responsibility |
|---|---|
| [Host](02-host-application.md), `Diginsight.SmartDocs.Web` | Serves content, menus and search, decides what each reader may see, and renders the first view of a page <!-- ^[smartdocs-web/code-01,smartdocs-web/code-05,smartdocs-web/code-46] --> |
| [Browser client](03-browser-client.md), `Diginsight.SmartDocs.Web.Client` | Runs the interactive application in the browser with WebAssembly <!-- ^[smartdocs-web-client/code-01,smartdocs-web-client/code-15] --> |
| [Shared library](04-shared-library.md), `Diginsight.SmartDocs.Web.Shared` | Carries the rendering, navigation, search and space types used on both sides <!-- ^[smartdocs-web-shared/code-01,smartdocs-web-shared/code-search-types] --> |
| `Diginsight.SmartDocs.Authorization.Abstractions` | Defines what a role provider must implement <!-- ^[smartdocs-authorization/code-role-provider-interface,smartdocs-authorization/code-module-interface] --> |
| Content storage | Holds each space's Markdown, assets and folder settings <!-- ^[smartdocs-web/data-01,smartdocs-web/data-mounted-namespace] --> |

The next table gives the run-time exchanges in words, with their protocols.

| From | To | What passes |
|---|---|---|
| Browser client | Host | Requests over Hypertext Transfer Protocol (HTTP) for pages, menus and search <!-- ^[smartdocs-web-client/code-02,smartdocs-web-client/code-article-fetch,smartdocs-web-client/code-12,smartdocs-web-client/code-search-server] --> |
| Host | Browser client | Live-update messages over a SignalR connection that the client opens <!-- ^[smartdocs-web/code-nav-hub-contract,smartdocs-web-client/code-hub-events] --> |
| Host | Content storage | Reads of content, per space <!-- ^[smartdocs-web/code-08,smartdocs-web/data-content-ingress] --> |
| Host | Role provider | At sign-in, the signed-in reader goes in and role names come back <!-- ^[smartdocs-authorization/code-signin-hook,smartdocs-authorization/code-provider-input,smartdocs-authorization/code-role-provider-interface] --> |

The repository's automation publishes no NuGet package, including the role provider contracts. <!-- ^[smartdocs-web/devops-no-package-publication] --> If you build a role provider, build it against the source of the host you deploy, and see the [role provider extension contract](../06.00-reference/11-role-provider-contract.md).

Two related programs sit beside the product. A command-line tool can render pages and build a search index before publication. <!-- ^[prerender-tool/code-command-line,prerender-tool/code-generate-output,prerender-tool/code-search] --> A Windows installer packages the host as [SmartDocs Desktop](09-desktop-viewer.md), a viewer for local folders. <!-- ^[desktop-installer/code-payload,desktop-installer/code-context-menu] -->

## 🔀 Key flows

### Serving a page

The host finds the file behind an address by trying a fixed list of names, checks that the reader may see the file it selected, and returns the rendered page. A refusal is final: it never tries another file instead. <!-- ^[smartdocs-web/code-render-route-candidates,smartdocs-web/code-20] --> [Rendering](06-rendering.md) follows a page from Markdown to the screen, and [the host](02-host-application.md) follows one request.

### Reader access

Each space combines the site's default requirement, the deployment's minimum and its own access policy; a reader needs every required permission. <!-- ^[smartdocs-web/code-47] --> Reader-specific filtering happens on each response, while shared caches hold content facts. <!-- ^[smartdocs-web/code-46,smartdocs-web/code-cache-reader-verdicts] --> [Authentication and access](08-authentication-and-access.md) explains the decision, including role providers.

### Building the sidebar

The menu is never built whole. The host builds **one level** at a time: it lists a folder, reads each child's settings or heading concurrently, drops what the rules exclude, classifies the rest and sorts them. <!-- ^[smartdocs-web/code-23,smartdocs-web/code-24,smartdocs-web/configuration-12] --> A folder with subfolders or several articles becomes a section; a folder with a single article collapses into a direct link; an empty one disappears. <!-- ^[smartdocs-web/code-25] --> The [shared library](04-shared-library.md) has a worked example.

### Keeping counts honest

The article count under a folder can't be known without walking it, which the on-demand menu avoids. SmartDocs therefore says when it doesn't know yet.

```mermaid
stateDiagram-v2
    [*] --> None
    None --> Partial: some children counted
    Partial --> Complete: whole subtree counted
    None --> Complete: small subtree counted at once
    Complete --> [*]
```

*How much is known about a folder's article count.*

A count shows as `…` while nothing is known, `≥ N` while only a minimum is known and `N` once complete; an unknown count never shows as zero. <!-- ^[smartdocs-web/code-32] --> Totals include only what the reader may see, and updated counts are pushed to the browser. <!-- ^[smartdocs-web/code-50,smartdocs-web/code-52,smartdocs-web-client/code-07] -->

### Search and changes

Where a space enables it, search finds passages from a per-space index; see [Search](07-search.md). <!-- ^[smartdocs-web/code-search-enablement,smartdocs-web/code-search-database] --> When content changes, the host drops the affected cached entries and tells connected browsers; see [Caching and invalidation](05-caching-and-invalidation.md). <!-- ^[smartdocs-web/code-nav-change-publication] -->

## 📈 How it scales

The work for one reader doesn't depend on how many articles a site holds. A request reads one menu level or one article, and the host reuses what it has already read. <!-- ^[smartdocs-web/code-23,smartdocs-web/code-render-on-demand,smartdocs-web/code-cache-registration] --> The work that needs every article runs in the background: counting them for the footer, and building a search index for each space. <!-- ^[smartdocs-web/code-nav-count-folding,smartdocs-web/code-search-corpus] -->

This table compares two generated libraries on one laptop. They were measured on 30 December 2026 with a release build, and with logging and telemetry turned off.

| What was measured | 1,000 articles | 100,000 articles |
|---|---|---|
| Open an article nobody has opened yet | 7 to 11 ms <!-- ^[smartdocs-web/environment-scale-comparison] --> | 7 to 9 ms <!-- ^[smartdocs-web/environment-scale-comparison] --> |
| Open a menu folder nobody has opened yet | 23 to 27 ms <!-- ^[smartdocs-web/environment-scale-comparison] --> | 18 to 19 ms <!-- ^[smartdocs-web/environment-scale-comparison] --> |
| First page sent to the browser | 104 KB <!-- ^[smartdocs-web/environment-scale-comparison] --> | 104 KB <!-- ^[smartdocs-web/environment-scale-comparison] --> |
| Count all articles, in the background | 4 to 7 s <!-- ^[smartdocs-web/environment-scale-comparison] --> | 1.5 to 3 min <!-- ^[smartdocs-web/environment-scale-comparison,smartdocs-web/environment-scale-limits] --> |
| Build the search index, in the background | 2 s <!-- ^[smartdocs-web/environment-scale-comparison] --> | 5 min <!-- ^[smartdocs-web/environment-scale-comparison] --> |
| Memory of the host, after both | 185 MB <!-- ^[smartdocs-web/environment-scale-comparison] --> | 2.4 GB <!-- ^[smartdocs-web/environment-scale-comparison] --> |

What a reader waits for stays the same; the background work and the memory grow. In the picture, the footer counts 100,000 articles (1), while the menu holds only the folders that are open (2).

![An article deep in a large library, with 100,000 articles counted in the footer](../images/sl-many-articles.png)

*The [reading view](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor) over 100,000 generated articles (as of 30/12/2026).*

Plan for these effects before you run a very large site.

| On a very large site | What to do |
|---|---|
| **Memory limits the background work.** With 1 GB for 100,000 articles, pages still opened in about 24 ms, but the count stopped. With 2 GB it finished. <!-- ^[smartdocs-web/environment-scale-limits] --> | Give the host at least 2 GB for 100,000 articles, and more if it also builds the search index. |
| **Console logging costs time.** It's on in the base settings, and it raised the time to open an article from about 10 to 90 ms. <!-- ^[smartdocs-web/environment-scale-limits] --> | Set `Observability:ConsoleEnabled` to `false` where speed matters. |
| **Filter menu…** loads the list of all articles: 22 MB for 100,000, and almost two minutes the first time. <!-- ^[smartdocs-web/environment-scale-limits] --> | Use **Search** instead. Most queries took about 15 ms; a phrase found in every article took 1.4 s. <!-- ^[smartdocs-web/environment-scale-comparison] --> |
| **Two limits apply to each space**: a search index of 512 mebibytes (MiB) unless you raise it, and a sealed storage release that lists roughly 80,000 files at most. <!-- ^[smartdocs-web/environment-scale-limits] --> | Divide a very large library into several spaces. |

## 🔗 Dependencies

| Depends on | For | Nature |
|---|---|---|
| Markdig | Markdown to HTML, including front matter and Mermaid diagrams | rendering <!-- ^[smartdocs-web-shared/code-17] --> |
| SQLite | The search index | embedded <!-- ^[smartdocs-web/code-deps-web-packages,smartdocs-web/code-search-database] --> |
| Diginsight libraries | Diagnostics, parallel work and SmartCache | cross-cutting <!-- ^[smartdocs-web/code-deps-diginsight-packages,smartdocs-web/code-cache-registration] --> |
| OpenTelemetry | Trace and metric export | cross-cutting <!-- ^[smartdocs-web/configuration-14] --> |
| Azure Blob Storage | Content storage for spaces configured to use it | external <!-- ^[smartdocs-web/data-05,smartdocs-web/data-06] --> |
| Azure Service Bus | Cache invalidation between host instances | external, optional <!-- ^[smartdocs-web/configuration-19] --> |
| Redis | A second-level cache store | external, optional <!-- ^[smartdocs-web/configuration-20] --> |
| Microsoft Entra | Reader sign-in | external, optional <!-- ^[smartdocs-web/configuration-28,smartdocs-web/configuration-40] --> |

SmartDocs has no database server: the files are the source of truth, and the search index and stored renderings are derived from them. <!-- ^[smartdocs-web/data-01] --> [Sources and storage](10-sources-and-storage.md) describes where content comes from and how it's laid out.

## 🛡️ Cross-cutting structure

| Concern | Decides | Enforces | Carries |
|---|---|---|---|
| Authentication | The identity provider, when sign-in is enabled | The host | A session cookie with a fixed lifetime <!-- ^[smartdocs-web/code-54,smartdocs-web/data-reader-session-state] --> |
| Authorization | Each space's access policy, applied to the reader's roles | The host; the browser decides nothing | Role claims in the session <!-- ^[smartdocs-web/code-47,smartdocs-web-client/code-access-boundary,smartdocs-authorization/code-permission-authority] --> |

## 💡 Design decisions

**Render on demand rather than build a site.** Publishing a Markdown file is enough for it to be rendered when requested. <!-- ^[smartdocs-web/code-render-on-demand] --> Stored renderings can be read instead, and are off by default. <!-- ^[smartdocs-web/code-render-stored-read] --> The price is work at request time, so caching is always registered. <!-- ^[smartdocs-web/code-cache-registration,smartdocs-web/configuration-09] -->

**One cache over all spaces.** Each space has its own physical source, all are joined into one path namespace, and one cache sits in front of it. <!-- ^[smartdocs-web/code-09,smartdocs-web/data-11] --> The mount segment in the path keeps two spaces' `index.md` files apart. <!-- ^[smartdocs-web/data-12] -->

**Optional companions are enabled by configuration.** Service Bus needs both a connection string and a topic name; Redis needs a configuration string. <!-- ^[smartdocs-web/configuration-19,smartdocs-web/configuration-20] --> Each host instance uses its own Service Bus subscription name, generated at startup, so every instance receives invalidations. <!-- ^[smartdocs-web/configuration-19] -->

**Fail early on broken configuration.** The host refuses to start without a `Site` section. <!-- ^[smartdocs-web/code-06,smartdocs-web/code-startup-configuration-failures] -->

**Keep resource identity out of the repository.** The public settings declare no spaces; each environment supplies where its content is stored. <!-- ^[smartdocs-web/configuration-07,smartdocs-web/configuration-26] --> A space's identifier, mount point and presentation can come from the `space` block of its root `metadata.yml`, and configured values win. <!-- ^[smartdocs-web/code-space-compose-precedence] -->

## 🏗️ Physical placement

Two deployments host the application on Azure App Service as self-contained Windows builds. <!-- ^[smartdocs-web/environment-01,smartdocs-web/environment-03,smartdocs-web/environment-05,smartdocs-web/environment-06] --> The documentation deployment reads Blob content through its managed identity. <!-- ^[smartdocs-web/environment-08,smartdocs-web/environment-10] --> The repository holds no infrastructure-as-code definition for these resources. <!-- ^[_discovery:stack-profile] --> [The host](02-host-application.md) shows where each part runs, and [Physical architecture](../05.00-infrastructure/03-physical-architecture.md) lists the resources of the two reference environments.

## 🔗 Related

- Read next: [The host](02-host-application.md), then [the browser client](03-browser-client.md) and [the shared library](04-shared-library.md)
- By topic: [Caching and invalidation](05-caching-and-invalidation.md), [Rendering](06-rendering.md), [Search](07-search.md), [Authentication and access](08-authentication-and-access.md), [Desktop viewer](09-desktop-viewer.md) and [Content sources, storage and dependencies](10-sources-and-storage.md)
- Reference: [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md)
- Use case: [Reading a document](../04.00-use-cases/01-reading-a-document.md)
