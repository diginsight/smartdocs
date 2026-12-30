---
title: "Diginsight SmartDocs"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, home]
description: "SmartDocs turns folders of Markdown files into a documentation site you can browse and search, with no site build."
source_sets:
  - composition-root
  - entry-points
  - domain-model
  - settings-sources
  - deployment-descriptor
  - authn-authz-surface
---

# Diginsight SmartDocs

SmartDocs turns folders of Markdown files into a documentation site that you browse and search, **without building the site first**. It's for teams who keep their documentation as files, and for anyone who wants to read such a folder comfortably on a Windows computer. <!-- ^[smartdocs-web/data-01,smartdocs-web/code-render-on-demand,desktop-installer/code-scope-platform] -->

## 📚 Table of contents

- [🎯 What SmartDocs is](#what-smartdocs-is)
- [🧩 The problem it solves](#the-problem-it-solves)
- [🖼️ What it looks like](#what-it-looks-like)
- [✨ Main capabilities](#main-capabilities)
- [⚙️ How it works](#how-it-works)
- [🧭 Where to start](#where-to-start)
- [🗺️ Chapters](#chapters)

## 🎯 What SmartDocs is

SmartDocs is a .NET web application: a server program, called the *host*, and an application that runs in the reader's browser. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-05] --> The same host also runs on your own computer as **SmartDocs Desktop**, which opens local folders in a window on Windows. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-desktop-window,desktop-installer/code-scope-platform] --> The source is in the [SmartDocs repository](https://github.com/diginsight/smartdocs).

## 🧩 The problem it solves

Markdown files are easy to write and keep in folders, but a folder isn't a pleasant thing to read. SmartDocs serves the folders as they are: the menu follows the folder tree and a page is turned into a web page when someone asks for it, so there's no site build and no hand-written menu to keep in step. <!-- ^[smartdocs-web/code-23,smartdocs-web/code-render-on-demand] --> When the host learns that content changed, it tells open browsers, which refresh what they show. <!-- ^[smartdocs-web/code-nav-change-publication,smartdocs-web-client/code-article-live-refresh] -->

## 🖼️ What it looks like

The picture shows this documentation on a local run. The menu (1) follows the [chapters listed below](#chapters). The article (2) sits in the middle, and the header (3) holds **Search**.

![SmartDocs home with navigation tree and article](./images/sl-home-reader.png)
<!-- capture: slot=sl-home-reader; asset=images/sl-home-reader.png; date=2026-12-30 -->

*The [reading view](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor) on a local run (as of 30/12/2026).*

## ✨ Main capabilities

| You can | How SmartDocs does it | Read more |
|---|---|---|
| Browse and read | A menu that mirrors the folders, and a contents list for each article <!-- ^[smartdocs-web/code-23,smartdocs-web-client/code-15] --> | [Reading a document](04.00-use-cases/01-reading-a-document.md) |
| Search passages | Finds the section that mentions something, not only the page <!-- ^[smartdocs-web-client/code-search-results] --> | [Searching content](04.00-use-cases/06-searching-content.md) |
| See changes live | An open page updates when its content changes <!-- ^[smartdocs-web-client/code-article-live-refresh] --> | [Seeing changes as they happen](04.00-use-cases/08-seeing-live-changes.md) |
| Combine several sources | Each *space* is its own set of content, from a folder or Azure Blob Storage <!-- ^[smartdocs-web/data-mounted-namespace,smartdocs-web/code-08,smartdocs-web/code-09] --> | [Create a documentation space](02.00-getting-started/04-create-a-documentation-space.md) |
| Restrict who reads | Sign-in with Microsoft Entra, and an access policy for each space <!-- ^[smartdocs-web/configuration-28,smartdocs-web/code-47] --> | [Controlling who reads content](04.00-use-cases/07-controlling-access.md) |
| Read local folders | SmartDocs Desktop, on Windows <!-- ^[smartdocs-web/code-desktop-target-folder,desktop-installer/code-scope-platform] --> | [Reading local folders on the desktop](04.00-use-cases/09-reading-local-folders.md) |

**Publish only what you trust.** SmartDocs trusts the content it publishes, so give publishing rights only to people you trust. <!-- ^[smartdocs-web-shared/code-html-unsanitized] -->

## ⚙️ How it works

You put files in a folder or in Blob storage. The host reads them when a reader asks, builds the menu level by level and renders the article; the browser shows it. <!-- ^[smartdocs-web/code-08,smartdocs-web/code-23,smartdocs-web/code-render-on-demand] --> The [system architecture](03.00-architecture/01-system-architecture.md) page explains each step.

```mermaid
flowchart TB
    Author["<i class='bi bi-person'></i> Author"]
    Files[("<i class='bi bi-folder2-open'></i> Folder or Blob storage")]
    Host["<i class='bi bi-server'></i> SmartDocs host"]
    Browser["<i class='bi bi-browser-edge'></i> Reader's browser"]

    Author -->|"saves or publishes Markdown"| Files
    Files -->|"read on demand"| Host
    Host <-->|"pages, searches and change notices"| Browser
```

*Files stay the source; the host turns them into pages when a browser asks.*

The product is made of these parts.

| Part | What it does | Documentation |
|---|---|---|
| SmartDocs host | Serves content, menu and search, and renders pages <!-- ^[smartdocs-web/code-01,smartdocs-web/code-search-enablement] --> | [The host](03.00-architecture/02-host-application.md) |
| Browser client and shared library | Run in the reader's browser, with rules and types shared with the host <!-- ^[smartdocs-web-client/code-02,smartdocs-web-shared/code-01] --> | [Browser client](03.00-architecture/03-browser-client.md), [shared library](03.00-architecture/04-shared-library.md) |
| Content and metadata model | Markdown files, with `metadata.yml` files that describe folders and spaces <!-- ^[smartdocs-content/data-key-order,smartdocs-content/data-key-space-presentation] --> | [Unified metadata contract](06.00-reference/08-unified-metadata-contract.md) |
| Role provider contracts | Let a separately built role provider supply reader roles <!-- ^[smartdocs-authorization/code-module-interface] --> | [Role provider extension contract](06.00-reference/11-role-provider-contract.md), [sample](11.00-appendix/04-sample-role-provider.md) |
| Command-line tools | Check metadata and render pages ahead of publication <!-- ^[metadata-checks/code-command-validate,prerender-tool/code-command-line] --> | [Metadata checker](07.00-other-components/05-metadata-checks.md), [Prerender tool](07.00-other-components/06-prerender-tool.md) |
| Desktop installer | Packages SmartDocs Desktop for Windows <!-- ^[desktop-installer/code-scope-platform] --> | [Desktop installer assets](07.00-other-components/07-installer-assets.md) |

The repository also holds guidance files for AI assistants, described in [Other components](07.00-other-components/index.md). <!-- ^[_discovery:component-registry] -->

## 🧭 Where to start

Pick the row that matches your goal.

| I want to… | Start here | Then |
|---|---|---|
| read a documentation site | [Explore an existing site](02.00-getting-started/01-explore-a-site.md) | [Reading a document](04.00-use-cases/01-reading-a-document.md), [Searching content](04.00-use-cases/06-searching-content.md) |
| read folders on my computer | [Open local folders with SmartDocs Desktop](02.00-getting-started/06-open-local-folders.md) | [Reading local folders on the desktop](04.00-use-cases/09-reading-local-folders.md), [Desktop installation](05.00-infrastructure/04-desktop-installation.md) |
| write and publish documentation | [Prepare Markdown content](02.00-getting-started/03-prepare-markdown.md) | [Create a documentation space](02.00-getting-started/04-create-a-documentation-space.md), [Publishing content](04.00-use-cases/03-publishing-content.md) |
| host and operate a site | [Host a site and publish to it](02.00-getting-started/05-host-and-publish.md) | [Configuration settings](06.00-reference/01-configuration-settings.md), [Operate, diagnose and recover](10.00-devops/08-operate-diagnose-and-recover.md) |
| work on the code | [Run SmartDocs locally](02.00-getting-started/02-run-smartdocs-locally.md) | [System architecture](03.00-architecture/01-system-architecture.md), [Build and deploy pipeline](10.00-devops/01-build-and-deploy-pipeline.md) |

The same choices as a picture, one first page for each reader.

<!-- diagram: dg-audience-paths -->

```mermaid
flowchart LR
    Reader["<i class='bi bi-person'></i> Reader"] --> Explore["Explore a site"]
    Desktop["<i class='bi bi-window'></i> Desktop reader"] --> Local["Open local folders"]
    Writer["<i class='bi bi-filetype-md'></i> Author"] --> Prepare["Prepare Markdown"]
    Operator["<i class='bi bi-rocket-takeoff'></i> Operator"] --> Hosting["Host and publish"]
    Developer["<i class='bi bi-terminal'></i> Developer"] --> Run["Run locally"]
```

*Each reader and the Getting started page to open first.*

## 🗺️ Chapters

The chapters appear in this order in the menu.

| Chapter | Covers | For |
|---|---|---|
| [Getting started](02.00-getting-started/index.md) | Six task paths, from reading a site to hosting one | Everyone |
| [Architecture](03.00-architecture/index.md) | How the parts work and why | Developers |
| [Use cases](04.00-use-cases/index.md) | What readers, authors and developers do with SmartDocs | Everyone |
| [Infrastructure](05.00-infrastructure/index.md) | Hosting needs, the reference environments and Desktop installation | Operators |
| [Reference](06.00-reference/index.md) | Exact settings, routes, schemas and rules | Authors, operators, developers |
| [Other components](07.00-other-components/index.md) | Tools and repository automation | Developers |
| [Validation](08.00-validation/index.md) | What is checked, and the recorded results | Developers, operators |
| [Security](09.00-security/index.md) | Protections, what you must do, and the limits | Operators, authors |
| [DevOps](10.00-devops/index.md) | Builds, deployments, publication and operation | Operators, developers |
| [Appendix](11.00-appendix/index.md) | [Glossary](11.00-appendix/01-glossary.md), dependencies and conventions | Everyone |

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.41-doc-home.template.md@2.1.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
