---
title: "testmcdocs environment"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, infrastructure]
description: "The environment hosting the docs site deployment and receiving published content."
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

# testmcdocs environment

This page describes where the documentation site runs and receives its content: its resources, settings, connections and operations. Use it to compare what the repository declares with what was observed on 30 December 2026.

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
- [↔️ Differences from testmc](#differences-from-testmc)
- [🧾 Provenance](#provenance)
- [🔗 Related](#related)

## 🎯 Purpose

`testmcdocs` is one of the two GitHub deployment environments the workflows name. <!-- ^[environment-01] --> It hosts the **docs app service** — the deployment serving the `diginsight.smartdocs` content space, which is the publish workflow's default space. <!-- ^[devops-20] --> It is targeted by the *02 · Deploy docs site* workflow, <!-- ^[devops-06] --> and it is also the fixed environment of the *03 · Publish docs content* workflow. <!-- ^[devops-21] -->

That second point is the meaningful difference between the two environments: this one receives content, not just code. It's an example of a hosted SmartDocs, not a recommended design.

On 30 December 2026 the image below was taken from the signed-out home page. It lists several repositories' spaces; workflow `03` publishes one space of this repository per run. <!-- ^[devops-20,devops-22] -->

![Documentation site home page listing several repositories' documentation spaces with navigation and search](./images/sl-testmcdocs-home.png)
<!-- capture: slot=sl-testmcdocs-home; asset=images/sl-testmcdocs-home.png; date=2026-12-30 -->

*The home page of the [documentation site](https://docs-testmc-app-itn-01.azurewebsites.net/) on testmcdocs, signed out (as of 30/12/2026).*

## 🧭 Kind and deployment state

This is a cloud environment on Azure App Service. <!-- ^[environment-03] --> On 30 December 2026 it was deployed and running. <!-- ^[environment-docs-hosting-observed] --> The latest successful code deployment seen came from commit `0d73f75`, and the latest content publication from commit `935f970`. <!-- ^[environment-docs-delivery-observed] -->

## 🗺️ Topology

Readers reach the app service over HTTP Secure (HTTPS), and the app reads content from blob containers. One workflow deploys code; another writes content to the containers and asks the app to refresh. <!-- ^[environment-docs-https-observed,environment-10,environment-docs-delivery-declared] --> The App Service plan and the storage account are shared with `testmc`. <!-- ^[environment-difference-between-environments] -->

```mermaid
flowchart TB
    Reader["<i class='bi bi-person'></i> Reader"] -->|"opens over HTTPS"| App
    Deploy["<i class='bi bi-github'></i> Workflow 02"] -->|"deploys code"| App
    Publish["<i class='bi bi-github'></i> Workflow 03"] -->|"asks to refresh"| App
    App["<i class='bi bi-server'></i> Docs app service, shared plan"]
    App -->|"reads content"| Store[("<i class='bi bi-cloud'></i> testmcdocs containers in the shared storage account")]
    Publish -->|"writes content"| Store
```

*The resources that serve testmcdocs: code and content arrive by separate workflows.*

## 🧱 Provisioned resources

| Category | Resource role | Kind | Status on 30/12/2026 |
|---|---|---|---|
| Resource group | Application resource group | Looked up with `az webapp list` at deploy time rather than declared <!-- ^[devops-17] --> | Declared <!-- ^[devops-17] --> |
| Compute | Docs app service: runs the host | Azure App Service, Windows, `win-x64` <!-- ^[environment-03,environment-05] --> | Observed running <!-- ^[environment-docs-hosting-observed] --> |
| Compute | Shared plan: supplies the worker | Basic B1, one instance, Italy North <!-- ^[environment-docs-hosting-observed] --> | Observed present <!-- ^[environment-docs-hosting-observed] --> |
| Identity | App identity: reads content | System-assigned managed identity <!-- ^[environment-docs-identity-observed] --> | Observed present <!-- ^[environment-docs-identity-observed] --> |
| Identity | Deployment and publication identity | Federated workload identity, no stored client secret <!-- ^[devops-14] --> | Declared <!-- ^[devops-14] --> |
| Network | Virtual network integration | Integration of the app service <!-- ^[environment-docs-hosting-observed] --> | Observed present <!-- ^[environment-docs-hosting-observed] --> |
| Storage | Content storage containers | Blob containers in the shared storage account; the publish workflow creates a container when absent <!-- ^[environment-08,environment-docs-storage-observed] --> | Observed present <!-- ^[environment-docs-storage-observed] --> |
| Monitoring | Application logs | Log files on the app service, and OpenTelemetry <!-- ^[environment-13,environment-docs-monitoring-declared] --> | Declared <!-- ^[environment-docs-monitoring-declared] --> |

The log files are in `%USERPROFILE%\LogFiles\Diginsight` on the app service. <!-- ^[environment-13] --> To export telemetry, set `OpenTelemetry:AzureMonitorConnectionString`, which is empty in the base settings. <!-- ^[environment-docs-monitoring-declared] -->

The application is deployed self-contained, so the platform's own .NET runtime is not relied on. <!-- ^[environment-06] -->

## 🖥️ Hosting settings

Most platform settings have no declaration, so the observed column is the only source for them. <!-- ^[environment-difference-undeclared-platform] -->

| Setting | Declared in the workflow | Observed on 30/12/2026 |
|---|---|---|
| Operating system and worker | Windows, 64-bit worker, .NET Framework version setting `v4.0` <!-- ^[environment-docs-hosting-declared] --> | Windows, 64-bit worker <!-- ^[environment-docs-hosting-observed] --> |
| Plan and region | Not declared <!-- ^[environment-docs-hosting-declared] --> | Basic B1, one instance, Italy North <!-- ^[environment-docs-hosting-observed] --> |
| Public reach and network | No virtual network declared <!-- ^[environment-docs-hosting-declared] --> | Publicly reachable, with virtual network integration <!-- ^[environment-docs-hosting-observed] --> |
| Session affinity | Not set by the workflow <!-- ^[devops-17] --> | On <!-- ^[environment-docs-hosting-observed] --> |
| Availability | One post-deployment request must return HTTP 200 <!-- ^[environment-docs-availability-declared] --> | One worker <!-- ^[environment-docs-availability-observed] --> |

## 💾 Storage

The publish workflow takes the account and container from the private overlay, creating the container if it's absent. <!-- ^[environment-docs-storage-declared] --> The settings below describe the account that holds the containers.

| Setting | Declared in the workflow | Observed on 30/12/2026 |
|---|---|---|
| Account kind | Not declared <!-- ^[environment-docs-storage-declared] --> | StorageV2 with hierarchical namespace, Italy North <!-- ^[environment-docs-storage-observed] --> |
| Redundancy and tier | Not declared <!-- ^[environment-docs-storage-declared] --> | Locally redundant storage (LRS), Hot tier <!-- ^[environment-docs-storage-observed] --> |
| Soft delete | Not declared <!-- ^[environment-docs-storage-declared] --> | Blob and container soft delete, 7 days <!-- ^[environment-docs-storage-observed] --> |

## ⚙️ Configuration surface

The deployment workflow writes these application settings. <!-- ^[devops-18] --> Deployed application settings weren't read, so none of them is confirmed by observation. <!-- ^[environment-07,environment-12] -->

| Setting | Declared in the workflow | Observed on 30/12/2026 |
|---|---|---|
| `AppsettingsEnvironmentName` | `TestmcDocs`, the name the caller passes; <!-- ^[devops-06] --> it selects the out-of-tree overlay <!-- ^[configuration-04] --> | No observation |
| `ASPNETCORE_ENVIRONMENT` | `Production` <!-- ^[devops-18] --> | No observation |
| `Site__MetricsSnapshotPath` | A path under the App Service data directory, where the navigation metrics snapshot is written <!-- ^[environment-12] --> | No observation |

The workflow also writes `Site__InvalidateApiKey` from the notification key. <!-- ^[devops-18] -->

The public base file now has an empty `Site:Spaces` array; the environment overlay, `appsettings.TestmcDocs.json`, declares each space's source and storage settings. <!-- ^[configuration-07,environment-02] --> Its identifier, route base and presentation can come from the content's root `metadata.yml`; see the [unified metadata contract](../06.00-reference/08-unified-metadata-contract.md#moving-space-settings-into-metadata). <!-- ^[configuration-space-composition] --> Environment-specific storage identity belongs in that external overlay. <!-- ^[configuration-26] -->

The host fills each key a `Site:Spaces` entry omits from the container's root `metadata.yml` `space` block at startup, <!-- ^[configuration-space-composition] --> and the publish workflow can find an entry without an `Id` by the `space.id` its container declares, or by the `space-index` input. <!-- ^[devops-22] -->

## 🔗 Connections

| From | To | Mechanism |
|---|---|---|
| Reader's browser | Docs app service | HTTPS; on 30/12/2026 a plain HTTP request was redirected and HTTPS answered 200 over HTTP/2 <!-- ^[environment-docs-https-observed] --> |
| Docs app service | Content storage containers | `DefaultAzureCredential` — in Azure, the App Service's managed identity; no storage credential is deployed with the application <!-- ^[environment-10] --> |
| Publish workflow | Content storage containers | Writes by one of two routes, chosen by the container's layout: the current layout uses the private repository's publisher; only a legacy-layout container gets the workflow's own `az storage blob upload-batch --overwrite true --auth-mode login` and removal of stale blobs. Both routes remove stored files that are no longer in the source <!-- ^[devops-publish-layout-selection,devops-24,devops-25] --> |
| Publish workflow | Docs app service | A `POST /_nav/invalidate` with the changed paths, the notification key in the `X-Invalidate-Key` header and a sixty-second timeout, up to five attempts; only a response carrying a `version` counts, and if all attempts fail the run fails although the content stays published <!-- ^[devops-26] --> |
| Deploy workflow | Docs app service | OpenID Connect (OIDC) sign-in, <!-- ^[devops-14] --> then the zip is posted to the deployment service's `/api/publish` endpoint with a Microsoft Entra token, not with `az webapp deploy`; up to three upload tries, then the deployment is polled until it succeeds, <!-- ^[devops-12] --> closed by a smoke check expecting HTTP 200 <!-- ^[devops-19] --> |

## 🔐 Security dependencies

Deploying and publishing need the workload identity's client and tenant identifiers and a read token for the private repository, all held as workflow secrets. <!-- ^[devops-secret-roles] --> Running needs an app identity that can read the content. <!-- ^[environment-10] --> The publication identity also needs write access to the content containers. <!-- ^[devops-24,environment-docs-delivery-declared] --> Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[configuration-22,devops-secret-roles] --> [Physical architecture](03-physical-architecture.md#access-and-restrictions) lists the access routes and restrictions for both environments.

## 🛠️ Operations

| Task | How it works |
|---|---|
| Deploy code | Push to `main` touching the web projects or build files, or run workflow `02` by hand <!-- ^[devops-07] --> |
| Publish content | Push to `main` touching `src/docs` or the publishing tools, or run workflow `03` by hand <!-- ^[devops-20] --> |
| Know what gets built | Both jobs take the tip of `main` when they run, not the commit that triggered them <!-- ^[devops-checkout-builds-main-tip] --> |
| Overlapping runs | A run in progress is left to finish <!-- ^[devops-08] --> |
| Diagnose a run | Per-step logs show deployment status, the change-set size, the publication marker state and the refresh result <!-- ^[devops-diagnostics-runs] --> |
| Recover | Change the code or content in `main` and deliver it again with workflow `02` or `03` <!-- ^[devops-application-rollback,devops-content-rollback,devops-checkout-builds-main-tip] --> |

On 30 December 2026 the latest observed publication used the current layout; its first refresh request timed out and the second was accepted. <!-- ^[devops-run-publish-20261230] -->

Before configuring the app service, a deployment checks the publication of each Blob space. On `main` at commit `935f970` it also creates a missing publication marker when the stored content validates; at commit `5f1ba91` it only checks. <!-- ^[devops-publication-verification-gate] --> The observed deployment ran commit `0d73f75`, which behaves like `main`. <!-- ^[environment-difference-deployed-workflow] -->

## ↔️ Differences from testmc

The two app services share a plan and a storage account, and match on hosting, availability and storage settings. <!-- ^[environment-difference-between-environments] -->

| Topic | `testmcdocs` | [`testmc`](01-testmc-environment.md) |
|---|---|---|
| Content containers | Its own <!-- ^[environment-difference-between-environments] --> | Its own <!-- ^[environment-difference-between-environments] --> |
| Content publication from this repository | Workflow `03` <!-- ^[environment-docs-delivery-declared] --> | Code deployment only <!-- ^[environment-learning-delivery-declared] --> |
| Settings overlay | `appsettings.TestmcDocs.json` <!-- ^[environment-02] --> | `appsettings.Testmc.json` <!-- ^[environment-02] --> |

## 🧾 Provenance

- **Evidence type**: declarations and live observation
- **Observed from**: repository source — workflow definitions and settings files — plus read-only platform and storage queries, root-page requests and the public run history <!-- ^[environment-docs-hosting-observed,environment-docs-delivery-observed] -->
- **Environment**: `testmcdocs`
- **Observed**: 30/12/2026
- **Reachable**: yes, the site answered on this date <!-- ^[environment-docs-https-observed] -->

<!-- capture-gap: slot=cloud-portal-testmcdocs; missing=cloud portal view of the testmcdocs resources; why=not captured; date=2026-12-30 -->

## 🔗 Related

- [Physical architecture](03-physical-architecture.md) — both environments side by side
- [Docs site deployment](../10.00-devops/03-docs-site-deployment.md) — the workflow that deploys here
- [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md) — the workflow that publishes content here
- [Publishing content](../04.00-use-cases/03-publishing-content.md) — the flow from a merge to a live page
- [testmc environment](01-testmc-environment.md) — the other environment
