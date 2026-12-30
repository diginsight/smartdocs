---
title: "Content publish checks"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, validation]
description: "The checks content passes on its way to storage, what they leave unchecked, and when they last ran."
source_sets:
  - pipeline-definition
  - release-gates
---

# Content publish checks

Publishing checks where the content is going and whether its metadata files are valid before anything is written. This page shows what a passed publication proves, what it doesn't, and the latest recorded runs. <!-- ^[smartdocs-content/devops-destination-resolution,smartdocs-content/devops-metadata-gate] -->

## 📚 Table of contents

- [🎯 What it proves](#what-it-proves)
- [📋 Covered behaviours](#covered-behaviours)
- [🚫 What it does not prove](#what-it-does-not-prove)
- [▶️ Where execution is defined](#where-execution-is-defined)
- [📊 Dated result details](#dated-result-details)
- [🔗 Dependencies](#dependencies)
- [🚦 Where it gates](#where-it-gates)
- [🔗 Related](#related)

## 🎯 What it proves

Workflow `03 · Publish docs content` stops before any storage write when the destination is incomplete, no Markdown is staged, or a metadata file is invalid. <!-- ^[smartdocs-web/devops-publish-gate-order,smartdocs-web/devops-22,smartdocs-web/devops-23,metadata-checks/devops-ci-validate-tree] -->

- **Kind**: integration checks inside the publication workflow <!-- ^[smartdocs-web/devops-publish-gate-order] -->
- **Component under test**: the content about to be published and its destination <!-- ^[smartdocs-content/devops-destination-resolution,smartdocs-content/devops-content-staging] -->
- **Defined in**: `.github/workflows/03.PublishDocsContent.yml` and `eng/metadata-checks/` <!-- ^[metadata-checks/devops-ci-validate-tree] -->

In a publication run on GitHub, read on 30 December 2026, look at **Validate staged metadata** (1). It passed, and the cloud sign-in comes after it. The run used the current storage layout, so the four older upload steps show as skipped. The run shown may have published a later commit than the one this page describes. <!-- ^[metadata-checks/devops-ci-validate-tree,smartdocs-content/devops-layout-selection] -->

![Publication run steps with Validate staged metadata passed and four older-layout steps skipped](./images/sl-publish-checks.png)
<!-- capture: slot=sl-publish-checks; asset=images/sl-publish-checks.png; date=2026-12-30 -->

*The [validation steps](https://github.com/diginsight/smartdocs/actions/workflows/03.PublishDocsContent.yml) of publication (as of 30/12/2026).*

## 📋 Covered behaviours

The first four checks run before any storage write. The others run during or after publication, or by hand. <!-- ^[smartdocs-web/devops-publish-gate-order] -->

| Check | What it proves | Last recorded run |
|---|---|---|
| Destination | The space is served from Blob storage and names its account and container; a missing or ambiguous match fails. <!-- ^[smartdocs-web/devops-22] --> | Passed, 30 December 2026, run `52722291389` <!-- ^[smartdocs-web/devops-run-publish-20261230] --> |
| Staged content | At least one Markdown file remains after staging. <!-- ^[smartdocs-content/devops-content-staging] --> | Passed, 30 December 2026, run `52722291389` <!-- ^[smartdocs-web/devops-run-publish-20261230] --> |
| Metadata validation (`validate-tree`) | The staged `metadata.yml` files are valid. <!-- ^[metadata-checks/devops-ci-validate-tree,smartdocs-content/devops-metadata-gate] --> | Passed in the workflow, 30 December 2026 <!-- ^[metadata-checks/devops-observed-ci-validation] --> |
| Space identification (`describe-space`) | The root metadata can be read and the space matched. <!-- ^[metadata-checks/devops-ci-describe-space] --> | Passed, 30 December 2026, run `52722291389` <!-- ^[smartdocs-web/devops-run-publish-20261230] --> |
| Upload verification (current layout) | Stored files match the source files by length and MD5 checksum. <!-- ^[smartdocs-content/devops-current-publish-observed] --> | Passed, 30 December 2026: 577 files <!-- ^[smartdocs-content/devops-current-publish-observed] --> |
| Cache invalidation | The site answers the refresh request with a new version. <!-- ^[smartdocs-web/devops-26] --> | Passed on the second attempt, 30 December 2026 <!-- ^[smartdocs-web/devops-run-publish-20261230] --> |
| Publication protocol (`Test-Publication.ps1`, by hand) | The older layout's marker script handles ownership and failed writes, against a stand-in for the cloud tool. <!-- ^[metadata-checks/code-publication-script,smartdocs-content/devops-legacy-marker-guards] --> | Passed, 30 November 2026: 8 assertions <!-- ^[metadata-checks/code-results-storage] --> |

The publication protocol run predates assertions that the [script](https://github.com/diginsight/smartdocs/blob/main/eng/metadata-checks/Test-Publication.ps1) now has; run it again with `pwsh -File eng\metadata-checks\Test-Publication.ps1`.

You can run the metadata validation yourself before you push. A normal build restores its packages; `eng\Download-Dependencies.cmd` is the fallback when a version isn't on the public gallery yet. <!-- ^[smartdocs-web/devops-upstream-inventory,smartdocs-web/devops-upstream-selection] --> On 30 December 2026 it passed on a sample copy of this documentation: <!-- ^[metadata-checks/code-command-validate] -->

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj `
  -- validate-tree <content-folder>
```

```text
PASS: canonical metadata validated under '<content-folder>'.
```

*A clean run of the metadata checker on a local copy (as of 30/12/2026).*

On the same day, a small sample that misspelled `access.requires` as `require` failed with exit code 1: <!-- ^[metadata-checks/code-command-validate,metadata-checks/code-exit-codes] -->

```text
<content-folder>\metadata.yml: Unknown key 'require' in 'access'.
```

*The checker naming an unknown key inside `access` (as of 30/12/2026).*

## 🚫 What it does not prove

A passed publication doesn't show any of these:

- **Articles are well formed.** The metadata check doesn't read article Markdown or front matter. <!-- ^[smartdocs-content/devops-metadata-gate] -->
- **Links work.** It doesn't follow hyperlinks in articles. <!-- ^[smartdocs-content/devops-metadata-gate] -->
- **Pages render.** The workflow's content check validates metadata only. <!-- ^[smartdocs-content/devops-disclosure-pipeline-side] -->
- **The content is suitable to publish.** There is no classification check and no approval step, so review what you commit and give publishing rights only to people you trust. <!-- ^[smartdocs-content/devops-disclosure-pipeline-side,smartdocs-web/devops-27] -->
- **A bad publication can be undone.** Neither the workflow nor its marker script offers a rollback. <!-- ^[smartdocs-web/devops-content-rollback] -->
- **Readers already see the change.** If the site never confirms the refresh, the run fails although the content stays published. <!-- ^[smartdocs-web/devops-26] -->

No application test ran for this documentation. <!-- ^[metadata-checks/code-results-suites] -->

## ▶️ Where execution is defined

Triggers, inputs and prerequisites are described in [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md). <!-- ^[smartdocs-web/devops-20] -->

## 📊 Dated result details

Publication can fail for reasons other than these checks. On 30 December 2026, the run list showed 53 runs since 17 August 2026: 23 succeeded, 27 failed and 3 were cancelled. <!-- ^[smartdocs-content/devops-run-history] -->

| Date and run | Mode and environment | Result | Sequence or evidence gap |
|---|---|---|---|
| 30 December 2026, `52722291389` <!-- ^[smartdocs-web/devops-run-publish-20261230] --> | Push, documentation site, `935f970` | Succeeded. Current result: [Runs](https://github.com/diginsight/smartdocs/actions/workflows/03.PublishDocsContent.yml) <!-- ^[smartdocs-web/devops-run-publish-20261230] --> | Step log only |
| 29 December 2026, `52553432083` <!-- ^[smartdocs-web/devops-run-publish-failures] --> | Workflow of that date, documentation site, revision not recorded | Failed downloading packages. Current result: [Runs](https://github.com/diginsight/smartdocs/actions/workflows/03.PublishDocsContent.yml) <!-- ^[smartdocs-web/devops-run-publish-failures] --> | Step log only |
| 29 December 2026, `52542515726` <!-- ^[smartdocs-web/devops-run-publish-failures] --> | Workflow of that date, documentation site, revision not recorded | Failed detecting the storage layout. Current result: [Runs](https://github.com/diginsight/smartdocs/actions/workflows/03.PublishDocsContent.yml) <!-- ^[smartdocs-web/devops-run-publish-failures] --> | Step log only |

## 🔗 Dependencies

The destination check reads private settings, so a run needs access to them as well as to storage. <!-- ^[smartdocs-content/devops-operator-prerequisites] -->

| Depends on | Kind |
|---|---|
| Private settings overlay naming the storage account and container <!-- ^[smartdocs-content/devops-destination-resolution] --> | Required |
| A root `metadata.yml` and a cloud identity able to write the container <!-- ^[smartdocs-content/devops-operator-prerequisites] --> | Required |

## 🚦 Where it gates

The checks gate publication, not merging: the workflow has no pull-request trigger. <!-- ^[metadata-checks/devops-no-pr-gate] -->

## 🔗 Related

- [Rendering, navigation and link checks](03-rendering-navigation-and-links.md)
- [Publishing content](../04.00-use-cases/03-publishing-content.md)
- [Recorded results](08-recorded-results.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.80-doc-validation-unit@2.1.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
