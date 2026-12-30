---
title: "Validation"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, validation]
description: "What checks SmartDocs, when each check runs and which have a recorded result, as of 30 December 2026."
source_sets:
  - test-surface
  - pipeline-definition
  - release-gates
  - authn-authz-surface
  - domain-model
  - composition-root
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.81-doc-validation-summary@2.0.0"
  evidence:
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/configuration.md", observed: "2026-08-18"}
    - {dossier: "_evidence/desktop-installer/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/pe-artifacts/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Validation

Use this chapter to see what is checked before and after a change reaches readers, what you still have to run yourself and what was last recorded. "A check exists" and "a check passed on a date" are kept apart throughout. <!-- ^[metadata-checks/devops-hand-only-groups,metadata-checks/code-results-suites] -->

## 📚 Table of contents

- [🎯 Snapshot context](#snapshot-context)
- [🔄 How checking works](#how-checking-works)
- [🧪 Test projects and categories](#test-projects-and-categories)
- [📋 Checks and last recorded runs](#checks-and-last-recorded-runs)
- [🧭 Validation structure](#validation-structure)
- [📊 Outcomes by category](#outcomes-by-category)
- [🔎 Coverage gaps](#coverage-gaps)
- [🗺️ Pages in this section](#pages-in-this-section)
- [🔗 Related](#related)

## 🎯 Snapshot context

Evidence date: 30 December 2026 · Run: no single run, results come from separate dated runs · Mode: mixed · Environment: local hosts and GitHub workflows · Tested revision: differs by run, and several records name none. <!-- ^[metadata-checks/code-results-suites] -->

Current results: [Recorded results](08-recorded-results.md). No application test was run for this documentation. <!-- ^[metadata-checks/code-results-suites] -->

## 🔄 How checking works

Some checks run by themselves: publication validates content before it writes, deployment verifies publication and then asks the site to answer, and the desktop workflow installs and removes its own setup file. Everything else you run by hand. No workflow runs on pull requests, so run the checks for your change before you push. <!-- ^[smartdocs-web/devops-publish-gate-order,smartdocs-web/devops-deploy-gate-order,desktop-installer/devops-gates-install,metadata-checks/devops-no-pr-gate] -->

```mermaid
flowchart TB
    Change["<i class='bi bi-person'></i> Your change"] -->|"first"| Hand["<i class='bi bi-terminal'></i> Checks by hand"]
    Hand -->|"content"| Publish["<i class='bi bi-patch-check'></i> Publication<br/>checks"]
    Hand -->|"code"| Deploy["<i class='bi bi-hammer'></i> Build and<br/>deploy gates"]
    Hand -->|"desktop tag"| Install["<i class='bi bi-box-seam'></i> Installer<br/>checks"]
    Publish -->|"after upload"| Refresh["<i class='bi bi-broadcast'></i> Cache<br/>refresh"]
    Deploy -->|"after deploy"| Smoke["<i class='bi bi-patch-check'></i> Smoke check"]
```

*Which check runs at which point.*

A failed cache refresh now fails the publication run, although the content stays published. A failed smoke check fails the deployment run, although the new build is already live. Check the site after either one. <!-- ^[smartdocs-web/devops-26,smartdocs-web/devops-19] -->

The approach follows these rules:

- **Risks.** The catalogue covers invalid metadata, failed publication and deployment, access to content, search and live refresh. <!-- ^[metadata-checks/code-command-validate,smartdocs-web/devops-26,smartdocs-web/code-route-page-guard] -->
- **Levels and paths.** Command checks, workflow gates and manual browser sequences, each with happy and unhappy cases where they apply. <!-- ^[metadata-checks/code-command-line,smartdocs-web/devops-publish-gate-order,metadata-checks/code-results-suites] -->
- **Expected values.** They come from what the code and workflows declare, which shows implemented behaviour and isn't independent proof that it is correct. <!-- ^[smartdocs-web/code-route-content-status] -->
- **Safety.** `test-blob-recovery` writes only to a local storage emulator. `Smartdocs.Deployed.Experiment.ps1` changes a deployed site, so get authorization first. Leave `Testing:ContentMutationEnabled` off on hosted sites. <!-- ^[metadata-checks/code-group-blob-recovery,smartdocs-web/devops-measure-deployed,smartdocs-web/code-17] -->

## 🧪 Test projects and categories

The checks are a console project, script files, workflow steps and written manual sequences, not a unit-test suite that a workflow runs. <!-- ^[metadata-checks/devops-build-shape,smartdocs-web/devops-no-test-gate] -->

| Where (example) | Category | How it runs |
|---|---|---|
| `eng/metadata-checks/` (`test-navigation`) | Integration checks, a console project | By hand; two commands also run in publication <!-- ^[metadata-checks/devops-hand-only-groups,metadata-checks/devops-ci-validate-tree,metadata-checks/devops-ci-describe-space] --> |
| `eng/search-client-checks/` (`search-worker.test.mjs`) | Browser script checks | By hand <!-- ^[smartdocs-web-client/code-check-sources] --> |
| `eng/sync/`, `devops/scripts/tests/` (`*.Tests.ps1`) | Script tests | By hand <!-- ^[smartdocs-web/devops-no-test-gate,smartdocs-web/devops-deploy-script-test] --> |
| `scripts/docs/`, `scripts/pe/fixtures/` (`test_*.py`) | Documentation and tooling tests | By hand <!-- ^[pe-artifacts/code-tooling-tests,smartdocs-web/devops-no-test-gate] --> |
| Workflow steps (smoke check) | Publication and deployment gates | On push or manual start <!-- ^[smartdocs-web/devops-20,smartdocs-web/devops-27] --> |
| Desktop workflow (silent install) | Installer checks | On a desktop tag or manual start <!-- ^[smartdocs-web/devops-desktop-triggers,desktop-installer/devops-gates-install] --> |
| Validation records (live saves) | Manual browser sequences | By a person, recorded with a date <!-- ^[metadata-checks/code-results-suites] --> |

Every project under `src` compiles against the same build settings, which treat nullable warnings as errors, so the build itself stops that kind of mistake. <!-- ^[smartdocs-web-client/configuration-05] -->

## 📋 Checks and last recorded runs

The first table lists the checks that run inside workflows.

| Check | What it proves | Last recorded run |
|---|---|---|
| Destination and staged content | The publication target is complete and there is Markdown to publish. <!-- ^[smartdocs-web/devops-22,smartdocs-web/devops-23] --> | 30 December 2026, run `52722291389` <!-- ^[smartdocs-web/devops-run-publish-20261230] --> |
| Metadata validation (`validate-tree`) | The staged `metadata.yml` files are valid; article front matter isn't read. <!-- ^[metadata-checks/devops-ci-validate-tree,metadata-checks/code-command-validate] --> | 30 December 2026 <!-- ^[metadata-checks/devops-observed-ci-validation] --> |
| Cache refresh | The site answers with a new version, or the run fails. <!-- ^[smartdocs-web/devops-26] --> | 30 December 2026, second attempt <!-- ^[smartdocs-web/devops-run-publish-20261230] --> |
| Publication verification before deployment | Each Blob-served space has a valid publication marker; on `main` as of 30 December 2026 a missing one is written when the stored content validates. <!-- ^[smartdocs-web/devops-publication-verification-gate] --> | 29 December 2026, run `52622360905` <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> |
| Smoke check | The site root answers Hypertext Transfer Protocol (HTTP) 200. <!-- ^[smartdocs-web/devops-19] --> | 29 December 2026, run `52622360905` <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> |
| Installer checks | The desktop setup installs, registers and uninstalls as expected. <!-- ^[desktop-installer/devops-gates-install] --> | 28 December 2026, run `52389910660`, on an earlier workflow definition <!-- ^[desktop-installer/devops-run-release-latest,desktop-installer/devops-definition-unrun] --> |

The second table lists the checks you run by hand, where a date is a recorded pass for the code of that day.

| Check | What it proves | Last recorded run |
|---|---|---|
| `test` | The metadata, access, search and prerender checks and the navigation regression checks hold together. <!-- ^[metadata-checks/code-group-test] --> | Passed, 27 December 2026: 512 assertions on an isolated rerun, after one search rate-limit assertion failed in the first run ([record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261227.01-validation-sequence.md)) |
| `test-navigation` | Navigation and article previews behave as asserted. <!-- ^[metadata-checks/code-group-navigation] --> | 28 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| `test-authorization` | Access and role providers behave as asserted. <!-- ^[metadata-checks/code-group-authorization] --> | 28 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| `test-login` | Sign-in entry scenarios behave as asserted. <!-- ^[metadata-checks/code-group-login] --> | 27 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| `test-metadata` | Metadata parsing and space composition behave as asserted. <!-- ^[metadata-checks/code-group-metadata] --> | 26 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| `test-prerender` | Stored renderings are written and read as asserted. <!-- ^[metadata-checks/code-group-prerender] --> | 26 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| `test-search` | Search indexing, access and requests behave as asserted. <!-- ^[metadata-checks/code-group-search] --> | 26 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| `test-blob-recovery` | Two hosts recover from missed updates on a storage emulator. <!-- ^[metadata-checks/code-group-blob-recovery] --> | 30 November 2026 <!-- ^[metadata-checks/code-results-storage] --> |
| `test-blob-recovery --releases <packet.json>` | Staged and revoked releases behave as asserted. <!-- ^[metadata-checks/code-group-blob-recovery] --> | No run recorded <!-- ^[metadata-checks/code-results-none] --> |
| `test-document-telemetry` | Document telemetry records cache outcomes and failures. <!-- ^[metadata-checks/code-group-telemetry] --> | No run recorded <!-- ^[metadata-checks/code-results-none] --> |
| `validate-tree <content-folder>` | The metadata files under a folder are valid. <!-- ^[metadata-checks/code-command-validate] --> | 30 December 2026, [sample copy](02-content-publish-checks.md#covered-behaviours); 24 December, [record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261224.01-validation-sequence.md) |
| `validate-file <metadata.yml>` | One metadata file is valid. <!-- ^[metadata-checks/code-command-validate] --> | No run recorded <!-- ^[metadata-checks/code-results-none] --> |
| `Test-Publication.ps1` | Publication markers handle failed writes, against a stand-in cloud tool. <!-- ^[metadata-checks/code-publication-script] --> | 30 November 2026 <!-- ^[metadata-checks/code-results-storage] --> |
| `search-worker.test.mjs`, `search-dialog.test.mjs`, [`browser-smoke.py`](https://github.com/diginsight/smartdocs/blob/main/eng/search-client-checks/browser-smoke.py) | The browser side of search is exercised. <!-- ^[smartdocs-web-client/code-check-sources] --> | No run recorded in a validation record <!-- ^[smartdocs-web-client/code-check-sources] --> |
| `00.00-deploy-smartdocs.Tests.ps1` | The deployment script packs, sends and checks as asserted, with a simulated build and App Service. <!-- ^[smartdocs-web/devops-deploy-script-test] --> | Passed, 30 December 2026 <!-- ^[smartdocs-web/devops-deploy-script-test] --> |
| `Sync-Downstream.Tests.ps1` | Tests the script that synchronizes a downstream copy. <!-- ^[smartdocs-web/devops-no-test-gate] --> | No run recorded |
| `test_*.py` under `scripts/` | Tests the documentation and guidance tooling. <!-- ^[pe-artifacts/code-tooling-tests] --> | No run recorded |
| Browser sequences (live saves) | What a person saw in a visible browser or SmartDocs Desktop. <!-- ^[metadata-checks/code-results-suites] --> | 29 December 2026, [desktop icons](../90.00-issues/202612/20261229.01-desktop-fixes/_validation/20261229.01-validation-sequence.md) |

## 🧭 Validation structure

The chapter has six parts.

| Part | Definition or linked detail | Evidence or unresolved input |
|---|---|---|
| Strategy | [How checking works](#how-checking-works); commands and triggers are under [DevOps](../10.00-devops/index.md) | Expected values come from code and workflows <!-- ^[smartdocs-web/code-route-content-status] --> |
| Test surfaces | [Rendering and navigation](03-rendering-navigation-and-links.md), [search](04-search-and-indexing.md), [cache and performance](05-performance-cache-and-regression.md), [publication](02-content-publish-checks.md), [deployment](01-deployment-smoke-check.md) | Automation as listed above <!-- ^[metadata-checks/code-command-line] --> |
| Catalogue | [31 cases with planned sequences](06-case-catalogue.md) | Specifications, not executed as a set <!-- ^[metadata-checks/code-results-suites] --> |
| Coverage per unit | [Coverage by route and page](07-coverage.md) | Some routes and flows have no case or no recorded run |
| Progress | [Recorded results](08-recorded-results.md) | Separate dated runs <!-- ^[metadata-checks/code-results-suites] --> |
| Bindings | Run the checker from the repository root with the upstream packages; recovery checks need a storage emulator | Build and fixture needs <!-- ^[metadata-checks/code-repository-root,metadata-checks/devops-hand-run-needs] --> |

## 📊 Outcomes by category

Each case counts once, with the latest outcome matched to it in [Recorded results](08-recorded-results.md). The outcomes come from different dates, modes and code versions, so the totals aren't one run's score. <!-- ^[metadata-checks/code-results-suites] -->

| Category | Cases | Happy / unhappy | Pass | Fail | Differs | Not run |
|---|---:|---:|---:|---:|---:|---:|
| [Metadata](06-case-catalogue.md#metadata-checker) | 5 | 1 / 4 | 2 | 0 | 0 | 3 |
| [Publication](06-case-catalogue.md#publication-and-deployment) | 5 | 1 / 4 | 1 | 0 | 0 | 4 |
| [Deployment](06-case-catalogue.md#publication-and-deployment) | 3 | 1 / 2 | 2 | 0 | 0 | 1 |
| [Reading and access](06-case-catalogue.md#reading-and-access) | 9 | 3 / 6 | 4 | 0 | 0 | 5 |
| [Search](06-case-catalogue.md#search) | 6 | 2 / 4 | 0 | 0 | 0 | 6 |
| [Live refresh](06-case-catalogue.md#live-refresh) | 3 | 2 / 1 | 3 | 0 | 0 | 0 |

**Cases** counts active cases, and all 31 of them are the denominator. No case is blocked. Disabled: 0. Dismissed: 0.

## 🔎 Coverage gaps

Plan a manual check when your change touches one of these.

- **Nothing runs before a merge.** Run the matching commands yourself before you push. <!-- ^[metadata-checks/devops-no-pr-gate] -->
- **Article links and front matter.** Publication validates metadata files only, so open changed pages and select their links. <!-- ^[smartdocs-content/devops-metadata-gate] -->
- **Diagrams.** The browser draws them, so look at changed pages. <!-- ^[smartdocs-web/code-render-mermaid] -->
- **Role assignments.** Roles are fixed at sign-in, so sign in again after a change; an existing session doesn't prove the new assignment. <!-- ^[smartdocs-web/code-106,smartdocs-web/code-107] -->
- **Search cases.** `test-search` passed as a group, and none of the six search cases has its own recorded outcome. <!-- ^[metadata-checks/code-results-suites] -->
- **Deployed behaviour.** The recorded browser sequences are local, so verify reader access on your own deployment with test accounts. <!-- ^[smartdocs-web/devops-measure-browser] -->

## 🗺️ Pages in this section

Start with the unit page for your change, or with the catalogue to plan a full pass.

| Page | Covers |
|---|---|
| [Deployment smoke check](01-deployment-smoke-check.md) | Deployment gates and the request to the deployed site |
| [Content publish checks](02-content-publish-checks.md) | Checks applied as content reaches storage |
| [Rendering, navigation and link checks](03-rendering-navigation-and-links.md) | Commands for rendering, navigation and metadata |
| [Search and indexing checks](04-search-and-indexing.md) | Which check covers each search layer |
| [Performance, cache and regression checks](05-performance-cache-and-regression.md) | Cache checks and measurement tools |
| [Case catalogue](06-case-catalogue.md) | Cases, expected outcomes and planned sequences |
| [Coverage by route and page](07-coverage.md) | What applies to each route and reader flow |
| [Recorded results](08-recorded-results.md) | Dated outcomes and their limits |

## 🔗 Related

- [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md)
- [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md)
- [Security posture](../09.00-security/01-security-posture.md)
