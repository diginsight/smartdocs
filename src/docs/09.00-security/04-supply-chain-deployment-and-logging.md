---
title: "Supply chain, deployment and logging"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, security]
description: "What is checked between source and release, how deployment signs in, how the network edge is protected and what gets logged."
source_sets: [pipeline-definition, composition-root, entry-points, infrastructure-definition]
---

# Supply chain, deployment and logging

SmartDocs pins and checks what goes into a build, deploys with a short-lived cloud sign-in, and writes security events to its application log. <!-- ^[smartdocs-web/security-lock-files,smartdocs-web/security-09,smartdocs-web/security-audit-scope] --> This page shows each control and what you set around it.

## 📚 Table of contents

- [🎯 Questions this page answers](#questions-this-page-answers)
- [📦 From source to release](#from-source-to-release)
- [🚀 Deployment](#deployment)
- [🌐 Network](#network)
- [🕰️ Logging and auditing](#logging-and-auditing)
- [🔎 What has been observed](#what-has-been-observed)
- [🔗 Related](#related)

## 🎯 Questions this page answers

| Question | Short answer | Example |
|---|---|---|
| Can a dependency change without anyone noticing? | The web and Desktop publishes restore exactly what the committed lock files record. <!-- ^[smartdocs-web/security-lock-files] --> | A different package version fails the web build. <!-- ^[smartdocs-web/devops-locked-restore] --> |
| Who can deploy? | A push to the main branch for listed paths, or a manual start of the workflow. <!-- ^[smartdocs-web/security-pipeline-gates] --> | A merged change to the web project <!-- ^[smartdocs-web/devops-07] --> |
| Where do I look after a problem? | In the application log and the workflow run log. <!-- ^[smartdocs-web/security-audit-scope,smartdocs-web/devops-diagnostics-runs] --> | A warning for a rejected notification key <!-- ^[smartdocs-web/security-06] --> |

**Whoever can change the main branch, create a release tag or control a build runner can affect what gets released, so limit those rights.**

## 📦 From source to release

The diagram shows the two release paths and what each step verifies. The web path ends on a hosted site; the Desktop path ends in an installer on a GitHub Release. <!-- ^[smartdocs-web/security-pipeline-gates,desktop-installer/security-signing-stage] -->

```mermaid
flowchart TB
    Main["<i class='bi bi-github'></i> Main branch"]
    Tag["<i class='bi bi-github'></i> Desktop version tag"]
    WB["<i class='bi bi-hammer'></i> Web build: upstream and lock checks"]
    DB["<i class='bi bi-hammer'></i> Installer build: compiler and lock checks"]
    WG["<i class='bi bi-patch-check'></i> Settings and publication checks"]
    SG["<i class='bi bi-patch-check'></i> Sign, timestamp and verify"]
    Site["<i class='bi bi-rocket-takeoff'></i> Hosted site, then response check"]
    Rel["<i class='bi bi-box-seam'></i> GitHub Release"]

    Main -->|"starts"| WB
    WB -->|"must pass"| WG
    WG -->|"allows"| Site
    Tag -->|"starts"| DB
    DB -->|"must pass"| SG
    SG -->|"allows"| Rel
```

*Each release path has its own checks between source and release.*

| Control | What is verified | What you do | Example |
|---|---|---|---|
| Lock files and build tools | Each product project has a committed package lock file; the web and Desktop publishes restore in locked mode, with the software development kit (SDK) selected by `global.json`. <!-- ^[smartdocs-web/security-lock-files] --> | Review every lock file change. | <code>src/<wbr>Diginsight.SmartDocs.Web/<wbr>packages.lock.json</code> <!-- ^[smartdocs-web/security-lock-files] --> |
| Package sources | Packages come from the public NuGet gallery and a local folder of verified upstream packages. <!-- ^[smartdocs-web/security-lock-files] --> | Review changes to the source list. | `nuget.config` <!-- ^[smartdocs-web/security-lock-files] --> |
| Upstream packages | The web build checks each upstream download for size, digest (a fingerprint of the file), identity and version against that release's manifest and checksum file; a failure stops the build. <!-- ^[smartdocs-web/security-upstream-releases] --> | Trust the upstream projects you list, because the manifest and checksums come from their release. <!-- ^[smartdocs-web/devops-upstream-verification] --> | `eng/upstream-releases.json` <!-- ^[smartdocs-web/security-upstream-releases] --> |
| Bundled browser assets | Vendored search files have committed checksums, the diagram bundle is built from a committed lock file, and the application's own page shell loads its scripts and styles from the host. <!-- ^[smartdocs-web/security-pinned-assets] --> | Review the bundle when you update it. | The committed `package-lock.json` for the diagram library <!-- ^[smartdocs-web/security-pinned-assets] --> |
| Installer build inputs | The compiler download is checked against a committed digest, packages are restored in locked mode, and the release tag must match the built commit. <!-- ^[desktop-installer/security-build-inputs] --> | Restrict who can create release tags. | A tag such as `desktop-v0.9.1` <!-- ^[smartdocs-web/devops-run-desktop-20261228] --> |
| Installer signature | The release job signs the setup file with a self-signed certificate, adds a timestamp and verifies both. <!-- ^[desktop-installer/security-signing-stage] --> | Download from a release, and confirm the certificate fingerprint through a channel you trust. <!-- ^[desktop-installer/security-signature-proves] --> | The public certificate kept in the repository <!-- ^[desktop-installer/security-signing-stage] --> |

According to the Desktop readme, the signature doesn't make Windows treat the publisher as trusted, so warnings can appear, and you shouldn't install the certificate as a trusted root to silence them. <!-- ^[desktop-installer/security-signature-limits] --> The installer asks for the lowest privileges and installs for the current user. <!-- ^[desktop-installer/security-install-scope] -->

## 🚀 Deployment

The workflows that deploy the web app and publish content sign in to Azure with a federated credential (a trust between GitHub and Azure that needs no stored client secret). <!-- ^[smartdocs-web/security-09,smartdocs-web/security-pipeline-permissions] -->

| Control | What it covers | What you do | Example |
|---|---|---|---|
| Limited workflow permissions | Deployment and publication ask for an identity token and read access to the repository; only the Desktop release job can write releases. <!-- ^[smartdocs-web/security-pipeline-permissions] --> | Give the cloud identity only the roles it needs. | `id-token: write`, `contents: read` <!-- ^[smartdocs-web/devops-04] --> |
| Settings check | Deployment stops when the environment's settings lack the space list or the web app name. <!-- ^[smartdocs-web/devops-16] --> | Keep environment settings in a private repository. | `Site.Spaces` <!-- ^[smartdocs-web/devops-16] --> |
| Publication check | Deployment stops before changing the web app when a content space in blob storage has no usable publication. On `main` as of 30 December 2026, the step also writes a missing publication marker when the stored content validates. <!-- ^[smartdocs-web/devops-publication-verification-gate,smartdocs-web/security-pipeline-gates] --> | Publish content before you deploy a new space. | One space without an access policy stopped a run. <!-- ^[smartdocs-web/devops-run-verification-blocked-20261229] --> |
| Response check | The deployment ends by requesting the site and expects HTTP status 200; the new build is already in place at that point. <!-- ^[smartdocs-web/devops-19] --> | Check a failed run promptly. | Up to ten requests, fifteen seconds apart <!-- ^[smartdocs-web/devops-19] --> |
| Deployment by hand | The deployment script uses the Azure sign-in of the person who runs it, and asks before it starts. The package holds that environment's settings. <!-- ^[smartdocs-web/devops-deploy-script,smartdocs-web/devops-deploy-script-content] --> | Limit who may change the App Service, and keep passwords and keys out of the settings file. | `00.00-deploy-smartdocs.ps1` <!-- ^[smartdocs-web/devops-deploy-script] --> |
| GitHub environments | Jobs name an environment; its approval and branch rules are repository settings. <!-- ^[smartdocs-web/devops-27] --> | Set reviewers and restrictions on each environment and on release tags. | `smartdocs-desktop-release` <!-- ^[smartdocs-web/devops-27] --> |

Require reviews on the main branch, which deployments build from, and protect build machines like the deployment identity. <!-- ^[smartdocs-web/devops-checkout-builds-main-tip,smartdocs-web/devops-04] -->

## 🌐 Network

Which host names and network paths reach a hosted site is set at deployment. <!-- ^[smartdocs-web/security-browser-boundary] -->

| Control | What it covers | What you do | Example |
|---|---|---|---|
| HTTPS and HSTS | Outside `Development`, the hosted site redirects to HTTPS (encrypted web traffic) and sends HSTS (HTTP Strict Transport Security, which tells browsers to keep using HTTPS). <!-- ^[smartdocs-web/security-15] --> | Also require HTTPS on the hosting platform. | An HTTPS-only setting <!-- ^[smartdocs-web/environment-learning-https-observed] --> |
| Request forgery protection | Antiforgery checks run in every environment. <!-- ^[smartdocs-web/security-16] --> | Keep the cookie and form settings as shipped. | Sign-out needs the antiforgery token. <!-- ^[smartdocs-web/security-28] --> |
| Error handling | Outside `Development`, errors go to a general error page handler. <!-- ^[smartdocs-web/security-17] --> | Use `Development` only for local work. | The `/error` path <!-- ^[smartdocs-web/security-17] --> |
| Search limits | When search is on, its endpoints limit requests per client address, request body size and query time. <!-- ^[smartdocs-web/security-search-limits] --> | Review request limits on your hosting platform. | Too many search requests answer 429. <!-- ^[smartdocs-web/security-search-limits] --> |
| Same-origin default | The host grants no cross-origin sharing permission of its own, and compresses only selected response types other than pages. <!-- ^[smartdocs-web/security-browser-boundary] --> | Review any sharing rule you add in front of the site. | Another website's script gets no grant to read responses. <!-- ^[smartdocs-web/security-browser-boundary] --> |
| Desktop local server | The viewer listens on the local machine only and admits only the browser session it launched. <!-- ^[smartdocs-web/security-desktop-loopback] --> | Open the viewer through its own launch. | A secret created at each launch <!-- ^[smartdocs-web/security-desktop-loopback] --> |

## 🕰️ Logging and auditing

Security events, such as a rejected notification key, an unusable access policy or a sign-in without roles after a failed lookup, go into the ordinary application log. <!-- ^[smartdocs-web/security-audit-scope] --> For a record of who signed in, use your identity provider's and hosting platform's records. <!-- ^[smartdocs-web/security-audit-scope] --> How long logs are kept is set at deployment.

| Setting or behavior | What it means | What you do | Example |
|---|---|---|---|
| Log level | Application categories are at `Warning` in the tracked settings, with console and file logging, traces and metrics on. <!-- ^[smartdocs-web/security-logging-defaults] --> | Raise a level only while you investigate. | `Logging:LogLevel` <!-- ^[smartdocs-web/configuration-logging-keys] --> |
| Activity payload logging | It is on, and can record content paths and space identifiers when the level admits them. <!-- ^[smartdocs-web/security-logging-defaults] --> | Restrict who reads logs, especially for restricted spaces. | The path of an opened article <!-- ^[smartdocs-web/security-logging-defaults] --> |
| Telemetry export | The connection is empty in the tracked settings. <!-- ^[smartdocs-web/security-logging-defaults] --> | Supply it as a secret to export telemetry. | <code>OpenTelemetry:<wbr>AzureMonitor<wbr>ConnectionString</code> <!-- ^[smartdocs-web/configuration-secret-references] --> |
| Document retrieval telemetry | Optional; records the content key, space, cache and outcome, not the reader's identity. <!-- ^[smartdocs-web/security-document-telemetry] --> | Turn it on only if you need it. | <code>Observability:<wbr>DocumentRetrieval<wbr>Enabled</code> <!-- ^[smartdocs-web/configuration-document-telemetry] --> |

## 🔎 What has been observed

The sections above describe what the source and workflows declare. These dated records show particular runs.

| Date and place | What was recorded | What it doesn't show |
|---|---|---|
| 29 December 2026, web deployment run | A manual run succeeded: both checked spaces were ready, the upload was accepted and the site answered 200. <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> | The result of later runs |
| 29 December 2026, web deployment run | A run stopped at the publication check, and configuration and deployment were skipped. <!-- ^[smartdocs-web/devops-run-verification-blocked-20261229] --> | Every way the check can fail |
| 28 December 2026, Desktop release run | Both jobs succeeded; on 30 December 2026 the release carried one installer file. <!-- ^[smartdocs-web/devops-run-desktop-20261228] --> | A signature check on your downloaded copy |
| 30 December 2026, both reference environments | Plain HTTP answered with a redirect to HTTPS, HTTPS answered with an HSTS header, and the minimum TLS (Transport Layer Security) version was 1.2. <!-- ^[smartdocs-web/environment-learning-https-observed,smartdocs-web/environment-docs-https-observed] --> | The settings of your deployment |
| 30 December 2026, both reference environments | Each web app was integrated with a virtual network and publicly reachable. <!-- ^[smartdocs-web/environment-learning-hosting-observed,smartdocs-web/environment-docs-hosting-observed] --> | Which readers may see restricted spaces |

## 🔗 Related

- [Security posture](01-security-posture.md)
- [Public disclosure protection](05-public-disclosure-protection.md)
- [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md): every stage and gate
- [Logging and telemetry settings](../06.00-reference/09-observability.md): the keys and signals

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/security.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
