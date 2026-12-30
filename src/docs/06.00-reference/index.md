---
title: "Reference"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, reference]
description: "Find the SmartDocs setting, route, schema, rule or extension contract that answers your question."
source_sets:
  - settings-sources
  - entry-points
  - domain-model
  - authn-authz-surface
  - composition-root
  - options-model
  - test-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.71-doc-reference-overview@1.0.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/sample-role-provider/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/pe-artifacts/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Reference

Come here when you need an exact setting, route, key, rule or interface while you configure, extend or call SmartDocs. To understand how the parts fit together first, read [Architecture](../03.00-architecture/index.md) and its [system architecture](../03.00-architecture/01-system-architecture.md) page.

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [🗺️ Pages in this section](#pages-in-this-section)
- [🧩 Component coverage](#component-coverage)
- [🔑 Key points](#key-points)
- [🔗 Related](#related)

## 🎯 Purpose

Find the question closest to yours in the first table and open its page. The second table starts from a part of the product instead, and also leads to the command-line tools and packaging described outside this chapter.

## 🗺️ Pages in this section

Each row names the question a page answers, the kind of contract it holds and the component that owns it.

| Page | Answers | Kind and component |
|---|---|---|
| [Configuration settings](01-configuration-settings.md) | Which key do I change, what is its default, and which source wins? <!-- ^[smartdocs-web/configuration-precedence-hosted] --> | Configuration, SmartDocs host |
| [HTTP and hub endpoints](02-http-endpoints.md) | Which route and verb do I call, who may call it, and what status comes back? <!-- ^[smartdocs-web/code-61,smartdocs-web/code-search-route-query] --> | Hypertext Transfer Protocol (HTTP) API (application programming interface), SmartDocs host |
| [Navigation hub contract](03-navigation-hub-contract.md) | Which live messages reach the browser, and what do they carry? <!-- ^[smartdocs-web/code-nav-hub-messages] --> | Message contract, shared library and host |
| [Folder metadata schema](04-folder-metadata-schema.md) | How do I rename, reorder, hide or restyle a folder in the menu? <!-- ^[smartdocs-content/data-key-label,smartdocs-content/data-key-order,smartdocs-content/data-key-hidden,smartdocs-content/data-key-icon] --> | Data contract, host and shared library |
| [Article front matter](05-article-front-matter.md) | How do I set an article's title, date or author, or keep it out of the menu? <!-- ^[smartdocs-content/data-front-matter-title,smartdocs-content/data-front-matter-author-date,smartdocs-content/data-front-matter-publish-draft] --> | Data contract, shared library |
| [Navigation rules](06-navigation-rules.md) | Why does a menu entry have this label or position, or why is a file missing? <!-- ^[smartdocs-web-shared/code-13,smartdocs-web-shared/code-14,smartdocs-web-shared/code-15] --> | Rule set, shared library |
| [Access policy schema](07-access-file-schema.md) | How do I limit who sees a space, and why did a space disappear after a policy change? <!-- ^[smartdocs-content/security-access-carrier,smartdocs-content/security-access-fail-closed] --> | Data contract, SmartDocs host |
| [Unified metadata contract](08-unified-metadata-contract.md) | What can a `metadata.yml` hold, and why does the host reject mine? <!-- ^[smartdocs-web/data-metadata-root-blocks,smartdocs-web/data-metadata-validation] --> | Data contract, SmartDocs host |
| [Logging and telemetry settings](09-observability.md) | How do I see what the host is doing, or send traces and metrics to monitoring? <!-- ^[smartdocs-web/configuration-telemetry-keys] --> | Configuration, SmartDocs host |
| [Spaces and site settings](10-spaces-and-site.md) | How do I add, name, mount or brand a space, and which value wins? <!-- ^[smartdocs-web/configuration-space-keys,smartdocs-web/configuration-space-composition,smartdocs-web/configuration-branding-keys] --> | Configuration, host and shared library |
| [Role provider extension contract](11-role-provider-contract.md) | How do I supply reader roles from my own .NET assembly? <!-- ^[smartdocs-authorization/code-role-provider-interface,smartdocs-authorization/code-module-activation] --> | Extension contract, authorization contracts |

## 🧩 Component coverage

Start here when you know which part of the product you're working with.

| Component | Where its contracts are |
|---|---|
| SmartDocs host | [Settings](01-configuration-settings.md), [endpoints](02-http-endpoints.md), [telemetry](09-observability.md) and [spaces](10-spaces-and-site.md). No database server holds its authored content, so there is no database reference. <!-- ^[smartdocs-web/data-01] --> |
| Browser client | It receives the [hub messages](03-navigation-hub-contract.md); its screens are described in [the browser client](../03.00-architecture/03-browser-client.md) and [Use cases](../04.00-use-cases/index.md). <!-- ^[smartdocs-web-client/code-hub-events] --> |
| Shared library | [Hub messages](03-navigation-hub-contract.md), [navigation rules](06-navigation-rules.md) and [front matter](05-article-front-matter.md) <!-- ^[smartdocs-web-shared/code-08,smartdocs-web-shared/code-13,smartdocs-web-shared/code-18] --> |
| Content and metadata model | [Folder metadata](04-folder-metadata-schema.md), [front matter](05-article-front-matter.md), [access policy](07-access-file-schema.md) and the [unified contract](08-unified-metadata-contract.md) <!-- ^[smartdocs-content/data-metadata-document,smartdocs-content/data-front-matter-parsing,smartdocs-content/security-access-carrier] --> |
| Authorization contracts | [Role provider extension contract](11-role-provider-contract.md) <!-- ^[smartdocs-authorization/code-contracts-project] --> |
| Metadata checker | Commands: [Metadata checker](../07.00-other-components/05-metadata-checks.md) <!-- ^[metadata-checks/code-command-line] --> |
| Prerender tool | Commands: [Prerender tool](../07.00-other-components/06-prerender-tool.md) <!-- ^[prerender-tool/code-command-line] --> |
| Desktop installer | Installer script, file types and assets: [Desktop installer assets](../07.00-other-components/07-installer-assets.md) <!-- ^[desktop-installer/code-file-types,desktop-installer/code-payload] --> |
| Sample role provider | An example of the [role provider contract](11-role-provider-contract.md#the-smallest-working-provider) <!-- ^[sample-role-provider/code-sample-module] --> |
| Repository guidance artifacts | Described in [Other components](../07.00-other-components/index.md) <!-- ^[pe-artifacts/code-artifact-categories] --> |

## 🔑 Key points

- **Your settings say where content lives.** The base settings declare no space; the content's root `metadata.yml` can supply a space's identity, route and presentation. <!-- ^[smartdocs-web/configuration-07,smartdocs-web/configuration-space-composition] -->
- **Sign-in is optional.** A non-blank `AzureAd:ClientId` turns reader sign-in on. Where a space declares no access requirement, everyone reads it, unless its policy is invalid or a required one is missing. Declared requirements are evaluated even when nobody can sign in. <!-- ^[smartdocs-web/configuration-28,smartdocs-web/code-47,smartdocs-web/security-default-visibility,smartdocs-content/security-access-fail-closed] -->
- **Pushed counts are absolute.** Folder records sent over the hub replace earlier values and are filtered for each group of readers holding the same roles. <!-- ^[smartdocs-web/code-33,smartdocs-web/code-52] -->
- **Names are normalised when used as labels.** A date prefix becomes `YYYYMMDD - REST`, a numeric prefix is dropped, and what remains is titleized; titles and metadata labels come first. <!-- ^[smartdocs-web-shared/code-13,smartdocs-web-shared/code-nav-labels] -->
- **Some names never reach the menu.** Names beginning `_` or `.` and `*.changelog.md` files are excluded; so are `bin`, `obj` and `node_modules` folders, and at a space root folders such as `scripts` or `99.00-temp`. <!-- ^[smartdocs-web-shared/code-15,smartdocs-web/code-nav-infrastructure-names] -->
- **The access policy has one home.** It is the `access` section of the `metadata.yml` at a space's content root; no separate access file is read. <!-- ^[smartdocs-content/security-access-carrier] -->
- **An empty policy still counts.** An explicit `access: {}` satisfies `AccessFileRequired`; a file holding only navigation keys doesn't. <!-- ^[smartdocs-web/security-48,smartdocs-web/code-81] -->
- **Navigation and authorization share one read.** Both work from the same cached metadata snapshot. <!-- ^[smartdocs-web/code-83,smartdocs-web/code-48] -->

## 🔗 Related

- [Security posture](../09.00-security/01-security-posture.md) — the authorisation picture behind the endpoint table
- [Run SmartDocs locally](../02.00-getting-started/02-run-smartdocs-locally.md) — the settings that matter for a local run
- [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md) — how SmartDocs is built and deployed
- [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md) — how content is published
