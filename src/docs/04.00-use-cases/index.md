---
title: "Use cases"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, use-cases]
description: "What Diginsight SmartDocs is actually used to do."
source_sets:
  - entry-points
  - deployment-descriptor
  - domain-model
  - authn-authz-surface
  - test-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.61-doc-use-case-overview@1.1.0"
  evidence:
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/devops.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/configuration.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web-client/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-content/devops.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-content/data.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-content/security.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-authorization/security.md"
      observed: "2026-12-30"
    - dossier: "_evidence/desktop-installer/code.md"
      observed: "2026-12-30"
  gates: "pass"
  open_gaps: 0
-->

# Use cases

Here you find what you can do with SmartDocs: each goal, who pursues it, and a page that walks you through it. <!-- ^[smartdocs-web-client/code-09] -->

## 📚 Table of contents

- [🎯 Introduction](#introduction)
- [🗺️ Goals by group](#goals-by-group)
- [👥 Goals by actor](#goals-by-actor)
- [🎭 Actor catalogue](#actor-catalogue)
- [🔑 Key points](#key-points)
- [🔗 Related](#related)

## 🎯 Introduction

This chapter covers what readers, authors and developers do with SmartDocs, from reading a page to running the application. <!-- ^[smartdocs-web-client/code-09,smartdocs-web/devops-20,smartdocs-web/configuration-04] -->

The diagram answers one question: which actor pursues which goal? A reader reads, browses, searches, watches changes and opens local folders. An author publishes and restricts content. A developer deploys and runs the application. <!-- ^[smartdocs-web-client/code-09,smartdocs-web-client/code-16,smartdocs-web-client/code-search-dialog,smartdocs-web-client/code-article-live-refresh,smartdocs-web/code-desktop-target-folder,smartdocs-web/devops-20,smartdocs-content/security-access-carrier,smartdocs-web/devops-07,smartdocs-web/configuration-04] -->

```mermaid
flowchart LR
    Reader["<i class='bi bi-person'></i> Reader"]
    Author["<i class='bi bi-person'></i> Author"]
    Developer["<i class='bi bi-person'></i> Developer"]
    Reader -->|"opens"| Read["Read a document"]
    Reader -->|"explores"| Browse["Browse the tree"]
    Reader -->|"looks up"| Search["Search content"]
    Reader -->|"watches"| Live["See changes"]
    Reader -->|"opens"| Local["Read local folders"]
    Author -->|"releases"| Publish["Publish content"]
    Author -->|"restricts"| Access["Control access"]
    Developer -->|"releases"| Deploy["Deploy the application"]
    Developer -->|"runs"| Overlay["Run with the private overlay"]
```

*Each actor and the goals it pursues.*

## 🗺️ Goals by group

Goals are grouped by who pursues them. Within a group, the defining goals (P0) come first, then the frequent or supporting ones (P1), then the occasional ones (P2). <!-- ^[smartdocs-web-client/code-09,smartdocs-web/devops-07] -->

### Reading

| Goal | Priority | Page |
|---|---|---|
| Open an address and read the rendered page <!-- ^[smartdocs-web-client/code-09] --> | P0 <!-- ^[smartdocs-web-client/code-09] --> | [Reading a document](01-reading-a-document.md) |
| Find a page through the navigation tree <!-- ^[smartdocs-web-client/code-16] --> | P0 <!-- ^[smartdocs-web-client/code-16] --> | [Browsing the navigation tree](02-browsing-the-navigation-tree.md) |
| Find the passage that mentions something <!-- ^[smartdocs-web-client/code-search-results] --> | P1 <!-- ^[smartdocs-web-client/code-search-shortcut] --> | [Searching content](06-searching-content.md) |
| See an open page update when its content changes <!-- ^[smartdocs-web-client/code-article-live-refresh] --> | P1 <!-- ^[smartdocs-web-client/code-article-live-refresh] --> | [Seeing changes as they happen](08-seeing-live-changes.md) |
| Read a folder of files on your own computer <!-- ^[smartdocs-web/code-desktop-target-folder] --> | P1 <!-- ^[desktop-installer/code-context-menu] --> | [Reading local folders on the desktop](09-reading-local-folders.md) |

Authors have two goals: getting content to readers, and deciding who those readers are. <!-- ^[smartdocs-web/devops-20,smartdocs-content/security-access-requires] -->

### Authoring

| Goal | Priority | Page |
|---|---|---|
| Make merged Markdown the live content <!-- ^[smartdocs-web/devops-20] --> | P0 <!-- ^[smartdocs-web/devops-20] --> | [Publishing content](03-publishing-content.md) |
| Restrict a space and preview the result <!-- ^[smartdocs-content/security-access-requires,smartdocs-authorization/security-desktop-reader-preview] --> | P1 <!-- ^[smartdocs-authorization/security-surface-filtering] --> | [Controlling who reads content](07-controlling-access.md) |

The last group changes or runs the application rather than its content. <!-- ^[smartdocs-web/devops-publication-kinds] -->

### Deploying and running

| Goal | Priority | Page |
|---|---|---|
| Get an application change into a running environment <!-- ^[smartdocs-web/devops-07] --> | P2 <!-- ^[smartdocs-web/devops-07] --> | [Deploying the application](04-deploying-the-application.md) |
| Run locally with an environment's settings <!-- ^[smartdocs-web/configuration-04] --> | P2 <!-- ^[smartdocs-web/configuration-04] --> | [Running against the private overlay](05-running-against-the-private-overlay.md) |

## 👥 Goals by actor

| Actor | Goal | Group | Priority | Page |
|---|---|---|---|---|
| Reader <!-- ^[smartdocs-web-client/code-09] --> | Read a page <!-- ^[smartdocs-web-client/code-09] --> | Reading <!-- ^[smartdocs-web-client/code-09] --> | P0 <!-- ^[smartdocs-web-client/code-09] --> | [Reading a document](01-reading-a-document.md) |
| Reader <!-- ^[smartdocs-web-client/code-16] --> | Browse the tree <!-- ^[smartdocs-web-client/code-16] --> | Reading <!-- ^[smartdocs-web-client/code-16] --> | P0 <!-- ^[smartdocs-web-client/code-16] --> | [Browsing the navigation tree](02-browsing-the-navigation-tree.md) |
| Reader <!-- ^[smartdocs-web-client/code-search-dialog] --> | Search content <!-- ^[smartdocs-web-client/code-search-results] --> | Reading <!-- ^[smartdocs-web-client/code-search-results] --> | P1 <!-- ^[smartdocs-web-client/code-search-shortcut] --> | [Searching content](06-searching-content.md) |
| Reader <!-- ^[smartdocs-web-client/code-article-live-refresh] --> | See changes <!-- ^[smartdocs-web-client/code-article-live-refresh] --> | Reading <!-- ^[smartdocs-web-client/code-article-live-refresh] --> | P1 <!-- ^[smartdocs-web-client/code-article-live-refresh] --> | [Seeing changes as they happen](08-seeing-live-changes.md) |
| Reader <!-- ^[smartdocs-web/code-desktop-target-folder] --> | Read local folders <!-- ^[smartdocs-web/code-desktop-target-folder] --> | Reading <!-- ^[smartdocs-web/code-desktop-target-folder] --> | P1 <!-- ^[desktop-installer/code-context-menu] --> | [Reading local folders on the desktop](09-reading-local-folders.md) |
| Author <!-- ^[smartdocs-web/devops-20] --> | Publish content <!-- ^[smartdocs-web/devops-20] --> | Authoring <!-- ^[smartdocs-web/devops-20] --> | P0 <!-- ^[smartdocs-web/devops-20] --> | [Publishing content](03-publishing-content.md) |
| Author <!-- ^[smartdocs-content/security-access-carrier] --> | Control access <!-- ^[smartdocs-content/security-access-requires] --> | Authoring <!-- ^[smartdocs-content/security-access-carrier] --> | P1 <!-- ^[smartdocs-authorization/security-surface-filtering] --> | [Controlling who reads content](07-controlling-access.md) |
| Developer <!-- ^[smartdocs-web/devops-07] --> | Deploy the application <!-- ^[smartdocs-web/devops-07] --> | Deploying and running <!-- ^[smartdocs-web/devops-07] --> | P2 <!-- ^[smartdocs-web/devops-07] --> | [Deploying the application](04-deploying-the-application.md) |
| Developer <!-- ^[smartdocs-web/configuration-04] --> | Run with the private overlay <!-- ^[smartdocs-web/configuration-04] --> | Deploying and running <!-- ^[smartdocs-web/configuration-04] --> | P2 <!-- ^[smartdocs-web/configuration-04] --> | [Running against the private overlay](05-running-against-the-private-overlay.md) |

## 🎭 Actor catalogue

| Actor | Role | Scope | Evidence |
|---|---|---|---|
| Reader <!-- ^[smartdocs-web-client/code-09] --> | Reads content in a browser or in SmartDocs Desktop <!-- ^[smartdocs-web-client/code-09,smartdocs-web/code-desktop-window] --> | The five reading goals <!-- ^[smartdocs-web-client/code-09,smartdocs-web/code-desktop-target-folder] --> | [ContentPage.razor](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Pages/ContentPage.razor) |
| Author <!-- ^[smartdocs-web/devops-20] --> | Writes Markdown and the access rules of a space <!-- ^[smartdocs-web/devops-20,smartdocs-content/security-access-carrier] --> | Publishing and access control <!-- ^[smartdocs-web/devops-20,smartdocs-content/security-access-carrier] --> | [Publish workflow](https://github.com/diginsight/smartdocs/blob/main/.github/workflows/03.PublishDocsContent.yml) |
| Developer <!-- ^[smartdocs-web/devops-07] --> | Changes the application, deploys it and runs it locally <!-- ^[smartdocs-web/devops-07,smartdocs-web/configuration-04] --> | Deployment and local runs <!-- ^[smartdocs-web/devops-07,smartdocs-web/configuration-04] --> | [Deployment workflow](https://github.com/diginsight/smartdocs/blob/main/.github/workflows/00.BuildSmartDocsWeb.yml) |

## 🔑 Key points

- **Publishing and deploying are separate.** They are different workflows with different triggers: the two deployment workflows fire on pushes touching the three project folders and the shared build files, while the content workflow fires on pushes touching `src/docs` and the metadata checks it depends on. <!-- ^[smartdocs-web/devops-07,smartdocs-web/devops-20] --> Publishing writes content to storage and then posts a cache-invalidation request; <!-- ^[smartdocs-web/devops-publication-kinds,smartdocs-web/devops-26] --> deployment pushes a zip package to App Service. <!-- ^[smartdocs-web/devops-12] -->
- **Deleting a file can remove a page.** Publication removes stored files that are no longer in the source, on both storage layouts. <!-- ^[smartdocs-content/devops-current-publish-observed,smartdocs-content/data-14] -->
- **Every flow fails closed at configuration.** Startup throws when the `Site` section is absent; <!-- ^[smartdocs-web/code-06] --> the deployment workflow fails when the overlay declares no `Site.Spaces` or no deployment target; <!-- ^[smartdocs-web/devops-16] --> the publish workflow fails when the target space is not blob-backed or is missing its account or container. <!-- ^[smartdocs-web/devops-22] -->
- **Role grants are space-local.** A reader's roles contribute a union of grants through each space's own `access` section; every effective requirement must be covered. <!-- ^[smartdocs-web/code-47,smartdocs-content/security-access-roles] -->
- **The workflows run no unit-test suite.** The deployment smoke check only requests the site and expects HTTP (Hypertext Transfer Protocol) status 200, trying up to ten times. <!-- ^[smartdocs-web/devops-no-test-gate,smartdocs-web/devops-19] -->

## 🔗 Related

- [System architecture](../03.00-architecture/01-system-architecture.md) — the parts behind these flows
- [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md) and [publish content pipeline](../10.00-devops/04-publish-content-pipeline.md) — the workflows two of these flows run through
- [Coverage](../08.00-validation/07-coverage.md) — what is and is not verified
