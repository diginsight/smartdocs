---
title: "Publishing content"
author: "Dario Airoldi"
date: "2026-08-18"
description: "An author merges Markdown to main and it becomes live without a build."
source_sets:
  - deployment-descriptor
  - settings-sources
  - entry-points
  - authn-authz-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.60-doc-use-case@3.0.0"
  evidence:
    - dossier: "_evidence/smartdocs-content/devops.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-content/data.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-content/security.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/devops.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web-shared/code.md"
      observed: "2026-12-30"
  gates: "pass-with-gaps"
  open_gaps: 1
-->

# Publishing content

An author merges a change to the documentation and the deployed site serves it, without rebuilding the application. This page states the goal and its result; the pipeline procedure belongs to [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md).

## 📚 Table of contents

- [🎯 Goal](#goal)
- [✅ Preconditions](#preconditions)
- [🔬 Flow](#flow)
- [🏁 Expected outcome](#expected-outcome)
- [⚙️ Configuration notes](#configuration-notes)
- [📷 Visual walkthrough](#visual-walkthrough)
- [🔀 Alternate and failure paths](#alternate-and-failure-paths)
- [🧪 What proves it](#what-proves-it)
- [🕳️ Open questions](#open-questions)
- [🔗 Related](#related)

## 🎯 Goal

- **Actor**: an author allowed to change the `main` branch
- **Goal**: make changed Markdown, images and settings reach readers
- **Components involved**: the content in `src/docs` (`smartdocs-content`), the publish workflow and the host (`smartdocs-web`) <!-- ^[smartdocs-content/data-01,smartdocs-content/devops-publish-workflow] -->

## ✅ Preconditions

- The target space, a mounted set of content, is stored in cloud blob storage and declared in the deployment's private settings. <!-- ^[smartdocs-content/devops-destination-resolution] -->
- The folder to publish holds at least one Markdown file. <!-- ^[smartdocs-content/devops-content-staging] -->
- The workflow's runner, cloud identity and secrets are set up, as the pipeline page describes. <!-- ^[smartdocs-content/devops-operator-prerequisites] -->
- Publishing rights go only to people you trust, because SmartDocs trusts the content it publishes. <!-- ^[smartdocs-web-shared/code-html-unsanitized] -->

## 🔬 Flow

| Step | Action | Expected result | Event / trigger |
|---|---|---|---|
| 1 | Merge the change to `main`, or start the workflow by hand. A push publishes only the default space; start other spaces by hand. <!-- ^[smartdocs-content/devops-publish-workflow,smartdocs-content/devops-operator-run] --> | One publication run starts; a run already in progress isn't cancelled. <!-- ^[smartdocs-content/devops-publish-workflow] --> | Push under `src/docs/**`, or manual start |
| 2 | Wait for the content check. | A problem in `metadata.yml` files, or a symbolic link, stops the run before anything is stored. <!-- ^[smartdocs-content/devops-metadata-gate] --> | No new event |
| 3 | Wait for the upload. | The stored content follows the source, and the publication is marked ready when the upload completes. <!-- ^[smartdocs-content/devops-current-publish-observed,smartdocs-content/devops-legacy-publish-order] --> | No new event |
| 4 | Check that the run succeeded. | The host was told which paths changed; if it never confirms, the run fails although the content is already stored. <!-- ^[smartdocs-web/devops-26] --> | Run result |
| 5 | Open the changed page. | The new content is served; an open article is told that its file changed. <!-- ^[smartdocs-web/code-nav-change-publication,smartdocs-web/code-nav-article-changed] --> | Browser |

The content check does not read article text, front matter or hyperlinks, so review those yourself before merging. <!-- ^[smartdocs-content/devops-metadata-gate] -->

## 🏁 Expected outcome

The run succeeds and readers get the new content without an application deployment. <!-- ^[smartdocs-web/devops-publication-kinds] --> A file removed from the source is also removed from storage. <!-- ^[smartdocs-content/devops-current-publish-observed,smartdocs-content/data-14] --> On 2026-12-30 one publication run succeeded this way; the host confirmed the change notice on the second attempt. <!-- ^[smartdocs-web/devops-run-publish-20261230] -->

## ⚙️ Configuration notes

| Item | Meaning | Example |
|---|---|---|
| `source-path` | Folder to publish on a manual start. It replaces the space's whole stored content, so name the matching space whenever you change it. <!-- ^[smartdocs-content/devops-operator-run,smartdocs-content/devops-change-set,smartdocs-content/data-14] --> | `src/docs` |
| `space-id` | Space to publish on a manual start. <!-- ^[smartdocs-content/devops-operator-run] --> | `diginsight.smartdocs` |
| `space-index` | The space's position in the settings, for a first publication into a container that doesn't declare the space yet. <!-- ^[smartdocs-content/devops-operator-run] --> | `0` |
| `access` section of the space's root `metadata.yml` | Says who may read the space; it is published with the content. <!-- ^[smartdocs-content/security-access-carrier] --> | `requires: [Read]` |

An access change takes effect through publication, so check it first: an invalid or unreadable policy hides the space. <!-- ^[smartdocs-content/security-access-fail-closed] --> A misspelled `access` key adds no restriction, unless the space requires an access policy. <!-- ^[smartdocs-content/security-access-misspelled-section] --> See the [access policy schema](../06.00-reference/07-access-file-schema.md).

On the older storage layout, everything in the published folder is uploaded apart from build and reserved folders. Hiding an article from the menu doesn't keep it off the site, and the workflow doesn't judge whether content is sensitive. <!-- ^[smartdocs-content/data-13,smartdocs-content/devops-disclosure-pipeline-side] -->

## 📷 Visual walkthrough

The diagram shows how a change reaches readers: the workflow checks it, stores it and tells the host, which then serves it.

```mermaid
flowchart TB
    Author["<i class='bi bi-person'></i> Author"]
    Workflow["<i class='bi bi-github'></i> Publish workflow"]
    Check["<i class='bi bi-patch-check'></i> Metadata check"]
    Store[("<i class='bi bi-cloud'></i> Blob storage")]
    Host["<i class='bi bi-server'></i> SmartDocs host"]
    Reader["<i class='bi bi-person'></i> Reader"]
    Author -->|"merges to main"| Workflow
    Workflow -->|"checks"| Check
    Check -->|"passes, files upload"| Store
    Store -->|"supplies content"| Host
    Workflow -->|"reports changed paths"| Host
    Host -->|"serves new pages"| Reader
```

*How a change reaches readers.*

The job graph and step list of a run are shown with the [publication pipeline](../10.00-devops/04-publish-content-pipeline.md).

## 🔀 Alternate and failure paths

| Situation | What happens |
|---|---|
| The space isn't found, is ambiguous or isn't in blob storage | The run fails before writing to storage. <!-- ^[smartdocs-content/devops-destination-resolution,smartdocs-web/devops-publish-gate-order] --> |
| The folder has no Markdown | The run fails rather than publish an empty site. <!-- ^[smartdocs-content/devops-content-staging] --> |
| An upload is interrupted in the older storage layout | The publication stays marked as in progress. <!-- ^[smartdocs-content/devops-legacy-publish-order] --> |
| The host reads a publication still in progress | Cached answers for that space are unavailable until it is ready. <!-- ^[smartdocs-web/code-cache-blob-revision-check] --> |
| You want to undo a publication | Neither the workflow nor its publication script offers a rollback operation. <!-- ^[smartdocs-web/devops-content-rollback] --> Put the earlier content on `main`, then run the publication, as [Rollback](../10.00-devops/08-operate-diagnose-and-recover.md#rollback) describes. <!-- ^[smartdocs-web/devops-checkout-builds-main-tip] --> |

## 🧪 What proves it

The workflow's own gates refuse a wrong destination, an empty folder and invalid metadata before storage changes. <!-- ^[smartdocs-web/devops-publish-gate-order] --> A successful run shows that the host confirmed the change notice, not that each page was opened and checked. <!-- ^[smartdocs-web/devops-26] --> The [publication checks](../08.00-validation/02-content-publish-checks.md) describe what is verified.

## 🕳️ Open questions

> **Not established** (2026-12-30): which file rules the privately held publisher applies when it uploads to the current storage layout; its script wasn't readable. Don't rely on it to leave out restricted files. <!-- ^[gap] -->

## 🔗 Related

- [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md) — the procedure and its stages
- [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md) — what to do when a publication fails
- [Caching and invalidation](../03.00-architecture/05-caching-and-invalidation.md) — what a change notice refreshes
- [testmcdocs environment](../05.00-infrastructure/02-testmcdocs-environment.md) — the environment the default publication targets
- [Reading a document](01-reading-a-document.md) — what the reader then sees
