---
title: "Infrastructure"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, infrastructure]
description: "What any hosted SmartDocs site needs, and the two reference environments that serve as examples."
source_sets:
  - deployment-descriptor
  - infrastructure-definition
  - settings-sources
  - composition-root
  - options-model
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.40-doc-chapter-overview.template.md@2.4.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-10-28"}
    - {dossier: "_evidence/desktop-installer/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/devops.md", observed: "2026-12-30"}
  gates: "pass-with-gaps"
  open_gaps: 1
-->

# Infrastructure

This page tells you what you need to host a SmartDocs site, then shows two environments where it runs today. Read the first part to plan your own hosting, and the second to see a working example.

## 📚 Table of contents

- [🎯 Introduction](#introduction)
- [🧰 What any SmartDocs site needs](#what-any-smartdocs-site-needs)
- [🧪 Two reference environments](#two-reference-environments)
- [🗂️ Inventory by kind](#inventory-by-kind)
- [🗺️ Pages in this section](#pages-in-this-section)
- [🔑 Key points](#key-points)
- [🕳️ Open questions](#open-questions)
- [🔗 Related](#related)

## 🎯 Introduction

A hosted SmartDocs site is one web application, called the host, plus the Markdown content it reads and the settings that connect the two. <!-- ^[code-08,configuration-01] --> The Desktop viewer is a separate case: it runs on the reader's own Windows machine. <!-- ^[code-scope-platform] -->

## 🧰 What any SmartDocs site needs

This part is general guidance. It applies wherever you host, whatever the size or names of your resources.

| You need | What you set | Example |
|---|---|---|
| Somewhere to run the host | A web application platform for a .NET 10 application <!-- ^[code-deps-web-packages] --> | Azure App Service <!-- ^[environment-03] --> |
| Content | At least one *space* (a content collection), read from a folder or an Azure Blob Storage container <!-- ^[code-08,configuration-01] --> | `"Source": "Blob"` with a container name <!-- ^[code-space-registry-validation] --> |
| Settings | The base settings file, plus an environment file named by `AppsettingsEnvironmentName` <!-- ^[configuration-02] --> | `Testmc` selects `appsettings.Testmc.json` <!-- ^[environment-02] --> |
| Access to Blob content | An identity for the host that can read the container; the host signs in with `DefaultAzureCredential` <!-- ^[security-08,environment-10] --> | A managed identity in Azure <!-- ^[environment-10] --> |
| Local disk the host can write to | Room for temporary search indexes and the navigation counts snapshot <!-- ^[code-search-store,code-37] --> | `Site:MetricsSnapshotPath` <!-- ^[code-37] --> |
| An HTTP Secure (HTTPS) address | Outside development, the host redirects to HTTPS and sends HTTP Strict Transport Security (HSTS) <!-- ^[code-pipeline-order] --> | `https://docs.example.com` |
| A route for live updates | Readers' browsers connect to the host's SignalR hub <!-- ^[code-route-hub] --> | An open page that follows content changes |

The diagram shows how these parts connect. Solid arrows are needed by the site; dashed arrows apply only if you use sign-in or publish content to the site.

```mermaid
flowchart TB
    Reader["<i class='bi bi-person'></i> Reader"] -->|"opens pages"| Host["<i class='bi bi-server'></i> SmartDocs host"]
    Settings["<i class='bi bi-gear'></i> Settings"] -->|"configure"| Host
    Host -->|"reads"| Content["<i class='bi bi-cloud'></i> Folder or Blob container"]
    Host -.->|"signs readers in with"| Identity["<i class='bi bi-key'></i> Identity provider"]
    Publisher["<i class='bi bi-terminal'></i> Publishing route"] -.->|"writes"| Content
    Publisher -.->|"asks to refresh"| Host
```

*A hosted site needs a host, content and settings; sign-in and publishing are added as you need them.* <!-- ^[code-08,configuration-02,configuration-28,code-15] -->

Some choices add requirements of their own.

| If you want | Also provide |
|---|---|
| Reader sign-in | An identity provider registration; setting `AzureAd:ClientId` turns sign-in on <!-- ^[configuration-28] --> |
| Roles from your own system | A role provider under the host's `plugins` folder, selected at startup; a blank `Assembly` keeps Microsoft Entra ID roles <!-- ^[code-106] --> |
| Published content that appears promptly | A call to the host's `/_nav/invalidate` after publishing. Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[code-15,configuration-22] --> |
| Search over Blob content | A publication that includes the search index, because the host doesn't build one for Blob spaces <!-- ^[code-search-blob-artifacts] --> |
| Search over folder content | A file watcher on the folder, or a declaration that the folder never changes <!-- ^[code-search-filesystem-freshness] --> |
| A cache shared between hosts | Redis, and Azure Service Bus for cache messages between instances; both are optional settings <!-- ^[code-cache-registration] --> |

A role provider runs inside the host, so it doesn't add a server to your plan. <!-- ^[code-106] --> Its nonsecret environment values can use your private settings file. <!-- ^[configuration-04,configuration-42] -->

The smallest hosted site is one Windows App Service. The deployment script puts your folder on it together with the application, so you need no storage account. <!-- ^[devops-deploy-script,devops-deploy-script-content] --> [Host a site and publish to it](../02.00-getting-started/05-host-and-publish.md) shows this first, then the setup with a storage account and GitHub.

## 🧪 Two reference environments

The project's own sites run in two GitHub deployment environments, `testmc` and `testmcdocs`. <!-- ^[environment-01] --> Treat them as examples, not as the recommended design: their size and options are what these two happen to use.

`testmc` serves the Learning Hub, and `testmcdocs` serves the documentation site. <!-- ^[devops-05,devops-06] --> Each has its own app service; they share one App Service plan and one storage account, with separate content containers. <!-- ^[environment-difference-between-environments] --> The table separates what the repository declares from what was observed.

| Setting | Declared in the workflow | Observed on 30/12/2026 |
|---|---|---|
| Operating system and worker | Windows, 64-bit worker, self-contained `win-x64` application <!-- ^[environment-05,environment-06] --> | Windows, 64-bit worker, in both <!-- ^[environment-learning-hosting-observed,environment-docs-hosting-observed] --> |
| Plan and region | Set on the platform <!-- ^[environment-difference-undeclared-platform] --> | One shared Basic B1 plan of one instance, Italy North <!-- ^[environment-difference-between-environments,environment-learning-hosting-observed] --> |
| Content store | Account and container come from the private settings <!-- ^[environment-learning-storage-declared,environment-docs-storage-declared] --> | One shared storage account, separate containers <!-- ^[environment-difference-between-environments] --> |
| Content publication | Workflow `03` publishes to `testmcdocs` <!-- ^[devops-21] --> | A `testmcdocs` publication succeeded <!-- ^[environment-docs-delivery-observed] --> |

Three points explain how a deployment finds its resources:

- Each deployment workflow selects its environment's settings file by name and fetches it from a private repository. <!-- ^[environment-02] -->
- Storage and app names stay in that private file. <!-- ^[configuration-26] --> The workflow masks the app name and removes the deployment section before staging the settings. <!-- ^[devops-15] -->
- The workflow looks up the app's resource group with `az webapp list`. <!-- ^[devops-17] -->

The workflows sign in to Azure with an OpenID Connect (OIDC) federated credential. <!-- ^[devops-14] -->

## 🗂️ Inventory by kind

The table lists the kinds of infrastructure that SmartDocs was found to use.

| Kind | What exists | Details |
|---|---|---|
| Cloud environment | `testmc` and `testmcdocs` <!-- ^[environment-01] --> | [Physical architecture](03-physical-architecture.md) |
| Build runner | A self-hosted GitHub Actions runner with a .NET 10 SDK, PowerShell, Azure CLI, Git and GitHub CLI; workflows `00` to `03` need it, while the SmartDocs Desktop release runs on GitHub-hosted runners <!-- ^[devops-04,devops-09,desktop-installer/devops-jobs] --> | [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md) |
| User-machine deployment | SmartDocs Desktop, installed per user on Windows <!-- ^[code-scope-platform] --> | [Desktop installation](04-desktop-installation.md) |
| Distribution endpoint | GitHub Releases, which hold the Desktop setup file <!-- ^[devops-release-assets,devops-releases-observed] --> | [Desktop build and release](../10.00-devops/06-desktop-build-and-release.md) |

Each cloud environment is deployed straight from `main`, independently of the other. <!-- ^[devops-05,devops-06,devops-27] --> NuGet packages aren't a distribution route: the repository publishes none through automation. <!-- ^[devops-no-package-publication] -->

## 🗺️ Pages in this section

The pages go from each environment to the combined view and the desktop.

| Page | Covers |
|---|---|
| [testmc environment](01-testmc-environment.md) | Resources, settings and operations of the Learning Hub site |
| [testmcdocs environment](02-testmcdocs-environment.md) | Resources, settings and content arrival of the documentation site |
| [Physical architecture](03-physical-architecture.md) | Both environments side by side, by resource role, with access routes |
| [Desktop installation](04-desktop-installation.md) | What the Desktop viewer needs and puts on a Windows machine |

## 🔑 Key points

- A site needs a host, at least one content space, and settings that connect them. <!-- ^[code-08,configuration-01] -->
- With Blob content, give the host an identity that can read the container. <!-- ^[environment-10] -->
- `testmc` and `testmcdocs` are examples that share a plan and a storage account. <!-- ^[environment-difference-between-environments] -->
- Environment-specific names belong in your private settings, not in the public repository. <!-- ^[configuration-26] -->

## 🕳️ Open questions

> **Not established** (30 December 2026): how the cloud resources are created, and which role assignments they need. The repository holds no infrastructure definition. To build a new environment, plan the host, storage, identities and role assignments yourself; you can't recreate the reference environments from this repository alone. <!-- ^[gap] -->

## 🔗 Related

- [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md) — the workflow that configures and deploys to these environments
- [Security posture](../09.00-security/01-security-posture.md) — how identities and secrets are handled
- [System architecture](../03.00-architecture/01-system-architecture.md) — what is deployed into them
