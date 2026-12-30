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

SmartDocs turns folders of Markdown files into a documentation site that you browse and search. In local development it reads this repository's own `src/docs` folder, so you can try it with no cloud resource. <!-- ^[smartdocs-web/environment-11,smartdocs-web/code-search-enablement] -->

## 🖼️ Main products

The **SmartDocs site** is a web host with a browser client. Readers get a menu tree, articles with a contents list and search. <!-- ^[smartdocs-web-client/code-15] --> The picture, from a local run over a copy of this documentation, marks the menu tree (1), the **Search** button (2) and the contents list (3).

![An article with tree, search button and contents list](./images/sl-explore-site.png)
<!-- capture: slot=sl-explore-site; asset=images/sl-explore-site.png; date=2026-12-30 -->

*The [page layout](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor) of a site (as of 30/12/2026).*

**SmartDocs Desktop** opens local folders in a window on Windows, using the same host on your computer. <!-- ^[desktop-installer/code-scope-platform,smartdocs-web/code-desktop-window] --> The picture, from a local run over a sample folder, marks the menu (1) and the article (2); the **All files** badge means that access rules aren't being applied. <!-- ^[smartdocs-web-client/code-desktop-signin] -->

![SmartDocs Desktop showing a local folder](./images/sl-desktop-window.png)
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
| [Host a site and publish to it](05-host-and-publish.md) | **Operator**: set up hosting, publish a repository's content and confirm the site answers. <!-- ^[smartdocs-web/devops-publication-kinds] --> |
| [Open local folders with SmartDocs Desktop](06-open-local-folders.md) | **Desktop user**: install the viewer and open a folder or a collection. <!-- ^[desktop-installer/code-context-menu] --> |

## 📋 Shared prerequisites

The six paths have no prerequisite in common: reading a site needs only a browser and an address, while the Desktop path needs a Windows computer. <!-- ^[desktop-installer/code-scope-platform] --> This table shows what each group of paths shares.

| Paths | You need |
|---|---|
| Run locally, prepare Markdown, create a space | A copy of the [SmartDocs repository](https://github.com/diginsight/smartdocs) and the .NET software development kit (SDK) 10.0.400 or later (a 10.0 SDK) <!-- ^[smartdocs-web-client/configuration-05,smartdocs-web/security-lock-files] --> |
| Host and publish | Azure resources, a GitHub runner and access to a private configuration repository, listed in [its prerequisites](05-host-and-publish.md#prerequisites) <!-- ^[smartdocs-web/devops-13] --> |
| Open local folders | Windows 11 on an x64-compatible processor, with Microsoft Edge <!-- ^[desktop-installer/code-scope-platform,smartdocs-web/code-desktop-window] --> |

## 🔑 Key points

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
