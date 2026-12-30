---
title: "Physical architecture"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, infrastructure]
description: "The cloud resources behind the two reference environments, how they are reached, and what they share."
source_sets: [infrastructure-definition, deployment-descriptor, settings-sources]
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

# Physical architecture

This page maps the cloud resources that serve SmartDocs in its two reference environments, by role. Use it to see what exists, how each resource is reached, and what the two environments share or keep apart.

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [🧭 Kind and deployment state](#kind-and-deployment-state)
- [🗺️ Topology](#topology)
- [🧱 Resource inventory](#resource-inventory)
- [⚖️ Declared and observed settings](#declared-and-observed-settings)
- [↔️ Environment differences](#environment-differences)
- [⚙️ Configuration selection](#configuration-selection)
- [🔐 Access and restrictions](#access-and-restrictions)
- [🔗 Relationships](#relationships)
- [🧾 Provenance](#provenance)
- [🔗 Related](#related)

## 🎯 Purpose

The repository's workflows target two environments, `testmc` and `testmcdocs`. <!-- ^[environment-01] --> They are working examples of a hosted SmartDocs, not a recommended design: size and resilience settings are what these two happen to use.

The resources are described in two views. *Declared* means a workflow or settings file says it. *Observed* means read-only platform queries or web requests showed it on 30 December 2026. Neither view replaces the other.

## 🧭 Kind and deployment state

Both environments are cloud environments on Azure App Service. <!-- ^[environment-03] --> On 30 December 2026 both app services were running. <!-- ^[environment-learning-hosting-observed,environment-docs-hosting-observed] --> Each environment is deployed by its own workflow. <!-- ^[devops-publication-kinds,devops-05,devops-06] -->

| Environment | State | Detail page |
|---|---|---|
| `testmc` | Deployed, observed running <!-- ^[environment-learning-hosting-observed] --> | [testmc environment](01-testmc-environment.md) |
| `testmcdocs` | Deployed, observed running <!-- ^[environment-docs-hosting-observed] --> | [testmcdocs environment](02-testmcdocs-environment.md) |

## 🗺️ Topology

The two app services run on one App Service plan. Their content sits in one storage account, in separate containers. <!-- ^[environment-difference-between-environments] --> Each environment has its own deployment workflow, and only `testmcdocs` also has a content publication workflow in this repository. <!-- ^[devops-publication-kinds,devops-21] -->

```mermaid
flowchart TB
    Workflows["<i class='bi bi-github'></i> GitHub workflows"]
    subgraph Plan["One App Service plan"]
        Learn["<i class='bi bi-server'></i> testmc app service"]
        Docs["<i class='bi bi-server'></i> testmcdocs app service"]
    end
    subgraph Account["One storage account"]
        LearnContent[("<i class='bi bi-cloud'></i> testmc content containers")]
        DocsContent[("<i class='bi bi-cloud'></i> testmcdocs content containers")]
    end
    Workflows -->|"deploy code"| Learn
    Workflows -->|"deploy code"| Docs
    Learn -->|"reads"| LearnContent
    Docs -->|"reads"| DocsContent
    Workflows -->|"publish content"| DocsContent
```

*The two environments share a plan and a storage account, and keep their app services and containers apart.*

## 🧱 Resource inventory

The inventory covers the resources these two environments were seen to use. It isn't a listing of everything in a subscription or resource group.

| Environment | Resource role | Kind | Tier or size | Hosts | Status and source |
|---|---|---|---|---|---|
| Both | Shared hosting plan | App Service plan, Italy North | Basic B1, one instance | Both app services | Observed present, 30/12/2026 <!-- ^[environment-difference-between-environments,environment-learning-hosting-observed,environment-docs-hosting-observed] --> |
| `testmc` | Learning Hub app service | App Service on Windows | On the shared plan | SmartDocs host | Observed running, 30/12/2026 <!-- ^[environment-learning-hosting-observed] --> |
| `testmcdocs` | Docs app service | App Service on Windows | On the shared plan | SmartDocs host | Observed running, 30/12/2026 <!-- ^[environment-docs-hosting-observed] --> |
| Both | Shared content account | General-purpose v2 storage account, Italy North | Locally redundant, Hot tier | Content containers of both environments | Observed present, 30/12/2026 <!-- ^[environment-learning-storage-observed,environment-docs-storage-observed,environment-difference-between-environments] --> |
| Each | Application resource group | Resource group | Not applicable | The app service | Declared: looked up by the workflow at deploy time <!-- ^[devops-17] --> |
| Each | App identity | System-assigned managed identity | Not applicable | Used by its app service | Observed present, 30/12/2026 <!-- ^[environment-learning-identity-observed,environment-docs-identity-observed] --> |
| Both | Deployment identity | Federated workload identity | Not applicable | Used by the workflows | Declared <!-- ^[devops-14] --> |
| Both | Build runner | Self-hosted GitHub Actions runner, with a .NET 10 SDK | Not declared | Workflows `00` to `03` | Declared <!-- ^[devops-04,devops-09] --> |

The plan, region, virtual network integration, app identities and storage settings have no declaration in this repository. <!-- ^[environment-difference-undeclared-platform] -->

## ⚖️ Declared and observed settings

Hosting settings are the same in both environments. "Not declared" means the workflows say nothing about the setting.

| Setting | Declared in the workflow | Observed on 30/12/2026 |
|---|---|---|
| Operating system and worker | Windows, 64-bit worker <!-- ^[environment-learning-hosting-declared,environment-docs-hosting-declared] --> | Windows, 64-bit worker, in both <!-- ^[environment-learning-hosting-observed,environment-docs-hosting-observed] --> |
| Plan tier, instances, region | Not declared <!-- ^[environment-learning-hosting-declared,environment-docs-hosting-declared] --> | Basic B1, one instance, Italy North <!-- ^[environment-learning-hosting-observed,environment-docs-hosting-observed] --> |
| Virtual network | Not declared <!-- ^[environment-learning-hosting-declared,environment-docs-hosting-declared] --> | Both app services integrated with one <!-- ^[environment-learning-hosting-observed,environment-docs-hosting-observed] --> |
| Availability | One post-deployment request must return HTTP 200 <!-- ^[environment-learning-availability-declared,environment-docs-availability-declared] --> | One worker in each <!-- ^[environment-learning-availability-observed,environment-docs-availability-observed] --> |

Storage settings come from the same shared account, and the repository declares none of them.

| Setting | Declared in the workflow | Observed on 30/12/2026 |
|---|---|---|
| Account kind | Not declared <!-- ^[environment-learning-storage-declared,environment-docs-storage-declared] --> | StorageV2 with hierarchical namespace <!-- ^[environment-learning-storage-observed,environment-docs-storage-observed] --> |
| Redundancy and tier | Not declared <!-- ^[environment-learning-storage-declared,environment-docs-storage-declared] --> | Locally redundant storage (LRS), Hot tier <!-- ^[environment-learning-storage-observed,environment-docs-storage-observed] --> |
| Soft delete | Not declared <!-- ^[environment-learning-storage-declared,environment-docs-storage-declared] --> | Blob and container soft delete, 7 days <!-- ^[environment-learning-storage-observed,environment-docs-storage-observed] --> |

## ↔️ Environment differences

On 30 December 2026 the environments matched on region, worker count, identity type and storage settings. <!-- ^[environment-difference-between-environments] --> The main differences for delivery are these.

| Topic | `testmc` | `testmcdocs` |
|---|---|---|
| Deployment workflow | *01 · Deploy Learning Hub* <!-- ^[devops-05] --> | *02 · Deploy docs site* <!-- ^[devops-06] --> |
| Settings overlay selected by the workflow | `appsettings.Testmc.json` <!-- ^[environment-02] --> | `appsettings.TestmcDocs.json` <!-- ^[environment-02] --> |
| Content publication from this repository | Code deployment only <!-- ^[environment-learning-delivery-declared] --> | *03 · Publish docs content* <!-- ^[environment-docs-delivery-declared] --> |

## ⚙️ Configuration selection

The caller workflow names the environment, and the deploy step writes that name into the `AppsettingsEnvironmentName` application setting. <!-- ^[devops-05,devops-06,devops-18] --> The matching overlay comes from a private repository at deploy time. <!-- ^[environment-02,devops-13] --> Application settings in the deployed app services weren't read, so this remains a declaration. <!-- ^[environment-07] -->

## 🔐 Access and restrictions

This table lists the routes the repository declares, and who uses each one. It names mechanisms, never credentials.

| Environment or store | Authorized role | Mechanism | Forbidden target or restriction | Evidence |
|---|---|---|---|---|
| Both app services | Deployment identity | OpenID Connect (OIDC) federated sign-in, then a Microsoft Entra token <!-- ^[devops-14,devops-12] --> | Approval rules are set on the GitHub environment <!-- ^[devops-27] --> | Declared |
| Content containers | Deployment identity | Writes a publication marker only where a space has none, on `main` at commit `935f970`; at commit `5f1ba91` the step only checks <!-- ^[devops-publication-verification-gate] --> | Only when the content already in storage validates <!-- ^[devops-publication-verification-gate] --> | Declared |
| `testmcdocs` content containers | Publication identity | OIDC federated sign-in, storage commands in sign-in mode <!-- ^[devops-14,devops-24] --> | Publish job fixed to `testmcdocs` <!-- ^[devops-21] --> | Declared |
| Content containers | App identity of each app service | `DefaultAzureCredential`, the managed identity in Azure <!-- ^[environment-10] --> | No storage credential deployed with the application <!-- ^[environment-10] --> | Declared |
| Private settings repository | Workflows | Read token held as a workflow secret <!-- ^[devops-13] --> | Read by sparse clone <!-- ^[devops-13] --> | Declared |
| Content refresh on a hosted site | Publisher; workflow `03` for `testmcdocs` | `POST /_nav/invalidate`, key in the `X-Invalidate-Key` header <!-- ^[devops-26] --> | Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[configuration-22] --> | Declared |

Readers use the sites in a browser; sign-in and access rules are described in [Authentication and access](../03.00-architecture/08-authentication-and-access.md).

## 🔗 Relationships

The rows below separate reading a store from writing to it.

| From | To | Relationship or protocol | Status |
|---|---|---|---|
| Browser | Either app service | Web requests; plain HTTP is redirected to HTTP Secure (HTTPS) <!-- ^[environment-learning-https-observed,environment-docs-https-observed] --> | Observed, 30/12/2026 |
| Workflow `01` or `02` | Its app service | Deploy: zip upload over HTTPS <!-- ^[devops-12] --> | Declared |
| Each app service | Its content containers | Read <!-- ^[environment-10] --> | Declared |
| Workflow `01` or `02` | Its content containers | Write: a missing publication marker, on `main` at commit `935f970` <!-- ^[devops-publication-verification-gate] --> | Declared |
| Workflow `03` | `testmcdocs` content containers | Write <!-- ^[environment-docs-delivery-declared] --> | Declared; a successful run was observed <!-- ^[environment-docs-delivery-observed] --> |
| Workflow `03` | Docs app service | Invoke: cache invalidation request <!-- ^[devops-26] --> | Declared; an accepted request was observed <!-- ^[devops-run-publish-20261230] --> |

## 🧾 Provenance

| Field | Value |
|---|---|
| Evidence type | Declarations and live observation |
| Source | Workflows `00` to `03`, settings files, read-only platform and storage queries, root-page requests, GitHub Actions run history <!-- ^[environment-difference-between-environments,environment-docs-delivery-observed] --> |
| Environment or class | `testmc`, `testmcdocs` <!-- ^[environment-01] --> |
| Observed | 30/12/2026 |
| Reachable | Yes, both sites answered on this date <!-- ^[environment-learning-https-observed,environment-docs-https-observed] --> |

## 🔗 Related

- [Infrastructure](index.md): the chapter overview
- [testmc environment](01-testmc-environment.md) and [testmcdocs environment](02-testmcdocs-environment.md): settings and operations per environment
- [Desktop installation](04-desktop-installation.md): the installation on a user's own machine
- [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md): the workflow that deploys both
- [Configuration settings](../06.00-reference/01-configuration-settings.md): every setting and its source
