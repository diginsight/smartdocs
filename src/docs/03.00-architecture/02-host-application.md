---
title: "The host — Diginsight.SmartDocs.Web"
author: "Dario Airoldi"
date: "2026-08-18"
description: "How the server project composes itself, what it exposes, and how it warms up."
source_sets:
  - composition-root
  - entry-points
  - settings-sources
  - pipeline-definition
  - authn-authz-surface
  - transport-and-crypto
  - options-model
  - domain-model
  - test-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/configuration.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/data.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/devops.md"
      observed: "2026-08-18"
    - dossier: "_evidence/smartdocs-web-client/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-authorization/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-content/data.md"
      observed: "2026-12-30"
    - dossier: "_evidence/desktop-installer/code.md"
      observed: "2026-12-30"
  gates: "pass"
  open_gaps: 0
-->

# The host — Diginsight.SmartDocs.Web

The host is the server program behind every SmartDocs site. This page follows it from start-up to one answered request, and then shows where it runs. <!-- ^[smartdocs-web/code-01] -->

## 📚 Table of contents

- [🎯 Purpose and context](#purpose-and-context)
- [🧱 Structure](#structure)
- [🔀 Key flows](#key-flows)
- [🔗 Dependencies](#dependencies)
- [🧭 Design decisions](#design-decisions)
- [🏗️ Physical placement](#physical-placement)
- [🔗 Related](#related)

## 🎯 Purpose and context

The host serves pages, menus and search, decides what each reader may see, renders the first view of a page and then hands over to the [browser client](03-browser-client.md). <!-- ^[smartdocs-web/code-01,smartdocs-web/code-05,smartdocs-web/code-46,smartdocs-web/code-search-enablement] --> The web deployment publishes this project, and the SmartDocs Desktop installer packages the same one. <!-- ^[smartdocs-web/devops-10,desktop-installer/code-build] -->

## 🧱 Structure

| Part | Responsibility |
|---|---|
| `Program.cs` | Composes the whole application, from logging to endpoints <!-- ^[smartdocs-web/code-01,smartdocs-web/code-startup-order] --> |
| `ContentSources/` | A folder or Blob source per space and the cache over them <!-- ^[smartdocs-web/code-08,smartdocs-web/code-09] --> |
| `Navigation/` | Builds menu levels, counts articles and pushes changes <!-- ^[smartdocs-web/code-23,smartdocs-web/code-36,smartdocs-web/code-nav-change-publication] --> |
| `Endpoints/` | Pages, raw content, menus, search, sign-in and site data <!-- ^[smartdocs-web/code-61,smartdocs-web/code-10,smartdocs-web/code-search-route-query,smartdocs-web/code-54,smartdocs-web/code-route-site] --> |
| `Search/` | Builds or downloads search indexes and answers queries <!-- ^[smartdocs-web/code-search-store] --> |
| `Authorization/` | Access requirements, role handling and filtering per request <!-- ^[smartdocs-web/code-46,smartdocs-web/code-47] --> |
| `Desktop/` | The mode that runs the host as the viewer <!-- ^[smartdocs-web/code-desktop-host-configuration,smartdocs-web/code-desktop-window] --> |
| `Observability.cs`, `ObservabilityManager.cs` | Logging and tracing setup <!-- ^[smartdocs-web/code-02,smartdocs-web/code-obs-early-logging] --> |

## 🔀 Key flows

### Startup, in order

1. Logging starts before the application builder exists, so start-up itself is logged. <!-- ^[smartdocs-web/code-02] -->
2. The builder reads configuration. A web run uses the deployment's settings layers; a desktop run replaces them with its own. <!-- ^[smartdocs-web/code-03,smartdocs-web/configuration-precedence-desktop] -->
3. Telemetry and base services are registered. <!-- ^[smartdocs-web/code-startup-order] -->
4. The `Site` settings are bound and, outside desktop mode, each space is completed from its root `metadata.yml`. <!-- ^[smartdocs-web/code-startup-order,smartdocs-web/code-space-compose-precedence] -->
5. Settings are validated; a broken value stops the start. <!-- ^[smartdocs-web/code-startup-configuration-failures] -->
6. Sign-in, caching, content, access, navigation and background services are registered. <!-- ^[smartdocs-web/code-startup-order] -->
7. The application is built, the request pipeline and endpoints are added, change publication is wired, and the host starts listening. <!-- ^[smartdocs-web/code-startup-order,smartdocs-web/code-35] -->

After startup, a background warm-up fills menu levels and counts, unless `Site:NavigationWarmupEnabled` is false. It waits for the first response or two seconds, starts from a saved snapshot of counts, then walks the top folders one at a time and pushes updated counts. <!-- ^[smartdocs-web/code-36,smartdocs-web/code-51] --> The snapshot path is `Site:MetricsSnapshotPath`, or a file beside the binaries. <!-- ^[smartdocs-web/code-37] -->

### The path of one request

Take a signed-in reader who opens `/guides/setup` (a made-up address) on a hosted site:

1. **Protect the transport.** Outside the Development environment, the pipeline handles exceptions, and enforces HTTPS with HTTP Strict Transport Security (HSTS) on a web run. <!-- ^[smartdocs-web/code-38,smartdocs-web/code-pipeline-order] -->
2. **Identify the reader.** Authentication runs when sign-in is enabled, then the reader's access context is set up for this request. <!-- ^[smartdocs-web/code-pipeline-order,smartdocs-web/code-46] -->
3. **Guard the route.** The request continues, or ends with 401 (sign in first), 403 (not permitted), 404 (nothing there) or 503 (access can't be decided). <!-- ^[smartdocs-web/code-route-page-guard] -->
4. **Find the file.** The host tries `guides/setup.md`, then `index.md`, `overview.md`, `readme.md` and `README.md` inside `guides/setup/`. <!-- ^[smartdocs-web/code-render-page-candidate-order,smartdocs-web/code-render-route-candidates] -->
5. **Check that file.** The reader must be allowed to see the exact file selected; a refusal ends the search. <!-- ^[smartdocs-web/code-20] -->
6. **Render and answer.** The page comes from the cache, a stored rendering or a fresh rendering of the Markdown. <!-- ^[smartdocs-web/code-render-on-demand,smartdocs-web/code-render-stored-read] --> The host adds the reader's filtered starting data to the HyperText Markup Language (HTML) and marks it `private, no-store`. <!-- ^[smartdocs-web/code-55] -->

Later page changes in the browser don't reload the document: the client asks `/_page/…` for the article. <!-- ^[smartdocs-web/code-61,smartdocs-web-client/code-article-fetch] --> If a reader leaves before a menu request finishes, it's recorded as status **499**, a client abort, not a server fault. <!-- ^[smartdocs-web/code-19] -->

### Selecting reader roles

Without a configured role provider, a reader's roles are those carried by the sign-in token. <!-- ^[smartdocs-authorization/code-builtin-entra-provider] --> With one, the host loads the module named in its settings from the `plugins` folder at startup, and any loading failure stops the start. <!-- ^[smartdocs-authorization/code-module-path-rules,smartdocs-authorization/code-load-failure] --> The role provider runs at sign-in, not on each request, under a time limit; if it fails, the reader stays signed in without roles for a shortened session. <!-- ^[smartdocs-authorization/code-signin-hook,smartdocs-authorization/code-provider-timeout,smartdocs-authorization/code-provider-failure-degraded,smartdocs-authorization/code-provider-no-result-cache] --> It returns role names only; each space's policy turns them into permissions. <!-- ^[smartdocs-authorization/code-permission-authority] -->

The viewer loads a role provider only when role-based access is switched on, and fails the sign-in if roles can't be resolved. <!-- ^[smartdocs-authorization/code-desktop-loading,smartdocs-authorization/code-desktop-resolution] --> See [Authentication and access](08-authentication-and-access.md) and [Desktop viewer](09-desktop-viewer.md).

<!-- human-authored: preserved across regeneration -->
> A role provider that calls an API as the reader declares the scope and gets its token from the host; the [role provider extension contract](../06.00-reference/11-role-provider-contract.md) has the rest.

## 🔗 Dependencies

| Depends on | Direction | Protocol or form |
|---|---|---|
| [Browser client](03-browser-client.md) | Inbound requests, outbound live updates | HTTP and SignalR <!-- ^[smartdocs-web/code-61,smartdocs-web/code-route-hub] --> |
| [Shared library](04-shared-library.md) and role provider contracts | Outbound | Project references <!-- ^[_discovery:application-project-dependencies] --> |
| Content storage | Outbound | Files, or Azure Blob Storage <!-- ^[smartdocs-web/data-content-ingress] --> |
| Redis and Azure Service Bus | Outbound, optional | Cache store and invalidation messages <!-- ^[smartdocs-web/code-cache-registration] --> |

## 🧭 Design decisions

**Sources are chosen at startup.** Each space gets a folder or Blob source according to its `Source` value, and one cache sits in front of all of them. <!-- ^[smartdocs-web/code-08,smartdocs-web/code-09] --> See [Sources and storage](10-sources-and-storage.md).

**Blob access without a key.** The Blob source signs in with `DefaultAzureCredential` and accepts no account key or connection string. <!-- ^[smartdocs-web/data-06] -->

**Test-only endpoints don't exist by default.** The content-change and menu-metrics diagnostic routes are mapped only when `Testing:ContentMutationEnabled` is true. <!-- ^[smartdocs-web/code-17,smartdocs-web/configuration-21] -->

**Guard the change report.** Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[smartdocs-web/code-15] --> The key is `Site:InvalidateApiKey`. `POST /_nav/invalidate` compares it with the `X-Invalidate-Key` header in fixed time and returns 401 on a mismatch. <!-- ^[smartdocs-web/code-15] --> The repository's workflows take one secret for both sides: deployment writes it to the site's settings, and content publication sends it. <!-- ^[smartdocs-web/devops-secret-roles] -->

## 🏗️ Physical placement

In the hosted setup the server runs in Azure App Service, content sits in Blob storage, and the browser client runs on each reader's device. Two separate workflows deliver the application and the content. The dashed link is optional.

```mermaid
flowchart TB
    Deploy["<i class='bi bi-github'></i> Deployment workflow"]
    Publish["<i class='bi bi-github'></i> Content publication workflow"]
    Reader["<i class='bi bi-browser-edge'></i> Reader's browser: client"]
    Host["<i class='bi bi-server'></i> Azure App Service: host"]
    Blob[("<i class='bi bi-cloud'></i> Blob storage: content")]
    Companions[("<i class='bi bi-database'></i> Redis and Service Bus")]

    Deploy -->|"builds and uploads the application"| Host
    Publish -->|"uploads content"| Blob
    Publish -->|"reports changed paths"| Host
    Reader -->|"asks for pages and menus"| Host
    Host -->|"reads content"| Blob
    Host -.->|"shares cache changes"| Companions
```

*Where each part runs once deployed.*

The application is published self-contained for Windows, <!-- ^[smartdocs-web/devops-10] --> zipped and uploaded to Azure App Service, <!-- ^[smartdocs-web/devops-12] --> and checked with a request that must succeed. <!-- ^[smartdocs-web/devops-19] --> Before packaging, the workflow removes empty Brotli-compressed files and updates the file list to match. <!-- ^[smartdocs-web/devops-11] --> The publication workflow uploads content and then reports the changed paths to the host. <!-- ^[smartdocs-content/data-14,smartdocs-content/data-16] --> On a developer machine, a space can read a local folder instead. <!-- ^[smartdocs-web/data-03] --> See [Physical architecture](../05.00-infrastructure/03-physical-architecture.md).

## 🔗 Related

- Read next: [The browser client](03-browser-client.md), or [Caching and invalidation](05-caching-and-invalidation.md)
- Reference: [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md) and [Configuration settings](../06.00-reference/01-configuration-settings.md)
- Use cases: [Deploying the application](../04.00-use-cases/04-deploying-the-application.md) and [Reading a document](../04.00-use-cases/01-reading-a-document.md)
- Security: [Authentication and access control](../09.00-security/02-authentication-and-access-control.md)
