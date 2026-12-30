---
title: "Seeing changes as they happen"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, use-cases]
description: "A reader keeps a page open and sees it update when its content changes."
source_sets: [entry-points, domain-model]
---

# Seeing changes as they happen

Keep an article open while someone edits it: the open page changes by itself, with no notice to dismiss and no reload to press. <!-- ^[smartdocs-web-client/code-article-live-refresh,smartdocs-web-client/code-notifications] -->

## 📚 Table of contents

- [🎯 Goal](#goal)
- [✅ Preconditions](#preconditions)
- [🔬 Flow](#flow)
- [📷 Visual walkthrough](#visual-walkthrough)
- [🔀 Alternate and failure paths](#alternate-and-failure-paths)
- [🔧 Configuration notes](#configuration-notes)
- [🧪 What proves it](#what-proves-it)
- [🔗 Related](#related)

## 🎯 Goal

- **Actors**: a reader with an open page; an author whose change starts the update <!-- ^[smartdocs-web-client/code-article-live-refresh,smartdocs-web/code-nav-change-publication] -->
- **Group**: Reading <!-- ^[smartdocs-web-client/code-article-live-refresh] -->
- **Priority**: P1, it works on any open article where changes are reported <!-- ^[smartdocs-web-client/code-article-live-refresh,smartdocs-web/code-nav-change-publication] -->
- **Outcome**: the open article shows the new text <!-- ^[smartdocs-web-client/code-article-live-refresh] -->
- **Components**: the SmartDocs host detects and announces the change, and the browser client fetches the article again <!-- ^[smartdocs-web/code-nav-article-changed,smartdocs-web-client/code-article-live-refresh] -->

## ✅ Preconditions

- The reader has an article open, and the browser is connected to the host's live channel. <!-- ^[smartdocs-web-client/code-hub-events] -->
- The host learns about the change, either because it watches the folder or because it is told after a publication. <!-- ^[smartdocs-web/code-nav-change-publication] -->
- A watched folder exists when the host starts. If it's missing, the host logs a warning and never watches it, and new pages stay missing until a restart. <!-- ^[smartdocs-web/code-live-watch-missing-root] -->

## 🔬 Flow

| Step | Action | Expected result | Event or trigger |
|---|---|---|---|
| 1 | The reader opens an article and leaves it open. <!-- ^[smartdocs-web-client/code-hub-events] --> | Once the browser is idle, it connects to the host's live channel. <!-- ^[smartdocs-web-client/code-hub-events] --> | Page load <!-- ^[smartdocs-web-client/code-hub-events] --> |
| 2 | An author saves the file in a watched folder, or publishes it. <!-- ^[smartdocs-web/code-nav-file-watcher,smartdocs-web/devops-26] --> | The host learns which file changed. <!-- ^[smartdocs-web/code-nav-change-publication] --> | File change or publication <!-- ^[smartdocs-web/code-nav-change-publication] --> |
| 3 | The host tells the readers who can see that space. <!-- ^[smartdocs-web/code-nav-article-changed] --> | The open page checks its article again at once. <!-- ^[smartdocs-web-client/code-article-live-refresh] --> | [`ArticleChanged`](../06.00-reference/03-navigation-hub-contract.md) |
| 4 | The reader carries on reading. <!-- ^[smartdocs-web-client/code-article-live-refresh] --> | The new text is in place, and the reading position and selected text are kept where they can be matched. <!-- ^[smartdocs-web-client/code-article-live-refresh] --> | No new screen |

The diagram answers one question: how does a file change reach an open page? A saved file is noticed by the host, and a publication tells the host which paths changed. The host then sends a message to open pages, and the page asks for the article again. <!-- ^[smartdocs-web/code-nav-file-watcher,smartdocs-web/devops-26,smartdocs-web/code-nav-article-changed,smartdocs-web-client/code-article-live-refresh] -->

```mermaid
flowchart TB
    Author["<i class='bi bi-person'></i> Author"]
    File["<i class='bi bi-filetype-md'></i> Watched Markdown file"]
    Workflow["<i class='bi bi-github'></i> Publish workflow"]
    Host["<i class='bi bi-server'></i> SmartDocs host"]
    Page["<i class='bi bi-browser-edge'></i> Open page"]
    Author -->|"saves"| File
    Author -->|"publishes"| Workflow
    File -->|"change is noticed"| Host
    Workflow -->|"posts changed paths"| Host
    Host -->|"announces the change"| Page
    Page -->|"asks for the article again"| Host
```

*A change reaches the open page through the host.*

## 📷 Visual walkthrough

On a local run that watches its content folder, a sample article was left open while its file was edited. Look at the changed sentence (1): the page updated without a reload. <!-- ^[smartdocs-web/code-nav-file-watcher,smartdocs-web-client/code-article-live-refresh] -->

![An open sample article with the updated planning sentence outlined](./images/sl-live-change.png)
<!-- capture: slot=sl-live-change; asset=images/sl-live-change.png; date=2026-12-30 -->

*An [open article](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor) updated after its file changed (as of 30/12/2026).*

## 🔀 Alternate and failure paths

| Situation | What happens |
|---|---|
| Counts change | Menus, counts and the footer update in place. <!-- ^[smartdocs-web-client/code-hub-events] --> |
| A folder's `metadata.yml` changes, such as a label | The whole page reloads for readers who can see that folder. <!-- ^[smartdocs-web/code-nav-metadata-reconciliation,smartdocs-web/code-nav-client-updates] --> |
| The changed article is a `.qmd` file, or everything is refreshed at once | No article change is announced, so reload the page. A full refresh happens for more than 1000 changed files, for example. <!-- ^[smartdocs-web/code-nav-article-changed,smartdocs-web/code-nav-change-publication] --> |
| The set of spaces you can see changes, or the host asks for a refresh | The whole page reloads. <!-- ^[smartdocs-web-client/code-hub-events] --> |
| The connection drops | After a short drop the browser reconnects and reloads the page. It stops trying after about 40 seconds, so reload the page yourself after a longer outage. <!-- ^[smartdocs-web/code-nav-client-updates,smartdocs-web-client/code-13] --> |
| The live channel can't connect | Pages still load; they just don't receive live updates. <!-- ^[smartdocs-web-client/code-14] --> |
| The host's folder watcher fails | The host drops everything it has cached. Some failures also end watching for that space. <!-- ^[smartdocs-web/code-nav-file-watcher] --> |

## 🔧 Configuration notes

For a space read from a folder, set `FileSystem:WatchForChanges` to turn watching on; it is off by default. <!-- ^[smartdocs-web/code-nav-file-watcher,smartdocs-web-shared/configuration-space-storage-fields] --> Files and folders whose names start with a dot are ignored. <!-- ^[smartdocs-web/code-nav-file-watcher] -->

For published content, the publish workflow tells the host which paths changed. If every attempt to tell it fails, the workflow run fails even though the content is already stored. <!-- ^[smartdocs-web/devops-26] -->

## 🧪 What proves it

The figure above shows one update on a local run. <!-- ^[smartdocs-web-client/code-article-live-refresh] --> It shows the watched-folder route, not the publication route. <!-- ^[smartdocs-web/code-nav-file-watcher] -->

## 🔗 Related

- [Navigation hub contract](../06.00-reference/03-navigation-hub-contract.md) — the messages the host sends
- [Reading local folders on the desktop](09-reading-local-folders.md) — the same behaviour for your own files
- [Publishing content](03-publishing-content.md) — how published changes are announced
- [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md) — what to do when a published page stays old

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.60-doc-use-case@3.0.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/configuration.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
