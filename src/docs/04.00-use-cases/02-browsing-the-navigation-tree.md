---
title: "Browsing the navigation tree"
author: "Dario Airoldi"
date: "2026-08-18"
description: "A reader expands the sidebar and the tree is discovered as they go."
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
  gates: "pass"
  open_gaps: 0
-->

# Browsing the navigation tree

The sidebar shows how the content is organised, so a reader can open folders, find an article and see how many articles a folder holds. This page follows that goal from the reader's side.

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
- **Goal**: find an article by walking the content's folders
- **Components involved**: the host (`smartdocs-web`), the browser client (`smartdocs-web-client`) and the shared library (`smartdocs-web-shared`) <!-- ^[smartdocs-web-shared/code-01] -->

## ✅ Preconditions

- The application is running and a space, a mounted set of content, is configured. <!-- ^[smartdocs-web-shared/code-23] -->
- The reader's browser has loaded the WebAssembly client. <!-- ^[smartdocs-web-client/code-01] -->

## 🔬 Flow

| Step | Action | Expected result | Screen |
|---|---|---|---|
| 1 | Open the site. | The sidebar shows the top level of the current space, the mounted set of content being read. <!-- ^[smartdocs-web-client/code-space-scope] --> | [Sidebar](#visual-walkthrough) |
| 2 | Open a folder with its arrow. | Its contents load the first time it opens; the arrow only expands or collapses. <!-- ^[smartdocs-web-client/code-tree-behaviour] --> | [Sidebar](#visual-walkthrough) |
| 3 | Select the name of a closed folder. On an open folder, the name only closes it. | The folder opens, with its first article or its own page. <!-- ^[smartdocs-web-client/code-tree-behaviour] --> | No new screen |
| 4 | Look at the sidebar footer. | It shows the article count of the current section, the total and the count of the current space. <!-- ^[smartdocs-web-client/code-15] --> | [Footer](#visual-walkthrough) |
| 5 | Type in **Filter menu…** to narrow by name. | Up to 200 entries whose text or path match are listed; `Escape` clears the box. <!-- ^[smartdocs-web-client/code-tree-filter] --> | [Sidebar](#visual-walkthrough) |

The filter works on names and paths only. To search inside articles, use the separate **Search** button in the top bar. <!-- ^[smartdocs-web-client/code-search-shortcut] -->

## 🏁 Expected outcome

The reader reaches the wanted article through the tree. The tree follows the folders, with a few rules a reader can notice:

- A folder with subfolders or several articles is a section; a folder with a single article becomes a direct link. <!-- ^[smartdocs-web/code-25] -->
- Numbered folders come in number order, a `metadata.yml` file can set a folder's order, and articles are ordered by file name. <!-- ^[smartdocs-web-shared/code-nav-order] -->
- Folders marked `hidden` and articles marked `publish: false` or `draft: true` aren't listed. <!-- ^[smartdocs-web/code-26,smartdocs-web/code-22] --> One exception: a folder's only `index.md` or `readme.md` stays in the menu even when so marked; to remove it, set `hidden: true` in the folder's `metadata.yml`. <!-- ^[smartdocs-web/code-43,smartdocs-web/code-45] -->
- The tree lists only what this reader may see. <!-- ^[smartdocs-web/code-49] -->

The menu updates by itself when content changes: the host pushes new folder records to open browsers, which update menus and counts. <!-- ^[smartdocs-web-client/code-hub-events] --> Some changes reload the whole page instead. <!-- ^[smartdocs-web-client/code-hub-events] -->

## ⚙️ Configuration notes

| Setting | Effect on browsing | Example |
|---|---|---|
| `label` and `order` in a folder's `metadata.yml` | Set the folder's name and position in the menu. <!-- ^[smartdocs-web/code-27] --> | `order: 2` |
| `Site:AssetFolders` | Names extra folders to keep out of navigation. <!-- ^[smartdocs-web/code-24] --> | `["diagrams"]` |
| `FileSystem:WatchForChanges` of a space | Watches a local folder so that saved changes reach open pages. <!-- ^[smartdocs-web/code-nav-file-watcher] --> | `true` |

For a space in cloud storage, changes are announced by a publication instead; see [Publishing content](03-publishing-content.md). The [navigation rules](../06.00-reference/06-navigation-rules.md) give the exact ordering and exclusion rules.

## 📷 Visual walkthrough

On a local run over a copy of this documentation, the **Use cases** folder is expanded. The footer (1) reads "Use cases: 9 articles", and the line under it shows a total of 74 articles. The numbers are those of the content at the time of the capture.

![Sidebar with the Use cases folder expanded and the footer reading Use cases: 9 articles](./images/sl-nav-counts.png)
<!-- capture: slot=sl-nav-counts; asset=images/sl-nav-counts.png; date=2026-12-30 -->

*The [sidebar](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor) with a folder expanded and its count in the footer (as of 30/12/2026).*

Counts can arrive after the menu itself, because the host computes them folder by folder. <!-- ^[smartdocs-web/code-nav-count-folding] -->

## 🔀 Alternate and failure paths

| Situation | What happens |
|---|---|
| A count isn't yet known | It shows as `…`, a partial count shows as `≥ N`, and a complete count shows as `N`. <!-- ^[smartdocs-web/code-32] --> |
| The live connection drops | After a short drop the browser reconnects and reloads the page. It stops trying after about 40 seconds, so reload the page yourself after a longer outage. <!-- ^[smartdocs-web/code-nav-client-updates,smartdocs-web-client/code-13] --> |
| The live connection can't be made | The page still renders, and menus are still loaded over the Hypertext Transfer Protocol (HTTP). <!-- ^[smartdocs-web-client/code-14] --> |
| The window is narrower than 820 pixels | The sidebar collapses to a column of icons. <!-- ^[smartdocs-web-client/code-tree-behaviour] --> |
| A folder is one the reader may not see | It answers like a folder that doesn't exist. <!-- ^[smartdocs-web/security-26] --> |
| The reader's sign-in session expires | The host closes the live connection and the browser reconnects as an anonymous reader. <!-- ^[smartdocs-web/security-38] --> |

## 🧪 What proves it

The repository's check sources declare a check group for navigation; no run of it is claimed here. <!-- ^[smartdocs-web-shared/code-47] --> A manual run on a local host on 2026-11-02 observed that a hidden folder's listing matched a nonexistent one. <!-- ^[smartdocs-web/security-37] -->

## 🔗 Related

- [System architecture](../03.00-architecture/01-system-architecture.md) — the parts behind the menu and its counts
- [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md) — the navigation requests
- [Navigation hub contract](../06.00-reference/03-navigation-hub-contract.md) — the messages that update an open page
- [Folder metadata schema](../06.00-reference/04-folder-metadata-schema.md) — the settings in `metadata.yml`
- [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md) — what to do when the site misbehaves
