---
title: "Third-party dependencies"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, appendix]
description: "The packages the SmartDocs host, browser client and shared library declare, their versions and what each is used for."
source_sets:
  - composition-root
  - deployment-descriptor
---

# Third-party dependencies

Look up which packages SmartDocs brings in, which version it asks for and what it uses each one for. The list covers the host, browser client and shared library; the fourth project under `src`, the authorization contracts, adds no package beyond the build-only one below, and tools under `eng` aren't listed. <!-- ^[smartdocs-authorization/code-contracts-dependencies] -->

## 📚 Table of contents

- [🎯 How to read the list](#how-to-read-the-list)
- [🖥️ Host](#host)
- [🧩 Diginsight libraries](#diginsight-libraries)
- [🌐 Browser client and shared library](#browser-client-and-shared-library)
- [📦 Copied browser libraries](#copied-browser-libraries)
- [🔗 Related](#related)

## 🎯 How to read the list

Each NuGet package shows the version the project asks for and, in brackets, the version recorded in the lock file. A `*` means the project accepts newer releases in that range. <!-- ^[smartdocs-web/code-deps-web-packages] -->

The licences come from each package's own manifest at the locked version. <!-- ^[smartdocs-web/code-deps-package-licences] -->

## 🖥️ Host

These are declared in the [host project](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Diginsight.SmartDocs.Web.csproj) and locked in its [lock file](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/packages.lock.json).

| Package | Version (locked) | Used for | Licence |
|---|---|---|---|
| `Azure.Storage.Blobs` <!-- ^[smartdocs-web/code-deps-web-packages] --> | `12.*` (12.30.2) <!-- ^[smartdocs-web/code-deps-web-packages] --> | Content in Blob storage <!-- ^[smartdocs-web/code-deps-web-packages] --> | MIT <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `Azure.Identity` <!-- ^[smartdocs-web/code-deps-web-packages] --> | `1.*` (1.21.0) <!-- ^[smartdocs-web/code-deps-web-packages] --> | Credential for Blob storage <!-- ^[smartdocs-web/code-deps-web-packages] --> | MIT <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `Microsoft.Data.Sqlite` <!-- ^[smartdocs-web/code-deps-web-packages] --> | `10.0.15` (10.0.15) <!-- ^[smartdocs-web/code-deps-web-packages] --> | Search index <!-- ^[smartdocs-web/code-deps-web-packages] --> | MIT <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `Microsoft.AspNetCore.OpenApi` <!-- ^[smartdocs-web/code-deps-web-packages] --> | `10.0.15` (10.0.15) <!-- ^[smartdocs-web/code-deps-web-packages] --> | Description of the search routes, served in Development only <!-- ^[smartdocs-web/code-search-route-openapi] --> | MIT <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `Microsoft.AspNetCore.Components.WebAssembly.Server` <!-- ^[smartdocs-web/code-deps-web-packages] --> | `10.0.*` (10.0.16) <!-- ^[smartdocs-web/code-deps-web-packages] --> | Hosting the WebAssembly client <!-- ^[smartdocs-web/code-deps-web-packages] --> | MIT <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `Microsoft.Identity.Web` <!-- ^[smartdocs-web/code-deps-web-packages] --> | `4.16.1` (4.16.1) <!-- ^[smartdocs-web/code-deps-web-packages] --> | Reader sign-in <!-- ^[smartdocs-web/code-deps-web-packages] --> | MIT <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `YamlDotNet` <!-- ^[smartdocs-web/code-deps-web-packages] --> | `18.1.0` (18.1.0) <!-- ^[smartdocs-web/code-deps-web-packages] --> | Reading metadata and Desktop collections <!-- ^[smartdocs-web/code-deps-web-packages] --> | MIT <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `OpenTelemetry` <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | `1.*` (1.22.0) <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | Trace sampling for document retrieval <!-- ^[smartdocs-web/code-obs-document-sampling] --> | Apache-2.0 <!-- ^[smartdocs-web/code-deps-package-licences] --> |

The next group is declared by the same project, which labels it Azure configuration and secrets plus OpenTelemetry exporters and instrumentation. <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] -->

| Package | Version (locked) | Licence |
|---|---|---|
| `Azure.Core` <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | `1.*` (1.65.0) <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | MIT <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `Azure.Extensions.AspNetCore.Configuration.Secrets` <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | `1.*` (1.5.2) <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | MIT <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `Azure.Monitor.OpenTelemetry.AspNetCore` <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | `1.*` (1.6.0) <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | MIT <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `log4net` <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | `3.*` (3.6.0) <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | Apache-2.0 <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `OpenTelemetry.Exporter.Console`, `OpenTelemetry.Exporter.OpenTelemetryProtocol`, `OpenTelemetry.Extensions.Hosting` <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | `1.*` (1.22.0) <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | Apache-2.0 <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `OpenTelemetry.Instrumentation.AspNetCore`, `.Http`, `.Runtime` <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | `1.*` (1.21.0) <!-- ^[smartdocs-web/code-deps-telemetry-azure-packages] --> | Apache-2.0 <!-- ^[smartdocs-web/code-deps-package-licences] --> |

## 🧩 Diginsight libraries

The host also declares these, and a build property can replace each family with project references to a local copy of its source. <!-- ^[smartdocs-web/code-deps-diginsight-packages] -->

Each of these packages bundles a `LICENSE.md` file with the MIT licence's permission text. <!-- ^[smartdocs-web/code-deps-package-licences] -->

| Packages | Version (locked) | Used for |
|---|---|---|
| `Diginsight.Core`, `.Diagnostics`, `.Diagnostics.AspNetCore.OpenTelemetry`, `.Diagnostics.Log4Net`, `.Stringify` <!-- ^[smartdocs-web/code-deps-diginsight-packages] --> | `3.8.0.2` (3.8.0.2) <!-- ^[smartdocs-web/code-deps-diginsight-packages] --> | Telemetry, the heading the project file puts them under <!-- ^[smartdocs-web/code-deps-diginsight-packages,_discovery:stack-profile] --> |
| `Diginsight.SmartCache`, `.Externalization.Http`, `.Externalization.Redis`, `.Externalization.ServiceBus` <!-- ^[smartdocs-web/code-deps-diginsight-packages] --> | `3.8.0.2` (3.8.0.2) <!-- ^[smartdocs-web/code-deps-diginsight-packages] --> | Content caching, with optional Redis and Service Bus <!-- ^[smartdocs-web/code-cache-registration] --> |
| `Diginsight.Components`, `.Components.Configuration`, `.Components.Azure` <!-- ^[smartdocs-web/code-deps-diginsight-packages] --> | `1.*` (1.0.0.115) <!-- ^[smartdocs-web/code-deps-diginsight-packages] --> | Declared by the host; no narrower purpose is recorded <!-- ^[smartdocs-web/code-deps-diginsight-packages] --> |

## 🌐 Browser client and shared library

The [client project](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Diginsight.SmartDocs.Web.Client.csproj) and the [shared project](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Shared/Diginsight.SmartDocs.Web.Shared.csproj) each have a lock file beside them.

The client's packages are all MIT licensed, and their names all start with `Microsoft.AspNetCore.`, which the table leaves out. <!-- ^[smartdocs-web/code-deps-package-licences] -->

| Client package | Version (locked) | Used for |
|---|---|---|
| `Components.WebAssembly` <!-- ^[smartdocs-web-client/code-01] --> | `10.0.*` (10.0.16) | Running the client in the browser <!-- ^[smartdocs-web-client/code-01] --> |
| `Components.Authorization` <!-- ^[smartdocs-web-client/code-19] --> | `10.0.*` (10.0.16) | Showing whether a reader is signed in <!-- ^[smartdocs-web-client/code-19] --> |
| `SignalR.Client` <!-- ^[smartdocs-web-client/code-13] --> | `10.0.*` (10.0.16) | Live navigation connection to the host <!-- ^[smartdocs-web-client/code-13] --> |
| `Components.WebAssembly.DevServer` | `10.0.*` (10.0.16) | Declared as a private asset, so it isn't passed to referencing projects |

The shared library, which both the host and the client reference, declares two packages of its own. <!-- ^[smartdocs-web-shared/code-01] -->

| Shared library package | Version (locked) | Used for | Licence |
|---|---|---|---|
| `Microsoft.AspNetCore.Components.Web` <!-- ^[smartdocs-web-shared/code-01] --> | `10.0.*` (10.0.16) | Component types that run on both host and browser <!-- ^[smartdocs-web-shared/code-01] --> | MIT <!-- ^[smartdocs-web/code-deps-package-licences] --> |
| `Markdig` <!-- ^[smartdocs-web-shared/code-17] --> | `0.*` (0.45.0) | Turning Markdown into HyperText Markup Language (HTML) <!-- ^[smartdocs-web-shared/code-07,smartdocs-web-shared/code-17] --> | BSD-2-Clause <!-- ^[smartdocs-web/code-deps-package-licences] --> |

One build-only package applies to every project under `src`: `Microsoft.SourceLink.GitHub` `8.*` (8.0.0), declared as a private asset in [the shared build targets](https://github.com/diginsight/smartdocs/blob/main/src/Directory.Build.targets); it is MIT licensed. <!-- ^[smartdocs-authorization/code-contracts-dependencies,smartdocs-web/code-deps-package-licences] -->

## 📦 Copied browser libraries

Some libraries are files kept in the repository under the host's `wwwroot` folder rather than packages.

| Library and version | Used for | Licence in the repository |
|---|---|---|
| Bootstrap Icons 1.11.3 <!-- ^[smartdocs-content/data-key-icon] --> | Menu and page icons <!-- ^[smartdocs-content/data-key-icon] --> | [MIT licence file](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/wwwroot/lib/bootstrap-icons/LICENSE) |
| SQLite browser build 3.54.1 <!-- ^[smartdocs-web/security-pinned-assets] --> | Search in the browser <!-- ^[smartdocs-web/code-search-client-delivery] --> | [Emscripten: MIT or University of Illinois/NCSA](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/wwwroot/js/vendor/sqlite-3.54.1/EMSCRIPTEN-LICENSE.txt), and a [musl notice](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/wwwroot/js/vendor/sqlite-3.54.1/MUSL-COPYRIGHT.txt) |
| Mermaid bundle 11.17.2 <!-- ^[smartdocs-web/security-pinned-assets] --> | Drawing diagrams <!-- ^[smartdocs-web-client/code-article-enhancement] --> | Mermaid's own licence text isn't here; its package [declares MIT](https://github.com/diginsight/smartdocs/blob/main/devops/client/package-lock.json). [Notices cover the libraries inside the bundle](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/wwwroot/js/mermaid.bundle.mjs.LEGAL.txt). <!-- ^[smartdocs-web/security-pinned-assets] --> |

## 🔗 Related

- [System architecture](../03.00-architecture/01-system-architecture.md): how the host, client and shared library fit together

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.34-doc-appendix-dependencies@1.0.0"
  evidence:
    - {dossier: "_evidence/_discovery.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
