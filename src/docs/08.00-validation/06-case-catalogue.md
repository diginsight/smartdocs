---
title: "Case catalogue"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, validation]
description: "The happy and unhappy cases SmartDocs can be validated against, each with its expected outcome and planned sequence."
source_sets: [test-surface, entry-points, release-gates]
---

# Case catalogue

Use this catalogue to choose what to try after a change and to know what a correct answer looks like. Each case has an example input, an expected outcome and a planned sequence. <!-- ^[metadata-checks/code-command-line,smartdocs-web/code-route-content-status] -->

## 📚 Table of contents

- [🎯 Catalogue overview](#catalogue-overview)
- [📋 Cases by surface](#cases-by-surface)
- [🧭 Planned validation sequences](#planned-validation-sequences)
- [🔗 Related](#related)

## 🎯 Catalogue overview

The cases are specifications taken from what the repository's code, workflows and validation records establish. A listed case isn't a passed case. A check named in **Description** covers that area; it isn't a claim that the check asserts that exact input. Outcomes recorded for individual cases are in [Recorded results](08-recorded-results.md). <!-- ^[metadata-checks/code-results-suites] -->

The catalogue holds 31 active cases: 10 happy and 21 unhappy. None is disabled or dismissed.

## 📋 Cases by surface

Each surface states its logic coverage. *Partial* refers to specification coverage: the cases sample the behaviour and don't exhaust it.

### Metadata checker

Logic Coverage: 🟨 Partial (specification)

| Case | Type and category | Input | Expected | Description |
|---|---|---|---|---|
| MD-01 ✅ Active | Happy, Metadata | `validate-tree <content-folder>` on valid metadata | A `PASS:` line and exit code 0. <!-- ^[metadata-checks/code-command-validate,metadata-checks/code-exit-codes] --> | Accepts a valid tree ([checks](02-content-publish-checks.md)) |
| MD-02 ✅ Active | Unhappy, Metadata | `access.requires` misspelled as `require` | `Unknown key 'require' in 'access'.` and exit code 1. <!-- ^[metadata-checks/code-command-validate] --> | Rejects an unknown access key ([checks](02-content-publish-checks.md)) |
| MD-03 ✅ Active | Unhappy, Metadata | An unknown command, such as `validate-all` | A usage line and exit code 2. <!-- ^[metadata-checks/code-command-line,metadata-checks/code-exit-codes] --> | Refuses unknown arguments ([tool](03-rendering-navigation-and-links.md)) |
| MD-04 ✅ Active | Unhappy, Metadata | `describe-space` over two root files, one invalid | One JSON line per file and exit code 1. <!-- ^[metadata-checks/code-command-describe-space] --> | Reports the invalid space ([publication](02-content-publish-checks.md)) |
| MD-05 ✅ Active | Unhappy, Metadata | `validate-tree <content-folder> --require-access` with no root access policy | Validation fails with exit code 1. <!-- ^[metadata-checks/code-command-validate,metadata-checks/code-exit-codes] --> | Demands a root policy ([tool](03-rendering-navigation-and-links.md)) |

### Publication and deployment

Logic Coverage: 🟨 Partial (specification)

| Case | Type and category | Input | Expected | Description |
|---|---|---|---|---|
| PUB-01 ✅ Active | Unhappy, Publication. Stage: Staging. Profile: Publication | A source folder with no `.md` or `.qmd` file | The run fails before any storage write. <!-- ^[smartdocs-web/devops-23,smartdocs-web/devops-publish-gate-order] --> | Refuses an empty publication ([checks](02-content-publish-checks.md)) |
| PUB-02 ✅ Active | Unhappy, Publication. Stage: Destination. Profile: Publication | A `space-id` that matches no configured space | The run fails before any storage write. <!-- ^[smartdocs-web/devops-22,smartdocs-web/devops-publish-gate-order] --> | Requires one destination ([checks](02-content-publish-checks.md)) |
| PUB-03 ✅ Active | Unhappy, Publication. Stage: Metadata. Profile: Publication | A staged `metadata.yml` with an unknown `access` key | The run stops before cloud sign-in. <!-- ^[metadata-checks/devops-ci-validate-tree] --> | Blocks invalid metadata ([checks](02-content-publish-checks.md)) |
| PUB-04 ✅ Active | Happy, Publication. Stage: Cache refresh. Profile: Publication | The site answers the refresh request with a `version` | The refresh step succeeds. <!-- ^[smartdocs-web/devops-26] --> | Confirms readers get the change ([checks](02-content-publish-checks.md)) |
| PUB-05 ✅ Active | Unhappy, Publication. Stage: Cache refresh. Profile: Publication | No answer with a `version` in five attempts | The run fails and the content stays published. <!-- ^[smartdocs-web/devops-26] --> | Surfaces a failed refresh ([checks](02-content-publish-checks.md)) |
| DEP-01 ✅ Active | Happy, Deployment. Stage: Smoke check. Profile: Web deployment | The site root answers HTTP 200 | The smoke check passes. <!-- ^[smartdocs-web/devops-19] --> | Site answers after deployment ([smoke check](01-deployment-smoke-check.md)) |
| DEP-02 ✅ Active | Unhappy, Deployment. Stage: Smoke check. Profile: Web deployment | No HTTP 200 in ten attempts | The run fails, with the new build already live. <!-- ^[smartdocs-web/devops-19] --> | Flags a site that doesn't answer ([smoke check](01-deployment-smoke-check.md)) |
| DEP-03 ✅ Active | Unhappy, Deployment. Stage: Publication verification. Profile: Web deployment | A Blob-served space that fails verification, for example on invalid metadata | The run stops before the site is configured or deployed. <!-- ^[smartdocs-web/devops-publication-verification-gate] --> | Protects the running site ([smoke check](01-deployment-smoke-check.md)) |

HTTP in these tables means Hypertext Transfer Protocol.

### Reading and access

Logic Coverage: 🟨 Partial (specification)

| Case | Type and category | Input | Expected | Description |
|---|---|---|---|---|
| RD-01 ✅ Active | Happy, Reading and access | `GET /_content/staff/figure.txt` by a reader who can see the space | 200 with the file. <!-- ^[smartdocs-web/code-route-content-status] --> | Serves visible content ([coverage](07-coverage.md)) |
| RD-02 ✅ Active | Unhappy, Reading and access | The same request by a reader who can't see the space | 404. <!-- ^[smartdocs-web/code-route-content-status] --> | Hidden content answers like absent content ([coverage](07-coverage.md)) |
| RD-03 ✅ Active | Happy, Reading and access | The RD-01 request with a matching `If-None-Match` | 304. <!-- ^[smartdocs-web/code-route-content-status] --> | Revalidates without a new copy ([coverage](07-coverage.md)) |
| RD-04 ✅ Active | Unhappy, Reading and access | `GET /alpha/article` anonymously, on a page that needs sign-in, with <code>AutoRedirect<wbr>ToSignIn</code> off (the default) | 401 on a site with sign-in configured. <!-- ^[smartdocs-web/code-route-page-guard] --> | Asks the reader to sign in ([coverage](07-coverage.md)) |
| RD-05 ✅ Active | Unhappy, Reading and access | The same page by a signed-in reader without permission | 403. <!-- ^[smartdocs-web/code-route-page-guard] --> | Refuses a reader who lacks permission ([coverage](07-coverage.md)) |
| RD-06 ✅ Active | Unhappy, Reading and access | `GET /guide/no-such-page` on a public site | 404. <!-- ^[smartdocs-web/code-route-page-guard] --> | Unknown route ([coverage](07-coverage.md)) |
| RD-07 ✅ Active | Happy, Reading and access | `POST /_nav/invalidate?path=guide` with the right `X-Invalidate-Key` | 200 with `version`, `scope` and `count`. <!-- ^[smartdocs-web/code-15] --> | Accepts a refresh request ([coverage](07-coverage.md)) |
| RD-08 ✅ Active | Unhappy, Reading and access | The same request with a wrong key, on a host with a notification key set | 401. <!-- ^[smartdocs-web/code-15] --> | Refuses a wrong key. Set a notification key for every hosted site; requests to refresh its content must then present it ([coverage](07-coverage.md)) |
| RD-09 ✅ Active | Unhappy, Reading and access | `POST /_nav/invalidate` with the right key, `Content-Type: application/json` and the body `{` | 400. <!-- ^[smartdocs-web/code-15] --> | Refuses malformed input ([coverage](07-coverage.md)) |

### Search

Logic Coverage: 🟨 Partial (specification)

| Case | Type and category | Input | Expected | Description |
|---|---|---|---|---|
| SR-01 ✅ Active | Happy, Search | `GET /_search/manifest?space=<space-id>` for a visible, searchable space with a current index | 200 with delivery mode `local` or `server`. <!-- ^[smartdocs-web/code-search-route-manifest] --> | Says where to search ([search checks](04-search-and-indexing.md)) |
| SR-02 ✅ Active | Unhappy, Search | The same request for an unknown space | 404. <!-- ^[smartdocs-web/code-search-route-manifest] --> | Unknown and hidden spaces aren't listed ([search checks](04-search-and-indexing.md)) |
| SR-03 ✅ Active | Happy, Search | `POST /_search/query` for a word, with `scope: all-visible` | 200 with results from visible spaces. <!-- ^[smartdocs-web/code-search-route-query,smartdocs-web/code-search-query-order] --> | Searches what the reader can see ([search checks](04-search-and-indexing.md)) |
| SR-04 ✅ Active | Unhappy, Search | A query with `scope: everything` | 400. <!-- ^[smartdocs-web/code-search-route-query] --> | Refuses an invalid scope ([search checks](04-search-and-indexing.md)) |
| SR-05 ✅ Active | Unhappy, Search | A continuation whose version no longer matches, after content changed | 409. <!-- ^[smartdocs-web/code-search-route-query] --> | Stops paging across versions ([search checks](04-search-and-indexing.md)) |
| SR-06 ✅ Active | Unhappy, Search | A burst of more requests from one address than the limit of 40 | 429 with `Retry-After: 5`. <!-- ^[smartdocs-web/code-search-request-limits] --> | Limits request rate ([search checks](04-search-and-indexing.md)) |

### Live refresh

Logic Coverage: 🟨 Partial (specification)

| Case | Type and category | Input | Expected | Description |
|---|---|---|---|---|
| NV-01 ✅ Active | Happy, Live refresh | Save a change to the open Markdown file on a local host | The page updates without a reload and keeps the passage in view. <!-- ^[metadata-checks/code-results-suites] --> | Live update ([recorded sequence](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md)) |
| NV-02 ✅ Active | Happy, Live refresh | Save `Latest` while the answer for an older save is held | Only the newer text shows. <!-- ^[metadata-checks/code-results-suites] --> | Newer save wins ([recorded sequence](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md)) |
| NV-03 ✅ Active | Unhappy, Live refresh | The update check answers 500 | The article stays, with a **Retry** action. <!-- ^[metadata-checks/code-results-suites] --> | Recovers from a failed check ([recorded sequence](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md)) |

## 🧭 Planned validation sequences

For every sequence, the expected check is the case's **Expected** cell. Record the date, commit, environment, observed answer and verdict only after you run it.

### Metadata checker sequences

**Setup:** build the checker from the repository root; a normal build restores its locked packages, and `eng\Download-Dependencies.cmd` is the fallback when a version isn't on the public gallery yet. Work on a copy of a content folder in a temporary location. <!-- ^[metadata-checks/devops-build-shape,smartdocs-web/devops-upstream-inventory,smartdocs-web/devops-upstream-selection] --> **Cleanup:** delete the temporary copy.

| Case | Ordered actions | Evidence to keep |
|---|---|---|
| MD-01 | Run `validate-tree` on the copy | Command, output, exit code |
| MD-02 | Misspell the key in the copy's root `metadata.yml`, run `validate-tree` | Command, error line, exit code |
| MD-03 | Run the checker with `validate-all` | Usage line, exit code |
| MD-04 | Make one of two root files invalid, run `describe-space` on both | JSON lines, exit code |
| MD-05 | Remove the root access policy, run with `--require-access` | Error text, exit code |

### Publication and deployment sequences

**Setup:** a copy of the repository alone isn't enough, because both the [build](https://github.com/diginsight/smartdocs/blob/main/.github/workflows/00.BuildSmartDocsWeb.yml) and [publish](https://github.com/diginsight/smartdocs/blob/main/.github/workflows/03.PublishDocsContent.yml) workflows clone the original private configuration repository from a fixed address. <!-- ^[smartdocs-web/devops-13] --> Before you start any case, give your copy:

- its own private configuration repository, with the settings of a test site and test storage
- that repository's clone address, changed in both workflows
- its own GitHub environments and secrets
- a self-hosted runner <!-- ^[smartdocs-web/devops-04] -->

[Steps to deploy with CI/CD](../02.00-getting-started/05-host-and-publish.md#steps-to-deploy-with-cicd) gives the setup. **Don't start a case until the workflow's log shows your own space as the destination, or until you've checked the address in both files.**

Commit each test change to the copy's `main`. The publish and build workflows take the tip of `main`, so a commit on a side branch would publish `main` without your change. <!-- ^[smartdocs-web/devops-checkout-builds-main-tip] --> These sequences write to storage or the site, so get authorization first. **Cleanup:** restore the content, settings or deployment you changed.

| Case | Ordered actions | Evidence to keep |
|---|---|---|
| PUB-01 | Start `03 · Publish docs content` with a `source-path` holding no Markdown | Run link, failing step |
| PUB-02 | Start the workflow with a `space-id` that no space declares | Run link, failing step |
| PUB-03 | Commit the misspelled key to the copy's `main` and publish | Run link, validation log |
| PUB-04 | Publish a small content change | Refresh step log with the accepted answer |
| PUB-05 | Publish while the test site can't answer the refresh request | Five attempts, run outcome, stored content |
| DEP-01 | Deploy to the test environment | Smoke check log |
| DEP-02 | Deploy a test configuration that stops the site from answering 200 | Smoke check log, then the restoring run |
| DEP-03 | Give one test space invalid metadata and no publication marker, then deploy | Verification log, skipped steps |

### Reading and access sequences

**Setup:** run the host locally over a fixture with one public space and one protected space, using test accounts you own. RD-07 to RD-09 also need a test notification key. **Cleanup:** stop the host, and remove the fixture and test settings.

| Case | Ordered actions | Evidence to keep |
|---|---|---|
| RD-01 | Sign in as a permitted reader, request the file | Status and headers |
| RD-02 | Request the file without access | Status |
| RD-03 | Repeat RD-01 with the returned entity tag | Status |
| RD-04 | Open the protected page signed out | Status and refusal page |
| RD-05 | Sign in without the permission, open the page | Status and refusal page |
| RD-06 | Open the unknown route | Status |
| RD-07 | Send the request with the right key | Status and body |
| RD-08 | Send the request with a wrong key | Status |
| RD-09 | Send the malformed body with the right key and `Content-Type: application/json`. Without that header the [host](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Endpoints/NavEndpoints.cs) ignores the body, refreshes everything and answers 200 | Status |

### Search sequences

**Setup:** run the host locally with search enabled for a fixture folder space that has `FileSystem:WatchForChanges` set to `true`, and wait for its index. Without watching or `Search:ImmutableFileSystem`, the index never counts as current. <!-- ^[smartdocs-web/code-search-filesystem-freshness] --> **Cleanup:** stop the host and remove the fixture.

| Case | Ordered actions | Evidence to keep |
|---|---|---|
| SR-01 | Request the manifest | Status and body |
| SR-02 | Request the manifest for an unknown space | Status |
| SR-03 | Query for a word present in the fixture | Status and result list |
| SR-04 | Send the invalid scope | Status |
| SR-05 | Get a first page of many results, change content, request the next page | Both answers |
| SR-06 | Send a burst from one local client | Status and `Retry-After` |

### Live refresh sequences

**Setup:** follow the environment and fixture in the [28 December 2026 record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md), which uses a temporary content folder and a visible browser. **Cleanup:** stop the host and delete the folder. <!-- ^[metadata-checks/code-results-suites] -->

| Case | Ordered actions | Evidence to keep |
|---|---|---|
| NV-01 | Open an article, scroll, save a change | Screenshot before and after, timing |
| NV-02 | Hold the response for one save, save again, release it | Request list, final text |
| NV-03 | Return 500 to the update check, then select **Retry** | Message, request list |

## 🔗 Related

- [Recorded results](08-recorded-results.md)
- [Coverage by route and page](07-coverage.md)
- [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.70-doc-validation-catalogue@2.0.0"
  evidence:
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
