---
title: "Performance, cache and regression checks"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, validation]
description: "The cache and regression checks, the performance measurement tools and the results recorded for them."
source_sets: [test-surface]
---

# Performance, cache and regression checks

Use this page to choose a check for a caching or behaviour change, or a tool to measure speed. It also shows which results are recorded and how far they reach. <!-- ^[metadata-checks/code-command-line,smartdocs-web/devops-measure-local] -->

## 📚 Table of contents

- [🎯 What it proves](#what-it-proves)
- [📋 Covered behaviours](#covered-behaviours)
- [🚫 What it does not prove](#what-it-does-not-prove)
- [▶️ Where execution is defined](#where-execution-is-defined)
- [📊 Dated result details](#dated-result-details)
- [🔗 Dependencies](#dependencies)
- [🚦 Where it gates](#where-it-gates)
- [🔗 Related](#related)

## 🎯 What it proves

A check asserts behaviour and passes or fails. A measurement reports numbers for one machine, content set and moment. No application test ran for this documentation. <!-- ^[metadata-checks/code-exit-codes,smartdocs-web/devops-measure-local,metadata-checks/code-results-suites] --> One measurement did: [How it scales](../03.00-architecture/01-system-architecture.md#how-it-scales) compares 1,000 articles with 100,000. <!-- ^[smartdocs-web/environment-scale-comparison] -->

- **Kind**: integration checks and performance measurements <!-- ^[metadata-checks/code-command-line,smartdocs-web/devops-measure-deployed] -->
- **Component under test**: the web host, its caches and the article reader <!-- ^[metadata-checks/code-group-blob-recovery,smartdocs-web/devops-measure-browser] -->
- **Defined in**: `eng/metadata-checks/`, `scripts/` and `scripts/performance/` <!-- ^[metadata-checks/code-command-line,smartdocs-web/devops-measure-local,smartdocs-web/devops-measure-browser] -->

## 📋 Covered behaviours

The cache and regression checks come first. A date is the latest recorded pass, not a statement about the current code. <!-- ^[metadata-checks/code-results-suites,metadata-checks/code-results-storage] -->

| Check | What it proves | Last recorded run |
|---|---|---|
| `test-blob-recovery` | Two hosts sharing a storage emulator recover from missed update messages and revoked access, and stop serving cached answers on bad publication markers. <!-- ^[metadata-checks/code-group-blob-recovery] --> | Passed, 30 November 2026: 24 assertions, run with `--serve` <!-- ^[metadata-checks/code-results-storage] --> |
| `test-blob-recovery --releases <packet.json>` | Staged, interrupted, rolled-back and revoked releases behave as asserted, from a supplied fixture. <!-- ^[metadata-checks/code-group-blob-recovery] --> | No run recorded <!-- ^[metadata-checks/code-results-none] --> |
| `test-navigation` | Navigation behaviour and regressions for refresh races and disabled warm-up hold. <!-- ^[metadata-checks/code-group-navigation] --> | Passed, 28 December 2026: 60 assertions <!-- ^[metadata-checks/code-results-suites] --> |
| `test` | The metadata, access, search and prerender checks and the navigation regression checks hold together; `test-navigation` and `test-login` run on their own. <!-- ^[metadata-checks/code-group-test] --> | Passed, 27 December 2026: 512 assertions on an isolated rerun, after one search rate-limit assertion failed in the first run ([record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261227.01-validation-sequence.md)) |
| `test-authorization` | Access providers and role providers behave as asserted, including refusal of an invalid role provider. <!-- ^[metadata-checks/code-group-authorization] --> | Passed, 28 December 2026: 359 assertions <!-- ^[metadata-checks/code-results-suites] --> |
| `test-login` | The sign-in entry scenarios behave as asserted. <!-- ^[metadata-checks/code-group-login] --> | Passed, 27 December 2026: 109 assertions <!-- ^[metadata-checks/code-results-suites] --> |
| `test-document-telemetry` | Document telemetry records cache outcomes and failures; the full metadata regression set then runs. <!-- ^[metadata-checks/code-group-telemetry] --> | No run recorded <!-- ^[metadata-checks/code-results-none] --> |

The measurement tools answer a different question: how fast or how costly something is. <!-- ^[smartdocs-web/devops-measure-local] --> For the scripts and their effect on a target, see [Measurement scripts](../10.00-devops/08-operate-diagnose-and-recover.md#measurement-scripts).

| Tool | Measures | Last recorded run |
|---|---|---|
| `Smartdocs.Deployed.Measure.ps1` | Median and 95th percentile (p95) response times, bytes and revalidation of a deployed site. <!-- ^[smartdocs-web/devops-measure-deployed] --> | No run recorded in a validation record |
| `Smartdocs.Deployed.Load.ps1` | A deployed site under a fixed request rate. <!-- ^[smartdocs-web/devops-measure-deployed] --> | No run recorded in a validation record |
| `Smartdocs.Deployed.Experiment.ps1` | Idle and load windows after changing app settings or restarting; it **changes the site**. <!-- ^[smartdocs-web/devops-measure-deployed] --> | No run recorded in a validation record |
| `Smartdocs.Startup.Measure.ps1` | Time to listen and to first page, percentiles and memory in use. <!-- ^[smartdocs-web/devops-measure-local] --> | No run recorded in a validation record |
| `Smartdocs.Local.CpuCost.ps1` | Processor time added per request. <!-- ^[smartdocs-web/devops-measure-local] --> | No run recorded in a validation record |
| `replay-timed-articles.js` | Article request counts and time from selection to heading. <!-- ^[smartdocs-web/devops-measure-browser] --> | 28 December 2026 ([record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md)) |
| `replay-warm-articles.js` | Navigation to already-loaded articles on a synthetic content set. <!-- ^[smartdocs-web/devops-measure-browser] --> | 29 November 2026 ([record](../90.00-issues/202611/20261126.02-performance-analysis/_validation/20261129.02-validation-sequence.md)) |
| `measure-search <articles>` | Search index build time, size, memory and query timings. <!-- ^[metadata-checks/code-group-search] --> | No run recorded <!-- ^[metadata-checks/code-results-none] --> |
| `measure-document-telemetry` | What arrives when telemetry is exported to a local receiver. <!-- ^[metadata-checks/code-group-telemetry] --> | No run recorded <!-- ^[metadata-checks/code-results-none] --> |

`Smartdocs.ContentTree.Generate.ps1` creates synthetic content for local measurements, 100,000 articles by default. <!-- ^[smartdocs-web/devops-measure-local] --> **Correct its output before you use it:** on 30 December 2026 the host showed an empty menu for such a tree, because the script marks every article `publish: false` and leaves the `schema` line out of each `metadata.yml`. <!-- ^[smartdocs-web/environment-scale-generator] --> The comparison in [How it scales](../03.00-architecture/01-system-architecture.md#how-it-scales) used generated content that follows the current rules.

## 🚫 What it does not prove

The recorded runs are local, so treat them as comparisons, not service levels.

- **Production speed.** The [29 November record](../90.00-issues/202611/20261126.02-performance-analysis/_validation/20261129.02-validation-sequence.md) says it doesn't qualify a production deployment.
- **Behaviour with real cloud storage.** The 30 November recovery run used a storage emulator, not a deployed account. <!-- ^[metadata-checks/code-results-storage] -->
- **Several hosts under a real message broker.** The same run had no broker or distributed cache. <!-- ^[metadata-checks/code-results-storage] -->
- **That a later change kept these results.** No workflow runs these checks or tools. <!-- ^[metadata-checks/devops-hand-only-groups,smartdocs-web/devops-no-test-gate] -->

## ▶️ Where execution is defined

Run a check from the repository root. A normal build restores the locked packages; run `eng\Download-Dependencies.cmd` only if a version isn't on the public gallery yet. <!-- ^[metadata-checks/code-repository-root,smartdocs-web/devops-upstream-inventory,smartdocs-web/devops-upstream-selection] -->

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- test-navigation
```

`test-blob-recovery` also needs a Blob storage emulator, or a connection string in `SMARTDOCS_TEST_BLOB_CONNECTION`, and free local ports. The check writes only to a local emulator. <!-- ^[metadata-checks/devops-hand-run-needs,metadata-checks/code-group-blob-recovery] --> Add `--serve` only to inspect the two hosts: it keeps them running after the checks until you stop it. <!-- ^[metadata-checks/code-group-blob-recovery] -->

## 📊 Dated result details

The measured figures below come from two local runs on different builds and content, so don't compare one row with the other. Each row links the record that holds its figures.

| Date and run | Mode and environment | Result | Sequence or evidence gap |
|---|---|---|---|
| 16–17 December 2026, timed replay | Debug build, previews on and off; local, shared workstation; revision not recorded | Passed: p95 to first heading 33 ms with previews, 480 ms without. Current result: see the 28 December replay in its [record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md) | [Record](../90.00-issues/202612/20261205.01-search-support/_validation/20261216.01-validation-sequence.md) |
| 29 November 2026, warm replay | Release build, quiet profile; local loopback; changed tree against `193a10e` | Correctness passed; median p95 683.4 ms before, 337.2 ms after, within the normal variation. Current result: none later recorded | [Record](../90.00-issues/202611/20261126.02-performance-analysis/_validation/20261129.02-validation-sequence.md) |

## 🔗 Dependencies

What you need depends on the check or tool.

| Depends on | Kind |
|---|---|
| .NET 10 build and the upstream packages, for checks <!-- ^[metadata-checks/devops-build-shape] --> | Required |
| Blob storage emulator, for `test-blob-recovery` <!-- ^[metadata-checks/devops-hand-run-needs] --> | Required for that check |
| Playwright, for the two browser replays <!-- ^[smartdocs-web/devops-measure-browser] --> | Required for replays |

## 🚦 Where it gates

None of these gates a pipeline. Run the relevant check by hand before you merge a caching or navigation change. <!-- ^[metadata-checks/devops-hand-only-groups,metadata-checks/devops-no-pr-gate] -->

## 🔗 Related

- [Caching and invalidation](../03.00-architecture/05-caching-and-invalidation.md)
- [Search and indexing checks](04-search-and-indexing.md)
- [Coverage by route and page](07-coverage.md)
- [Recorded results](08-recorded-results.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.80-doc-validation-unit@2.1.0"
  evidence:
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
