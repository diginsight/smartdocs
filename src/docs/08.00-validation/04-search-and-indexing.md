---
title: "Search and indexing checks"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, validation]
description: "Which check covers each layer of SmartDocs search, how to run it and when it last passed."
source_sets: [test-surface, entry-points]
---

# Search and indexing checks

Search spans index building, a guarded server query and code in the browser. This page shows which check covers which layer, so you know what to run after a change. <!-- ^[smartdocs-web/code-search-database,smartdocs-web/code-search-route-query,smartdocs-web-client/code-search-local] -->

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

The host checks cover what goes into an index, how results are ranked and who may search. Separate Node.js and Python scripts exercise the browser side. No application test ran for this documentation. <!-- ^[metadata-checks/code-group-search,smartdocs-web-client/code-check-sources,metadata-checks/code-results-suites] -->

- **Kind**: integration checks and browser script checks <!-- ^[metadata-checks/code-group-search,smartdocs-web-client/code-check-sources] -->
- **Component under test**: search in the web host and the browser client <!-- ^[metadata-checks/code-group-search,smartdocs-web-client/code-check-sources] -->
- **Defined in**: `eng/metadata-checks/` and `eng/search-client-checks/` <!-- ^[metadata-checks/code-group-search,smartdocs-web-client/code-check-sources] -->

The diagram places each check beside the layer it exercises. <!-- ^[metadata-checks/code-group-search,smartdocs-web-client/code-check-sources] -->

```mermaid
flowchart TB
    Scripts["<i class='bi bi-patch-check'></i> Script tests<br/>browser-smoke.py"] -->|"exercise"| UI["<i class='bi bi-browser-edge'></i> Search in<br/>the browser"]
    UI -->|"asks"| Host["<i class='bi bi-search'></i> Server search<br/>and index"]
    Test["<i class='bi bi-patch-check'></i> test-search"] -->|"checks"| Host
    Measure["<i class='bi bi-terminal'></i> measure-search"] -->|"measures"| Host
```

*Which check covers which search layer.*

## 📋 Covered behaviours

Each row is a command or script you run by hand. <!-- ^[metadata-checks/devops-hand-only-groups] -->

| Check | What it proves | Last recorded run |
|---|---|---|
| `test-search`: index content and ranking | The search corpus, the ranking and repeatable index generation behave as asserted. <!-- ^[metadata-checks/code-group-search] --> | Passed, 26 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| `test-search`: access, requests and storage | Access is decided before an index is read, and the guarded search requests and index storage behave as asserted. <!-- ^[metadata-checks/code-group-search] --> | Passed, 26 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| [<code>search-worker<wbr>.test.mjs</code>](https://github.com/diginsight/smartdocs/blob/main/eng/search-client-checks/search-worker.test.mjs) | Exercises the browser's search worker: same ranking as the server's engine, paging past twenty results, and refusal of unverified index files. <!-- ^[smartdocs-web-client/code-check-sources] --> | No run recorded <!-- ^[smartdocs-web-client/code-check-sources] --> |
| [<code>search-dialog<wbr>.test.mjs</code>](https://github.com/diginsight/smartdocs/blob/main/eng/search-client-checks/search-dialog.test.mjs) | Exercises the search dialog script: keyboard and close before any search, and deep links that wait for their article. <!-- ^[smartdocs-web-client/code-check-sources] --> | No run recorded <!-- ^[smartdocs-web-client/code-check-sources] --> |
| [<code>browser-smoke<wbr>.py</code>](https://github.com/diginsight/smartdocs/blob/main/eng/search-client-checks/browser-smoke.py) | Drives the search dialog in Chromium against a locally built Debug host, without any deployment or account. | No run recorded in a validation record |
| `measure-search <articles>` | Reports build time, sizes, memory and query timings for 1 to 100,000 synthetic articles; it is a measurement, not a pass or fail check. <!-- ^[metadata-checks/code-group-search,metadata-checks/code-command-line] --> | No run recorded <!-- ^[metadata-checks/code-results-none] --> |

The `test` command also runs the search index and search host checks, together with the metadata checks. <!-- ^[metadata-checks/devops-test-composition] -->

## 🚫 What it does not prove

A passing `test-search` run leaves these open.

- **The search overlay works for a reader.** The command's checks are on the server side and the index; run `browser-smoke.py` to drive the overlay. <!-- ^[metadata-checks/code-group-search] -->
- **Browser-side search works.** A browser may search a downloaded index itself, or fall back to the server, and `test-search` doesn't cover the worker. <!-- ^[smartdocs-web-client/code-search-local,smartdocs-web-client/code-check-sources] -->
- **Search is fast enough at your size.** No validation record holds a capacity measurement. <!-- ^[metadata-checks/code-results-none] --> The search plan of 5 December 2026 reports a synthetic 100,000-article index built in 223 seconds, with 95th percentile (p95) engine queries under 4 ms. On 30 December, a local run over 100,000 generated articles answered most queries in about 15 ms; see [How it scales](../03.00-architecture/01-system-architecture.md#how-it-scales). <!-- ^[smartdocs-web/environment-scale-comparison] --> The plan's speed gate for browser search on a slowed client, run on a much smaller set, did not pass: 5.17 s cold and 710 ms warm, above 1.5 s and 75 ms.
- **Your site has search turned on.** It is on in the shipped settings; check your own site's and spaces' settings. <!-- ^[smartdocs-web/configuration-search-keys] -->

## ▶️ Where execution is defined

Run the host checks from the repository root. A normal build restores the locked packages; run `eng\Download-Dependencies.cmd` only if a version isn't on the public gallery yet. <!-- ^[metadata-checks/code-repository-root,smartdocs-web/devops-upstream-inventory,smartdocs-web/devops-upstream-selection] -->

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- test-search
```

To measure capacity, replace the last argument with an article count, for example `measure-search 1000`. <!-- ^[metadata-checks/code-command-line] -->

Run the browser scripts from the repository root too; build the web host in Debug before `browser-smoke.py`.

```powershell
node --test eng\search-client-checks\search-worker.test.mjs `
  eng\search-client-checks\search-dialog.test.mjs
python eng\search-client-checks\browser-smoke.py
```

## 📊 Dated result details

The 26 December record reports one failed search run during a metadata change. After the check was changed, `test-search` passed twice. <!-- ^[metadata-checks/code-results-suites] -->

| Date and run | Mode and environment | Result | Sequence or evidence gap |
|---|---|---|---|
| 26 December 2026, `test-search` <!-- ^[metadata-checks/code-results-suites] --> | Isolated build, local, revision not recorded | Passed twice after one failure and a check change. Current result: none later recorded <!-- ^[metadata-checks/code-results-suites] --> | [Record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261226.01-validation-sequence.md) |

## 🔗 Dependencies

The host checks share the checker's build; the browser scripts need their own tools.

| Depends on | Kind |
|---|---|
| .NET 10 build and the upstream packages <!-- ^[metadata-checks/devops-build-shape] --> | Required |
| Node.js 22 or later, Python and the restored native SQLite package | For the two `.mjs` scripts |
| Python Playwright and Chromium | For `browser-smoke.py` |

## 🚦 Where it gates

No workflow runs a search check, so a search regression doesn't stop a deployment or a publication. <!-- ^[metadata-checks/devops-hand-only-groups] -->

## 🔗 Related

- [Search](../03.00-architecture/07-search.md)
- [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md)
- [Performance, cache and regression checks](05-performance-cache-and-regression.md)
- [Case catalogue](06-case-catalogue.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.80-doc-validation-unit@2.1.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
