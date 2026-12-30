---
title: "Operate, diagnose and recover"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, devops]
description: "Start from what you see on a SmartDocs site, pipeline run or viewer, then find what to check, how to recover and which diagnostics help."
source_sets: [pipeline-definition, runtime-host, observability]
---

# Operate, diagnose and recover

Start here when a SmartDocs site, a pipeline run or SmartDocs Desktop doesn't behave as you expect. Find the symptom, check the first thing listed, then follow the recovery step.

## 📚 Table of contents

- [🛟 Recovery](#recovery)
- [↩️ Rollback](#rollback)
- [🩺 Operations](#operations)
- [📏 Measurement scripts](#measurement-scripts)
- [📸 Evidence](#evidence)
- [🔗 Related](#related)

## 🛟 Recovery

First decide which side has the problem. A failed run and a misbehaving site have different evidence, and content publication is separate from application deployment. <!-- ^[devops-publication-kinds] -->

```mermaid
flowchart TB
    Symptom["<i class='bi bi-people'></i> You see a problem"] -->|"a run failed"| Run["<i class='bi bi-clock-history'></i> Read the failed step"]
    Symptom -->|"a site misbehaves"| Site["<i class='bi bi-server'></i> Check what the site answers"]
    Run -->|"find the row"| Table["<i class='bi bi-search'></i> Symptom tables below"]
    Site -->|"find the row"| Table
    Table -->|"fix the cause"| Confirm["<i class='bi bi-patch-check'></i> Confirm the expected result"]
```

*Read the run or check the site first, then act on the matching row.* <!-- ^[devops-diagnostics-runs] -->

### On a running site

These rows describe how the host is written to behave.

| What you see | Check first | Then |
|---|---|---|
| Search says it's unavailable just after a publication or a start <!-- ^[code-search-manifest-unavailable] --> | Whether the index is still being filled; the host answers 503 and asks for a retry after 2 seconds <!-- ^[code-search-manifest-unavailable] --> | Wait, then search again; a failed fill is retried after 5 seconds <!-- ^[code-search-store] --> |
| Search stays unavailable for a space that reads from Blob storage <!-- ^[code-search-manifest-unavailable] --> | Whether the publication holds a matching search index; the host downloads it for these spaces <!-- ^[code-search-blob-artifacts] --> | Ask whoever maintains your publisher to include the index; the legacy publication steps produce none <!-- ^[devops-workflow-absence] --> |
| Search stays unavailable for a space that reads from a folder <!-- ^[code-search-filesystem-freshness] --> | The startup warning: the space needs a running file watcher or an immutability declaration <!-- ^[code-search-filesystem-freshness] --> | Under `Site:Spaces:<index>`, set `FileSystem:WatchForChanges`, or `Search:ImmutableFileSystem` for a folder that never changes, and restart <!-- ^[code-search-filesystem-freshness,configuration-search-keys] --> |
| Search is refused as too frequent (429) <!-- ^[code-search-request-limits] --> | How many requests came from the same address <!-- ^[code-search-request-limits] --> | Wait 5 seconds and retry <!-- ^[code-search-request-limits] --> |
| A request answers 503 and asks to retry after 5 seconds <!-- ^[code-pipeline-publication-unavailable] --> | Whether a publication is running or failed; an unreadable or `publishing` marker makes cached answers unavailable <!-- ^[code-cache-blob-revision-check] --> | Wait for a running publication. For a failed one, see the run rows below <!-- ^[code-cache-blob-revision-check] --> |
| A page answers 503 with a status page <!-- ^[code-route-page-guard] --> | Whether the space's access policy is valid and sign-in is configured <!-- ^[code-route-page-guard] --> | Correct the policy or sign-in settings through your normal change route <!-- ^[code-route-page-guard] --> |
| A change in a watched folder doesn't appear <!-- ^[code-nav-file-watcher] --> | Whether the space watches for changes and the file is outside dot-prefixed folders <!-- ^[code-nav-file-watcher] --> | Correct the location or the setting; a watcher error can end watching for that space <!-- ^[code-nav-file-watcher] --> |
| Pages of a local folder stay missing although the files exist <!-- ^[code-live-watch-missing-root] --> | The start-up warning that the content root "does not exist; not watching it" <!-- ^[code-live-watch-missing-root] --> | Create the folder and restart the host <!-- ^[code-live-watch-missing-root] --> |
| The host stops while starting <!-- ^[code-startup-configuration-failures] --> | The `Site` section, sign-in session and default requirement, search size budgets, theme names, prerender threshold and document telemetry settings <!-- ^[code-startup-configuration-failures] --> | Correct the value and start again <!-- ^[code-startup-configuration-failures] --> |

The open page reloads itself after its live connection is re-established, or when the set of spaces you can see changes. <!-- ^[code-nav-client-updates] -->

### In a pipeline run

These rows apply to the deployment and publication workflows. The publication verification step differs between commits: commit `5f1ba91` has a check-only step, while the later `main` commit `935f970` can create a missing publication marker when existing content validates. <!-- ^[devops-publication-verification-gate] -->

| What you see | Check first | Then |
|---|---|---|
| Deployment fails at publication verification <!-- ^[devops-publication-verification-gate] --> | The reported space index and reason; configuration and deployment didn't run <!-- ^[devops-publication-verification-gate] --> | Fix that space's content, access policy or publication, then run again <!-- ^[devops-publication-verification-gate,devops-run-verification-blocked-20261229] --> |
| Deployment fails while configuring App Service <!-- ^[devops-deploy-gate-order] --> | The site's settings, which can be partly changed <!-- ^[devops-deploy-gate-order] --> | Fix the cause and run the deployment again <!-- ^[devops-deploy-gate-order] --> |
| Deployment upload fails, or the wait for its status runs out <!-- ^[devops-12] --> | The deployment status in the run log, and whether the site already runs the new build <!-- ^[devops-12,devops-deploy-gate-order] --> | Fix the cause and run the deployment again <!-- ^[devops-12] --> |
| Deployment fails at the smoke check <!-- ^[devops-19] --> | The smoke-check status codes in the run log, what the site answers now, and the change that was deployed; the new build is already in place <!-- ^[devops-19,devops-diagnostics-runs] --> | Fix forward; see [Rollback](#rollback) <!-- ^[devops-19,devops-application-rollback] --> |
| A run fails at the package download <!-- ^[devops-run-publish-failures] --> | The pinned version and its upstream release <!-- ^[devops-upstream-selection] --> | Follow [When the download fails](07-packages-and-versioning.md#when-the-download-fails) |
| The current-layout publisher step fails <!-- ^[devops-publish-layout-selection] --> | The publisher's messages in the run log <!-- ^[devops-publish-layout-selection] --> | Fix the reported cause and run the publication again; recovery rules live with the publisher in the private repository <!-- ^[devops-publish-layout-selection] --> |
| Publication fails before the publication steps <!-- ^[devops-publish-gate-order] --> | The failed step, such as metadata validation or finding the space; stored content is unchanged <!-- ^[devops-publish-gate-order] --> | Fix the input and run again <!-- ^[devops-publish-gate-order] --> |
| An older-layout publication fails and the marker stays `publishing` <!-- ^[devops-content-revision-legacy] --> | Which run began it; a different run is refused <!-- ^[devops-content-revision-legacy] --> | Use **Re-run jobs** on the original run; a new run is refused <!-- ^[devops-content-revision-legacy] --> |
| Publication fails at the last step, invalidation <!-- ^[devops-26] --> | Whether the host answers, and whether its notification key matches the repository secret (a mismatch answers 401); the content is already committed <!-- ^[devops-26,code-15] --> | Select **Re-run jobs**, or start the workflow by hand. When storage already matches `main`, either one flushes the whole cache <!-- ^[devops-26,devops-invalidation-step] --> |
| A build fails at package restore <!-- ^[devops-locked-restore] --> | Differences from the committed lock files <!-- ^[devops-locked-restore] --> | Make dependencies and lock files agree through a reviewed change <!-- ^[devops-locked-restore] --> |

A re-run builds or publishes whatever `main` holds at that moment, not the earlier run's commit. <!-- ^[devops-checkout-builds-main-tip] --> Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[devops-secret-roles,code-15] -->

### In SmartDocs Desktop

The last group is for the installed viewer.

| What you see | Check first | Then |
|---|---|---|
| The viewer shows an error message and exits <!-- ^[code-desktop-launch-switches] --> | The folder or collection file you gave it, and the launch arguments <!-- ^[code-desktop-launch-switches] --> | Start it again with a valid target <!-- ^[code-desktop-launch-switches] --> |
| No viewer window can open <!-- ^[code-desktop-window] --> | That Microsoft Edge is available, which the viewer requires <!-- ^[code-desktop-window] --> | Make Edge available and start again <!-- ^[code-desktop-window] --> |
| Sign-in reports a configuration error <!-- ^[configuration-desktop-signin-keys] --> | The `Desktop:SignIn` values in the installed settings file <!-- ^[configuration-desktop-signin-keys] --> | Supply the values from your sign-in registration <!-- ^[configuration-desktop-signin-keys] --> |
| Edited settings are gone after an update <!-- ^[configuration-upgrade-overwrites-settings] --> | Whether a setup was run since the edit; it replaces the installed settings file <!-- ^[configuration-upgrade-overwrites-settings] --> | Enter the values again, from your own copy <!-- ^[configuration-upgrade-overwrites-settings] --> |

## ↩️ Rollback

The workflows build from the tip of `main`, so re-running them brings back an earlier state only if `main` holds that state again. <!-- ^[devops-checkout-builds-main-tip,devops-application-rollback] -->

| Delivery | How to return to an earlier state |
|---|---|
| Application deployment | Put the earlier code on `main`; a push that changes application paths starts both site deployments <!-- ^[devops-checkout-builds-main-tip,devops-07] --> |
| Content publication | Put the earlier content on `main`, then run the publication <!-- ^[devops-checkout-builds-main-tip] --> |

On 30 December 2026 the content storage of both reference environments kept soft-deleted blobs and containers for 7 days. <!-- ^[environment-learning-storage-observed,environment-docs-storage-observed] -->

For how a publication revision becomes current, see [Publish content pipeline](04-publish-content-pipeline.md). For SmartDocs Desktop releases, see [Desktop build and release](06-desktop-build-and-release.md#destination-and-progression).

## 🩺 Operations

### Run logs

Deployment logs carry the version, the verification result for each space, the deployment status and the smoke-check status codes. Publication logs carry the space index, the size of the change set, the marker state and the invalidation result. Storage, container, application and host names are masked. <!-- ^[devops-diagnostics-runs] --> Check run results in GitHub Actions.

### Application logs and telemetry

The base settings turn on console and Log4Net file logging. <!-- ^[configuration-15] --> The file sink writes to `%USERPROFILE%\LogFiles\Diginsight\Diginsight.SmartDocs.Web.<date>.log`. <!-- ^[environment-13] --> To export telemetry to Azure Monitor, set `OpenTelemetry:AzureMonitorConnectionString`. <!-- ^[configuration-telemetry-keys] --> SmartDocs Desktop turns off file logging, metrics and traces. <!-- ^[configuration-settings-overrides] -->

> **Not established** (30 December 2026): a log route for a deployed site. Set `OpenTelemetry:AzureMonitorConnectionString` before you need the logs. <!-- ^[gap] -->

[Logging and telemetry settings](../06.00-reference/09-observability.md) lists what you can change.

### Availability

After a deployment, a request to the site must return Hypertext Transfer Protocol (HTTP) status 200. <!-- ^[environment-learning-availability-declared,environment-docs-availability-declared] --> On 30 December 2026 the app service of each reference environment ran one worker. <!-- ^[environment-learning-availability-observed,environment-docs-availability-observed] -->

### Local and preview tools

| Tool | Use |
|---|---|
| `eng/sync/Sync-Downstream.ps1`, `Status` mode | Reports on a downstream copy without changing it <!-- ^[devops-sync-modes] --> |
| `eng/Publish-Packages.ps1 -Command Validate` or `Compare` | Checks a package release set <!-- ^[devops-diagnostics-local] --> |
| [`00.00-deploy-smartdocs.ps1`](../02.00-getting-started/05-host-and-publish.md#step-3-configure-the-target-app-service), with `-PlanOnly` | Shows what a deployment by hand would send, and where, without contacting Azure <!-- ^[devops-deploy-script] --> |
| `00.00-deploy-smartdocs.ps1`, with `-PackageOnly` | Builds the package and keeps it, so you can check a build without deploying it <!-- ^[devops-deploy-script] --> |

## 📏 Measurement scripts

Use these to measure performance, not to repair a problem. Run the deployed ones only against a site you're authorized to test.

| Script | Measures | Changes the target? |
|---|---|---|
| `scripts/Smartdocs.Deployed.Measure.ps1` | Response-time percentiles (p50 and p95), bytes and revalidation <!-- ^[devops-measure-deployed] --> | No configuration change <!-- ^[devops-measure-deployed] --> |
| `scripts/Smartdocs.Deployed.Load.ps1` | Behaviour under a fixed request rate <!-- ^[devops-measure-deployed] --> | No configuration change, but adds load <!-- ^[devops-measure-deployed] --> |
| `scripts/Smartdocs.Deployed.Experiment.ps1` | An idle and a load window <!-- ^[devops-measure-deployed] --> | Yes: sets or deletes app settings, or restarts the app <!-- ^[devops-measure-deployed] --> |

The remaining scripts work on your own machine.

| Script | Use |
|---|---|
| `scripts/Smartdocs.ContentTree.Generate.ps1` | Creates a synthetic content tree outside the repository, 100,000 articles by default <!-- ^[devops-measure-local] --> |
| `scripts/Smartdocs.Startup.Measure.ps1` | Listening time, first page, percentiles and memory in use <!-- ^[devops-measure-local] --> |
| `scripts/Smartdocs.Local.CpuCost.ps1` | Processor cost per extra request <!-- ^[devops-measure-local] --> |
| `scripts/performance/replay-timed-articles.js` and `replay-warm-articles.js` | Browser behaviour for article previews and repeat navigation <!-- ^[devops-measure-browser] --> |

## 📸 Evidence

The following runs were observed on 30 December 2026. They show how failures have looked, not that the same causes remain.

| Run, date | What happened |
|---|---|
| Learning Hub deployment `52622360905`, 29 December | Succeeded; the first smoke attempt returned 200 <!-- ^[devops-run-deploy-20261229] --> |
| Learning Hub deployment `52599105649`, 29 December | Stopped at publication verification; configuration and deployment were skipped <!-- ^[devops-run-verification-blocked-20261229] --> |
| Learning Hub deployment `52539404045` and docs deployment `52531933115`, 29 December | One stopped on a missing publication marker; the other couldn't get a sign-in token <!-- ^[devops-run-deploy-failures-20261229] --> |
| Publication `52722291389`, 30 December | Succeeded at commit `935f970`; the first invalidation attempt timed out and the second was accepted <!-- ^[devops-run-publish-20261230] --> |
| Publications `52553432083` and `52542515726`, 29 December, and `52371937682`, created 28 December | Failed at the package download, at layout detection and at finding the space <!-- ^[devops-run-publish-failures] --> |

## 🔗 Related

- [Publish content pipeline](04-publish-content-pipeline.md): the content delivery route
- [Build and deploy pipeline](01-build-and-deploy-pipeline.md): the application delivery route
- [Configuration settings](../06.00-reference/01-configuration-settings.md): the settings named above
- [Search](../03.00-architecture/07-search.md): how search indexes are built and served

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.63-doc-devops-delivery.template.md@1.2.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
  gates: "pass-with-gaps"
  open_gaps: 1
-->
