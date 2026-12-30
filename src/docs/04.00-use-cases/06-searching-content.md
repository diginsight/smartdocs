---
title: "Searching content"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, use-cases]
description: "A reader types a few words and opens the article or section that mentions them."
source_sets: [entry-points, domain-model, test-surface]
---

# Searching content

SmartDocs finds passages, not only page titles. Select **Search** in the top bar, type a few words, and open the article or section that mentions them. <!-- ^[smartdocs-web-client/code-search-shortcut,smartdocs-web-client/code-search-results] -->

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

- **Actors**: a reader, in a browser <!-- ^[smartdocs-web-client/code-search-dialog] -->
- **Group**: Reading <!-- ^[smartdocs-web-client/code-search-results] -->
- **Priority**: P1, a common route to content, with its own button in the top bar <!-- ^[smartdocs-web-client/code-search-shortcut] -->
- **Outcome**: the reader is on the article or section that matched <!-- ^[smartdocs-web-client/code-search-results] -->
- **Components**: the browser client draws the search overlay, and the SmartDocs host builds the search index and answers queries <!-- ^[smartdocs-web-client/code-search-dialog,smartdocs-web/code-search-database,smartdocs-web/code-search-route-query] -->

## ✅ Preconditions

At least one space (a set of content with its own address) has search turned on. Otherwise the **Search** button is disabled. <!-- ^[smartdocs-web-client/code-search-shortcut,smartdocs-web/code-search-enablement] -->

A space read from a folder also needs change watching, or a declaration that the folder doesn't change (`Search:ImmutableFileSystem`). With neither, search is unavailable for it. <!-- ^[smartdocs-web/code-search-filesystem-freshness,smartdocs-web/configuration-search-keys] -->

## 🔬 Flow

| Step | Action | Expected result | Screen |
|---|---|---|---|
| 1 | Select **Search** in the top bar. No keyboard shortcut opens it. <!-- ^[smartdocs-web-client/code-search-shortcut] --> | The search overlay opens over the page. <!-- ^[smartdocs-web-client/code-search-dialog] --> | [Search overlay](#visual-walkthrough) |
| 2 | Choose where to search: one space, or **All visible spaces**. <!-- ^[smartdocs-web-client/code-search-dialog] --> | The current space is selected to start with, if it has search turned on. <!-- ^[smartdocs-web-client/code-search-dialog] --> | [Search overlay](#visual-walkthrough) |
| 3 | Type at least two characters. <!-- ^[smartdocs-web-client/code-search-server] --> | Results appear after a short pause in typing. <!-- ^[smartdocs-web-client/code-search-server,smartdocs-web/code-search-client-flow] --> | [Search overlay](#visual-walkthrough) |
| 4 | Select a result, or press `Enter` in the search box to open the first one. <!-- ^[smartdocs-web-client/code-search-dialog] --> | The overlay closes on a plain click and the article or section opens. <!-- ^[smartdocs-web-client/code-search-results] --> | No new screen |

Each result shows the space, the position in the navigation tree, the article title and up to two passages. **Show more** extends the list. <!-- ^[smartdocs-web-client/code-search-results] --> The arrow keys move among results, and `Escape`, **Cancel** or a click outside the overlay closes it. <!-- ^[smartdocs-web-client/code-search-dialog] -->

A few rules decide what matches:

| Rule | Example |
|---|---|
| Every word must match. <!-- ^[smartdocs-web/code-search-query-syntax] --> | `search index` finds passages with both words. <!-- ^[smartdocs-web/code-search-query-syntax] --> |
| The last word also matches longer words, unless it is quoted or followed by a space. <!-- ^[smartdocs-web/code-search-query-syntax] --> | `config` also finds "configuration". <!-- ^[smartdocs-web/code-search-query-syntax] --> |
| A quoted phrase is kept together. <!-- ^[smartdocs-web/code-search-query-syntax] --> | `"access policy"` <!-- ^[smartdocs-web/code-search-query-syntax] --> |
| A search text has 2 to 128 characters and one to eight words. <!-- ^[smartdocs-web/code-search-query-syntax] --> | `access policy` is two words. <!-- ^[smartdocs-web/code-search-query-syntax] --> |
| Two spellings count as the same word. <!-- ^[smartdocs-web/code-search-query-syntax] --> | `.net` and `dotnet`, `c#` and `csharp` <!-- ^[smartdocs-web/code-search-query-syntax] --> |

Matches in an article title or a heading rank ahead of matches in the body text. <!-- ^[smartdocs-web/code-search-ranking] -->

## 📷 Visual walkthrough

On a local run over a copy of this repository's documentation, select **Search** and type `configuration`. Look at the search box (1) and the list of results with their passages (2). <!-- ^[smartdocs-web-client/code-search-dialog,smartdocs-web-client/code-search-results] -->

![The search overlay with the word configuration typed and a list of matching articles with passages](./images/sl-search-overlay.png)
<!-- capture: slot=sl-search-overlay; asset=images/sl-search-overlay.png; date=2026-12-30 -->

*The [search overlay](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/SearchOverlay.razor) with its results (as of 30/12/2026).*

## 🔀 Alternate and failure paths

| Situation | What happens |
|---|---|
| The search index isn't ready, or only some spaces answered | The overlay says so in a status line. Select **Retry** to search again. <!-- ^[smartdocs-web-client/code-search-server] --> |
| Too many requests arrive from one address | The **Retry** button works once the wait the host asks for has passed. <!-- ^[smartdocs-web/code-search-request-limits,smartdocs-web/code-search-client-flow] --> |
| An article is hidden from the menu or unpublished | It isn't in the search index. <!-- ^[smartdocs-web/code-search-corpus] --> |
| The file has the `.qmd` extension | It isn't in the search index; use `.md`. <!-- ^[smartdocs-web/code-search-corpus,smartdocs-content/data-05] --> |
| A space is restricted and you lack access | Its passages don't appear: search applies the same visibility rule as pages. <!-- ^[smartdocs-authorization/security-surface-filtering] --> |

## 🔧 Configuration notes

The shipped settings turn search on for the whole site. <!-- ^[smartdocs-web-shared/configuration-search-options] --> Change it for the whole site with `Site:Search:Enabled`, or for one space with its own `Search:Enabled` setting, which wins over the site value. <!-- ^[smartdocs-web/code-search-enablement,smartdocs-web/configuration-search-keys] -->

For one space, the browser can search a downloaded copy of the index by itself. It asks the host instead when that isn't offered or fails, and always for **All visible spaces**. <!-- ^[smartdocs-web-client/code-search-local,smartdocs-web/code-search-client-flow] -->

## 🧪 What proves it

The figure above shows one query answered on a local run. <!-- ^[smartdocs-web-client/code-search-results] --> The repository also has check scripts for the search overlay and the in-browser index worker; they weren't run for this page. <!-- ^[smartdocs-web-client/code-check-sources] -->

## 🔗 Related

- [Search](../03.00-architecture/07-search.md) — how the index is built and served
- [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md) — the search routes
- [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md) — what to do when search stays unavailable
- [Reading a document](01-reading-a-document.md) — what happens after you open a result

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.60-doc-use-case@3.0.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
