---
title: "The browser client — Diginsight.SmartDocs.Web.Client"
author: "Dario Airoldi"
date: "2026-08-18"
description: "What runs in the browser, how it reaches the server, and what state it owns."
source_sets:
  - composition-root
  - entry-points
  - domain-model
  - pipeline-definition
  - authn-authz-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - dossier: "_evidence/smartdocs-web-client/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web-client/configuration.md"
      observed: "2026-08-18"
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/devops.md"
      observed: "2026-08-18"
    - dossier: "_evidence/smartdocs-web-shared/code.md"
      observed: "2026-12-30"
  gates: "pass"
  open_gaps: 0
-->

# The browser client — Diginsight.SmartDocs.Web.Client

The browser client is what runs on your device when you read a SmartDocs site. This page shows how it's put together, what it does itself and what it always asks the host for. <!-- ^[smartdocs-web-client/code-01] -->

## 📚 Table of contents

- [🎯 Purpose and context](#purpose-and-context)
- [🧱 Structure](#structure)
- [🔀 Key flows](#key-flows)
- [🔗 Dependencies](#dependencies)
- [🧭 Design decisions](#design-decisions)
- [🏗️ Physical placement](#physical-placement)
- [🔗 Related](#related)

## 🎯 Purpose and context

The client shows the menus and the article, moves between pages without reloading and lets you search. It ships inside the host's published output, and the host adds its pages to its own routes. <!-- ^[smartdocs-web-client/code-01,smartdocs-web-client/code-15,smartdocs-web-client/code-10,smartdocs-web-client/code-search-dialog] -->

The first view arrives already rendered by the host, together with the data behind it. The client restores that data and takes over, then asks the host for whatever comes next. <!-- ^[smartdocs-web-client/code-startup-prerender,smartdocs-web-client/code-startup-restore] -->

```mermaid
flowchart TB
    Start["<i class='bi bi-gear'></i> Startup data from the host"]
    Layout["<i class='bi bi-browser-edge'></i> Screen layout"]
    Pages["<i class='bi bi-filetype-md'></i> Page fetcher"]
    Menus["<i class='bi bi-folder2-open'></i> Menu provider"]
    Live["<i class='bi bi-broadcast'></i> Live updates"]
    Search["<i class='bi bi-search'></i> Search overlay"]
    Host["<i class='bi bi-server'></i> SmartDocs host"]

    Start -->|"fills the first view"| Layout
    Layout -->|"opens an article"| Pages
    Layout -->|"expands a folder"| Menus
    Layout -->|"listens"| Live
    Layout -->|"opens search"| Search
    Pages -->|"asks for pages"| Host
    Menus -->|"asks for levels"| Host
    Live -->|"holds a connection"| Host
    Search -->|"asks for results or an index"| Host
```

*How the browser application is put together.*

## 🧱 Structure

| Part | Responsibility |
|---|---|
| `Program.cs` | Registers services and restores the startup data <!-- ^[smartdocs-web-client/code-05,smartdocs-web-client/code-startup-restore] --> |
| `Routes.razor` and `ContentPage` | Send every address to the content page <!-- ^[smartdocs-web-client/code-08,smartdocs-web-client/code-09] --> |
| `HttpContentSource` | Gets rendered pages and raw content from the host <!-- ^[smartdocs-web-client/code-04,smartdocs-web-client/code-11] --> |
| `HttpNavProvider` | Gets menu levels and keeps them in memory <!-- ^[smartdocs-web-client/code-06,smartdocs-web-client/code-12] --> |
| `NavHubClient` | Receives live updates <!-- ^[smartdocs-web-client/code-13,smartdocs-web-client/code-hub-events] --> |
| `Layout/` | Top bar, menus, contents pane, search overlay and footer <!-- ^[smartdocs-web-client/code-15] --> |
| `Marker.cs` | Lets the host locate this assembly <!-- ^[smartdocs-web-client/code-10] --> |

The screen has a top bar with the brand, space switcher, **Search**, sign-in and theme controls; a row of section tabs; the menu sidebar; the article; a contents pane; and a footer with totals, article title and word count. <!-- ^[smartdocs-web-client/code-15] -->

## 🔀 Key flows

### What the browser does and what the host decides

| The browser does this itself | It always asks the host for this |
|---|---|
| Theme choice and pane widths <!-- ^[smartdocs-web-client/code-theme,smartdocs-web-client/code-local-state] --> | Which spaces, menu entries and pages this reader may see <!-- ^[smartdocs-web-client/code-access-boundary] --> |
| Expanding and filtering menus it has data for <!-- ^[smartdocs-web-client/code-tree-behaviour,smartdocs-web-client/code-tree-filter] --> | New menu levels and the article index used by the filter <!-- ^[smartdocs-web-client/code-12] --> |
| Showing a saved article at once on revisit <!-- ^[smartdocs-web-client/code-article-preview] --> | The rendered article, and whether a saved one is still current <!-- ^[smartdocs-web-client/code-article-fetch] --> |
| Searching one space with a downloaded index, when allowed <!-- ^[smartdocs-web-client/code-search-local] --> | Whether search is offered, the index itself and searches of all spaces <!-- ^[smartdocs-web-client/code-search-server] --> |
| Drawing Mermaid diagrams <!-- ^[smartdocs-web-client/code-article-enhancement] --> | Sign-in and sign-out <!-- ^[smartdocs-web-client/code-21,smartdocs-web-client/code-22] --> |

The client evaluates no roles or policies. Its sign-in state only changes what's displayed. <!-- ^[smartdocs-web-client/code-access-boundary] -->

### Reaching the server

The client's HTTP (Hypertext Transfer Protocol) client uses the address that served the application, so no server address is built into it. <!-- ^[smartdocs-web-client/code-02] --> The single content page claims `/` and every other path, so any content address resolves to a page. <!-- ^[smartdocs-web-client/code-09] -->

### Opening an article

The client asks `/_page/…` for the rendered article. If access is refused or the service is unavailable, it reloads the whole document so the host can explain. <!-- ^[smartdocs-web-client/code-article-fetch] --> When you return to an article, the saved copy shows at once and is checked after you stay for one second; up to 32 pages or 8 MiB stay in memory. <!-- ^[smartdocs-web-client/code-article-preview,smartdocs-web-shared/code-preview-cache] --> The host can switch these previews off. <!-- ^[smartdocs-web-client/code-article-preview] -->

When you save the file behind the open article and the host reports it, the article updates and keeps your reading position where it can. <!-- ^[smartdocs-web-client/code-article-live-refresh] -->

### Menus and live updates

Each menu level is requested once and kept until an explicit refresh or a failed request. <!-- ^[smartdocs-web-client/code-06] --> When the browser is idle, the client opens a SignalR connection with automatic reconnect. Updated folder records replace cached ones without a new request; a changed set of visible spaces, a refresh message or a reconnection reloads the page. <!-- ^[smartdocs-web-client/code-13,smartdocs-web-client/code-07,smartdocs-web-client/code-hub-events] --> A failed connection doesn't stop the page from working. <!-- ^[smartdocs-web-client/code-14] -->

The sidebar and tabs show only the current space. <!-- ^[smartdocs-web-client/code-space-scope] --> `Filter menu…` matches menu names and paths; it isn't article search. <!-- ^[smartdocs-web-client/code-tree-filter] -->

### Searching

Select **Search** in the top bar. The button is disabled when no space has search, and no keyboard shortcut opens it. <!-- ^[smartdocs-web-client/code-search-shortcut] --> The overlay searches one space or all visible spaces, waits briefly while you type, and lists articles with up to two passages that link to the matching section. <!-- ^[smartdocs-web-client/code-search-dialog,smartdocs-web-client/code-search-results,smartdocs-web/code-search-client-flow] -->

For one space, the host may let the browser download the index and search it locally; otherwise, or if that fails, the host runs the query. <!-- ^[smartdocs-web-client/code-search-local,smartdocs-web-client/code-search-server] --> [Search](07-search.md) follows the whole path.

### Account and appearance

The client shows the signed-in reader's name from the startup data, without rebuilding roles. <!-- ^[smartdocs-web-client/code-19] --> **Sign in** appears only when the site enables it; signing in and out are full-page round trips. <!-- ^[smartdocs-web-client/code-20,smartdocs-web-client/code-21,smartdocs-web-client/code-22] --> On narrow screens the account control keeps its icon and hides its label. <!-- ^[smartdocs-web-client/code-23] --> In SmartDocs Desktop, the top bar shows the desktop sign-in state instead. <!-- ^[smartdocs-web-client/code-desktop-signin] -->

The notification bell opens a panel that currently never receives notifications. <!-- ^[smartdocs-web-client/code-notifications] -->

## 🔗 Dependencies

| Depends on | Direction | Protocol or form |
|---|---|---|
| [Shared library](04-shared-library.md) | Outbound | Project reference for state and navigation types <!-- ^[smartdocs-web-client/code-05,smartdocs-web-client/code-18] --> |
| [Host](02-host-application.md) | Outbound requests, inbound live updates | HTTP and SignalR on the same origin <!-- ^[smartdocs-web-client/code-02,smartdocs-web-client/code-13] --> |

## 🧭 Design decisions

**No settings file of its own.** The client project declares no `appsettings` file. <!-- ^[smartdocs-web-client/configuration-01] --> Branding, spaces and themes arrive as data from the host. <!-- ^[smartdocs-web-client/configuration-03] -->

**Little is kept on the device.** Only theme choices and two pane widths go to browser storage; saved articles, menu levels and search indexes stay in memory. <!-- ^[smartdocs-web-client/code-local-state] -->

**The host is the authority.** The client displays what it's given and reacts to refusals. <!-- ^[smartdocs-web-client/code-access-boundary] -->

## 🏗️ Physical placement

The client is compiled to WebAssembly <!-- ^[smartdocs-web-client/code-01] --> and carried inside the host's published output, under `wwwroot/_framework`, where the deployment workflow's compressed-file repair also acts. <!-- ^[smartdocs-web/devops-11] -->

## 🔗 Related

- Read next: [The shared library](04-shared-library.md), or [Search](07-search.md)
- Reference: [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md) and [Navigation hub contract](../06.00-reference/03-navigation-hub-contract.md)
- Use cases: [Browsing the navigation tree](../04.00-use-cases/02-browsing-the-navigation-tree.md), [Searching content](../04.00-use-cases/06-searching-content.md) and [Seeing changes as they happen](../04.00-use-cases/08-seeing-live-changes.md)
