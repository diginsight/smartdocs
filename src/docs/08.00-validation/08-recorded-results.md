---
title: "Recorded results"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, validation]
description: "The dated validation results that exist for SmartDocs, what each one covered and how far it reaches."
source_sets: [test-surface, pipeline-definition, release-gates]
---

# Recorded results

This page tells you what has been run, on which date and with what outcome. No application test was run for this documentation, but the metadata checker was, on 30 December (MD-01 and MD-02). <!-- ^[metadata-checks/code-command-validate] --> The other results come from earlier records or workflow runs. <!-- ^[metadata-checks/code-results-suites,smartdocs-web/devops-run-deploy-20261229] -->

## 📚 Table of contents

- [🎯 Run context](#run-context)
- [📋 Results by case](#results-by-case)
- [🧪 Check group results](#check-group-results)
- [🚀 Workflow run results](#workflow-run-results)
- [🖥️ Manual sequence results](#manual-sequence-results)
- [📝 Run summary](#run-summary)
- [🔗 Related](#related)

## 🎯 Run context

These runs give an outcome to at least one [catalogue case](06-case-catalogue.md). They differ in mode and code, so read each on its own.

| Evidence date | Run | Mode | Environment/profile | Tested revision | Current result |
|---|---|---|---|---|---|
| 30 December 2026 | Metadata checker on sample content <!-- ^[metadata-checks/code-command-validate] --> | By hand | Local copy | Not recorded | [Content publish checks](02-content-publish-checks.md) |
| 30 December 2026 | Publication `52722291389` <!-- ^[smartdocs-web/devops-run-publish-20261230] --> | Push | Documentation site | `935f970` <!-- ^[smartdocs-web/devops-run-publish-20261230] --> | [Runs](https://github.com/diginsight/smartdocs/actions/workflows/03.PublishDocsContent.yml) |
| 29 December 2026 | Deployment `52622360905` <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> | Manual start | Learning Hub | `0d73f75` <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> | [Runs](https://github.com/diginsight/smartdocs/actions/workflows/01.DeployLearnHub.yml) |
| 29 December 2026 | Deployment `52599105649` <!-- ^[smartdocs-web/devops-run-verification-blocked-20261229] --> | Push | Learning Hub | `0d73f75` <!-- ^[smartdocs-web/devops-run-verification-blocked-20261229] --> | [Runs](https://github.com/diginsight/smartdocs/actions/workflows/01.DeployLearnHub.yml) |
| 28 December 2026 | [Article navigation and live saves](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md) | Debug build, visible browser | Local host and SmartDocs Desktop | Working tree based on `952bc8e` <!-- ^[metadata-checks/code-results-suites] --> | None later recorded |
| 26 December 2026 | [Desktop reader access](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261226.01-validation-sequence.md) | Debug build, synthetic reader | SmartDocs Desktop and login fixture | Not recorded | None later recorded |

## 📋 Results by case

The table lists the cases that a run above gave an outcome to. A deployment job builds the tip of `main` when it executes, so its commit identifies the run rather than the built code. <!-- ^[smartdocs-web/devops-checkout-builds-main-tip] -->

| Case | Lifecycle | Result | Expected | Observed | Sequence or evidence gap |
|---|---|---|---|---|---|
| MD-01 | Active | Pass | `PASS:` line | `PASS:` line on a sample copy, 30 December <!-- ^[metadata-checks/code-command-validate] --> | [Command and output](02-content-publish-checks.md#covered-behaviours) |
| MD-02 | Active | Pass | Unknown key, exit 1 | Error naming `require`, exit 1, on a small sample, 30 December <!-- ^[metadata-checks/code-command-validate] --> | [Command and output](02-content-publish-checks.md#covered-behaviours) |
| PUB-04 | Active | Pass | Refresh accepted | Accepted on the second attempt, 30 December <!-- ^[smartdocs-web/devops-run-publish-20261230] --> | Step log only |
| DEP-01 | Active | Pass | HTTP 200 | HTTP (Hypertext Transfer Protocol) 200 on the first attempt, 29 December <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> | Step log only |
| DEP-03 | Active | Pass | Stop before the site changes | Verification failed; configuration, deployment and smoke check skipped, 29 December <!-- ^[smartdocs-web/devops-run-verification-blocked-20261229] --> | Step log only |
| RD-01 | Active | Pass | 200 | 200 for a permitted reader in SmartDocs Desktop, 26 December | [Record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261226.01-validation-sequence.md) |
| RD-02 | Active | Pass | 404 | 404 for an anonymous reader in SmartDocs Desktop, 26 December | [Record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261226.01-validation-sequence.md) |
| RD-04 | Active | Pass | 401 | 401 on the hosted-mode login fixture, 26 December | [Record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261226.01-validation-sequence.md) |
| RD-05 | Active | Pass | 403 | 403 on the same fixture, 26 December | [Record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261226.01-validation-sequence.md) |
| NV-01 | Active | Pass | Update in place | Saved file updated the reader and kept the passage, 28 December <!-- ^[metadata-checks/code-results-suites] --> | [Record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md) |
| NV-02 | Active | Pass | Newer save wins | Only the newer text showed, 28 December <!-- ^[metadata-checks/code-results-suites] --> | [Record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md) |
| NV-03 | Active | Pass | Article kept, retry | Article kept; one retry cleared the warning, 28 December <!-- ^[metadata-checks/code-results-suites] --> | [Record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md) |

The other 19 cases count as **Not run**: no result is matched to them here.

## 🧪 Check group results

These are the latest dated outcomes of the commands run by hand or in publication. A group passing says nothing about a case it wasn't matched to.

| Command (example of what it covers) | Latest recorded outcome | Date and record |
|---|---|---|
| `test-navigation` (refresh races) | Passed, 60 assertions <!-- ^[metadata-checks/code-results-suites] --> | 28 December 2026, [record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md) |
| `test-authorization` (invalid role provider refused) | Passed, 359 assertions <!-- ^[metadata-checks/code-results-suites] --> | 28 December 2026, [record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md) |
| `test-login` (protected entry page) | Passed, 109 assertions <!-- ^[metadata-checks/code-results-suites] --> | 27 December 2026, [record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261227.02-validation-sequence.md) |
| `test` (metadata rejection cases) | Passed, 454 assertions on 24 December; on 27 December the first run failed one search rate-limit assertion and an isolated rerun passed 512. <!-- ^[metadata-checks/code-results-suites] --> | [24 December](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261224.01-validation-sequence.md) and [27 December 2026](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261227.01-validation-sequence.md) |
| `test-metadata`, `test-prerender` (stored renderings) | Passed <!-- ^[metadata-checks/code-results-suites] --> | 26 December 2026, [record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261226.01-validation-sequence.md) |
| `test-search` (ranking) | Passed twice after one failure and a check change <!-- ^[metadata-checks/code-results-suites] --> | 26 December 2026, [record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261226.01-validation-sequence.md) |
| `validate-tree` (metadata files) | Passed <!-- ^[metadata-checks/code-results-suites,metadata-checks/code-command-validate] --> | 24 December 2026, [record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261224.01-validation-sequence.md); 30 December, [sample copy](02-content-publish-checks.md#covered-behaviours) |
| `test-blob-recovery --serve` (missed update messages) | Passed, 24 assertions, on a storage emulator <!-- ^[metadata-checks/code-results-storage] --> | 30 November 2026, [record](../90.00-issues/202611/20261126.02-performance-analysis/_validation/20261130.04-validation-sequence.md) |
| `Test-Publication.ps1` (publication markers) | Passed, 8 assertions <!-- ^[metadata-checks/code-results-storage] --> | 30 November 2026, [record](../90.00-issues/202611/20261126.02-performance-analysis/_validation/20261130.04-validation-sequence.md) |

No run is recorded for `test-document-telemetry`, `measure-document-telemetry`, `test-blob-recovery --releases`, `measure-search`, `validate-file` or `describe-space` run by hand. <!-- ^[metadata-checks/code-results-none] -->

## 🚀 Workflow run results

Workflow runs also record failures, which matter as much as passes.

| Run (workflow) | Date | Outcome |
|---|---|---|
| `52722291389` (publish content) | 30 December 2026 | Succeeded <!-- ^[smartdocs-web/devops-run-publish-20261230] --> |
| `52622360905` (deploy Learning Hub) | 29 December 2026 | Succeeded <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> |
| `52599105581` (deploy documentation site) | 29 December 2026 | Succeeded <!-- ^[smartdocs-web/devops-run-verification-blocked-20261229] --> |
| `52599105649` (deploy Learning Hub) | 29 December 2026 | Failed at publication verification <!-- ^[smartdocs-web/devops-run-verification-blocked-20261229] --> |
| `52553432083` (publish content) | 29 December 2026 | Failed downloading packages <!-- ^[smartdocs-web/devops-run-publish-failures] --> |
| `52389910660` (desktop release `0.9.1`) | 28 December 2026 | Succeeded, including installer checks <!-- ^[desktop-installer/devops-run-release-latest] --> |

The desktop workflow has changed since that run, and no run of its current definition is listed. <!-- ^[desktop-installer/devops-definition-unrun] --> More runs are on [Content publish checks](02-content-publish-checks.md) and [Deployment smoke check](01-deployment-smoke-check.md).

## 🖥️ Manual sequence results

People ran these sequences and wrote down what they saw, using local hosts, fixtures or SmartDocs Desktop. The list selects records by behaviour; it isn't every record in the repository.

| Behaviour (record) | Date | Outcome |
|---|---|---|
| [SmartDocs Desktop icons](../90.00-issues/202612/20261229.01-desktop-fixes/_validation/20261229.01-validation-sequence.md) | 29 December 2026 | PASS |
| [Article navigation and live saves](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md) | 28 December 2026 | PASS |
| [Desktop sign-in and role-based access](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261227.01-validation-sequence.md), synthetic reader | 27 December 2026 | PASS |
| [Linked HTML images in a mounted space](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261225.01-validation-sequence.md) | 25 December 2026 | PASS |
| [Space settings from `metadata.yml`](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261224.01-validation-sequence.md) | 24 December 2026 | PASS |
| [Forward-compatible `metadata.yml`](../90.00-issues/202612/20261222.04-client-ignore-authmetadata/_validation/20261222.01-validation-sequence.md) | 22 December 2026 | PASS |
| [Instant article previews](../90.00-issues/202612/20261205.01-search-support/_validation/20261216.01-validation-sequence.md) | 16 December 2026 | PASS |
| [Search paging](../90.00-issues/202612/20261205.01-search-support/_validation/20261208.01-validation-sequence.md) | 8 December 2026 | PASS |
| [Search, navigation and new pages](../90.00-issues/202612/20261205.01-search-support/_validation/20261206.01-validation-sequence.md) | 6 December 2026 | PASS |
| [Sign-out from a refused page](../90.00-issues/202612/20261202.02-denied-access-signout/_validation/20261202.01-validation-sequence.md): browser steps not run | 2 December 2026 | FAIL |
| [Sidebar repository identity](../90.00-issues/202612/20261202.03-sidebar-mount-identity/_validation/20261202.01-validation-sequence.md): browser steps not run | 2 December 2026 | FAIL |
| [First sign-in experience](../90.00-issues/202611/20261130.01-loginform/_validation/20261130.01-validation-sequence.md) | 30 November 2026 | PASS |
| [Server flow logging](../90.00-issues/202611/20261126.01-server-flow-logging/_validation/20261126.01-validation-sequence.md): browser steps not run | 26 November 2026 | FAIL |
| [Delegated role-provider tokens](../90.00-issues/202611/20261119.01-authorized-access/_validation/20261120.01-validation-sequence.md) | 20 November 2026 | FAIL |
| [The follow-up run for current-user roles](../90.00-issues/202611/20261119.01-authorized-access/_validation/20261120.02-validation-sequence.md) | 20 November 2026 | PASS |
| [End-to-end reader access](../90.00-issues/202610/20261027.01-smartdocs-authentication/_validation/20261102.04-validation-sequence.md), which supersedes a 28 October FAIL <!-- ^[smartdocs-web/security-34] --> | 2 November 2026 | PASS <!-- ^[smartdocs-web/security-34] --> |

## 📝 Run summary

Recorded results cover metadata checks, access providers, navigation, search, publication, deployment and several reader flows. Read them with these limits:

- **Old code.** A result belongs to the code of its date, and several records don't name a commit. <!-- ^[metadata-checks/code-results-suites] -->
- **Local scope.** The browser sequences listed here aren't observations of a production deployment. <!-- ^[smartdocs-web/security-34,smartdocs-web/devops-measure-browser] -->
- **Synthetic readers.** The 26 and 27 December desktop sign-ins didn't use a live directory account.
- **Performance figures** are on [Performance, cache and regression checks](05-performance-cache-and-regression.md).

## 🔗 Related

- [Case catalogue](06-case-catalogue.md)
- [Coverage by route and page](07-coverage.md)
- [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.83-doc-validation-run@1.0.0"
  evidence:
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
