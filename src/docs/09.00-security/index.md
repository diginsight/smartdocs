---
title: "Security"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, security]
description: "Where trust changes in SmartDocs, how its security model works, who is responsible for what and where to read the detail."
source_sets: [authn-authz-surface, transport-and-crypto, secret-references, entry-points, pipeline-definition, settings-sources]
---

# Security

SmartDocs serves documentation that can be public, limited to signed-in readers or limited by role, and it decides on the server what each reader receives. <!-- ^[smartdocs-web/security-default-visibility,smartdocs-web/security-24,smartdocs-web-client/security-server-decides-access] --> Read this page for the overall model and your own responsibilities, then follow the links for detail.

## 📚 Table of contents

- [🎯 Introduction](#introduction)
- [🧱 Trust boundaries](#trust-boundaries)
- [🛡️ Security model](#security-model)
- [🤝 Who is responsible for what](#who-is-responsible-for-what)
- [🗺️ Pages in this section](#pages-in-this-section)
- [🔑 Key points](#key-points)
- [🔗 Related](#related)

## 🎯 Introduction

A trust boundary is a place where data or requests pass between parts that you trust differently, so something has to be checked or protected there. A SmartDocs site has boundaries toward readers, sign-in, content storage, optional services and the workflows that release it. <!-- ^[smartdocs-web/security-35] -->

| Term | Plain meaning | Example |
|---|---|---|
| Space | A section of the site with its own content and access rules <!-- ^[smartdocs-web/security-24] --> | Product documentation for signed-in readers |
| Operator | The person who deploys and configures a site | Sets the sign-in registration |
| Publisher | A person whose changes reach the published content | Merges an article to the publishing branch <!-- ^[smartdocs-content/devops-publish-workflow] --> |

## 🧱 Trust boundaries

The diagram shows where trust changes. Readers reach the host, the host reaches identity and storage services, and workflows release code and content toward Azure. <!-- ^[smartdocs-web/security-35] --> Dashed arrows mark parts that are optional.

```mermaid
flowchart TB
    R["<i class='bi bi-browser-edge'></i> Reader's browser"]
    W["<i class='bi bi-github'></i> Release workflows"]
    H["<i class='bi bi-server'></i> SmartDocs host"]
    I["<i class='bi bi-key'></i> Identity provider"]
    C[("<i class='bi bi-cloud'></i> Content store")]
    M["<i class='bi bi-gear'></i> Role provider"]
    O[("<i class='bi bi-database'></i> Cache, message bus,<br/>telemetry")]

    R <-->|"requests,<br/>filtered content"| H
    I <-.->|"sign-in, claims"| H
    H -->|"reads"| C
    H -.->|"loads"| M
    H -..->|"data"| O
    W -->|"deploys"| H
    W -->|"publishes"| C
```

*Trust changes at the reader's requests, at sign-in, at storage and services, and at release.*

The table says what protects each crossing.

| Boundary | What protects it | Example |
|---|---|---|
| Reader and host | The host filters pages, files, menus, search and live updates by space visibility; antiforgery checks protect forms. <!-- ^[smartdocs-authorization/security-surface-filtering,smartdocs-web/security-16] --> | A restricted space stays out of search. <!-- ^[smartdocs-web/security-search-access] --> |
| Host and identity provider | Optional sign-in with OpenID Connect (a standard sign-in protocol) <!-- ^[smartdocs-web/security-02] --> | A work account sign-in <!-- ^[smartdocs-web/security-02] --> |
| Host and role provider | The role provider is loaded from the host's `plugins` folder and trusted as part of the deployment. <!-- ^[smartdocs-web/security-role-provider-loading] --> | Limit who can change that folder. |
| Host and content store | An Azure credential for blob storage; no account key or connection string is accepted. <!-- ^[smartdocs-web/security-08] --> | A managed identity <!-- ^[smartdocs-web/environment-10] --> |
| Publication workflow and host | A shared notification key, which you set for every hosted site <!-- ^[smartdocs-web/security-05,smartdocs-web/security-06] --> | `Site:InvalidateApiKey` |
| Workflows and Azure | A federated sign-in that stores no client secret <!-- ^[smartdocs-web/security-09] --> | The deployment workflow <!-- ^[smartdocs-web/security-09] --> |
| SmartDocs Desktop and your computer | The viewer serves only the local machine and the browser session it launched. <!-- ^[smartdocs-web/security-desktop-loopback] --> | Its access preview doesn't protect the files themselves. <!-- ^[smartdocs-web/security-desktop-sign-in] --> |

## 🛡️ Security model

Access is granted per space. A space states which permissions it requires and which roles grant them, and a reader sees it only when all requirements are met. <!-- ^[smartdocs-web/security-24,smartdocs-content/security-restriction-granularity] --> **A space with no requirement is open to everyone while the site default is empty.** <!-- ^[smartdocs-web/security-default-visibility] --> An invalid or unreadable policy hides the space. <!-- ^[smartdocs-content/security-access-fail-closed] -->

| Principle | What it means | Example |
|---|---|---|
| The server decides | The browser app holds no roles or tokens. <!-- ^[smartdocs-web-client/security-reader-state] --> | It shows only the reader's display name. <!-- ^[smartdocs-web-client/security-reader-state] --> |
| Requirements only add up | No source removes a requirement another source sets. <!-- ^[smartdocs-authorization/security-effective-requirement] --> | Content can't lower a deployment's floor (its minimum requirement). <!-- ^[smartdocs-web/security-storage-ownership] --> |
| Listing isn't access control | `publish: false` and similar flags **don't restrict access**. <!-- ^[smartdocs-web/security-listing-flags] --> | A draft needs a restricted space to stay private. <!-- ^[smartdocs-web/security-listing-flags] --> |
| Published content is trusted | SmartDocs trusts the content it publishes. <!-- ^[smartdocs-web-shared/security-raw-markup-output] --> | Give publishing rights only to people you trust. |

## 🤝 Who is responsible for what

SmartDocs supplies the controls; operators, authors and publishers decide how they are used.

| Who | Responsible for | Example |
|---|---|---|
| SmartDocs | Applying space visibility on the server <!-- ^[smartdocs-authorization/security-surface-filtering] --> | Refusing a page with 403 <!-- ^[smartdocs-web/security-26] --> |
| Operator | Sign-in, secrets including the notification key, network and storage settings, logs and release permissions <!-- ^[smartdocs-web/security-secret-settings,smartdocs-web/security-browser-boundary] --> | Setting `AzureAd:ClientId` <!-- ^[smartdocs-web/security-02] --> |
| Space owner or author | The access policy of each space <!-- ^[smartdocs-content/security-access-carrier] --> | Adding `requires: [authenticated]` <!-- ^[smartdocs-content/security-access-example] --> |
| Publisher and reviewer | What goes into published content <!-- ^[smartdocs-content/devops-disclosure-pipeline-side] --> | Keeping private detail out of the source folder |
| Identity and hosting platform | Accounts, sign-in records and protection of stored data <!-- ^[smartdocs-web/security-audit-scope] --> | Your identity provider's sign-in records |
| Reader | Care on shared computers, because the browser may keep opened articles <!-- ^[smartdocs-web-client/security-page-http-cache] --> | Clearing browser data after use |

## 🗺️ Pages in this section

Pages are listed in reading order.

| Page | Covers |
|---|---|
| [Security posture](01-security-posture.md) | The eleven categories with status, evidence and limits, for example whether deployment is covered <!-- ^[smartdocs-web/security-35] --> |
| [Authentication and access control](02-authentication-and-access-control.md) | Sign-in, roles and space rules, for example a role-based space <!-- ^[smartdocs-web/security-24] --> |
| [Configuration, secrets and data protection](03-configuration-secrets-and-data.md) | Secret roles and stored data, for example the notification key <!-- ^[smartdocs-web/security-secret-settings] --> |
| [Supply chain, deployment and logging](04-supply-chain-deployment-and-logging.md) | Build checks, deployment, network and logs, for example lock files <!-- ^[smartdocs-web/security-lock-files] --> |
| [Public disclosure protection](05-public-disclosure-protection.md) | Gates before publication, for example the metadata check <!-- ^[smartdocs-content/security-publication-validation] --> |

## 🔑 Key points

- Turn sign-in on and set a requirement on every space that must be restricted. <!-- ^[smartdocs-web/security-sign-in-off,smartdocs-web/security-default-visibility] -->
- Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[smartdocs-web/security-06] -->
- Give publishing and deployment rights only to people you trust. <!-- ^[smartdocs-web-shared/security-raw-markup-output,smartdocs-web/security-pipeline-gates] -->
- After you deploy, check your site with accounts that should and shouldn't have access.

## 🔗 Related

- [Authentication and access](../03.00-architecture/08-authentication-and-access.md): the parts and flows behind sign-in and visibility
- [Physical architecture](../05.00-infrastructure/03-physical-architecture.md): where the reference environments run
- [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md): how the web app is released
- [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md): how content is released

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.40-doc-chapter-overview@2.4.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

