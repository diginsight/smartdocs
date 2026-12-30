---
title: "testmc environment"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, infrastructure]
description: "The environment hosting the Learning Hub deployment."
source_sets:
  - deployment-descriptor
  - settings-sources
  - infrastructure-definition
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.40-doc-infrastructure-environment@1.5.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# testmc environment

This page describes where the Learning Hub deployment of SmartDocs runs: its resources, settings, connections and operations. Use it to compare what the repository declares with what was observed on 30 December 2026.

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [🧭 Kind and deployment state](#kind-and-deployment-state)
- [🗺️ Topology](#topology)
- [🧱 Provisioned resources](#provisioned-resources)
- [🖥️ Hosting settings](#hosting-settings)
- [💾 Storage](#storage)
- [⚙️ Configuration surface](#configuration-surface)
- [🔗 Connections](#connections)
- [🔐 Security dependencies](#security-dependencies)
- [🛠️ Operations](#operations)
- [↔️ Differences from testmcdocs](#differences-from-testmcdocs)
- [🧾 Provenance](#provenance)
- [🔗 Related](#related)

## 🎯 Purpose

`testmc` is one of the two GitHub deployment environments the workflows name. <!-- ^[environment-01] --> It hosts the **Learning Hub app service**, which runs the Learning Hub deployment of Diginsight SmartDocs, and is targeted by the *01 · Deploy Learning Hub* workflow, which calls the reusable build-and-deploy workflow with the `testmc` deployment environment. <!-- ^[devops-05] --> It's an example of a hosted SmartDocs, not a recommended design.

On 30 December 2026 the image below was taken from the signed-out home page. It shows the Learning Hub space; a grey box covers the repository link.

![Learning Hub home page with a Learning Hub space card, navigation tree and search box](./images/sl-devlearn-home.png)
<!-- capture: slot=sl-devlearn-home; asset=images/sl-devlearn-home.png; date=2026-12-30 -->

*The Learning Hub home page in the [page layout](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor) on testmc, with the repository link redacted (as of 30/12/2026).*

## 🧭 Kind and deployment state

This is a cloud environment on Azure App Service. <!-- ^[environment-03] --> On 30 December 2026 it was deployed and running. <!-- ^[environment-learning-hosting-observed] --> The latest successful deployment seen that day was a manual run started on 29 December 2026 from commit `0d73f75`. <!-- ^[environment-learning-delivery-observed] -->

## 🗺️ Topology

Readers reach the app service over HTTP Secure (HTTPS), the app reads its content from blob containers, and a GitHub workflow deploys the code. <!-- ^[environment-learning-https-observed,environment-10,devops-05] --> The App Service plan and the storage account are shared with `testmcdocs`. <!-- ^[environment-difference-between-environments] -->

```mermaid
flowchart TB
    Reader["<i class='bi bi-person'></i> Reader"] -->|"opens over HTTPS"| App
    Workflow["<i class='bi bi-github'></i> Workflow 01"] -->|"deploys code"| App
    Overlay["<i class='bi bi-gear'></i> Private settings overlay"] -->|"supplies settings"| Workflow
    App["<i class='bi bi-server'></i> Learning Hub app service, shared plan"]
    App -->|"reads content"| Store[("<i class='bi bi-cloud'></i> testmc containers in the shared storage account")]
```

*The resources that serve testmc: one app service on a shared plan, and its containers in a shared storage account.*

## 🧱 Provisioned resources

| Category | Resource role | Kind | Status on 30/12/2026 |
|---|---|---|---|
| Resource group | Application resource group | Looked up with `az webapp list` at deploy time rather than declared <!-- ^[devops-17] --> | Declared <!-- ^[devops-17] --> |
| Compute | Learning Hub app service: runs the host | Azure App Service, Windows, `win-x64` <!-- ^[environment-03,environment-05] --> | Observed running <!-- ^[environment-learning-hosting-observed] --> |
| Compute | Shared plan: supplies the worker | Basic B1, one instance, Italy North <!-- ^[environment-learning-hosting-observed] --> | Observed present <!-- ^[environment-learning-hosting-observed] --> |
| Identity | App identity: reads content | System-assigned managed identity <!-- ^[environment-learning-identity-observed] --> | Observed present <!-- ^[environment-learning-identity-observed] --> |
| Identity | Deployment identity: deploys code | Federated workload identity, no stored client secret <!-- ^[devops-14] --> | Declared <!-- ^[devops-14] --> |
| Network | Virtual network integration | Integration of the app service <!-- ^[environment-learning-hosting-observed] --> | Observed present <!-- ^[environment-learning-hosting-observed] --> |
| Storage | Content store | Blob containers in the shared storage account <!-- ^[environment-learning-storage-observed,environment-difference-between-environments] --> | Observed present <!-- ^[environment-learning-storage-observed] --> |
| Monitoring | Application logs | Log files on the app service, and OpenTelemetry <!-- ^[environment-13,environment-learning-monitoring-declared] --> | Declared <!-- ^[environment-learning-monitoring-declared] --> |

The log files are in `%USERPROFILE%\LogFiles\Diginsight` on the app service. <!-- ^[environment-13] --> To export telemetry, set `OpenTelemetry:AzureMonitorConnectionString`, which is empty in the base settings. <!-- ^[environment-learning-monitoring-declared] -->

The application is deployed self-contained, so the runner's .NET software development kit (SDK) produces the build and the platform's own runtime is not relied on. <!-- ^[environment-06] -->

## 🖥️ Hosting settings

Most platform settings have no declaration, so the observed column is the only source for them. <!-- ^[environment-difference-undeclared-platform] -->

| Setting | Declared in the workflow | Observed on 30/12/2026 |
|---|---|---|
| Operating system and worker | Windows, 64-bit worker, .NET Framework version setting `v4.0` <!-- ^[environment-learning-hosting-declared] --> | Windows, 64-bit worker <!-- ^[environment-learning-hosting-observed] --> |
| Plan and region | Not declared <!-- ^[environment-learning-hosting-declared] --> | Basic B1, one instance, Italy North <!-- ^[environment-learning-hosting-observed] --> |
| Public reach and network | No virtual network declared <!-- ^[environment-learning-hosting-declared] --> | Publicly reachable, with virtual network integration <!-- ^[environment-learning-hosting-observed] --> |
| Session affinity | Not set by the workflow <!-- ^[devops-17] --> | On <!-- ^[environment-learning-hosting-observed] --> |
| Availability | One post-deployment request must return HTTP 200 <!-- ^[environment-learning-availability-declared] --> | One worker <!-- ^[environment-learning-availability-observed] --> |

## 💾 Storage

The public workflows say that Blob spaces take their account and container from the private overlay. <!-- ^[environment-learning-storage-declared] --> The repository's content publication workflow targets `testmcdocs` only. <!-- ^[devops-21] --> The settings below describe the account that holds those containers.

| Setting | Declared in the workflow | Observed on 30/12/2026 |
|---|---|---|
| Account kind | Not declared <!-- ^[environment-learning-storage-declared] --> | StorageV2 with hierarchical namespace, Italy North <!-- ^[environment-learning-storage-observed] --> |
| Redundancy and tier | Not declared <!-- ^[environment-learning-storage-declared] --> | Locally redundant storage (LRS), Hot tier <!-- ^[environment-learning-storage-observed] --> |
| Soft delete | Not declared <!-- ^[environment-learning-storage-declared] --> | Blob and container soft delete, 7 days <!-- ^[environment-learning-storage-observed] --> |

## ⚙️ Configuration surface

The deployment workflow writes these application settings. <!-- ^[devops-18] --> Deployed application settings weren't read, so none of them is confirmed by observation. <!-- ^[environment-07,environment-12] -->

| Setting | Declared in the workflow | Observed on 30/12/2026 |
|---|---|---|
| `AppsettingsEnvironmentName` | `Testmc`, the name the caller passes; <!-- ^[devops-05] --> it selects the out-of-tree overlay the host layers on top of its in-tree settings <!-- ^[configuration-04] --> | No observation |
| `ASPNETCORE_ENVIRONMENT` | `Production` <!-- ^[devops-18] --> | No observation |
| `Site__MetricsSnapshotPath` | A path under the App Service data directory, where the navigation metrics snapshot is written <!-- ^[environment-12] --> | No observation |

The workflow also writes `Site__InvalidateApiKey` from the notification key. <!-- ^[devops-18] -->

Every deployment sets the worker bitness and `--net-framework-version v4.0`, so it overwrites a manual change: 64-bit here, 32-bit when the runtime identifier is `win-x86`. <!-- ^[devops-17,environment-05] -->

Everything else arrives from the overlay, which the workflow selects by name for this environment: `appsettings.Testmc.json` from the private peer repository. <!-- ^[environment-02] --> The overlay's deployment section is masked and then **removed** before the settings file is staged into the published output, so the running application never sees the values used to place it. <!-- ^[devops-15] -->

## 🔗 Connections

| From | To | Mechanism |
|---|---|---|
| Reader's browser | Learning Hub app service | HTTPS; on 30/12/2026 a plain HTTP request was redirected and HTTPS answered 200 over HTTP/2 <!-- ^[environment-learning-https-observed] --> |
| GitHub Actions | Learning Hub app service | OpenID Connect (OIDC) sign-in, then the zip is posted to the deployment service's `/api/publish` endpoint with a Microsoft Entra token, not with `az webapp deploy`; up to three upload tries, then the deployment is polled until it succeeds <!-- ^[devops-14,devops-12] --> |
| GitHub Actions | Learning Hub app service | A closing smoke check, up to ten attempts fifteen seconds apart, expecting HTTP 200 <!-- ^[devops-19] --> |
| GitHub Actions | Private peer repository | Sparse clone for the settings overlay, authenticated with a read token <!-- ^[devops-13] --> |

Where a space in this environment declares `Source: Blob`, the host reaches that store with `DefaultAzureCredential` — in Azure, the App Service's managed identity — so no storage credential is deployed with the application. <!-- ^[environment-10] -->

## 🔐 Security dependencies

Deploying needs the workload identity's client and tenant identifiers and a read token for the private repository, all held as workflow secrets. <!-- ^[devops-secret-roles] --> Running needs an app identity that can read the content. <!-- ^[environment-10] --> Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[configuration-22,devops-secret-roles] --> [Physical architecture](03-physical-architecture.md#access-and-restrictions) lists the access routes and restrictions for both environments.

## 🛠️ Operations

| Task | How it works |
|---|---|
| Deploy | Push to `main` touching the web projects or build files, or run workflow `01` by hand <!-- ^[devops-07] --> |
| Know what gets built | The job builds the tip of `main` when it runs, not the commit that triggered it <!-- ^[devops-checkout-builds-main-tip] --> |
| Overlapping runs | A run in progress is left to finish <!-- ^[devops-08] --> |
| Diagnose a run | Per-step logs show the version, publication checks, deployment status and smoke-check codes <!-- ^[devops-diagnostics-runs] --> |
| Recover | Change `main` and deliver again; the job builds what `main` holds <!-- ^[devops-application-rollback,devops-checkout-builds-main-tip] --> |

A failed smoke check happens after the new build is already in place. <!-- ^[devops-19] -->

Before configuring the app service, the workflow checks the publication of each Blob space. On `main` at commit `935f970` it also creates a missing publication marker when the stored content validates; at commit `5f1ba91` it only checks. <!-- ^[devops-publication-verification-gate] --> The observed deployment ran commit `0d73f75`, which behaves like `main`. <!-- ^[environment-difference-deployed-workflow,devops-run-deploy-20261229] -->

## ↔️ Differences from testmcdocs

The two app services share a plan and a storage account, and match on hosting, availability and storage settings. <!-- ^[environment-difference-between-environments] -->

| Topic | `testmc` | [`testmcdocs`](02-testmcdocs-environment.md) |
|---|---|---|
| Content containers | Its own <!-- ^[environment-difference-between-environments] --> | Its own <!-- ^[environment-difference-between-environments] --> |
| Content publication from this repository | Code deployment only <!-- ^[environment-learning-delivery-declared] --> | Workflow `03` <!-- ^[environment-docs-delivery-declared] --> |
| Settings overlay | `appsettings.Testmc.json` <!-- ^[environment-02] --> | `appsettings.TestmcDocs.json` <!-- ^[environment-02] --> |

## 🧾 Provenance

- **Evidence type**: declarations and live observation
- **Observed from**: repository source — workflow definitions, settings files and launch profiles — plus read-only platform and storage queries, root-page requests and the public run history <!-- ^[environment-learning-hosting-observed,environment-learning-delivery-observed] -->
- **Environment**: `testmc`
- **Observed**: 30/12/2026
- **Reachable**: yes, the site answered on this date <!-- ^[environment-learning-https-observed] -->

<!-- capture-gap: slot=cloud-portal-testmc; missing=cloud portal view of the testmc resources; why=not captured; date=2026-12-30 -->

## 🔗 Related

- [Physical architecture](03-physical-architecture.md) — both environments side by side
- [Learning Hub deployment](../10.00-devops/02-learn-hub-deployment.md) — the workflow that targets this environment
- [Deploying the application](../04.00-use-cases/04-deploying-the-application.md) — the flow that reaches it
- [testmcdocs environment](02-testmcdocs-environment.md) — the other environment
