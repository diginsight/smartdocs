---
title: "Desktop build and release"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, devops]
description: "How a version tag becomes a signed Windows installer for SmartDocs Desktop, which gates it passes, and where it is published."
source_sets: [pipeline-definition, release-gates, installer]
---

# Desktop build and release

One workflow builds the Windows installer for SmartDocs Desktop, and for a version tag it also signs and publishes it. This page tells you what starts it, what it checks, what you can download and what a failure stops. <!-- ^[devops-pipeline] -->

## 📚 Table of contents

- [🎯 Delivery model](#delivery-model)
- [📦 Delivery steps](#delivery-steps)
- [🗺️ Destination and progression](#destination-and-progression)
- [📸 Evidence](#evidence)
- [🔗 Related](#related)

## 🎯 Delivery model

This is the release of an installed product. The artifact is one setup file, `SmartDocs-Desktop-{version}-win-x64-Setup.exe` (for example, version `0.9.1`), and its destination is a GitHub Release. <!-- ^[devops-release-assets] --> It doesn't deploy a website or publish content.

The installer is per user, needs no elevation and requires Windows build 22000 or later on an x64-compatible processor. <!-- ^[code-scope-platform] -->

### Build SmartDocs Desktop workflow

The workflow is defined in `.github/workflows/04.BuildSmartDocsDesktop.yml`. <!-- ^[devops-pipeline] --> It has two starting points and no branch or path trigger. <!-- ^[smartdocs-web/devops-desktop-triggers] -->

| Trigger | Version used | What runs |
|---|---|---|
| Push of a `desktop-v*` tag, such as `desktop-v0.9.1` <!-- ^[devops-triggers] --> | The tag suffix, which must be three dot-separated numbers <!-- ^[devops-triggers] --> | Build, then signing and release <!-- ^[devops-jobs] --> |
| Manual dispatch <!-- ^[devops-triggers] --> | The required `version` input, default `0.1.0` <!-- ^[devops-triggers] --> | Build only; the release job runs only for a tag push <!-- ^[devops-jobs] --> |

The work is split into two jobs, and only the second one can write to the repository.

| Job | Runner and condition | Produces |
|---|---|---|
| `installer` | GitHub-hosted Windows Server 2025 <!-- ^[devops-jobs] --> | An unsigned setup file, uploaded as the run artifact `SmartDocs-Desktop-win-x64` <!-- ^[devops-jobs,smartdocs-web/devops-desktop-installer-job] --> |
| `release` | GitHub-hosted Windows Server 2022; needs `installer`, runs only for a tag push, bound to a GitHub environment <!-- ^[devops-jobs] --> | A signed installer attached to a GitHub Release <!-- ^[devops-release-assets] --> |

The following diagram shows the same path. A manual run stops after the first job.

```mermaid
flowchart TB
    Tag["<i class='bi bi-github'></i> Version tag pushed"] -->|"starts"| Build["<i class='bi bi-hammer'></i> Build the installer"]
    Build -->|"passes to"| Check["<i class='bi bi-patch-check'></i> Install and uninstall checks"]
    Check -->|"hands over unsigned file"| Sign["<i class='bi bi-shield-lock'></i> Sign and verify"]
    Sign -->|"publishes"| Release["<i class='bi bi-rocket-takeoff'></i> GitHub Release"]
```

*A version tag becomes a signed installer only after the build and install checks pass.* <!-- ^[devops-jobs,devops-gates-signing,devops-gates-publish] -->

## 📦 Delivery steps

### Inputs

The build logic is written in the workflow itself. From `devops/client` it takes the Inno Setup script and the public signing certificate. <!-- ^[devops-script-inputs] -->

- The workflow downloads Inno Setup 6.7.4 and checks a pinned Secure Hash Algorithm 256 (SHA-256) digest before running it. <!-- ^[devops-toolchain-fetch] -->
- It gets the .NET 10.0.x software development kit (SDK) through a setup action. Actions are referenced by major-version tag, and signing and release creation use the runner's own tools. <!-- ^[devops-toolchain-fetch] -->
- Packages are restored in locked mode from the repository's local package folder and nuget.org. No package download script runs. <!-- ^[devops-package-restore] -->
- The `release` job uses the GitHub environment `smartdocs-desktop-release`. <!-- ^[smartdocs-web/devops-desktop-release-job] --> Set the secrets `SMARTDOCS_DESKTOP_SIGNING_PFX` (the signing key, base64-encoded) and `SMARTDOCS_DESKTOP_SIGNING_PFX_PASSWORD`. The release is created with the run's built-in GitHub token. <!-- ^[desktop-installer/devops-secret-roles] -->
- The Mermaid bundle is committed. To update it, run `npm ci --prefix devops/client` and `npm run build:mermaid --prefix devops/client` from the repository root, then commit the bundle and its license notices. <!-- ^[smartdocs-web/devops-desktop-client-bundle] -->

### Build gates, in order

Every check in the workflow fails its step when unmet. <!-- ^[devops-gates-blocking] -->

| Order | Gate in the `installer` job |
|---|---|
| 1 | The Inno Setup digest matches and its installation succeeds <!-- ^[devops-gates-build] --> |
| 2 | The version has a valid format <!-- ^[devops-gates-build] --> |
| 3 | A self-contained `win-x64` publish succeeds with locked restore <!-- ^[devops-gates-build] --> |
| 4 | Three required web assets are in the payload <!-- ^[devops-gates-build] --> |
| 5 | The installer compiles <!-- ^[devops-gates-build] --> |
| 6 | Requires a hosted runner: a silent install and uninstall pass the registration and icon checks, and another application's file handlers survive install, reinstall and uninstall <!-- ^[devops-gates-install] --> |
| 7 | A setup file is found to upload <!-- ^[devops-gates-install] --> |

The release job then applies its own gates, and publication comes last.

| Order | Gate in the `release` job |
|---|---|
| 1 | Both signing secrets are present, and so is the signing tool <!-- ^[devops-gates-signing] --> |
| 2 | Exactly one setup file was downloaded <!-- ^[devops-gates-signing] --> |
| 3 | The private key matches the committed public certificate, and signing succeeds <!-- ^[devops-gates-signing] --> |
| 4 | The signature has the expected signer and a timestamp; verification succeeds or reports only the expected untrusted root <!-- ^[devops-gates-signing] --> |
| 5 | The release tag resolves to the build commit <!-- ^[devops-gates-publish] --> |
| 6 | If the release already exists, it isn't a draft and holds one non-empty asset of the same name <!-- ^[devops-gates-publish] --> |

An existing asset is left in place. <!-- ^[devops-gates-publish] -->

### Signing and what it proves

The release job signs only the setup file, with SHA-256 and an external timestamp service. It then removes the imported certificate and temporary key file, whether or not signing succeeded. <!-- ^[devops-signing,code-signature-limits] -->

The certificate is self-signed, so expect unknown-publisher warnings. The signature can show that the installer is unchanged since it was signed with the key matching the published certificate. <!-- ^[code-signature-limits] -->

### Outputs

The release is titled `SmartDocs Desktop {version}`, has generated notes, carries the one setup file and isn't requested as the latest release. The run artifact stays unsigned, so download the installer from the release. <!-- ^[devops-release-assets] -->

### What a failure stops

A failed step stops the rest of its job. A failed `installer` job keeps `release` from running, and a failed signing step prevents publication. The pushed tag and an already uploaded artifact stay in place. <!-- ^[devops-failure-stops] -->

### Local release route

The installer README, written by the repository maintainers, describes a second route. Scripts in the private companion repository build, sign a temporary copy, verify it and create the release with the same tag form. <!-- ^[devops-local-route] --> The README warns that a tag pushed separately also starts the workflow. <!-- ^[devops-local-route] -->

## 🗺️ Destination and progression

A tag push leads to a GitHub Release. <!-- ^[smartdocs-web/devops-27] --> Approval rules are set on the GitHub environment. <!-- ^[smartdocs-web/devops-27] --> The installer README asks maintainers to restrict the release environment to `desktop-v*` tags and to protect who can create those tags. <!-- ^[devops-environment-restriction] -->

To update, run a later setup, which overwrites the shipped files, including edited settings files that ship with it. <!-- ^[code-repair-update] --> For what installation changes on your machine, see [Desktop installation](../05.00-infrastructure/04-desktop-installation.md).

To recover a failed run, fix the cause, such as a missing secret, then select **Re-run failed jobs**. <!-- ^[devops-failure-stops,devops-gates-signing] --> A re-run keeps a complete release that already exists for the tag. <!-- ^[devops-gates-publish] --> To correct a bad release or a fault in the tagged code, push a new `desktop-v*` tag with a higher version; the published release stays listed. <!-- ^[devops-triggers,devops-gates-publish] -->

## 📸 Evidence

On 30 December 2026 the public run list showed a successful run of this workflow with both jobs (1) green. The graph shows that `release` follows `installer`. The latest listed run, for tag `desktop-v0.9.1`, used the definition at commit `5303598`, not the definition at commit `5f1ba91` described here. <!-- ^[devops-run-release-latest,devops-definition-unrun] -->

![Job graph of a Desktop run: the installer job and then the release job, both successful](./images/sl-desktop-run.png)
<!-- capture: slot=sl-desktop-run; asset=images/sl-desktop-run.png; date=2026-12-30 -->

*A [Desktop build](https://github.com/diginsight/smartdocs/actions/workflows/04.BuildSmartDocsDesktop.yml) run (as of 30/12/2026).*

Since that run, the definition has added payload and icon checks, stricter signature verification, a tag-to-commit check and handling of an existing release. On 30 December 2026 no listed run used these changes. <!-- ^[devops-definition-unrun] -->

The list held four runs from 20 to 28 December 2026. <!-- ^[devops-runs-listed] -->

| Run | Result observed on 30 December 2026 |
|---|---|
| Tag `desktop-v0.9.1`, 28 December | Both jobs succeeded <!-- ^[devops-run-release-latest] --> |
| Tag `desktop-v0.1.5`, 20 December | Both jobs succeeded <!-- ^[devops-run-release-earlier] --> |
| Tag `desktop-v0.1.3`, 20 December | First attempt failed before signing, at a sign-in step of an earlier release job; second attempt was cancelled <!-- ^[devops-run-unfinished] --> |
| Manual run on `main`, 20 December | Build succeeded and release was skipped <!-- ^[devops-run-manual] --> |

The release list is a separate record from the run list. It showed versions 0.1.5, 0.9.0 and 0.9.1, each with one setup file, and no run was listed for 0.9.0. <!-- ^[devops-releases-observed,devops-runs-listed] --> It also marked 0.9.1 as `Latest`, although the workflow asks for it not to be. <!-- ^[devops-latest-label] -->

## 🔗 Related

- [Packages and versioning](07-packages-and-versioning.md): how this version relates to the other version numbers
- [Desktop installer assets](../07.00-other-components/07-installer-assets.md): the installer script and certificate
- [Desktop viewer](../03.00-architecture/09-desktop-viewer.md): what the installed product does

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.63-doc-devops-delivery.template.md@1.2.0"
  evidence:
    - {dossier: "_evidence/desktop-installer/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
