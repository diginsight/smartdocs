---
title: "Coverage by route and page"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, validation]
description: "Which cases, checks and dated results apply to each SmartDocs route and reader flow."
source_sets: [test-surface, entry-points]
---

# Coverage by route and page

Find the route or page you changed, then see which cases to run, which check reaches it and what was last recorded. Rows come from what the product exposes, so units without a case or a run stay visible. <!-- ^[smartdocs-web/code-route-components,smartdocs-web/code-route-content-status] -->

## 📚 Table of contents

- [🎯 What it proves](#what-it-proves)
- [📋 Covered behaviours](#covered-behaviours)
- [🗺️ Coverage per product unit](#coverage-per-product-unit)
- [🚫 What it does not prove](#what-it-does-not-prove)
- [▶️ Where execution is defined](#where-execution-is-defined)
- [📊 Dated result details](#dated-result-details)
- [🔗 Dependencies](#dependencies)
- [🚦 Where it gates](#where-it-gates)
- [🔗 Related](#related)

## 🎯 What it proves

The matrix keeps three things apart: a planned case, an automated check and an observed result. A check group named for a route or flow exercises that area; it isn't proof that every method and status is asserted. No application test ran for this documentation. <!-- ^[metadata-checks/code-results-suites] -->

- **Kind**: coverage view over integration checks and manual sequences <!-- ^[metadata-checks/code-command-line] -->
- **Component under test**: the SmartDocs web host, browser client and SmartDocs Desktop <!-- ^[smartdocs-web/code-01,smartdocs-web/code-route-components] -->
- **Defined in**: `eng/metadata-checks/`, `eng/search-client-checks/` and the dated validation records <!-- ^[metadata-checks/code-command-line,smartdocs-web-client/code-check-sources] -->

## 📋 Covered behaviours

The check groups in the matrix assert these behaviours. <!-- ^[metadata-checks/code-command-line] -->

| Behaviour | Asserted by |
|---|---|
| Navigation, article previews and live-update delivery | `test-navigation` <!-- ^[metadata-checks/code-group-navigation] --> |
| Access and role providers, and the sign-in entry scenarios | `test-authorization`, `test-login` <!-- ^[metadata-checks/code-group-authorization,metadata-checks/code-group-login] --> |
| Search ranking, access before index reads and guarded search requests | `test-search` <!-- ^[metadata-checks/code-group-search] --> |
| Revocation and missed updates across two Blob-backed hosts | `test-blob-recovery` <!-- ^[metadata-checks/code-group-blob-recovery] --> |

## 🗺️ Coverage per product unit

The first table lists routes. Case codes such as `RD-01` are defined in the [case catalogue](06-case-catalogue.md), and runs are in [Recorded results](08-recorded-results.md).

| Product unit (example) | Planned cases and sequences | Declared automation and limits | Observed result and sequence |
|---|---|---|---|
| Pages, `GET /{*path}` (`/guide/overview`) <!-- ^[smartdocs-web/code-route-components] --> | RD-04, RD-05, RD-06 | `test-login`, for sign-in entry <!-- ^[metadata-checks/code-group-login] --> | 401 and 403 on a local fixture ([26 December](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261226.01-validation-sequence.md)) |
| Raw content, `GET /_content/{**key}` (`/_content/guide/logo.png`) <!-- ^[smartdocs-web/code-route-content-status] --> | RD-01, RD-02, RD-03 | `test-blob-recovery`, across two Blob-backed hosts <!-- ^[metadata-checks/code-group-blob-recovery] --> | RD-01 and RD-02 passed in SmartDocs Desktop, [26 December 2026](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261226.01-validation-sequence.md); passed on a local host, 2 November 2026 <!-- ^[smartdocs-web/security-40] --> |
| Page data, `GET /_page/{**path}` (`/_page/guide/a`) <!-- ^[smartdocs-web/code-61] --> | NV-01 to NV-03 | `test-blob-recovery` requests the route; `test-navigation` checks preview logic only <!-- ^[metadata-checks/code-group-blob-recovery,metadata-checks/code-group-navigation] --> | Passed, 28 December 2026 ([record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md)) |
| Navigation reads, `GET /_nav/children`, `folder`, `total`, `index` (`/_nav/total`) <!-- ^[smartdocs-web/code-11,smartdocs-web/code-13,smartdocs-web/code-14,smartdocs-web/code-61] --> | No case yet | `test-navigation` <!-- ^[metadata-checks/code-group-navigation] --> | Anonymous answers unchanged by access filtering, 2 November 2026 <!-- ^[smartdocs-web/security-40] --> |
| Navigation version, `GET /_nav/version` <!-- ^[smartdocs-web/code-12] --> | No case yet | No check group names this route | No run recorded |
| Cache refresh, `POST /_nav/invalidate` (`?path=guide`) <!-- ^[smartdocs-web/code-15] --> | RD-07 to RD-09, PUB-04, PUB-05 | No check group names this route | Accepted on the second attempt, 30 December 2026 <!-- ^[smartdocs-web/devops-run-publish-20261230] --> |
| Live hub, `/_nav/hub` (a saved file) <!-- ^[smartdocs-web/code-route-hub] --> | NV-01 | `test-navigation`, for cold live-update delivery <!-- ^[metadata-checks/code-group-navigation] --> | Push to a permitted group, 2 November 2026 <!-- ^[smartdocs-web/security-30] --> |
| Search, `GET /_search/manifest`, `GET /_search/index/…`, `POST /_search/query` <!-- ^[smartdocs-web/code-search-route-manifest,smartdocs-web/code-search-route-index,smartdocs-web/code-search-route-query] --> | SR-01 to SR-06 | `test-search`, for guarded requests; not stated per route <!-- ^[metadata-checks/code-group-search] --> | Group passed, 26 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| Search description, `/_search/openapi/{documentName}.json` (Development only) <!-- ^[smartdocs-web/code-search-route-openapi] --> | No case yet | [`test-search`](https://github.com/diginsight/smartdocs/blob/main/eng/metadata-checks/SearchHostChecks.cs) requests it and checks that it lists the search routes <!-- ^[metadata-checks/code-group-search] --> | Group passed, 26 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| Sign in and out, `GET /_auth/signin`, `POST /_auth/signout` <!-- ^[smartdocs-web/code-54] --> | No case yet | `test-login`, for entry scenarios <!-- ^[metadata-checks/code-group-login] --> | Session end observed, 2 November 2026 <!-- ^[smartdocs-web/security-28] --> |
| Desktop entry, `GET /_desktop/open/{secret}`, `POST /_desktop/signin` <!-- ^[smartdocs-web/code-desktop-loopback-guard,smartdocs-web/code-desktop-sign-in] --> | No case yet | `test-login`, for the desktop menu states | Passed with a synthetic reader, 27 December 2026 ([record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261227.02-validation-sequence.md)) |
| Site shell, `GET /_site` <!-- ^[smartdocs-web/code-route-site] --> | No case yet | No check group names this route | Anonymous answer unchanged, 2 November 2026 <!-- ^[smartdocs-web/security-40] --> |
| Crawler rules, `GET /robots.txt` <!-- ^[smartdocs-web/code-route-robots] --> | No case yet | No check group names this route | Public caching observed, 2 November 2026 <!-- ^[smartdocs-web/security-40] --> |
| Brand mark, `GET /_branding/logo` <!-- ^[smartdocs-web/code-route-branding-logo] --> | No case yet | No check group names this route | Passed, 2 November 2026 <!-- ^[smartdocs-web/security-44] --> |
| Test-only routes, `/_test/article` and `/_nav/metrics` <!-- ^[smartdocs-web/code-17] --> | No case yet | No check group names these routes | No run recorded |

The test-only routes exist only when `Testing:ContentMutationEnabled` is true, so leave it off on every hosted site. <!-- ^[smartdocs-web/code-17] -->

The second table follows what a reader does, across several routes.

| Reader flow (example) | Planned cases and sequences | Declared automation and limits | Observed result and sequence |
|---|---|---|---|
| Read an article and follow a save (edit `guide/a.md`) | NV-01 to NV-03 | `test-navigation`; no browser is opened <!-- ^[metadata-checks/code-group-navigation] --> | Passed, 28 December 2026 ([record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md)) |
| Search from the dialog (type a word) | SR-03, SR-05 | `search-dialog.test.mjs`, `search-worker.test.mjs` and [`browser-smoke.py`](https://github.com/diginsight/smartdocs/blob/main/eng/search-client-checks/browser-smoke.py), run by hand <!-- ^[smartdocs-web-client/code-check-sources] --> | Passed, 8 December 2026 ([record](../90.00-issues/202612/20261205.01-search-support/_validation/20261208.01-validation-sequence.md)) |
| Sign in and see permitted spaces (a reader with one role) | RD-01, RD-04, RD-05 | `test-authorization`, `test-login` <!-- ^[metadata-checks/code-group-authorization,metadata-checks/code-group-login] --> | Passed on a local host, 2 November 2026 <!-- ^[smartdocs-web/security-34] --> |
| Sign out from a refused page (a 403 page) <!-- ^[smartdocs-web/code-route-status-page] --> | No case yet | [`test-login`](https://github.com/diginsight/smartdocs/blob/main/eng/metadata-checks/ProviderChecks.cs) checks that only a 403 page offers the sign-out form; it doesn't sign out <!-- ^[metadata-checks/code-group-login] --> | Recorded FAIL, 2 December 2026: the host for the browser steps didn't start ([record](../90.00-issues/202612/20261202.02-denied-access-signout/_validation/20261202.01-validation-sequence.md)) |
| Open a folder in SmartDocs Desktop (a `.spaces` file) | No case yet | `test-metadata`, for desktop collections <!-- ^[metadata-checks/code-group-metadata] --> | Icons passed, 29 December 2026 ([record](../90.00-issues/202612/20261229.01-desktop-fixes/_validation/20261229.01-validation-sequence.md)) |
| See a diagram (a Mermaid block) <!-- ^[smartdocs-web/code-render-mermaid] --> | No case yet | The browser draws it; no check group does <!-- ^[smartdocs-web/code-render-mermaid] --> | No run recorded |
| Install and remove SmartDocs Desktop (the setup file) | No case yet | Install and uninstall checks in workflow `04` <!-- ^[desktop-installer/devops-gates-install] --> | Passed, 28 December 2026, run `52389910660`, on an earlier workflow definition <!-- ^[desktop-installer/devops-run-release-latest,desktop-installer/devops-definition-unrun] --> |

## 🚫 What it does not prove

- **That a row is adequately tested.** A named group or a passed sequence covers what it asserted or observed, and no more. <!-- ^[metadata-checks/code-results-suites] -->
- **That the current code passes.** Each date belongs to the code of that day. <!-- ^[metadata-checks/code-results-suites] -->
- **That a deployed site behaves the same.** The browser results listed here come from local hosts and SmartDocs Desktop. <!-- ^[smartdocs-web/security-34,smartdocs-web/devops-measure-browser] -->
- **That later behaviour matches older observations.** Page status handling changed after the 2 November run. <!-- ^[smartdocs-web/security-37] -->

## ▶️ Where execution is defined

Commands for the check groups are on the pages for [rendering and navigation](03-rendering-navigation-and-links.md), [search](04-search-and-indexing.md) and [cache and regression](05-performance-cache-and-regression.md). Workflow steps are described under [DevOps](../10.00-devops/index.md).

## 📊 Dated result details

The latest browser sequence and the latest `test-navigation` run are shown here; [Recorded results](08-recorded-results.md) holds the rest, including the 30 December results.

| Date and run | Mode and environment | Result | Sequence or evidence gap |
|---|---|---|---|
| 29 December 2026, desktop icon sequence | Published Release build, local, revision not recorded | PASS. Current result: none later recorded | [Record](../90.00-issues/202612/20261229.01-desktop-fixes/_validation/20261229.01-validation-sequence.md) |
| 28 December 2026, `test-navigation` <!-- ^[metadata-checks/code-results-suites] --> | Debug build, local, working tree based on `952bc8e` | Passed. Current result: none later recorded <!-- ^[metadata-checks/code-results-suites] --> | [Record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md) |

## 🔗 Dependencies

What a row needs depends on how you check it.

| Depends on | Kind |
|---|---|
| .NET 10 build and the upstream packages, for check groups <!-- ^[metadata-checks/devops-build-shape] --> | Required |
| A local host, fixture content and test accounts, for sequences | Required |

## 🚦 Where it gates

No check group in this matrix gates a workflow. Run the ones for your change by hand before you push. <!-- ^[metadata-checks/devops-hand-only-groups,metadata-checks/devops-no-pr-gate] -->

## 🔗 Related

- [Case catalogue](06-case-catalogue.md)
- [Recorded results](08-recorded-results.md)
- [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.80-doc-validation-unit@2.1.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
