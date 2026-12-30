---
title: "Getting started"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, getting-started]
description: "Six task paths into Diginsight SmartDocs: who each one is for, what it needs and which to choose."
source_sets:
  - composition-root
  - settings-sources
  - options-model
  - pipeline-definition
  - deployment-descriptor
  - authn-authz-surface
  - domain-model
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.40-doc-chapter-overview.template.md@2.4.1"
  evidence:
    - dossier: "_evidence/smartdocs-web/configuration.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/data.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/devops.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/security.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/environment.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web-client/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web-client/configuration.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-content/data.md"
      observed: "2026-12-30"
    - dossier: "_evidence/desktop-installer/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-authorization/security.md"
      observed: "2026-12-30"
  gates: "pass"
  open_gaps: 0
-->

# Getting started

Choose the path that matches what you want to do with Diginsight SmartDocs: read a site, write for it, run it or operate it. Each path ends with a result you can see.

## 📚 Table of contents

- [🎯 Introduction](#introduction)
- [🖼️ Main products](#main-products)
- [🧭 Which path fits your goal](#which-path-fits-your-goal)
- [🗺️ Pages in this section](#pages-in-this-section)
- [📋 Shared prerequisites](#shared-prerequisites)
- [🔑 Key points](#key-points)
- [🔗 Related](#related)

## 🎯 Introduction

SmartDocs renders Markdown files when someone opens them, so none of these paths has a build step: you save a file, and the page shows it. <!-- ^[smartdocs-web/code-render-on-demand,smartdocs-web-client/code-article-live-refresh] --> Three things hold for every path:

- **You write and read at the same time.** Keep a page open beside your editor, and it follows what you save. <!-- ^[smartdocs-web-client/code-article-live-refresh] -->
- **Your files can live where it suits you.** Write in a folder on your computer. When others should read, put that folder online with the site, or publish it to an Azure storage account. One site can join several folders and accounts. <!-- ^[smartdocs-web/devops-deploy-script-content,smartdocs-web/data-mounted-namespace,smartdocs-web/data-content-ingress] -->
- **Size doesn't slow your readers.** The steps are the same for ten articles and for a hundred thousand, and an article opens just as fast. <!-- ^[smartdocs-web/environment-scale-comparison] -->

[What makes it different](../index.md#what-makes-it-different) shows each of these in a picture. In local development SmartDocs reads this repository's own `src/docs` folder, so you can try it with no cloud resource. <!-- ^[smartdocs-web/environment-11,smartdocs-web/code-search-enablement] -->

## 🖼️ Main products

The **SmartDocs site** publishes your files for others. It's a web host that reads storage accounts, folders or both, and readers get a menu tree, articles with a contents list and search in their browser. <!-- ^[smartdocs-web/data-mounted-namespace,smartdocs-web-client/code-15] --> The picture, from a local run over a copy of this documentation, marks the menu tree (1), the **Search** button (2) and the contents list (3).

![An article with tree, search button and contents list](./images/sl-explore-site.png)
<!-- capture: slot=sl-explore-site; asset=images/sl-explore-site.png; date=2026-12-30 -->

*The [page layout](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor) of a site (as of 30/12/2026).*

**SmartDocs Desktop** is the same host on your own Windows computer. It opens local folders in a window of its own and uploads nothing, so it suits writing and maintaining the files. <!-- ^[desktop-installer/code-scope-platform,smartdocs-web/code-desktop-window,smartdocs-web/code-desktop-target-folder] --> The picture, from a local run over a sample folder, marks the menu (1), the article (2) and the **All files** badge (3), which means that access rules aren't being applied. <!-- ^[smartdocs-web-client/code-desktop-signin] -->

![SmartDocs Desktop in its own window, showing a local folder](./images/sl-desktop-window.png)
<!-- capture: slot=sl-desktop-window; asset=images/sl-desktop-window.png; date=2026-12-30 -->

*The [Desktop viewer](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs) on a local folder (as of 30/12/2026).*

## 🧭 Which path fits your goal

Start from your goal in the diagram. Writers follow three paths in a row: prepare a page, create a space, then host and publish it.

```mermaid
flowchart TB
    You["<i class='bi bi-person'></i> What do you want to do?"]
    You -->|"read a site"| Explore["<i class='bi bi-browser-edge'></i> Explore a site"]
    You -->|"run the code"| Run["<i class='bi bi-terminal'></i> Run locally"]
    You -->|"publish docs"| Write["<i class='bi bi-filetype-md'></i> Prepare Markdown"]
    You -->|"read my folders"| Desktop["<i class='bi bi-window'></i> Open local folders"]
    Write -->|"then"| Space["<i class='bi bi-folder2-open'></i> Create a space"]
    Space -->|"then"| Publish["<i class='bi bi-rocket-takeoff'></i> Host and publish"]
```

*The six paths, grouped by what you want to do.*

## 🗺️ Pages in this section

| Page | Covers |
|---|---|
| [Explore an existing site](01-explore-a-site.md) | **Reader**: move around a site, search it, sign in and recognise restricted content. <!-- ^[smartdocs-web-client/code-15] --> |
| [Run SmartDocs locally](02-run-smartdocs-locally.md) | **Developer or maintainer**: build from source, start the host and open a first article. <!-- ^[smartdocs-web/environment-11] --> |
| [Prepare Markdown content](03-prepare-markdown.md) | **Author**: add a file with front matter and see it as an article. <!-- ^[smartdocs-content/data-front-matter-title] --> |
| [Create a documentation space](04-create-a-documentation-space.md) | **Space owner**: give a folder a title, an ordered menu and search. <!-- ^[smartdocs-content/data-key-space-presentation,smartdocs-content/data-key-order,smartdocs-content/data-key-space-search] --> |
| [Host a site and publish to it](05-host-and-publish.md) | **Operator**: put a folder online with one script, then let GitHub publish every change. <!-- ^[smartdocs-web/devops-deploy-script,smartdocs-web/devops-publication-kinds] --> |
| [Open local folders with SmartDocs Desktop](06-open-local-folders.md) | **Desktop user**: install the viewer and open a folder or a collection. <!-- ^[desktop-installer/code-context-menu] --> |

## 📋 Shared prerequisites

The six paths have no prerequisite in common: reading a site needs only a browser and an address, while the Desktop path needs a Windows computer. <!-- ^[desktop-installer/code-scope-platform] --> This table shows what each group of paths shares.

| Paths | You need |
|---|---|
| Run locally, prepare Markdown, create a space | A copy of the [SmartDocs repository](https://github.com/diginsight/smartdocs), made with `git clone`, and the .NET software development kit (SDK) 10.0.400 or later (a 10.0 SDK) <!-- ^[smartdocs-web-client/configuration-05,smartdocs-web/security-lock-files] --> |
| Host and publish | The same, plus an Azure account and an App Service; see [what you need](05-host-and-publish.md#what-you-need). Publishing through GitHub needs [more](05-host-and-publish.md#what-you-need-in-addition). <!-- ^[smartdocs-web/devops-deploy-script,smartdocs-web/devops-13] --> |
| Open local folders | Windows 11 on an x64-compatible processor, with Microsoft Edge <!-- ^[desktop-installer/code-scope-platform,smartdocs-web/code-desktop-window] --> |

## 🔑 Key points

- There's nothing to compile: save a file, and the page shows it. <!-- ^[smartdocs-web/code-render-on-demand,smartdocs-web-client/code-article-live-refresh] -->
- You can run SmartDocs on your computer without cloud resources. <!-- ^[smartdocs-web/environment-11] -->
- Publishing content and deploying the application are separate deliveries. <!-- ^[smartdocs-web/devops-publication-kinds] -->
- SmartDocs Desktop reads local folders; its access filtering is a preview, not protection. <!-- ^[smartdocs-web/code-desktop-target-folder,smartdocs-authorization/security-desktop-reader-preview] -->

## 🔗 Related

- [Use cases](../04.00-use-cases/index.md) — what readers, authors and operators do after setup
- [System architecture](../03.00-architecture/01-system-architecture.md) — how the pieces fit together
- [Configuration settings](../06.00-reference/01-configuration-settings.md) — [run profiles](../06.00-reference/01-configuration-settings.md#run-profiles), sign-in and [role providers](../06.00-reference/01-configuration-settings.md#siteauthorizationroleprovider)
- [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md) and [publish content pipeline](../10.00-devops/04-publish-content-pipeline.md) — how the builds and publications run
- [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md) — what to do when a site, a pipeline run or the viewer misbehaves
- [Desktop installation](../05.00-infrastructure/04-desktop-installation.md) — update, repair and remove SmartDocs Desktop
