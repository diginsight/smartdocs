---
title: "Diginsight SmartDocs"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, home]
description: "SmartDocs renders Markdown files on demand, at hyper scale and from several sources, as a searchable site and on your own computer."
source_sets:
  - composition-root
  - entry-points
  - domain-model
  - settings-sources
  - deployment-descriptor
  - authn-authz-surface
---

# Diginsight SmartDocs

SmartDocs gives you **hyper-scale**, **dynamic** and **multisource** rendering of **Markdown files**. Nothing is compiled: a page is rendered when someone opens it, from files that stay where they are. Publish a searchable site with it, and read and edit the same files on your own computer. <!-- ^[smartdocs-web/data-01,smartdocs-web/code-render-on-demand,smartdocs-web/data-mounted-namespace,smartdocs-web/code-desktop-target-folder] -->

## 📚 Table of contents

- [🎯 What SmartDocs is](#what-smartdocs-is)
- [✨ What makes it different](#what-makes-it-different)
- [🧰 What else you can do](#what-else-you-can-do)
- [⚙️ How it works](#how-it-works)
- [🧭 Where to start](#where-to-start)
- [🗺️ Chapters](#chapters)

## 🎯 What SmartDocs is

SmartDocs is a .NET web application for teams who keep their documentation as Markdown files. The menu follows your folders, so there's no site to build and no menu to write by hand. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-23,smartdocs-web/code-render-on-demand] --> Its server program, called the *host*, runs on a server or on your own Windows computer. <!-- ^[smartdocs-web/code-01,desktop-installer/code-scope-platform] --> The source is in the [SmartDocs repository](https://github.com/diginsight/smartdocs).

Four ideas set it apart:

| Idea | What it means for you |
|---|---|
| [Dynamic](#dynamic-write-and-read-at-the-same-time) | You save a file, and the open page shows the new text. <!-- ^[smartdocs-web-client/code-article-live-refresh] --> |
| [Hyper-scale](#hyper-scale-a-virtually-unlimited-number-of-articles) | An article opens as fast among 100,000 as among 1,000. <!-- ^[smartdocs-web/environment-scale-comparison] --> |
| [Multisource](#multisource-storage-accounts-and-folders-in-one-site) | One site joins Azure storage accounts and folders. <!-- ^[smartdocs-web/data-mounted-namespace] --> |
| [Server and client](#one-rendering-on-a-server-and-on-your-computer) | Readers search a site, and you browse the same files on your computer. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-desktop-target-folder] --> |

## ✨ What makes it different

### Dynamic: write and read at the same time

Markdown files don't need to be compiled. The host renders an article when it's opened, and it notices when the file changes. <!-- ^[smartdocs-web/code-render-on-demand,smartdocs-web/code-nav-file-watcher] --> So you can write and read together: edit the file in the editor you like, save it, and the open page shows the new text by itself. <!-- ^[smartdocs-web-client/code-article-live-refresh] -->

In the picture, from a local run, a sentence was just saved in the editor (1). Half a second later, the open page showed it (2). <!-- ^[smartdocs-web/environment-save-to-page] -->

![A Markdown file in an editor, beside the same article in SmartDocs](./images/sl-write-and-read.png)
<!-- capture: slot=sl-write-and-read; asset=images/sl-write-and-read.png; date=2026-12-30 -->

*One [article](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor), in an editor and in SmartDocs (as of 30/12/2026).*

A folder that SmartDocs watches updates this way on every save. Content in a storage account updates when you publish it. <!-- ^[smartdocs-web/code-nav-file-watcher,smartdocs-web/code-nav-change-publication] --> [Seeing changes as they happen](04.00-use-cases/08-seeing-live-changes.md) explains both.

### Hyper-scale: a virtually unlimited number of articles

For each reader, SmartDocs loads one menu level and one article at a time, and it counts the rest in the background. So the time to open an article doesn't depend on how many there are. <!-- ^[smartdocs-web/code-23,smartdocs-web/code-render-on-demand,smartdocs-web/environment-scale-comparison] -->

On a laptop, an article that nobody had opened yet took 7 to 11 milliseconds in a library of 1,000 articles, and no longer in one of 100,000. <!-- ^[smartdocs-web/environment-scale-comparison] --> The picture shows the large library: the footer counts 100,000 articles (1), while the menu holds only the folders that are open (2).

![An article deep in a large library, with 100,000 articles counted in the footer](./images/sl-many-articles.png)
<!-- capture: slot=sl-many-articles; asset=images/sl-many-articles.png; date=2026-12-30 -->

*The [reading view](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor) over 100,000 generated articles (as of 30/12/2026).*

[How it scales](03.00-architecture/01-system-architecture.md#how-it-scales) gives the whole measurement and says what does grow with size, such as memory.

### Multisource: storage accounts and folders in one site

Each set of articles, called a *space*, has its own source: a container in an Azure storage account, or a folder on the file system. <!-- ^[smartdocs-web/data-mounted-namespace,smartdocs-web/code-08] --> One site can join several spaces, and readers browse and search them together. <!-- ^[smartdocs-web/code-09,smartdocs-web-client/code-search-dialog] -->

The picture, from a local run, shows one site over three folders: the start page lists the spaces (1), and the total covers them all (2).

![The start page of a site that lists three spaces, with the total number of articles](./images/sl-several-sources.png)
<!-- capture: slot=sl-several-sources; asset=images/sl-several-sources.png; date=2026-12-30 -->

*The [start page](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Shared/Components/SpaceIndex.razor) of a site with three spaces (as of 30/12/2026).*

[Content sources and storage](03.00-architecture/10-sources-and-storage.md) shows how to combine a storage account and a folder.

### One rendering, on a server and on your computer

The same host runs in two places, so an article looks the same in both. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-desktop-host-configuration] -->

| Where it runs | What you get | Good for |
|---|---|---|
| On a server | A site that readers open in a browser and search <!-- ^[smartdocs-web/code-01,smartdocs-web/code-search-enablement] --> | Publishing |
| On your computer, as **SmartDocs Desktop** | The same menu, pages and search over your own folders, in a window of its own; nothing is uploaded <!-- ^[smartdocs-web/code-desktop-window,smartdocs-web/code-desktop-target-folder] --> | Writing and maintaining |

The picture shows SmartDocs Desktop on a sample folder: the menu follows the folder (1), and the article comes from a Markdown file in it (2). The **All files** badge (3) means that access rules aren't being applied. <!-- ^[smartdocs-web-client/code-desktop-signin] -->

![SmartDocs Desktop in its own window, showing a local folder](./02.00-getting-started/images/sl-desktop-window.png)

*The [Desktop viewer](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs) on a local folder (as of 30/12/2026).*

[Open local folders with SmartDocs Desktop](02.00-getting-started/06-open-local-folders.md) starts from the download.

## 🧰 What else you can do

These come with every site.

| You can | How SmartDocs does it | Read more |
|---|---|---|
| Browse and read | A menu that mirrors the folders, and a contents list for each article <!-- ^[smartdocs-web/code-23,smartdocs-web-client/code-15] --> | [Reading a document](04.00-use-cases/01-reading-a-document.md) |
| Search passages | Finds the section that mentions something, not only the page <!-- ^[smartdocs-web-client/code-search-results] --> | [Searching content](04.00-use-cases/06-searching-content.md) |
| Restrict who reads | Sign-in with Microsoft Entra, and an access policy for each space <!-- ^[smartdocs-web/configuration-28,smartdocs-web/code-47] --> | [Controlling who reads content](04.00-use-cases/07-controlling-access.md) |

**Publish only what you trust.** SmartDocs trusts the content it publishes, so give publishing rights only to people you trust. <!-- ^[smartdocs-web-shared/code-html-unsanitized] -->

## ⚙️ How it works

Your files stay the source. The host reads them when a reader asks, builds the menu level by level and renders the article; the browser shows it. <!-- ^[smartdocs-web/data-01,smartdocs-web/code-08,smartdocs-web/code-23,smartdocs-web/code-render-on-demand] --> The [system architecture](03.00-architecture/01-system-architecture.md) page explains each step.

```mermaid
flowchart TB
    Blob[("<i class='bi bi-cloud'></i> Azure storage accounts")]
    Folder[("<i class='bi bi-folder2-open'></i> File system folders")]
    Server["<i class='bi bi-server'></i> SmartDocs on a server"]
    Desktop["<i class='bi bi-window'></i> SmartDocs Desktop"]
    Readers["<i class='bi bi-browser-edge'></i> Readers"]
    You["<i class='bi bi-person'></i> You, while you write"]

    Blob -->|"read on demand"| Server
    Folder -->|"read on demand"| Server
    Folder -->|"read on demand"| Desktop
    Server -->|"a searchable site"| Readers
    Desktop -->|"a local window"| You
```

*Two kinds of source and one host, which runs on a server or on your computer.*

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
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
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
