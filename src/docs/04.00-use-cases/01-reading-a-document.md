---
title: "Reading a document"
author: "Dario Airoldi"
date: "2026-08-18"
description: "A reader opens a URL and gets a rendered page."
source_sets:
  - entry-points
  - domain-model
  - composition-root
  - authn-authz-surface
  - test-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.60-doc-use-case@3.0.0"
  evidence:
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/security.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web-client/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web-shared/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-content/security.md"
      observed: "2026-12-30"
  gates: "pass"
  open_gaps: 0
-->

# Reading a document

Open the address of a page and SmartDocs shows the Markdown file behind it as a formatted article, with a contents list beside it. This page follows that goal from the reader's side.

## 📚 Table of contents

- [🎯 Goal](#goal)
- [✅ Preconditions](#preconditions)
- [🔬 Flow](#flow)
- [🏁 Expected outcome](#expected-outcome)
- [⚙️ Configuration notes](#configuration-notes)
- [📷 Visual walkthrough](#visual-walkthrough)
- [🔀 Alternate and failure paths](#alternate-and-failure-paths)
- [🧪 What proves it](#what-proves-it)
- [🔗 Related](#related)

## 🎯 Goal

- **Actor**: a reader with a browser
- **Goal**: read the document published at an address
- **Components involved**: the host (`smartdocs-web`), the browser client (`smartdocs-web-client`) and the shared library (`smartdocs-web-shared`) <!-- ^[smartdocs-web-shared/code-01] -->

## ✅ Preconditions

- The application is running and the reader can reach it.
- At least one space, a mounted set of content, is configured; the host validates the spaces when it starts. <!-- ^[smartdocs-web-shared/code-23] -->
- A document exists for the address, and the reader is allowed to see its space. <!-- ^[smartdocs-web/code-route-page-guard] -->

## 🔬 Flow

The reader does two things: open an address, then move on from there. Everything else is what the reader sees in return.

| Step | Action | Expected result | Screen |
|---|---|---|---|
| 1 | Open an address, such as the site root or a link to a page. <!-- ^[smartdocs-web-client/code-09] --> | The host first decides whether this reader may proceed; a refused request shows a status page instead of the article. <!-- ^[smartdocs-web/code-route-page-guard,smartdocs-web/code-route-status-page] --> | No new screen |
| 2 | Wait for the article. | The article appears with its title; its level 2 and 3 headings form the contents list. <!-- ^[smartdocs-web-shared/code-toc-wordcount] --> | [Article view](#visual-walkthrough) |
| 3 | Select an entry in the contents list. | The page scrolls to that heading within the article. <!-- ^[smartdocs-web-client/code-article-enhancement] --> | [Article view](#visual-walkthrough) |
| 4 | Follow a link to another page. | The browser asks the host for the finished page and shows it without rendering Markdown itself. <!-- ^[smartdocs-web-client/code-04,smartdocs-web-client/code-article-fetch] --> | No new screen |
| 5 | Return to an article read earlier. | A saved copy shows at once; after one second on the article, the browser checks that it is still current. <!-- ^[smartdocs-web-client/code-article-preview] --> | No new screen |

To find the file behind an address, the host picks the space with the longest matching route base <!-- ^[smartdocs-web-shared/code-24] --> and tries the candidate file names in a fixed order: for example, `guide/setup` tries `guide/setup.md` before `guide/setup/index.md`. <!-- ^[smartdocs-web/code-render-page-candidate-order] --> The [rendering pipeline](../03.00-architecture/06-rendering.md) turns that file into the page.

## 🏁 Expected outcome

The reader sees the article for the address. <!-- ^[smartdocs-web/code-route-page-guard] --> Its title in the menu and on the browser tab comes from the `title` line in the file's front matter, the settings block at its top, or else from the first level 1 heading. <!-- ^[smartdocs-web/code-22] --> Mermaid blocks are drawn as diagrams in the browser. <!-- ^[smartdocs-web-client/code-article-enhancement] --> When the host announces that the open file changed, the view rechecks the article and keeps the reading position where it can. <!-- ^[smartdocs-web-client/code-article-live-refresh] -->

## ⚙️ Configuration notes

| Setting | Effect on reading | Example |
|---|---|---|
| `Site:ArticlePreviewEnabled` | On by default: a revisited article shows its saved copy before the check. <!-- ^[smartdocs-web/code-render-article-preview] --> | `false` |
| `Site:Authorization:AutoRedirectToSignIn` | Sends an anonymous reader straight to sign-in when a page needs it. <!-- ^[smartdocs-web/code-route-status-page] --> | `true` |

Stored renderings, which spare the host a new rendering on a first read, are a separate option and are off by default. <!-- ^[smartdocs-web/code-render-stored-read] --> The [configuration reference](../06.00-reference/01-configuration-settings.md) lists the keys.

## 📷 Visual walkthrough

The diagram shows what happens when a reader opens a page: the host checks access, finds the file, and returns the finished article, or returns a status page.

```mermaid
flowchart TB
    Reader["<i class='bi bi-person'></i> Reader"]
    Guard["<i class='bi bi-shield-lock'></i> Access check"]
    Status["<i class='bi bi-file-code'></i> Status page"]
    Host["<i class='bi bi-server'></i> SmartDocs host"]
    File["<i class='bi bi-filetype-md'></i> Markdown file"]
    Client["<i class='bi bi-browser-edge'></i> Browser client"]
    Reader -->|"opens an address"| Guard
    Guard -->|"refused or nothing there"| Status
    Guard -->|"may proceed"| Host
    Host -->|"reads or reuses"| File
    Host -->|"sends the rendered article"| Client
```

*What happens when a reader opens a page.*

On a local run over a copy of this documentation, look at the **Goal** heading (1) in the article and its entry in the contents pane (2) on the right.

![Article scrolled to its Goal heading, beside the contents pane listing the article's sections](./images/sl-article-toc.png)
<!-- capture: slot=sl-article-toc; asset=images/sl-article-toc.png; date=2026-12-30 -->

*The [article view](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor) beside the [contents pane](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/TocPane.razor) (as of 30/12/2026).*

The contents pane is open by default, and the reader can close, reopen and resize it. <!-- ^[smartdocs-web-client/code-toc-pane] -->

## 🔀 Alternate and failure paths

| Situation | What happens |
|---|---|
| Sign-in is needed | The request is answered 401, the Hypertext Transfer Protocol (HTTP) status for "sign in first"; on a private site this happens before the address is looked up. <!-- ^[smartdocs-web/code-route-page-guard] --> |
| A signed-in reader lacks permission | The request is answered 403 with a status page. <!-- ^[smartdocs-web/code-route-page-guard,smartdocs-web/code-route-status-page] --> |
| Nothing is published at the address | The request is answered 404. <!-- ^[smartdocs-web/code-route-page-guard] --> |
| The access policy or a needed sign-in isn't usable | The request is answered 503. <!-- ^[smartdocs-web/security-26] --> |
| A saved article can't be rechecked | The saved copy stays on screen and a retry is offered. <!-- ^[smartdocs-web-client/code-article-preview] --> |
| The document declares `publish: false` or `draft: true` | It is left out of navigation and search, but this is not access control. <!-- ^[smartdocs-content/security-publish-flag-not-access] --> |
| A linked image or file isn't there, or the reader can't see it | The host answers 404 in both cases. <!-- ^[smartdocs-web/code-route-content-status] --> |

## 🧪 What proves it

The repository's check sources declare check groups for rendering, navigation, article previews and search indexing. <!-- ^[smartdocs-web-shared/code-47] --> No run of them is claimed here. A manual run on a local host on 2026-11-02 observed that a protected asset answered like a nonexistent one. <!-- ^[smartdocs-web/security-37] -->

## 🔗 Related

- [System architecture](../03.00-architecture/01-system-architecture.md) — the parts involved in this flow
- [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md) — the requests behind each step
- [Article front matter](../06.00-reference/05-article-front-matter.md) — the settings block of a document
- [Browsing the navigation tree](02-browsing-the-navigation-tree.md) — how a reader finds the next page
- [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md) — what to do when a page doesn't load
