---
title: "Learning Hub deployment"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, devops]
description: "The caller workflow that deploys the application to the Learning Hub environment."
source_sets:
  - pipeline-definition
  - deployment-descriptor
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

# Learning Hub deployment

This page tells you what starts a deployment of the application to the Learning Hub site, what it passes on, and what a failure stops. It doesn't publish content or release any package. <!-- ^[devops-publication-kinds] -->

## 📚 Table of contents

- [🎯 Delivery model](#delivery-model)
- [📦 Delivery steps](#delivery-steps)
- [🗺️ Destination and progression](#destination-and-progression)
- [📸 Evidence](#evidence)
- [🔗 Related](#related)

## 🎯 Delivery model

This is a cloud application deployment: it ships the code and one environment configuration overlay to the **Learning Hub app service**. <!-- ^[devops-publication-kinds,devops-05] -->

- **Defined in**: `.github/workflows/01.DeployLearnHub.yml` <!-- ^[devops-05] -->
- **Components**: `smartdocs-web`, `smartdocs-web-client`, `smartdocs-web-shared`

### 01 · Deploy Learning Hub workflow

The workflow has no build logic of its own: it calls the [build and deploy pipeline](01-build-and-deploy-pipeline.md) with the Learning Hub environment's inputs. <!-- ^[devops-05] --> It's configured to start in two ways.

| Trigger | Condition |
|---|---|
| `push` to `main` | A change under the web, client, or shared project folders, `src/Directory.Build.props`, `src/Directory.Build.targets`, `global.json`, `nuget.config`, `eng/**`, the reusable workflow, or this file; Markdown under the three project folders is excluded <!-- ^[devops-07] --> |
| `workflow_dispatch` | Manual, with no inputs; use it after a change only in the authorization contracts project, which the push paths don't cover <!-- ^[devops-07] --> |

Editing a document under `src/docs` doesn't redeploy the application, because that folder isn't in the list. <!-- ^[devops-07] --> It starts [content publication](04-publish-content-pipeline.md), which by default updates the documentation site, not Learning Hub. <!-- ^[devops-20,devops-21] -->

The concurrency group `deploy-learnhub` doesn't cancel a run in progress. <!-- ^[devops-08] --> The workflow passes these values to the reusable one.

| Input | Value |
|---|---|
| `environment-name` | `Testmc` <!-- ^[devops-05] --> |
| `runtime-identifier` | `win-x64` <!-- ^[devops-05] --> |
| `internal-config-path` | `src/Diginsight.SmartDocs.Web/appsettings.Testmc.json` <!-- ^[devops-05] --> |
| `deployment-environment` | `testmc` <!-- ^[devops-05] --> |

It also passes `publish-release: false`, so no web release is published. <!-- ^[devops-web-release-disabled] -->

## 📦 Delivery steps

The reusable workflow's gates apply in this order, and each failure stops every later step. <!-- ^[devops-deploy-gate-order] --> [Its gate table](01-build-and-deploy-pipeline.md#gates) gives the criteria.

1. Check out the configuration overlay, check the .NET version, and download the upstream releases. <!-- ^[devops-deploy-gate-order] -->
2. Publish the application, repair empty assets, and stage the overlay. <!-- ^[devops-deploy-gate-order] -->
3. Sign in to Azure and verify the content publications. <!-- ^[devops-deploy-gate-order] -->
4. Configure App Service, deploy, and run the smoke check. <!-- ^[devops-deploy-gate-order] -->

A failure in the first three groups leaves App Service unconfigured and undeployed by that run. <!-- ^[devops-deploy-gate-order] --> A configuration failure can leave the site partly reconfigured, and a smoke-check failure happens after the new build is in place. <!-- ^[devops-deploy-gate-order,devops-19] -->

The output is a deployed App Service build, that site's application settings, and a publication marker for any space that had none. <!-- ^[devops-web-deploy-job,devops-publication-verification-gate] --> The build travels as `smartdocs-deploy.zip`, posted to the deployment endpoint `/api/publish` with a Microsoft Entra ID token. The upload is tried up to three times, and the deployment must then report success. <!-- ^[devops-12] -->

## 🗺️ Destination and progression

The destination is the Learning Hub app service, in one step from `main`. <!-- ^[devops-05,devops-27] --> The job checks out the tip of `main` when it executes, which can be newer than the commit that started it. <!-- ^[devops-checkout-builds-main-tip] -->

Approval rules are set on the GitHub environment. <!-- ^[devops-27] -->

To recover from a bad deployment, correct `main` and deliver again. The workflow builds the tip of `main`, so re-running an earlier run doesn't rebuild that run's commit. <!-- ^[devops-application-rollback,devops-checkout-builds-main-tip] --> [Roll back a change](08-operate-diagnose-and-recover.md#rollback) gives the steps.

## 📸 Evidence

The run summary shows a manually started run of commit `0d73f75` that succeeded, as seen on GitHub on 30 December 2026. <!-- ^[devops-run-deploy-20261229] --> `0d73f75` is an earlier `main` commit with the same build workflow. <!-- ^[devops-run-deploy-20261229] --> The account name is redacted.

![Summary of a successful manual Learning Hub deployment run of commit 0d73f75, account covered](./images/sl-learnhub-run.png)
<!-- capture: slot=sl-learnhub-run; asset=images/sl-learnhub-run.png; date=2026-12-30 -->

*A [Learning Hub deployment](https://github.com/diginsight/smartdocs/actions/workflows/01.DeployLearnHub.yml) run, account redacted (as of 30/12/2026).*

In that run, both checked content spaces reported a ready publication, the deployment succeeded, and the first smoke-check attempt returned Hypertext Transfer Protocol (HTTP) status 200. <!-- ^[devops-run-deploy-20261229] -->

Other runs on 29 December 2026 failed. A push run stopped at publication verification and skipped configuration, deployment, and the smoke check. <!-- ^[devops-run-verification-blocked-20261229] --> Another stopped at an earlier check-only form of that step because a space had no publication marker. <!-- ^[devops-run-deploy-failures-20261229] -->

## 🔗 Related

- [Build and deploy pipeline](01-build-and-deploy-pipeline.md) — everything this workflow delegates to
- [Docs site deployment](03-docs-site-deployment.md) — the sibling caller
- [testmc environment](../05.00-infrastructure/01-testmc-environment.md) — the target
