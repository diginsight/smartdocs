---
title: "Configuration, secrets and data protection"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, security]
description: "Which secrets SmartDocs uses, how they reach the host, what the host and browser keep, and what you set to protect it."
source_sets: [settings-sources, secret-references, composition-root, pipeline-definition]
---

# Configuration, secrets and data protection

SmartDocs takes its secrets from configuration that you supply at deployment, and it reads blob storage with an Azure identity instead of a stored storage key. <!-- ^[smartdocs-web/security-secret-settings,smartdocs-web/security-08] --> This page shows which secrets exist, how they reach the host, and what data the host and the reader's browser keep.

## 📚 Table of contents

- [🎯 Questions this page answers](#questions-this-page-answers)
- [🔑 Secrets by role](#secrets-by-role)
- [🔀 How secrets reach the host](#how-secrets-reach-the-host)
- [⚙️ Configuration controls](#configuration-controls)
- [🗄️ What is kept and where](#what-is-kept-and-where)
- [🔐 Data protection controls](#data-protection-controls)
- [🔎 What has been observed](#what-has-been-observed)
- [🔗 Related](#related)

## 🎯 Questions this page answers

| Question | Short answer | Example |
|---|---|---|
| Where do secrets live? | Outside the tracked settings: in an external settings file for your environment, in hosting application settings or in repository secrets. <!-- ^[smartdocs-web/security-secret-settings] --> | The notification key as a hosting application setting <!-- ^[smartdocs-web/security-06,smartdocs-web/security-secret-settings] --> |
| Does the host need a storage key? | No. It uses an Azure credential and accepts no account key, shared-access signature or connection string for content. <!-- ^[smartdocs-web/security-08] --> | A hosted site reading with its managed identity <!-- ^[smartdocs-web/environment-10] --> |
| What does the host keep? | Cached content, search index copies, a navigation count file and logs. <!-- ^[smartdocs-web/security-host-storage] --> | A search index copy in a temporary folder <!-- ^[smartdocs-web/security-host-storage] --> |

**Treat the host's settings and disks as sensitive: give access only to the people who operate the site.**

## 🔑 Secrets by role

The tracked base settings leave the sign-in identifiers, key vault address and telemetry connection empty. <!-- ^[smartdocs-web/security-secret-settings] --> You supply the values your deployment needs.

| Secret, by role | What it is for | Example of what you set |
|---|---|---|
| Content notification key | Checks that a request to refresh cached content comes from someone who holds the key. <!-- ^[smartdocs-web/security-05] --> | `Site:InvalidateApiKey`, for every hosted site <!-- ^[smartdocs-web/security-06] --> |
| Reader sign-in registration and any client credential | Lets readers sign in. <!-- ^[smartdocs-web/security-02,smartdocs-web/security-secret-settings] --> | `AzureAd:ClientId` set to `<your-client-id>` <!-- ^[smartdocs-web/security-02] --> |
| Telemetry connection | Sends telemetry to Azure Monitor. <!-- ^[smartdocs-web/configuration-secret-references] --> | `OpenTelemetry:AzureMonitorConnectionString` set to `<secret-reference>` <!-- ^[smartdocs-web/configuration-secret-references] --> |
| Message bus connection | Tells several host instances to drop cached entries. <!-- ^[smartdocs-web/configuration-cache-keys] --> | `Diginsight:SmartCache:ServiceBus:ConnectionString` set to `<secret-reference>` <!-- ^[smartdocs-web/configuration-cache-keys] --> |
| Distributed cache connection | Connects to an optional cache outside the host; it is secret when it carries a password. <!-- ^[smartdocs-web/security-host-storage,smartdocs-web/configuration-secret-references] --> | A Redis configuration value set to `<secret-reference>` <!-- ^[smartdocs-web/configuration-secret-references] --> |
| Private repository read token | Lets the deployment and publication workflows fetch the environment's settings. <!-- ^[smartdocs-web/security-pipeline-configuration] --> | A repository secret <!-- ^[smartdocs-web/devops-secret-roles] --> |
| Cloud workload identity identifiers | Let a workflow sign in to Azure without a stored client secret. <!-- ^[smartdocs-web/security-09,smartdocs-web/devops-secret-roles] --> | Repository secrets for the client and tenant identifiers <!-- ^[smartdocs-web/devops-secret-roles] --> |
| Installer signing key and password | Sign the Desktop installer. <!-- ^[smartdocs-web/devops-secret-roles] --> | Repository secrets used by the release job <!-- ^[smartdocs-web/devops-secret-roles] --> |

## 🔀 How secrets reach the host

In this repository's deployment, the workflow reads repository secrets, fetches the environment's settings file from a private companion repository, and configures the hosted site. <!-- ^[smartdocs-web/security-pipeline-configuration,smartdocs-web/devops-secret-roles] --> It writes the notification key from a repository secret to the site's application settings, and it removes the deployment-only section from the settings file before staging it. <!-- ^[smartdocs-web/devops-18,smartdocs-web/devops-15] -->

```mermaid
flowchart TB
    S["<i class='bi bi-github'></i> Repository secrets"]
    P["<i class='bi bi-gear'></i> Private environment settings"]
    W["<i class='bi bi-rocket-takeoff'></i> Deployment workflow"]
    A["<i class='bi bi-gear'></i> Hosting application settings"]
    B["<i class='bi bi-gear'></i> Tracked base settings"]
    H["<i class='bi bi-server'></i> SmartDocs host"]

    S -->|"supply token, identity, notification key"| W
    P -->|"fetched with the token"| W
    W -->|"writes settings"| A
    W -->|"stages the settings file"| H
    A -->|"are read by"| H
    B -->|"give non-secret defaults to"| H
```

*Secrets and environment settings reach the host through the deployment workflow and the hosting settings.*

The workflow registers log masks for the names it reads from the private settings: the web app, storage accounts and containers. <!-- ^[smartdocs-web/security-19] --> For local runs, a command-line argument overrides an environment variable, which overrides user secrets, which override the settings files. <!-- ^[smartdocs-web/configuration-precedence-hosted] --> [Configuration settings](../06.00-reference/01-configuration-settings.md) lists the full order.

## ⚙️ Configuration controls

| Control | What it covers | What you do | Example |
|---|---|---|---|
| Startup validation | The host refuses to start on the settings it checks, such as an unsupported default requirement or a session lifetime that isn't positive. <!-- ^[smartdocs-web/security-startup-validation] --> | Read the startup log after a settings change. | `Site:Authorization:SessionLifetime` set to `00:00:00` stops the start. <!-- ^[smartdocs-web/security-startup-validation] --> |
| Storage settings belong to the deployment | Content metadata can't set where content is stored or the storage credentials. <!-- ^[smartdocs-web/security-storage-ownership] --> | Set them in deployment configuration. | `Blob:AccountUri` comes from the environment's settings. <!-- ^[smartdocs-web/configuration-26] --> |
| Notification key | A request without the matching key answers 401 and is logged. <!-- ^[smartdocs-web/security-06] --> | Set a notification key for every hosted site; requests to refresh its content must then present it. Give the publication workflow the same key. <!-- ^[smartdocs-web/security-06,smartdocs-web/devops-26] --> | `<long-random-value-from-your-secret-store>` |

## 🗄️ What is kept and where

The inspected source keeps no reader account database. <!-- ^[smartdocs-web/security-host-storage] --> These are the places where data does stay.

| Where | What is kept | Example |
|---|---|---|
| Host memory | Cached content, until it expires <!-- ^[smartdocs-web/security-host-storage] --> | A rendered article <!-- ^[smartdocs-web/security-host-storage] --> |
| Optional distributed cache | Cached entries outside the host process; off in the tracked settings <!-- ^[smartdocs-web/security-host-storage] --> | A Redis cache you add at deployment <!-- ^[smartdocs-web/configuration-secret-references] --> |
| Host disk | Search index copies, a navigation count file and log files <!-- ^[smartdocs-web/security-host-storage] --> | `nav-metrics-snapshot.json` <!-- ^[smartdocs-web/environment-12] --> |
| Host memory, during sign-in | Tokens a role provider asks for, when it declares delegated scopes (named permissions for calling another service) <!-- ^[smartdocs-web/security-delegated-tokens] --> | A token to query a membership service <!-- ^[smartdocs-web/security-delegated-tokens] --> |
| Browser storage | Display preferences only, from the application's own scripts and layout <!-- ^[smartdocs-web-client/security-local-storage] --> | The theme and the sidebar width <!-- ^[smartdocs-web-client/security-local-storage] --> |
| Browser memory | Recently opened articles, until the tab reloads, and the downloaded search index <!-- ^[smartdocs-web-client/security-article-preview-memory,smartdocs-web-client/security-search-no-storage] --> | The article you just left <!-- ^[smartdocs-web-client/security-article-preview-memory] --> |
| Browser HTTP cache | It may keep a copy of an opened article, even after sign-out. <!-- ^[smartdocs-web-client/security-page-http-cache] --> | On a shared computer, clear the browser's data. <!-- ^[smartdocs-web-client/security-page-http-cache] --> |

## 🔐 Data protection controls

The controls below are in the product. Encryption of stored content, cache, messages and logs, and how long each is kept, are set on those services at deployment.

| Control | What it covers | What you do | Example |
|---|---|---|---|
| Encrypted transport | Outside the `Development` environment, the hosted site redirects to HTTPS (encrypted web traffic) and sends HSTS (HTTP Strict Transport Security, which tells browsers to keep using HTTPS). <!-- ^[smartdocs-web/security-15] --> | Run a deployed site outside `Development`. | `ASPNETCORE_ENVIRONMENT=Production` <!-- ^[smartdocs-web/devops-18] --> |
| Response caching rules | Restricted raw files are marked not to be stored; rendered pages are private and rechecked before reuse. <!-- ^[smartdocs-web/security-27] --> | Keep these headers if you add a proxy or delivery network. | `Cache-Control: private, no-store` <!-- ^[smartdocs-web/security-27] --> |
| Release integrity check | For immutable content releases (published versions that don't change), the host checks each source and stored rendering against its recorded length and digest (a fingerprint of the bytes), and checks search indexes too. <!-- ^[smartdocs-web/security-artifact-integrity] --> | Limit who can write to the content store. | A file that doesn't match its digest isn't served from that release. <!-- ^[smartdocs-web/security-artifact-integrity] --> |
| Content key checks | Ambiguous content addresses are rejected, and file reads stay inside the configured folder. <!-- ^[smartdocs-web/security-31,smartdocs-web/security-11] --> | Point each space at a folder that holds only its content. | `FileSystem:RootPath` set to the documentation folder <!-- ^[smartdocs-web/environment-11] --> |

## 🔎 What has been observed

The sections above describe what the source and workflows declare, apart from the dated results below. Platform settings are set at deployment. <!-- ^[smartdocs-web/environment-difference-undeclared-platform] -->

| Date and place | What was recorded | What it doesn't show |
|---|---|---|
| 30 December 2026, both reference environments | The content storage had anonymous and shared-key access off and public network access off, required TLS (Transport Layer Security) 1.2 or later, and kept deleted blobs and containers for 7 days. <!-- ^[smartdocs-web/environment-learning-storage-observed,smartdocs-web/environment-docs-storage-observed] --> | The settings of your deployment |
| 30 December 2026, both reference environments | Each web app had a system-assigned managed identity (an identity the platform manages for it). <!-- ^[smartdocs-web/environment-learning-identity-observed,smartdocs-web/environment-docs-identity-observed] --> | Your role assignments, set at deployment |
| 30 December 2026, local run | The order of settings sources described above <!-- ^[smartdocs-web/configuration-precedence-hosted] --> | The order outside `Development` |

## 🔗 Related

- [Security posture](01-security-posture.md)
- [Authentication and access control](02-authentication-and-access-control.md)
- [Configuration settings](../06.00-reference/01-configuration-settings.md): every key, default and source
- [Physical architecture](../05.00-infrastructure/03-physical-architecture.md): the reference environments

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/security.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
