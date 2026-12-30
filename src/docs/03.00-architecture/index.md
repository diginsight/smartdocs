---
title: "Architecture"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, architecture]
description: "How SmartDocs works, which layers make it up and which architecture page answers your question."
source_sets:
  - composition-root
  - entry-points
  - domain-model
  - settings-sources
  - authn-authz-surface
  - options-model
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.40-doc-chapter-overview@2.4.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Architecture

This chapter explains how SmartDocs works, from the whole system down to its parts. Use it to find the page that answers your question.

## 📚 Table of contents

- [🎯 Introduction](#introduction)
- [🗺️ Pages in this section](#pages-in-this-section)
- [🔑 Key points](#key-points)
- [🔗 Related](#related)

## 🎯 Introduction

SmartDocs renders Markdown files as documentation, dynamically, at hyper scale and from several sources, and this chapter shows you how. <!-- ^[smartdocs-web/data-01,smartdocs-web/code-23,smartdocs-web/data-mounted-namespace] --> A server program, called the *host*, reads your files and turns a page into HyperText Markup Language (HTML) when it's needed, so you don't build the site first. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-render-on-demand] --> An application in your browser then takes over and asks the host for further pages. <!-- ^[smartdocs-web/code-05,smartdocs-web-client/code-02,smartdocs-web-client/code-04] --> When the host learns that content changed, it drops what it had saved and tells the connected browsers. <!-- ^[smartdocs-web/code-nav-change-publication] -->

Four ideas shape the design:

| Idea | How the design delivers it | Explained in |
|---|---|---|
| **Dynamic**: people write and read at the same time | A page is rendered when it's opened, and a change notice refreshes the open ones. <!-- ^[smartdocs-web/code-render-on-demand,smartdocs-web/code-nav-change-publication] --> | [Rendering](06-rendering.md), [Caching and invalidation](05-caching-and-invalidation.md) |
| **Hyper-scale**: size doesn't slow a reader | A request reads one menu level or one article; counting and search indexing run in the background. <!-- ^[smartdocs-web/code-23,smartdocs-web/environment-scale-comparison] --> | [How it scales](01-system-architecture.md#how-it-scales) |
| **Multisource**: storage accounts and folders | Each space, which is one set of content, has its own source, and the host joins them. <!-- ^[smartdocs-web/data-mounted-namespace,smartdocs-web/code-09] --> | [Content sources and storage](10-sources-and-storage.md) |
| **Server and client**: one rendering in both places | The same host runs on a server or, as SmartDocs Desktop, on your own computer. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-desktop-window] --> | [Desktop viewer](09-desktop-viewer.md) |

The next picture shows the layers and which one depends on which. Each arrow starts at the part that needs the other. The dashed arrow marks an optional role provider, which you build separately to supply reader roles. <!-- ^[smartdocs-authorization/code-module-interface,smartdocs-authorization/code-module-activation] -->

<!-- diagram: dg-logical-architecture -->

```mermaid
flowchart TB
    subgraph Browser["In the browser"]
        Client["<i class='bi bi-browser-edge'></i> Browser client"]
    end
    subgraph Programs["Programs"]
        Tool["<i class='bi bi-terminal'></i> Prerender tool"]
        Host["<i class='bi bi-server'></i> SmartDocs host"]
    end
    subgraph Common["Common code"]
        Shared["<i class='bi bi-box-seam'></i> Shared library"]
        Contracts["<i class='bi bi-box-seam'></i> Role provider contracts"]
    end
    Plugin["<i class='bi bi-people'></i> Role provider"]
    Store[("<i class='bi bi-cloud'></i> Folder or Blob storage")]

    Client -->|"calls"| Host
    Tool -->|"reuses rendering"| Host
    Client -->|"builds on"| Shared
    Host -->|"builds on"| Shared
    Host -->|"builds on"| Contracts
    Plugin -.->|"implements"| Contracts
    Host -->|"reads"| Store
    Tool -->|"reads source files"| Store
```

*The logical layers of SmartDocs and who depends on whom: the browser client depends on the host, and both share one library.*

The browser client calls the host over Hypertext Transfer Protocol (HTTP), and both build on the shared library. <!-- ^[smartdocs-web-client/code-02,smartdocs-web-shared/code-01] --> The host reads each set of content from a folder or Azure Blob Storage. <!-- ^[smartdocs-web/code-08] --> It also uses the role provider contracts, a small library that says what a role provider must implement. <!-- ^[smartdocs-web/code-105,smartdocs-authorization/code-module-interface] --> The prerender tool is a command-line program that renders pages ahead of time with the host's own rendering code. <!-- ^[prerender-tool/code-command-line,prerender-tool/code-shared-renderer] -->

## 🗺️ Pages in this section

**New here? Read [System architecture](01-system-architecture.md) next.** It and this page give you the whole working model. After that, jump to your question. The table lists the whole picture first, then three pages on the main parts, four on behaviour, and two on the desktop and content storage.

| Page | Read it to find out |
|---|---|
| [System architecture](01-system-architecture.md) | How the whole system fits together, how a page and the menu are served, and why <!-- ^[smartdocs-web/code-23,smartdocs-web/code-render-on-demand] --> |
| [The host — Diginsight.SmartDocs.Web](02-host-application.md) | What the server does with a request and how it starts <!-- ^[smartdocs-web/code-01,smartdocs-web/code-46] --> |
| [The browser client — Diginsight.SmartDocs.Web.Client](03-browser-client.md) | What runs on your device and how you move between pages <!-- ^[smartdocs-web-client/code-01,smartdocs-web-client/code-15] --> |
| [The shared library — Diginsight.SmartDocs.Web.Shared](04-shared-library.md) | Which rules and types the host and browser share, including menu names and order <!-- ^[smartdocs-web-shared/code-01,smartdocs-web-shared/code-nav-labels] --> |
| [Caching and invalidation](05-caching-and-invalidation.md) | What you see after an edit, and what makes SmartDocs drop saved content <!-- ^[smartdocs-web-client/code-article-live-refresh,smartdocs-web/code-nav-change-publication] --> |
| [Rendering](06-rendering.md) | When Markdown becomes a page, and which syntax works <!-- ^[smartdocs-web/code-render-on-demand] --> |
| [Search](07-search.md) | How passages are indexed, found and ranked <!-- ^[smartdocs-web/code-search-enablement,smartdocs-web/code-search-database] --> |
| [Authentication and access](08-authentication-and-access.md) | How readers sign in and who can read each set of content <!-- ^[smartdocs-web/code-54,smartdocs-web/code-47] --> |
| [Desktop viewer](09-desktop-viewer.md) | How to read local folders privately on your own computer <!-- ^[smartdocs-web/code-01,smartdocs-web/code-desktop-target-folder] --> |
| [Content sources, storage and dependencies](10-sources-and-storage.md) | Where content comes from, what gets stored and which services you might need <!-- ^[smartdocs-web/data-01,smartdocs-web/data-content-ingress] --> |

## 🔑 Key points

- **A space is one independently configured set of content.** One site can mount several. <!-- ^[smartdocs-web/data-mounted-namespace,smartdocs-web/code-09] -->
- **Your files are the source.** Search indexes and stored renderings are derived from them, and no database server holds your documentation. <!-- ^[smartdocs-web/data-01] -->
- **The host decides who reads what.** If you declare no requirement, everyone can read the content, signed in or not. <!-- ^[smartdocs-web/code-46,smartdocs-web/code-47,smartdocs-web/configuration-34,smartdocs-web/configuration-36,smartdocs-web/code-81] -->
- **Publish only what you trust.** SmartDocs trusts the content it publishes, so give publishing rights only to people you trust. <!-- ^[smartdocs-web-shared/code-html-unsanitized] -->
- **Size doesn't change how fast an article opens.** It does change how much memory and background work a site needs. <!-- ^[smartdocs-web/environment-scale-comparison] -->
- **SmartDocs Desktop is the same host.** It serves only your computer and shows pages in its own window. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-desktop-host-configuration,smartdocs-web/code-desktop-window] -->

## 🔗 Related

- [Run SmartDocs locally](../02.00-getting-started/02-run-smartdocs-locally.md) — build and run what this chapter describes
- [Reading a document](../04.00-use-cases/01-reading-a-document.md) — the first thing a reader does, step by step
- [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md) — the exact routes of the host
- [Physical architecture](../05.00-infrastructure/03-physical-architecture.md) — where SmartDocs is deployed
- [Authentication and access control](../09.00-security/02-authentication-and-access-control.md) — how readers and content are protected
