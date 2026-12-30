---
title: "Deploying the application"
author: "Dario Airoldi"
date: "2026-08-18"
description: "A change to the application code reaches a running environment."
source_sets:
  - deployment-descriptor
  - pipeline-definition
  - settings-sources
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.60-doc-use-case@3.0.0"
  evidence:
    - dossier: "_evidence/smartdocs-web/devops.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-content/devops.md"
      observed: "2026-12-30"
  gates: "pass-with-gaps"
  open_gaps: 1
-->

# Deploying the application

A developer merges a change to the application and each configured environment runs a new build of it. This page states the goal and its result; the procedure belongs to the [build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md).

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

- **Actor**: a developer who can change the `main` branch or start a workflow
- **Goal**: replace the running application with a current build
- **Components involved**: the host, browser client and shared library projects, and workflows `00` to `02` <!-- ^[smartdocs-web/devops-02,smartdocs-web/devops-07] -->

## ✅ Preconditions

- The self-hosted runner has a .NET 10 software development kit (SDK). <!-- ^[smartdocs-web/devops-09] -->
- The deployment's private settings are reachable and name the spaces and the target web application. <!-- ^[smartdocs-web/devops-13,smartdocs-web/devops-16] -->
- Every space kept in cloud blob storage has content that passes publication verification. <!-- ^[smartdocs-web/devops-publication-verification-gate] --> At commit `5f1ba91` the publication verification step only checks; on `main` as of 30 December 2026 (`935f970`), it also creates a missing publication marker when the content already in storage validates. <!-- ^[smartdocs-content/devops-host-deploy-publication-check,smartdocs-web/devops-publication-verification-gate] -->

## 🔬 Flow

| Step | Action | Expected result | Event / trigger |
|---|---|---|---|
| 1 | Merge an application change to `main`. To deploy by hand instead, start `01` (Learning Hub), `02` (documentation site) or both. <!-- ^[smartdocs-web/devops-07] --> | A merge starts both; a manual start runs only the workflow you choose. A run in progress isn't cancelled. <!-- ^[smartdocs-web/devops-07,smartdocs-web/devops-08] --> | Push under the application and build paths, or manual start |
| 2 | Follow the run. | Each calls workflow `00`, which checks, builds and deploys for its own environment. <!-- ^[smartdocs-web/devops-05,smartdocs-web/devops-06,smartdocs-web/devops-deploy-gate-order] --> | No new event |
| 3 | Read the result. | The run succeeds only after the site root answers Hypertext Transfer Protocol (HTTP) status 200, meaning success. <!-- ^[smartdocs-web/devops-19] --> | Run result |

Changes to Markdown files alone inside the three application project folders don't start a deployment. <!-- ^[smartdocs-web/devops-07] -->

## 🏁 Expected outcome

The target web application runs the new build with its environment's settings. <!-- ^[smartdocs-web/devops-web-deploy-job] --> The workflow is configured to build the tip of `main` at the time the job runs, which can be newer than the commit that started it. <!-- ^[smartdocs-web/devops-checkout-builds-main-tip] --> On 2026-12-29 a Learning Hub run succeeded, with a 200 answer at the first smoke check. <!-- ^[smartdocs-web/devops-run-deploy-20261229] -->

## ⚙️ Configuration notes

| Item | Meaning | Example |
|---|---|---|
| Repository variable `VERSION_PREFIX` | First part of the build version; the run number plus `BUILD_NUMBER_OFFSET` (default 0) follows. <!-- ^[smartdocs-web/devops-version-stamp] --> | `1.0.0` |
| Secret `SMARTDOCS_INVALIDATE_KEY` | Set a notification key for every hosted site; requests to refresh its content must then present it. Deployment writes it to the site's settings. <!-- ^[smartdocs-web/devops-18,smartdocs-web/devops-26] --> | `<secret-reference>` |

The two environments count their runs separately, so the same commit gets a different version in each. <!-- ^[smartdocs-web/devops-version-stamp] --> The [build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md) lists inputs and secrets.

## 📷 Visual walkthrough

The diagram shows who triggers what and what results: one change starts two callers, and both use the same reusable workflow for different environments.

```mermaid
flowchart TB
    Dev["<i class='bi bi-person'></i> Developer"]
    Hub["<i class='bi bi-github'></i> 01 Learning Hub"]
    Docs["<i class='bi bi-github'></i> 02 Docs site"]
    Build["<i class='bi bi-hammer'></i> 00 Build and deploy"]
    HubSite["<i class='bi bi-rocket-takeoff'></i> Learning Hub site"]
    DocsSite["<i class='bi bi-rocket-takeoff'></i> Documentation site"]
    Dev -->|"merges or starts"| Hub
    Dev -->|"merges or starts"| Docs
    Hub -->|"calls"| Build
    Docs -->|"calls"| Build
    Build -->|"deploys for testmc"| HubSite
    Build -->|"deploys for testmcdocs"| DocsSite
```

*Who triggers a deployment, and what results.*

## 🔀 Alternate and failure paths

| Situation | What happens |
|---|---|
| You deploy a site of your own, without these workflows | One script on your computer builds the application, adds your content and checks the site; see [Steps to deploy manually](../02.00-getting-started/05-host-and-publish.md#steps-to-deploy-manually). <!-- ^[smartdocs-web/devops-deploy-script,smartdocs-web/devops-deploy-script-content] --> |
| A check before configuration fails | Every later step is skipped, so the running application is not replaced. <!-- ^[smartdocs-web/devops-deploy-gate-order] --> |
| A space's content fails publication verification | The run stops before the web application is configured or deployed. <!-- ^[smartdocs-web/devops-publication-verification-gate] --> |
| Configuration fails partway | The site can be left partly reconfigured. <!-- ^[smartdocs-web/devops-deploy-gate-order] --> |
| The site doesn't answer 200 | The run fails, but the new build is already in place. <!-- ^[smartdocs-web/devops-19] --> |
| You want the previous build back | The workflows have no rollback step, and re-running an earlier run doesn't rebuild its commit. <!-- ^[smartdocs-web/devops-application-rollback] --> Put the earlier code on `main`, then run the deployment, as [Rollback](../10.00-devops/08-operate-diagnose-and-recover.md#rollback) describes. <!-- ^[smartdocs-web/devops-checkout-builds-main-tip] --> |

## 🧪 What proves it

The workflow's gates and the smoke check are the automated proof, and the smoke check looks only at the site root. <!-- ^[smartdocs-web/devops-deploy-gate-order,smartdocs-web/devops-19] --> No workflow runs on pull requests or runs a unit-test suite, so test before you merge. <!-- ^[smartdocs-web/devops-no-test-gate] --> No manual approval step is written into the workflows. <!-- ^[smartdocs-web/devops-27] -->

## 🕳️ Open questions

> **Not established** (2026-12-30): whether the hosting platform can restore a previous deployment; the workflows declare no restore, slot or backup operation. <!-- ^[gap] -->

## 🔗 Related

- [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md) — the procedure and its gates
- [Learning Hub deployment](../10.00-devops/02-learn-hub-deployment.md) and [docs site deployment](../10.00-devops/03-docs-site-deployment.md) — the two callers
- [testmc environment](../05.00-infrastructure/01-testmc-environment.md) and [testmcdocs environment](../05.00-infrastructure/02-testmcdocs-environment.md) — the environments deployed to
- [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md) — what to do when a deployment fails
- [Deployment smoke check](../08.00-validation/01-deployment-smoke-check.md) — what the last step verifies
