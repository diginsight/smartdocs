---
title: "Packages and versioning"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, devops]
description: "Where SmartDocs packages come from, how upstream releases are pinned and verified, and how each kind of version number is chosen."
source_sets: [pipeline-definition, release-gates, package-management]
---

# Packages and versioning

SmartDocs consumes packages from other repositories and publishes no NuGet package of its own through automation. This page shows where those packages come from, how they're checked and how versions are chosen. <!-- ^[devops-upstream-inventory,devops-no-package-publication] -->

## 📚 Table of contents

- [🎯 Release flow](#release-flow)
- [🌿 Branching and versioning](#branching-and-versioning)
- [✅ Gates and approval rules](#gates-and-approval-rules)
- [↩️ Rollback](#rollback)
- [🔗 Related](#related)

## 🎯 Release flow

Three upstream repositories supply Diginsight libraries: telemetry, smartcache and components. <!-- ^[devops-upstream-inventory] --> A download script fetches their GitHub releases, checks them and fills the local folder `artifacts/packages`. The build restores from that folder and public nuget.org only. <!-- ^[devops-upstream-inventory,devops-upstream-verification] -->

```mermaid
flowchart TB
    Upstream["<i class='bi bi-github'></i> Three upstream releases"] -->|"downloaded by the script"| Check["<i class='bi bi-patch-check'></i> Release verification"]
    Check -->|"fills"| Local[("<i class='bi bi-folder2-open'></i> Local package folder")]
    Local -->|"restored by"| Build["<i class='bi bi-hammer'></i> Locked restore and build"]
    Public["<i class='bi bi-box-seam'></i> nuget.org"] -->|"restored by"| Build
```

*In web deployment and publication builds, upstream releases are verified before restore.* <!-- ^[devops-upstream-verification,devops-upstream-inventory] -->

The web deployment and content publication workflows run the download before they build. <!-- ^[devops-deploy-gate-order,devops-publish-gate-order] --> The Desktop build doesn't run it. <!-- ^[smartdocs-web/devops-desktop-installer-job] -->

### Choosing and verifying an upstream release

The versions to use are properties in `src/Directory.Build.props`. <!-- ^[devops-upstream-inventory] -->

| Upstream | Property and declared value |
|---|---|
| Telemetry | `DiginsightCoreVersion`, exact pin `3.8.0.2` <!-- ^[devops-upstream-inventory] --> |
| Smartcache | `DiginsightSmartcacheVersion`, exact pin `3.8.0.2` <!-- ^[devops-upstream-inventory] --> |
| Components | `DiginsightComponentsVersion`, floating `1.*` <!-- ^[devops-upstream-inventory] --> |

The two forms of pin are resolved differently by `eng/Download-PackageRelease.ps1`. An exact pin takes tag `v<version>`, for example `v3.8.0.2`. A floating pin takes the newest matching release that isn't a prerelease, among up to 200 releases. <!-- ^[devops-upstream-selection] --> On 30 December 2026 the resolved libraries were 3.8.0.2 for the Core, Diagnostics, Stringify and SmartCache packages, and 1.0.0.115 for Components. <!-- ^[code-deps-diginsight-packages] -->

Before anything reaches the local folder, the script is written to require all of the following.

- Each release has a `release-manifest.json` file and a `SHA256SUMS` file. <!-- ^[devops-upstream-verification] -->
- Repository, tag, version, size, both Secure Hash Algorithm 256 (SHA-256) values and each package's own identifier and version agree. <!-- ^[devops-upstream-verification] -->
- No undeclared package is present. <!-- ^[devops-upstream-verification] -->
- Every upstream validates before the local folder is replaced, which happens by deleting and then copying files. <!-- ^[devops-upstream-verification] -->

The script compares each download with the manifest and checksum files of the same release. <!-- ^[devops-upstream-verification] -->

### Package publication

`eng/Publish-Packages.ps1` defines five commands. It takes a version from a `v`-prefixed tag (for example, `v1.2.3`), requires a release set to match a package inventory exactly, and needs a NuGet key to push, skipping duplicates. <!-- ^[devops-release-set-format] -->

| Command | Role |
|---|---|
| `ResolveVersion` | Resolves the version <!-- ^[devops-release-set-format] --> |
| `Stage`, `Validate`, `Compare` | Prepare and check a release set <!-- ^[devops-release-set-format] --> |
| `PublishNuGet` | Pushes packages to NuGet <!-- ^[devops-release-set-format] --> |

In this repository no workflow invokes the script directly or sets its key, and its default inventory file doesn't exist. The download script only reuses its functions. On 30 December 2026 the listed releases were Desktop installers. <!-- ^[devops-no-package-publication] -->

The web deployment workflow can also publish a web release, but no current caller enables it. <!-- ^[devops-web-release-disabled] -->

## 🌿 Branching and versioning

The deployment and publication workflows react to pushes to `main`. <!-- ^[devops-07,devops-20] --> The Desktop workflow reacts to `desktop-v*` tags or a manual run. <!-- ^[devops-desktop-triggers] --> The web build and publication workflows build the current tip of `main`, not the commit that triggered them. <!-- ^[devops-checkout-builds-main-tip] -->

Each kind of delivery numbers itself differently, so don't compare the numbers.

| What | How the version is chosen | Example |
|---|---|---|
| Web build | Repository variable `VERSION_PREFIX` (default `1.0.0`), followed by the run number plus `BUILD_NUMBER_OFFSET` (default 0) <!-- ^[devops-version-stamp] --> | The two site deployments count runs separately, so one commit gets a different version per target <!-- ^[devops-version-stamp] --> |
| Desktop installer | Tag suffix or manual input, three numbers <!-- ^[devops-desktop-triggers] --> | Tag `desktop-v0.9.1` gives `0.9.1` <!-- ^[devops-run-desktop-20261228] --> |
| Upstream libraries | Exact or floating pin <!-- ^[devops-upstream-selection] --> | `1.*` <!-- ^[devops-upstream-inventory] --> |
| Published content | An older-layout publication generates a revision identifier, whose state goes from `publishing` to `ready` <!-- ^[devops-content-revision-legacy] --> | A new identifier in `_smartdocs/revision.json` <!-- ^[devops-content-revision-legacy] --> |

## ✅ Gates and approval rules

Approval rules are set on the GitHub environment. <!-- ^[devops-27] --> Packages also pass two automatic gates: the release verification above, and the locked restore. The web publish restores from committed lock files, so any dependency difference fails the build. <!-- ^[devops-locked-restore] -->

## ↩️ Rollback

To return to an earlier upstream release, or move to another one:

1. Repin, naming one upstream repository and the version. <!-- ^[devops-upstream-selection] -->
2. Fetch all upstreams again. The first run leaves only the named upstream's packages in `artifacts/packages`, so the restore would miss the others. <!-- ^[devops-upstream-selection] -->
3. Regenerate the lock files, which the locked web publish must match. <!-- ^[devops-locked-restore] -->
4. Commit `src/Directory.Build.props` and the lock files. <!-- ^[devops-upstream-inventory,devops-locked-restore] -->

The first three steps, run from the repository root:

```powershell
./eng/Download-PackageRelease.ps1 https://github.com/diginsight/telemetry `
  -Version <earlier-version>
./eng/Download-PackageRelease.ps1
dotnet restore src/Diginsight.SmartDocs.slnx --force-evaluate
```

For a deployed site, see [Operate, diagnose and recover](08-operate-diagnose-and-recover.md#rollback).

### When the download fails

Check that the upstream repository has a release for the pinned version, with `release-manifest.json` and `SHA256SUMS`. <!-- ^[devops-upstream-selection,devops-upstream-verification] --> Then run `./eng/Download-PackageRelease.ps1` locally to see its message, and re-run the failed workflow once it succeeds. <!-- ^[devops-upstream-selection] -->

## 🔗 Related

- [Desktop build and release](06-desktop-build-and-release.md): the one release that ships an installer
- [Build and deploy pipeline](01-build-and-deploy-pipeline.md): where the web build restores these packages
- [Operate, diagnose and recover](08-operate-diagnose-and-recover.md): what to check when a run fails

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.62-doc-devops-release.template.md@1.0.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
