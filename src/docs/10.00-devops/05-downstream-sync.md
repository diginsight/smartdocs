---
title: "Keeping a private downstream in step"
author: "Dario Airoldi"
date: "2026-12-06"
categories: [repository-documentation, devops]
description: "How a private checkout that carries this product reports on and merges public changes without ever naming the downstream here."
source_sets:
  - pipeline-definition
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.63-doc-devops-delivery@1.2.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Keeping a private downstream in step

This page shows you how to find out what changed in the public repository and merge it into a private copy of the product.

## 📚 Table of contents

- [🎯 What it solves](#what-it-solves)
- [🗂️ What is managed](#what-is-managed)
- [🔖 The baseline marker](#the-baseline-marker)
- [🛠️ Modes](#modes)
- [🔁 The routine](#the-routine)
- [⚠️ Boundaries](#boundaries)
- [🔗 Related](#related)

## 🎯 What it solves

<!-- human-authored: preserved across regeneration -->
This repository is the public product. Organizations that deploy it keep a private checkout beside it, holding their own configuration, deployment scripts and role providers. Some keep a flattened copy that also carries the product source. A flattened copy drifts: it receives its own fixes, and the public repository receives different ones.

`eng/sync/` gives such a copy a repeatable way to find out what changed upstream and to merge it. <!-- ^[devops-sync-modes] --> The public repository stays ignorant of the downstream: the downstream repository holds the baseline marker, and the downstream is passed as a parameter. Nothing in this repository names it.

```mermaid
flowchart TB
    Public["<i class='bi bi-github'></i> Public repository"] -->|"managed paths"| Script["<i class='bi bi-terminal'></i> Sync script, run by hand"]
    Script -->|"stages merged changes on Apply"| Copy["<i class='bi bi-folder2-open'></i> Private downstream copy"]
    Public -->|"unmanaged paths stay"| Stay["<i class='bi bi-gear'></i> Not copied downstream"]
```

*Managed files flow to the downstream as staged changes; unmanaged ones don't flow.*

The script copies only the managed paths, and it doesn't commit or push. <!-- ^[devops-sync-modes,devops-sync-managed-paths] -->

## 🗂️ What is managed

`eng/sync/managed-paths.json` lists the paths this repository owns for downstream copies. <!-- ^[devops-sync-managed-paths] --> Rules are ordered, a later rule overrides an earlier one, and a path no rule matches is not managed. <!-- ^[devops-sync-managed-paths] -->

| Managed | Left unmanaged |
|---|---|
| The four product projects under `src/` <!-- ^[devops-sync-managed-paths] --> | The solution file, the strong-name key, `src/Directory.Build.targets`, `global.json`, and `nuget.config` <!-- ^[devops-sync-managed-paths] --> |
| `src/Directory.Build.props` <!-- ^[devops-sync-managed-paths] --> | `.github/` and `.copilot/` <!-- ^[devops-sync-managed-paths] --> |
| `eng/metadata-checks`, `eng/prerender`, `eng/search-client-checks`, `eng/fixtures`, `eng/sample-role-provider` <!-- ^[devops-sync-managed-paths] --> | Environment overlays `appsettings.<environment>.json` (`appsettings.Development.json` is the exception) <!-- ^[devops-sync-managed-paths] --> |
| `src/docs/**` <!-- ^[devops-sync-managed-paths] --> | `src/docs/90.00-issues/**`, `launchSettings.json`, `packages.lock.json`, `bin/` and `obj/` <!-- ^[devops-sync-managed-paths] --> |

The package scripts and release pins directly under `eng/` are unmanaged too, so compare them and the root build files by hand after a release, or the merged code can fail to build. <!-- ^[devops-sync-managed-paths] -->

A downstream that keeps its own copy of a managed area passes `-ExtraExclude <glob>` for that run instead of editing the manifest.

## 🔖 The baseline marker

<!-- human-authored: preserved across regeneration -->
The downstream records the public commit it was last aligned with in `.smartdocs-upstream.json` at its repository root: <!-- ^[devops-sync-modes] -->

```json
{
  "schema": "smartdocs-sync/v1",
  "commit": "<public commit sha>",
  "synced": "<yyyy-mm-dd>"
}
```

With a marker, every managed file is classified three ways, from the baseline blob, the upstream blob and the downstream working file:

| State | Meaning |
|---|---|
| `Identical` | Upstream and downstream agree |
| `UpstreamChanged` | Only the public repository moved since the baseline; `Apply` takes it |
| `DownstreamChanged` | Only the downstream moved; a candidate to contribute back |
| `BothChanged` | Both moved; `Apply` attempts a 3-way merge and reports conflicts |

Without a marker only `Identical`, `Differs`, `OnlyUpstream` and `OnlyDownstream` can be told apart, which is enough for a first look but not for a merge.

## 🛠️ Modes

<!-- human-authored: preserved across regeneration -->
Run `eng/sync/Sync-Downstream.ps1` with PowerShell 7 or later. `-Downstream` is any path inside the downstream checkout; `-Ref` is the public commit to compare or apply and defaults to `HEAD`.

| Mode | Effect |
|---|---|
| `Status` | Read-only report. Hashes the downstream working tree with the downstream's own line-ending rules, so CRLF checkouts compare equal to LF blobs. Warns when the public working tree has uncommitted managed changes, because `-Ref` ignores them. <!-- ^[devops-sync-modes] --> |
| `Apply` | Requires a marker that is an ancestor of `-Ref` and a clean managed downstream. Builds a binary-safe patch of the managed changes between the marker and `-Ref`, fetches the baseline objects into the downstream and runs `git apply --3way`. The changes arrive staged. The marker advances only when every file applied cleanly. <!-- ^[devops-sync-modes] --> |
| `SetBaseline` | Writes the marker. Use it for the first alignment, and after resolving the conflicts `Apply` reported. <!-- ^[devops-sync-modes] --> |

```powershell
pwsh eng/sync/Sync-Downstream.ps1 -Mode Status `
  -Downstream <downstream> -Ref <public commit>
pwsh eng/sync/Sync-Downstream.ps1 -Mode SetBaseline `
  -Downstream <downstream> -Ref <public commit>
pwsh eng/sync/Sync-Downstream.ps1 -Mode Apply `
  -Downstream <downstream> -Ref <public commit>
```

## 🔁 The routine

<!-- human-authored: preserved across regeneration -->
1. **First alignment.** Run `Status` without a marker and review every `Differs` and `OnlyDownstream` file. Port what is generic into this repository, keep what is deployment-specific in the downstream, then record the agreed commit with `SetBaseline`.
2. **Each public release.** Run `Status`, then `Apply`. Review the staged result, run the downstream's own tests and commit.
3. **A conflict.** `Apply` stops, names the conflicted files and leaves the marker where it was. Resolve the files, then run `SetBaseline -Ref <commit>`.
4. **A downstream fix that is generic.** Port it here as a normal change, then run `SetBaseline` on the downstream to the commit that contains it.

## ⚠️ Boundaries

<!-- human-authored: preserved across regeneration -->
- The script never pushes and never edits the public repository. <!-- ^[devops-sync-modes] -->
- It manages whole files. A downstream customization inside a managed file comes back as a conflict, so keep customizations in unmanaged paths such as configuration overlays.
- A downstream whose content uses retired metadata formats must convert it before taking a release that rejects them; see [Converting retired metadata formats](../11.00-appendix/02-legacy-metadata-conversion.md).
- The tests in `eng/sync/Sync-Downstream.Tests.ps1` build throwaway repositories and cover CRLF downstreams, a separate object database, binary patches, conflicts and clean merges: `pwsh eng/sync/Sync-Downstream.Tests.ps1`.

## 🔗 Related

- [Publish content pipeline](04-publish-content-pipeline.md) — the content path that never rebuilds the product
- [Unified metadata contract](../06.00-reference/08-unified-metadata-contract.md) — the metadata schema a release may tighten
