---
title: "DevOps"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, devops]
description: "How SmartDocs documentation is written and published, how the application is deployed, and how SmartDocs Desktop is released."
source_sets:
  - pipeline-definition
  - release-gates
  - deployment-descriptor
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.61-doc-devops-overview.template.md@1.1.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/pe-artifacts/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# DevOps

This page shows how a change in the SmartDocs repository reaches readers and users, and which workflow delivers what. Use it to pick the right page before you publish, deploy or release.

## 📚 Table of contents

- [🎯 Delivery overview](#delivery-overview)
- [🗺️ Delivery map](#delivery-map)
- [🔀 Delivery flow](#delivery-flow)
- [🛠️ Build system](#build-system)
- [📄 Pages in this section](#pages-in-this-section)
- [🔑 Key points](#key-points)
- [🔗 Related](#related)

## 🎯 Delivery overview

Five activities are easy to confuse, and each one changes something different. The table keeps them apart.

| Activity | What starts it | What it changes | Start here |
|---|---|---|---|
| Writing the documentation | You, with the repository's prompts and agents <!-- ^[code-documentation-routes,code-checks-outside-ci] --> | Markdown pages in the repository <!-- ^[code-documentation-agents] --> | [Maintain the documentation](09-maintain-the-documentation.md) |
| Publishing content | A matching push to `main`, or a manual run <!-- ^[devops-20] --> | Files in one space's content container; the application isn't redeployed <!-- ^[devops-publication-kinds] --> | [Publish content pipeline](04-publish-content-pipeline.md) |
| Deploying the application | A matching push to `main`, or a manual run <!-- ^[devops-07] --> | Code and one environment's settings on one App Service <!-- ^[devops-publication-kinds] --> | [Build and deploy pipeline](01-build-and-deploy-pipeline.md) |
| Deploying a site by hand | You, with the deployment script on your computer <!-- ^[devops-deploy-script] --> | Code, settings and the content of your folders on one App Service <!-- ^[devops-deploy-script-content] --> | [Steps to deploy manually](../02.00-getting-started/05-host-and-publish.md#steps-to-deploy-manually) |
| Releasing SmartDocs Desktop or packages | A `desktop-v*` tag releases the viewer; packages have no publishing workflow <!-- ^[devops-desktop-triggers,devops-no-package-publication] --> | A GitHub Release with a setup file <!-- ^[devops-release-assets] --> | [Desktop build and release](06-desktop-build-and-release.md) |

The workflows deliver code to an app service that already exists. <!-- ^[devops-17] --> [Infrastructure](../05.00-infrastructure/index.md) says what you need before the first delivery.

## 🗺️ Delivery map

The map accounts for each group of components, including those that aren't shipped on their own.

| Component group | Pipeline | Artifact | Channel or environment |
|---|---|---|---|
| Web host, browser client and shared library | Workflows `01` and `02`, through `00` <!-- ^[devops-05,devops-06] --> | `smartdocs-deploy.zip` <!-- ^[devops-12] --> | The `testmc` and `testmcdocs` app services <!-- ^[devops-05,devops-06] --> |
| Authorization contracts | Built into the host; a change to this project alone doesn't start a deployment <!-- ^[code-105,devops-07] --> | Part of the host build <!-- ^[code-105] --> | Same as the host <!-- ^[code-105] --> |
| Documentation content | Workflow `03` <!-- ^[devops-publication-kinds] --> | Content files and a publication marker <!-- ^[devops-publication-kinds,devops-content-revision-legacy,devops-run-publish-20261230] --> | `testmcdocs` content storage <!-- ^[devops-21] --> |
| SmartDocs Desktop and its installer | Build SmartDocs Desktop (`04`) <!-- ^[devops-pipeline] --> | Windows setup file <!-- ^[devops-release-assets] --> | GitHub Releases <!-- ^[devops-release-assets] --> |
| Metadata checker | Used by workflow `03` to validate content <!-- ^[devops-publish-gate-order] --> | — | Not shipped: it runs inside the publication job <!-- ^[metadata-checks/devops-build-shape] --> |
| Prerender tool | None <!-- ^[devops-workflow-absence] --> | — | Not shipped: no workflow names it <!-- ^[devops-workflow-absence] --> |
| Sample role provider | None of its own <!-- ^[metadata-checks/devops-build-shape] --> | — | Not shipped: a sample that the metadata checker builds <!-- ^[metadata-checks/devops-build-shape] --> |
| Repository guidance and documentation tools | None <!-- ^[code-checks-outside-ci] --> | — | Not shipped: used from the repository <!-- ^[code-checks-outside-ci] --> |

The repository publishes no NuGet package through automation; it consumes upstream packages. <!-- ^[devops-no-package-publication,devops-upstream-inventory] --> [Packages and versioning](07-packages-and-versioning.md) covers them.

## 🔀 Delivery flow

Five workflows exist, numbered `00` to `04`. <!-- ^[devops-01] --> Workflow `00` is reusable: `01` and `02` call it, and it has no trigger of its own. <!-- ^[devops-02,devops-05,devops-06] -->

```mermaid
flowchart TB
    Push["<i class='bi bi-github'></i> Push to main or manual run"]
    Tag["<i class='bi bi-github'></i> Desktop tag or manual run"]
    Push -->|"starts"| W01["<i class='bi bi-github'></i> 01 Learning Hub"]
    Push -->|"starts"| W02["<i class='bi bi-github'></i> 02 Docs site"]
    Push -->|"starts"| W03["<i class='bi bi-github'></i> 03 Publish content"]
    Tag -->|"starts"| W04["<i class='bi bi-github'></i> 04 Desktop"]
    W01 -->|"calls"| W00["<i class='bi bi-hammer'></i> 00 Build and deploy"]
    W02 -->|"calls"| W00
    W00 -->|"deploys"| Apps["<i class='bi bi-server'></i> Two app services"]
    W03 -->|"publishes"| Storage["<i class='bi bi-cloud'></i> testmcdocs content storage"]
    W04 -->|"releases on a tag"| Release["<i class='bi bi-box-seam'></i> GitHub Release"]
```

*Which workflow delivers what: code to the app services, content to storage, and the viewer to a GitHub Release.* <!-- ^[devops-05,devops-06,devops-publication-kinds,devops-desktop-release-job] -->

The same information, with the conditions that start each workflow, is in this table.

| Workflow | Starts on | Delivers |
|---|---|---|
| `00` Build and deploy SmartDocs.Web | A call from `01` or `02` <!-- ^[devops-02] --> | The application build and settings, to the environment the caller names <!-- ^[devops-web-deploy-job] --> |
| `01` Deploy Learning Hub | Push to `main` on web or build paths, or manual run <!-- ^[devops-07] --> | The application, to `testmc` <!-- ^[devops-05] --> |
| `02` Deploy docs site | Push to `main` on web or build paths, or manual run <!-- ^[devops-07] --> | The application, to `testmcdocs` <!-- ^[devops-06] --> |
| `03` Publish docs content | Push to `main` on `src/docs` or publishing paths, or manual run <!-- ^[devops-20] --> | One space's content, to `testmcdocs` storage <!-- ^[devops-21,devops-publication-kinds] --> |
| Build SmartDocs Desktop (`04`) | A `desktop-v*` tag, or manual run that builds without releasing <!-- ^[devops-desktop-triggers,devops-desktop-release-job] --> | The setup file, to a GitHub Release <!-- ^[devops-release-assets] --> |

The publishing paths of `03` include the web project files and some shared build files, so one push can start both a deployment and a publication. <!-- ^[devops-07,devops-20] --> Each workflow then runs on its own. <!-- ^[devops-publication-kinds] -->

The image shows the workflow list (1) on the repository's **Actions** tab on GitHub, as observed on 30 December 2026. <!-- ^[devops-01] -->

![GitHub Actions sidebar listing the five workflows, outlined and marked 1](./images/sl-actions-workflows.png)
<!-- capture: slot=sl-actions-workflows; asset=images/sl-actions-workflows.png; date=2026-12-30 -->

*The repository's [workflows](https://github.com/diginsight/smartdocs/actions) (as of 30/12/2026).*

## 🛠️ Build system

For build entry points and local options, see [Run SmartDocs locally](../02.00-getting-started/02-run-smartdocs-locally.md).

## 📄 Pages in this section

The first pages follow the delivery routes; the last two help you operate and maintain.

| Page | Covers |
|---|---|
| [Build and deploy pipeline](01-build-and-deploy-pipeline.md) | Stages and gates of the reusable workflow |
| [Learning Hub deployment](02-learn-hub-deployment.md) | The caller that deploys to `testmc` |
| [Docs site deployment](03-docs-site-deployment.md) | The caller that deploys to `testmcdocs` |
| [Publish content pipeline](04-publish-content-pipeline.md) | How content is checked, written and announced to the site |
| [Keeping a private downstream in step](05-downstream-sync.md) | Reporting and merging public changes into a private copy |
| [Desktop build and release](06-desktop-build-and-release.md) | How a tag becomes a signed Windows installer |
| [Packages and versioning](07-packages-and-versioning.md) | Upstream packages and how versions are chosen |
| [Operate, diagnose and recover](08-operate-diagnose-and-recover.md) | What to check and do when a run or a site misbehaves |
| [Maintain the documentation](09-maintain-the-documentation.md) | How pages are regenerated and checked |

## 🔑 Key points

- One build workflow serves both site deployments, and each caller supplies its environment's inputs. <!-- ^[devops-02,devops-05,devops-06] -->
- Deployment uploads the zip to the App Service `/api/publish` endpoint with a Microsoft Entra ID token. <!-- ^[devops-12] -->
- A publication run fails if the site doesn't accept the cache invalidation after five attempts, although the content stays published. <!-- ^[devops-26] -->
- Environment settings come from a private repository, and workflows `00` and `03` sign in to Azure with OpenID Connect (OIDC) federated credentials. <!-- ^[devops-13,devops-14] -->
- Approval rules are set on the GitHub environment that a job names. <!-- ^[devops-27] -->

## 🔗 Related

- [Deployment smoke check](../08.00-validation/01-deployment-smoke-check.md) and [Content publish checks](../08.00-validation/02-content-publish-checks.md) — the deployment and publication checks
- [Physical architecture](../05.00-infrastructure/03-physical-architecture.md) — the environments they target
- [Security posture](../09.00-security/01-security-posture.md) — the pipeline's identity and secret handling
