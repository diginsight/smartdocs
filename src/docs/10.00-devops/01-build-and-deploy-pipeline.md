---
title: "Build and deploy pipeline"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, devops]
description: "The reusable workflow that builds, configures and deploys the application."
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
  gates: "pass"
  open_gaps: 0
-->

# Build and deploy pipeline

This page shows what has to pass before a new SmartDocs application build reaches a site, and what a failed step leaves behind. It covers application deployment only, not writing documentation, publishing content, or releasing SmartDocs Desktop or packages. <!-- ^[devops-publication-kinds] -->

## 📚 Table of contents

- [🎯 What it does](#what-it-does)
- [⚡ Triggers](#triggers)
- [🔀 Stages](#stages)
- [🚦 Gates](#gates)
- [📦 Artifacts](#artifacts)
- [🪜 Environment progression](#environment-progression)
- [🔗 Related](#related)

## 🎯 What it does

The workflow is configured to build the application as a self-contained executable, merge in a private configuration overlay, configure the target Azure App Service, deploy a zip, and check that the site answers. <!-- ^[devops-deploy-gate-order] -->

- **Defined in**: `.github/workflows/00.BuildSmartDocsWeb.yml` <!-- ^[devops-02] -->
- **Components**: `smartdocs-web`, `smartdocs-web-client`, `smartdocs-web-shared`

To deploy from your own computer, without this workflow and the private scripts it calls, follow the [steps to deploy manually](../02.00-getting-started/05-host-and-publish.md#steps-to-deploy-manually). <!-- ^[devops-deploy-script] -->

This page describes the workflow as it is on `main` at commit `935f970`. <!-- ^[devops-web-deploy-job] --> The checkout at commit `5f1ba91` differs in one step: it only checks that each content space is published. <!-- ^[devops-publication-verification-gate] -->

## ⚡ Triggers

It's a **reusable workflow**: another workflow invokes it through `workflow_call`, and it has no trigger of its own. <!-- ^[devops-02] --> [Learning Hub deployment](02-learn-hub-deployment.md) and [Docs site deployment](03-docs-site-deployment.md) call it. <!-- ^[devops-05,devops-06] --> The inputs are what make one deployment differ from another.

| Input | Default | Purpose |
|---|---|---|
| `environment-name` | *(required)* <!-- ^[devops-02] --> | Names the configuration overlay environment the site loads, for example `Testmc` <!-- ^[devops-18,devops-05] --> |
| `runtime-identifier` | `win-x64` <!-- ^[devops-02] --> | The publish target; the projects declare `win-x64` and `win-x86` <!-- ^[devops-locked-restore] --> |
| `internal-config-path` | `src/Diginsight.SmartDocs.Web/appsettings.Testmc.json` <!-- ^[devops-02] --> | Which overlay file to stage <!-- ^[devops-02] --> |
| `deployment-environment` | `testmc` <!-- ^[devops-02] --> | The GitHub environment the job runs in <!-- ^[devops-web-deploy-job] --> |
| `publish-release` | `false` <!-- ^[devops-02] --> | Publishes a GitHub Release of the build; no current caller turns it on <!-- ^[devops-web-release-disabled] --> |

The run also needs secrets, listed here by the role each one plays.

| Secret | Role | Required |
|---|---|---|
| `SMARTDOCS_INTERNAL_READ_TOKEN` | Reads the private configuration repository <!-- ^[devops-secret-roles] --> | Yes <!-- ^[devops-03] --> |
| `AZURE_CLIENT_ID` | Identifies the cloud workload identity <!-- ^[devops-secret-roles] --> | Yes <!-- ^[devops-03] --> |
| `AZURE_TENANT_ID` | Identifies the directory of that identity <!-- ^[devops-secret-roles] --> | Yes <!-- ^[devops-03] --> |
| `SMARTDOCS_INVALIDATE_KEY` | Notification key, also written to the site's settings <!-- ^[devops-secret-roles] --> | Yes, for a hosted site <!-- ^[devops-secret-roles] --> |

Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[devops-secret-roles,devops-26] -->

The workflow checks out the current tip of `main`, not the commit that triggered it. A queued or re-run job therefore builds whatever `main` holds when it executes. <!-- ^[devops-checkout-builds-main-tip] -->

## 🔀 Stages

The workflow has one job, `build-and-deploy`, on a self-hosted runner. <!-- ^[devops-web-deploy-job] --> The job declares `id-token: write` and `contents: read`. <!-- ^[devops-04] --> Its package download needs the GitHub command line (`gh`) on the runner; see the [runner prerequisites](04-publish-content-pipeline.md#triggers). <!-- ^[devops-upstream-selection] --> Its steps run in one line, and each one must pass before the next starts. <!-- ^[devops-deploy-gate-order] -->

```mermaid
flowchart TB
    A["<i class='bi bi-github'></i> Check out main and the overlay"] -->|"passes"| B["<i class='bi bi-patch-check'></i> Check .NET 10 and upstream releases"]
    B -->|"passes"| C["<i class='bi bi-hammer'></i> Publish and repair assets"]
    C -->|"passes"| D["<i class='bi bi-gear'></i> Stage the overlay"]
    D -->|"passes"| E["<i class='bi bi-key'></i> Sign in to Azure"]
    E -->|"passes"| F["<i class='bi bi-patch-check'></i> Verify content publications"]
    F -->|"passes"| G["<i class='bi bi-gear'></i> Configure App Service"]
    G -->|"passes"| H["<i class='bi bi-rocket-takeoff'></i> Deploy the zip"]
    H -->|"passes"| I["<i class='bi bi-patch-check'></i> Smoke check"]
```

*The gates that must pass before and after the build is deployed.*

The table says what each stage does. An optional release step sits between asset repair and overlay staging, and the current callers skip it. <!-- ^[devops-deploy-gate-order,devops-web-release-disabled] -->

| Stage | What it does |
|---|---|
| Check out configuration overlay | Makes a sparse clone of the private configuration repository with the read token <!-- ^[devops-13] --> |
| Verify .NET software development kit (SDK) | Checks that the runner's installed SDK matches `10.*` <!-- ^[devops-09] --> |
| Download upstream releases | Fetches the pinned Diginsight packages and checks each release's manifest, checksums, sizes, and package identity <!-- ^[devops-upstream-inventory,devops-upstream-verification] --> |
| Publish | Runs a self-contained `dotnet publish` with a locked restore and the computed version <!-- ^[devops-10,devops-locked-restore] --> |
| Repair empty compressed assets | Removes zero-byte Brotli files under the WebAssembly framework folder and prunes their manifest entries <!-- ^[devops-11] --> |
| Stage configuration overlay | Reads and masks `Deployment.WebAppName`, then removes the `Deployment` section from the staged settings <!-- ^[devops-15] --> |
| Sign in to Azure | Uses OpenID Connect (OIDC) federated credentials, so no client secret is stored <!-- ^[devops-14] --> |
| Verify publications | For every space served from Azure Blob Storage, creates a publication marker only if none exists and the content validates; it never mirrors or prunes source files <!-- ^[devops-publication-verification-gate] --> |
| Configure App Service | Finds the app, sets the worker bitness and framework version, and writes the application settings <!-- ^[devops-17,devops-18] --> |
| Deploy | Posts `smartdocs-deploy.zip` to the App Service deployment endpoint `/api/publish` with a Microsoft Entra ID token, trying the upload up to three times <!-- ^[devops-12] --> |
| Smoke check | Requests the site root up to ten times, 15 seconds apart, expecting Hypertext Transfer Protocol (HTTP) status 200 <!-- ^[devops-19] --> |

The job graph of a manually started [Learning Hub deployment](02-learn-hub-deployment.md) shows the single job (1), as seen on GitHub on 30 December 2026. <!-- ^[devops-web-deploy-job,devops-run-deploy-20261229] --> That run built `0d73f75`, an earlier `main` commit with the same build workflow. <!-- ^[devops-run-deploy-20261229] -->

![Job graph of a manual Learning Hub deployment run with one successful build-and-deploy job, marked 1](./images/sl-build-run.png)
<!-- capture: slot=sl-build-run; asset=images/sl-build-run.png; date=2026-12-30 -->

*A [build and deploy run](https://github.com/diginsight/smartdocs/actions) (as of 30/12/2026).*

## 🚦 Gates

A failing gate stops every later step. <!-- ^[devops-deploy-gate-order] --> The gates are listed in the order they run.

| Gate | Criterion | What a failure stops or leaves |
|---|---|---|
| Overlay clone | The read token is present <!-- ^[devops-13] --> | Nothing is built <!-- ^[devops-deploy-gate-order] --> |
| SDK check | The SDK version matches `10.*` <!-- ^[devops-09] --> | Nothing is built <!-- ^[devops-deploy-gate-order] --> |
| Upstream releases | Every downloaded release passes verification <!-- ^[devops-upstream-verification] --> | Nothing is built <!-- ^[devops-deploy-gate-order] --> |
| Publish | The locked restore succeeds and the executable exists <!-- ^[devops-10,devops-locked-restore] --> | Nothing is deployed <!-- ^[devops-deploy-gate-order] --> |
| Asset repair | No empty framework asset remains <!-- ^[devops-11] --> | Nothing is deployed <!-- ^[devops-deploy-gate-order] --> |
| Overlay staging | The overlay declares `Site.Spaces` and `Deployment.WebAppName` <!-- ^[devops-16] --> | Azure isn't signed in to or changed <!-- ^[devops-deploy-gate-order] --> |
| Azure sign-in | The federated login succeeds <!-- ^[devops-deploy-gate-order] --> | App Service isn't changed <!-- ^[devops-deploy-gate-order] --> |
| Publication verification | Every Blob space has a publication or gets one; all spaces are checked before the step fails <!-- ^[devops-publication-verification-gate] --> | App Service is neither configured nor deployed to <!-- ^[devops-publication-verification-gate] --> |
| App Service configuration | Login, lookup, and updates succeed <!-- ^[devops-17] --> | No deployment, but the site can be left partly reconfigured <!-- ^[devops-deploy-gate-order] --> |
| Deployment | The deployment reaches status 4 (success), polled every 10 seconds up to 90 times <!-- ^[devops-12] --> | No smoke check; the failure can occur after the build was uploaded <!-- ^[devops-deploy-gate-order] --> |
| Smoke check | The site root returns HTTP 200 <!-- ^[devops-19] --> | The run fails, but the new build is already in place <!-- ^[devops-19] --> |

These gates check the build and the deployment, so run your own tests before a change reaches `main`. <!-- ^[devops-deploy-gate-order] -->

On 29 December 2026, one caller run failed at publication verification. <!-- ^[devops-run-verification-blocked-20261229] --> Another stopped at an earlier check-only form of that step. A third failed in the deploy step because no Entra token could be acquired. <!-- ^[devops-run-deploy-failures-20261229] --> Each run log records the version, per-space verification, upload acceptance, deployment status, and smoke-check status codes. <!-- ^[devops-diagnostics-runs] -->

## 📦 Artifacts

The job declares no outputs and uploads no workflow artifact; what it produces lands on the target App Service. <!-- ^[devops-web-deploy-job] -->

| Artifact | Produced by | Consumed by |
|---|---|---|
| `smartdocs-deploy.zip`, a zip of the publish folder <!-- ^[devops-12] --> | Publish and deploy stages <!-- ^[devops-10,devops-12] --> | The App Service deployment endpoint <!-- ^[devops-12] --> |
| Application settings <!-- ^[devops-18] --> | Configure App Service <!-- ^[devops-18] --> | The deployed site <!-- ^[devops-18] --> |
| Publication markers, only where a space had none <!-- ^[devops-publication-verification-gate] --> | Publication verification <!-- ^[devops-publication-verification-gate] --> | The content publication state of that space <!-- ^[devops-publication-verification-gate] --> |

The settings are `AppsettingsEnvironmentName` (the `environment-name` input), `ASPNETCORE_ENVIRONMENT=Production`, `Site__MetricsSnapshotPath` in the App Service data folder, and `Site__InvalidateApiKey`, which takes the notification key. <!-- ^[devops-18] -->

The build version is the repository variable `VERSION_PREFIX` (default `1.0.0`) followed by the run number plus the variable `BUILD_NUMBER_OFFSET` (default 0). The two callers count runs separately, so the same commit gets a different version on each target. <!-- ^[devops-version-stamp] --> [Packages and versioning](07-packages-and-versioning.md) covers where the upstream packages come from.

## 🪜 Environment progression

Each caller deploys straight to its own target on a push or a manual dispatch. Approval rules are set on the GitHub environment. <!-- ^[devops-27] -->

To recover from a bad deployment, correct `main` and deliver again. The workflow builds the tip of `main`, so re-running an earlier run doesn't rebuild that run's commit. <!-- ^[devops-application-rollback,devops-checkout-builds-main-tip] --> [Roll back a change](08-operate-diagnose-and-recover.md#rollback) gives the steps.

## 🔗 Related

- [Learning Hub deployment](02-learn-hub-deployment.md) and [Docs site deployment](03-docs-site-deployment.md) — the two callers
- [Publish content pipeline](04-publish-content-pipeline.md) — how content reaches a site without redeploying it
- [Deployment smoke check](../08.00-validation/01-deployment-smoke-check.md) — the final gate, in detail
- [Deploying the application](../04.00-use-cases/04-deploying-the-application.md) — the same flow from an operator's point of view
