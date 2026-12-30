---
title: "Docs site deployment"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, devops]
description: "The caller workflow that deploys the application to the docs environment."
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

# Docs site deployment

This page tells you what starts a deployment of the application to the documentation site, what it passes on, and what a failure stops. It deploys code only; the site's content is published by a separate workflow. <!-- ^[devops-publication-kinds] -->

## 📚 Table of contents

- [🎯 Delivery model](#delivery-model)
- [📦 Delivery steps](#delivery-steps)
- [🗺️ Destination and progression](#destination-and-progression)
- [📸 Evidence](#evidence)
- [🔗 Related](#related)

## 🎯 Delivery model

This is a cloud application deployment: it ships the same application, with the documentation site's configuration overlay, to the **Docs App Service**. <!-- ^[devops-publication-kinds,devops-06] -->

- **Defined in**: `.github/workflows/02.DeployDocsSite.yml` <!-- ^[devops-06] -->
- **Components**: `smartdocs-web`, `smartdocs-web-client`, `smartdocs-web-shared`

### 02 · Deploy docs site workflow

The workflow calls the [build and deploy pipeline](01-build-and-deploy-pipeline.md), as [Learning Hub deployment](02-learn-hub-deployment.md) does with a different overlay file. <!-- ^[devops-05,devops-06] --> It's configured to start in two ways.

| Trigger | Condition |
|---|---|
| `push` to `main` | A change under the web, client, or shared project folders, `src/Directory.Build.props`, `src/Directory.Build.targets`, `global.json`, `nuget.config`, `eng/**`, the reusable workflow, or this file; Markdown under the three project folders is excluded <!-- ^[devops-07] --> |
| `workflow_dispatch` | Manual, with no inputs; use it after a change only in the authorization contracts project, which the push paths don't cover <!-- ^[devops-07] --> |

The concurrency group `deploy-docssite` doesn't cancel a run in progress. <!-- ^[devops-08] --> The Learning Hub deployment has its own group, so the two targets deploy independently. <!-- ^[devops-08] --> The workflow passes these values.

| Input | Value |
|---|---|
| `environment-name` | `TestmcDocs` <!-- ^[devops-06] --> |
| `internal-config-path` | `src/Diginsight.SmartDocs.Web/appsettings.TestmcDocs.json` <!-- ^[devops-06] --> |
| `deployment-environment` | `testmcdocs` <!-- ^[devops-06] --> |

It passes no `runtime-identifier`, so the default `win-x64` applies. <!-- ^[devops-02,devops-06] --> It also omits `publish-release`, so no web release is published. <!-- ^[devops-web-release-disabled] -->

## 📦 Delivery steps

The reusable workflow's gates apply in this order, and each failure stops every later step. <!-- ^[devops-deploy-gate-order] --> [Its gate table](01-build-and-deploy-pipeline.md#gates) gives the criteria.

1. Check out the configuration overlay, check the .NET version, and download the upstream releases. <!-- ^[devops-deploy-gate-order] -->
2. Publish the application, repair empty assets, and stage the overlay. <!-- ^[devops-deploy-gate-order] -->
3. Sign in to Azure and verify the content publications. <!-- ^[devops-deploy-gate-order] -->
4. Configure App Service, deploy, and run the smoke check. <!-- ^[devops-deploy-gate-order] -->

A failure in the first three groups leaves App Service unconfigured and undeployed by that run. <!-- ^[devops-deploy-gate-order] --> A configuration failure can leave the site partly reconfigured, and a smoke-check failure happens after the new build is in place. <!-- ^[devops-deploy-gate-order,devops-19] -->

The output is a deployed App Service build, that site's application settings, and a publication marker for any space that had none. <!-- ^[devops-web-deploy-job,devops-publication-verification-gate] --> The build travels as `smartdocs-deploy.zip`, posted to the deployment endpoint `/api/publish` with a Microsoft Entra ID token. The upload is tried up to three times, and the deployment must then report success. <!-- ^[devops-12] -->

## 🗺️ Destination and progression

The destination is the Docs App Service, in one step from `main`. <!-- ^[devops-06,devops-27] --> The job checks out the tip of `main` when it executes, which can be newer than the commit that started it. <!-- ^[devops-checkout-builds-main-tip] -->

Approval rules are set on the GitHub environment. <!-- ^[devops-27] -->

To recover from a bad deployment, correct `main` and deliver again. The workflow builds the tip of `main`, so re-running an earlier run doesn't rebuild that run's commit. <!-- ^[devops-application-rollback,devops-checkout-builds-main-tip] --> [Roll back a change](08-operate-diagnose-and-recover.md#rollback) gives the steps.

## 📸 Evidence

The run summary shows a successful run that a push of commit `0d73f75` started, as seen on GitHub on 30 December 2026. <!-- ^[devops-run-verification-blocked-20261229] --> `0d73f75` is an earlier `main` commit with the same build workflow. <!-- ^[devops-run-deploy-20261229] --> The account name is redacted.

![Summary of a successful docs site deployment run started by a push of commit 0d73f75, account covered](./images/sl-docsite-run.png)
<!-- capture: slot=sl-docsite-run; asset=images/sl-docsite-run.png; date=2026-12-30 -->

*A [docs site deployment](https://github.com/diginsight/smartdocs/actions/workflows/02.DeployDocsSite.yml) run, account redacted (as of 30/12/2026).*

The Learning Hub deployment of the same commit failed at publication verification while this target succeeded, so one result doesn't predict the other. <!-- ^[devops-run-verification-blocked-20261229] --> An earlier run on 29 December 2026 failed in the deploy step because no Entra token could be acquired. <!-- ^[devops-run-deploy-failures-20261229] -->

## 🔗 Related

- [Build and deploy pipeline](01-build-and-deploy-pipeline.md) — everything this workflow delegates to
- [Publish content pipeline](04-publish-content-pipeline.md) — the workflow that fills this site with content
- [testmcdocs environment](../05.00-infrastructure/02-testmcdocs-environment.md) — the target
