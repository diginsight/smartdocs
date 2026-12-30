---
title: "Publish content pipeline"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, devops]
description: "The workflow that publishes one space's documentation content to blob storage and tells the site what changed."
source_sets:
  - pipeline-definition
  - release-gates
  - deployment-descriptor
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.60-doc-devops-pipeline@1.4.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/devops.md", observed: "2026-12-30"}
  gates: "pass-with-gaps"
  open_gaps: 1
-->

# Publish content pipeline

This page shows how a change to your documentation becomes the content a site serves, which checks run first, and what a failed run leaves behind. It publishes content without redeploying the application. <!-- ^[smartdocs-web/devops-publication-kinds] -->

## 📚 Table of contents

- [🎯 What it does](#what-it-does)
- [⚡ Triggers](#triggers)
- [🔀 Stages](#stages)
- [🚦 Gates](#gates)
- [📦 Artifacts](#artifacts)
- [🪜 Environment progression](#environment-progression)
- [🕳️ Open questions](#open-questions)
- [🔗 Related](#related)

## 🎯 What it does

The workflow is configured to write one space's files to its Azure Blob Storage container and then tell the serving site what changed. <!-- ^[smartdocs-web/devops-publication-kinds] --> A *space* here is one content collection that a site mounts.

- **Defined in**: `.github/workflows/03.PublishDocsContent.yml` <!-- ^[smartdocs-content/devops-publish-workflow] -->
- **Components**: `smartdocs-content`

Writing documentation is a separate activity, and so is deploying the application, which the [build and deploy pipeline](01-build-and-deploy-pipeline.md) does. SmartDocs trusts the content it publishes, so give publishing rights only to people you trust. <!-- ^[smartdocs-content/devops-disclosure-pipeline-side] -->

## ⚡ Triggers

The workflow is configured to start in two ways.

| Trigger | Condition |
|---|---|
| `push` to `main` | A change under `src/docs/**`, `eng/metadata-checks/**`, the web metadata, access-file, and folder-metadata sources, the three web project and lock files, the package and publication scripts, the upstream release pins, the shared build settings, or this workflow file <!-- ^[smartdocs-web/devops-20] --> |
| `workflow_dispatch` | Manual, with four optional inputs <!-- ^[smartdocs-web/devops-20] --> |

The manual inputs choose what to publish and where to read the destination from.

| Manual input | Default | Example of use |
|---|---|---|
| `space-id` | `diginsight.smartdocs` <!-- ^[smartdocs-web/devops-20] --> | Publish another configured space <!-- ^[smartdocs-content/devops-operator-run] --> |
| `space-index` | *(empty)* <!-- ^[smartdocs-web/devops-20] --> | Needed for a first publication into a container that doesn't declare the space yet <!-- ^[smartdocs-content/devops-operator-run] --> |
| `source-path` | `src/docs` <!-- ^[smartdocs-web/devops-20] --> | Publish another folder. It replaces the space's whole stored content, so set `space-id` to match <!-- ^[smartdocs-content/devops-operator-run,smartdocs-content/devops-legacy-publish-order] --> |
| `internal-config-path` | The `testmcdocs` overlay <!-- ^[smartdocs-web/devops-20] --> | Read the destination from another overlay file <!-- ^[smartdocs-content/devops-operator-run] --> |

An overlay path has the form `src/Diginsight.SmartDocs.Web/appsettings.<name>.json`; the default name is `TestmcDocs`. <!-- ^[smartdocs-web/devops-20,smartdocs-content/devops-operator-run] -->

**Warning:** publication removes stored files that aren't in the source folder, on both layouts. If you set `source-path` to a subfolder and leave the default space, the run deletes the rest of that site's content. <!-- ^[smartdocs-content/devops-legacy-publish-order,smartdocs-content/devops-current-publish-observed] -->

The job is fixed to the GitHub environment `testmcdocs`, which isn't an input. <!-- ^[smartdocs-web/devops-21] --> The concurrency group `publish-docs-content` doesn't cancel a run in progress. <!-- ^[smartdocs-web/devops-08] --> The job checks out the current tip of `main`, not the commit that triggered it. <!-- ^[smartdocs-web/devops-checkout-builds-main-tip] -->

Before the first run, you need these prerequisites. <!-- ^[smartdocs-content/devops-operator-prerequisites] -->

- A Blob space entry (storage account address and container name) and the web app name in the private configuration overlay. <!-- ^[smartdocs-content/devops-operator-prerequisites] -->
- A root `metadata.yml` in the content. <!-- ^[smartdocs-content/devops-operator-prerequisites] -->
- A self-hosted runner with the .NET 10 software development kit (SDK), PowerShell, Git, the GitHub command line (`gh`), and the Azure command-line interface (CLI). <!-- ^[smartdocs-content/devops-operator-prerequisites,smartdocs-web/devops-upstream-selection] -->
- A federated cloud identity that can write the container and read the web app. <!-- ^[smartdocs-content/devops-operator-prerequisites] -->
- The secrets `SMARTDOCS_INTERNAL_READ_TOKEN`, `AZURE_CLIENT_ID`, `AZURE_TENANT_ID`, and `SMARTDOCS_INVALIDATE_KEY`. <!-- ^[smartdocs-web/devops-secret-roles] -->

Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[smartdocs-web/devops-secret-roles,smartdocs-web/devops-26] -->

## 🔀 Stages

The workflow has one job, `publish`. It runs every check and calculation first, writes storage next, and notifies the site last. <!-- ^[smartdocs-web/devops-publish-gate-order] --> How the write happens depends on the container: one that holds files under `.smartdocs/` uses the current layout, and any other uses the legacy layout. <!-- ^[smartdocs-content/devops-layout-selection] -->

```mermaid
flowchart TB
    A["<i class='bi bi-patch-check'></i> Resolve, stage, and validate"] -->|"passes"| B["<i class='bi bi-key'></i> Sign in and compare files"]
    B -->|"current layout"| C["<i class='bi bi-terminal'></i> Private publisher writes the revision"]
    B -->|"legacy layout"| D["<i class='bi bi-cloud'></i> Marker set to publishing"]
    D -->|"then"| E["<i class='bi bi-cloud'></i> Upload, then delete stale files"]
    E -->|"then"| F["<i class='bi bi-patch-check'></i> Marker set to ready"]
    C -->|"committed"| G["<i class='bi bi-broadcast'></i> Invalidate the site"]
    F -->|"committed"| G
```

*A revision is current once its marker is ready; the site is told afterwards.*

The table lists what each stage does.

| Stage | What it does |
|---|---|
| Check out the overlay | Makes a sparse clone of the private configuration repository with a read token <!-- ^[smartdocs-web/devops-13] --> |
| Resolve the destination | Reads the space's `Source` and `Blob` settings and masks the storage and app names <!-- ^[smartdocs-content/devops-destination-resolution,smartdocs-web/devops-22] --> |
| Stage the content | Copies the source folder to a temporary folder and drops build folders, `node_modules`, and the reserved storage folders <!-- ^[smartdocs-content/devops-content-staging] --> |
| Prepare tools and validate | Checks .NET 10, downloads the upstream releases, and runs `validate-tree` on the staged folder <!-- ^[smartdocs-web/devops-publish-gate-order] --> |
| Sign in to Azure | Uses OpenID Connect (OIDC) federated credentials; no client secret is stored <!-- ^[smartdocs-web/devops-14] --> |
| Compute the change set | Compares staged files with stored blobs by name and Message-Digest 5 (MD5) hash <!-- ^[smartdocs-content/devops-change-set] --> |
| Publish, current layout | Runs the publisher kept in the private repository, the same one manual deployments use <!-- ^[smartdocs-web/devops-publish-layout-selection] --> |
| Publish, legacy layout | Marks the revision `publishing`, uploads with overwrite, deletes stale blobs, then marks it `ready` <!-- ^[smartdocs-content/devops-legacy-publish-order] --> |
| Invalidate the site | Posts the changed paths to `/_nav/invalidate`, or an empty body to flush everything when the paths are unknown or exceed 1,000 <!-- ^[smartdocs-web/devops-26] --> |

In the legacy layout, the marker is the file `_smartdocs/revision.json`. A revision becomes current when the same run that began it sets the state to `ready`. <!-- ^[smartdocs-web/devops-content-revision-legacy,smartdocs-content/devops-legacy-marker-guards] --> The pipeline assigns content no version number or tag; Git holds its history. <!-- ^[smartdocs-content/devops-content-versioning] -->

The job graph of a push-started run shows the single `publish` job (1), as seen on GitHub on 30 December 2026. <!-- ^[smartdocs-web/devops-publish-gate-order] --> The image doesn't show which commit the run published.

![Job graph of a content publication run started by a push, with one successful publish job marked 1](./images/sl-publish-run.png)
<!-- capture: slot=sl-publish-run; asset=images/sl-publish-run.png; date=2026-12-30 -->

*A [content publication](https://github.com/diginsight/smartdocs/actions/workflows/03.PublishDocsContent.yml) run (as of 30/12/2026).*

A run on 30 December 2026, which published commit `935f970`, succeeded through the current-layout publisher. <!-- ^[smartdocs-web/devops-run-publish-20261230] --> The run uploaded the changed files, removed the stale ones, and verified the result. <!-- ^[smartdocs-content/devops-current-publish-observed] --> The site accepted the second invalidation attempt. <!-- ^[smartdocs-web/devops-run-publish-20261230] -->

## 🚦 Gates

The first nine gates run before any storage write, so a failure there leaves stored content unchanged. <!-- ^[smartdocs-web/devops-publish-gate-order] --> The gates are listed in order.

| Gate | What must pass | What a failure stops or leaves |
|---|---|---|
| 1. Overlay clone | The read token is present <!-- ^[smartdocs-web/devops-13] --> | Stored content unchanged <!-- ^[smartdocs-web/devops-publish-gate-order] --> |
| 2. Destination | The space is found once, is Blob-sourced, and names its account and container <!-- ^[smartdocs-content/devops-destination-resolution,smartdocs-web/devops-22] --> | Stored content unchanged <!-- ^[smartdocs-web/devops-publish-gate-order] --> |
| 3. Staging | At least one `.md` or `.qmd` file remains <!-- ^[smartdocs-content/devops-content-staging] --> | Stored content unchanged <!-- ^[smartdocs-web/devops-publish-gate-order] --> |
| 4. .NET check | The runner has .NET 10 <!-- ^[smartdocs-web/devops-publish-gate-order] --> | Stored content unchanged <!-- ^[smartdocs-web/devops-publish-gate-order] --> |
| 5. Upstream releases | The download succeeds <!-- ^[smartdocs-web/devops-publish-gate-order] --> | Stored content unchanged <!-- ^[smartdocs-web/devops-publish-gate-order] --> |
| 6. Metadata validation | `validate-tree` accepts the staged `metadata.yml` files and the file-system links it checks <!-- ^[smartdocs-content/devops-metadata-gate] --> | Stored content unchanged <!-- ^[smartdocs-web/devops-publish-gate-order] --> |
| 7. Azure sign-in | The federated login succeeds <!-- ^[smartdocs-web/devops-publish-gate-order] --> | Stored content unchanged <!-- ^[smartdocs-web/devops-publish-gate-order] --> |
| 8. Space identification | The requested space is identified among the candidate containers <!-- ^[smartdocs-content/devops-destination-resolution] --> | Stored content unchanged <!-- ^[smartdocs-web/devops-publish-gate-order] --> |
| 9. Change set | Completes; if the container can't be listed, everything counts as changed <!-- ^[smartdocs-web/devops-publish-change-set] --> | Stored content unchanged <!-- ^[smartdocs-web/devops-publish-gate-order] --> |
| 10. Publication | The publisher or the legacy steps finish <!-- ^[smartdocs-web/devops-publish-gate-order] --> | In the legacy layout, a failure before completion leaves the marker `publishing` <!-- ^[smartdocs-content/devops-legacy-publish-order] --> |
| 11. Invalidation | One of five attempts returns a `version` <!-- ^[smartdocs-web/devops-26] --> | The run fails, but the publication stays committed <!-- ^[smartdocs-web/devops-26] --> |

If a run fails, read its log in this order: resolved space, change-set size, marker or publisher output, and invalidation attempts. <!-- ^[smartdocs-web/devops-diagnostics-runs] -->

- **Publication failed:** fix the cause, then select **Re-run jobs** on the original run. A re-run keeps its inputs, so start a new run when `space-id`, `source-path` or another input was wrong. While a legacy marker says `publishing`, a different run is refused, so the original run must complete first. <!-- ^[smartdocs-web/devops-content-revision-legacy] -->
- **Invalidation failed:** check that `SMARTDOCS_INVALIDATE_KEY` matches the site's `Site__InvalidateApiKey`, then re-run. <!-- ^[smartdocs-web/devops-secret-roles,smartdocs-web/devops-26] --> When storage already matches `main`, a re-run flushes the whole cache; a first push run skips the call. <!-- ^[smartdocs-content/devops-invalidation-step] -->

To recover from a bad publication, correct `main` and publish again. The workflow publishes the tip of `main`, so re-running an earlier run doesn't publish that run's commit. <!-- ^[smartdocs-web/devops-content-rollback,smartdocs-web/devops-checkout-builds-main-tip] --> [Roll back a change](08-operate-diagnose-and-recover.md#rollback) gives the steps.

On 29 December 2026, runs failed while downloading upstream releases and while detecting the storage layout; a run created on 28 December failed because no container declared the requested space. In all three, publication and invalidation didn't complete. <!-- ^[smartdocs-web/devops-run-publish-failures] -->

## 📦 Artifacts

The workflow's output is content in storage and a notice to the site; it assigns no release or package. <!-- ^[smartdocs-web/devops-publication-kinds,smartdocs-content/devops-content-versioning] -->

| Artifact | Produced by | Consumed by |
|---|---|---|
| Files in the content container <!-- ^[smartdocs-web/devops-publication-kinds] --> | Publication stage <!-- ^[smartdocs-web/devops-publish-layout-selection] --> | The serving site <!-- ^[smartdocs-web/devops-publication-kinds] --> |
| Revision marker <!-- ^[smartdocs-content/devops-content-versioning] --> | Publication stage <!-- ^[smartdocs-content/devops-legacy-publish-order,smartdocs-content/devops-current-publish-observed] --> | The publication state the host reads <!-- ^[smartdocs-content/devops-content-versioning] --> |
| Changed-path list <!-- ^[smartdocs-content/devops-change-set] --> | Change-set stage <!-- ^[smartdocs-content/devops-change-set] --> | The site's invalidation endpoint <!-- ^[smartdocs-content/devops-invalidation-step] --> |

The workflow doesn't build or run the prerender tool, and its legacy steps produce no stored renderings or search index. <!-- ^[prerender-tool/devops-workflow-absence] -->

## 🪜 Environment progression

Content goes from `main` to the container selected through the overlay, in one step. <!-- ^[smartdocs-web/devops-21,smartdocs-web/devops-27] --> Approval rules are set on the GitHub environment. <!-- ^[smartdocs-web/devops-27] --> Content publication and application deployment run independently of each other. <!-- ^[smartdocs-web/devops-publication-kinds] -->

## 🕳️ Open questions

> **Not established** (as of 30 December 2026): how the private publisher commits, keeps, and restores revisions in the current layout, and whether it creates stored renderings or search data. <!-- ^[gap] -->

## 🔗 Related

- [Content publish checks](../08.00-validation/02-content-publish-checks.md) — the gates above, in detail
- [Publishing content](../04.00-use-cases/03-publishing-content.md) — the same flow from an author's point of view
- [Caching and invalidation](../03.00-architecture/05-caching-and-invalidation.md) — what the final step is talking to
