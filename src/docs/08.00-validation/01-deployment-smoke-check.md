---
title: "Deployment smoke check"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, validation]
description: "The checks a web deployment runs, what the closing smoke check proves, and when they last passed."
source_sets:
  - pipeline-definition
  - release-gates
---

# Deployment smoke check

Every web deployment ends by asking the deployed site to answer. This page shows what that smoke check and the gates before it prove, and which dated runs passed or failed. <!-- ^[smartdocs-web/devops-19,smartdocs-web/devops-deploy-gate-order] -->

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

The smoke check requests the site root and expects a Hypertext Transfer Protocol (HTTP) 200 answer. It tries up to ten times, fifteen seconds apart, with a thirty-second timeout each time, and the run fails if no 200 arrives. <!-- ^[smartdocs-web/devops-19] -->

- **Kind**: end-to-end, one request against the deployed site <!-- ^[smartdocs-web/devops-19] -->
- **Component under test**: the deployed SmartDocs web host <!-- ^[smartdocs-web/devops-19] -->
- **Defined in**: `.github/workflows/00.BuildSmartDocsWeb.yml`, the reusable build-and-deploy workflow <!-- ^[smartdocs-web/devops-02,smartdocs-web/devops-19] -->

In a deployment run of the documentation-site workflow on GitHub, read on 30 December 2026, look at **Smoke check** (1). It carries a passed mark and follows **Deploy to App Service**. The run shown may have built a later commit than other runs on this page.

![Step list of a deployment run with the Smoke check step marked passed](./images/sl-smoke-run.png)
<!-- capture: slot=sl-smoke-run; asset=images/sl-smoke-run.png; date=2026-12-30 -->

*The [smoke check](https://github.com/diginsight/smartdocs/actions/workflows/02.DeployDocsSite.yml) step of a deployment (as of 30/12/2026).*

## 📋 Covered behaviours

The deployment runs these checks in order, and a failure stops every later step. The last recorded run for each is a Learning Hub deployment of 29 December 2026 that concluded successfully. <!-- ^[smartdocs-web/devops-deploy-gate-order,smartdocs-web/devops-run-deploy-20261229] -->

| Check | What it proves | Last recorded run |
|---|---|---|
| .NET version | The build machine has a .NET 10 software development kit (SDK). <!-- ^[smartdocs-web/devops-09] --> | Passed, 29 December 2026, run `52622360905` <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> |
| Locked publish | Dependencies match the committed lock files and the host executable exists. <!-- ^[smartdocs-web/devops-locked-restore,smartdocs-web/devops-10] --> | Passed, 29 December 2026, run `52622360905` <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> |
| Framework assets | No compressed browser framework file is empty. <!-- ^[smartdocs-web/devops-11] --> | Passed, 29 December 2026, run `52622360905` <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> |
| Settings overlay | The environment's settings declare `Site.Spaces` and `Deployment.WebAppName`. <!-- ^[smartdocs-web/devops-16] --> | Passed, 29 December 2026, run `52622360905` <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> |
| Content publication | Each space served from Blob storage has a publication marker, checked before the site is changed. On `main` as of 30 December 2026, the step also writes a missing marker when the stored content validates. <!-- ^[smartdocs-web/devops-publication-verification-gate] --> | Passed, 29 December 2026: both spaces `ready` <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> |
| Deployment status | The hosting service reports the uploaded package as successfully deployed. <!-- ^[smartdocs-web/devops-12] --> | Passed, 29 December 2026 <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> |
| Smoke check | The site root answers HTTP 200. <!-- ^[smartdocs-web/devops-19] --> | Passed on the first attempt, 29 December 2026 <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> |

## 🚫 What it does not prove

The smoke check reads a status code and nothing else. A pass doesn't show any of these: <!-- ^[smartdocs-web/devops-19] -->

- **Pages render correctly.** No article is requested. <!-- ^[smartdocs-web/devops-19] -->
- **Navigation, search or live updates work.** The check makes no request for them. <!-- ^[smartdocs-web/devops-19] -->
- **Settings values are right.** The overlay check only requires that two keys are present. <!-- ^[smartdocs-web/devops-16] -->
- **A failed release is undone.** The check runs after the new build is in place, and the workflows have no rollback step, deployment slot or retained build. <!-- ^[smartdocs-web/devops-19,smartdocs-web/devops-application-rollback] -->

No workflow runs a unit-test suite or runs on pull requests. No application test ran for this documentation; the results here come from earlier runs. <!-- ^[smartdocs-web/devops-no-test-gate] -->

## ▶️ Where execution is defined

The smoke check is a step of the reusable workflow, not a separate script. Triggers, inputs and prerequisites are described in [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md). <!-- ^[smartdocs-web/devops-02,smartdocs-web/devops-19] -->

## 📊 Dated result details

These deployment runs are recorded. The job builds the tip of `main` when it executes, so the listed commit identifies the run, not necessarily the built code. <!-- ^[smartdocs-web/devops-checkout-builds-main-tip] -->

| Date and run | Mode and environment | Result | Sequence or evidence gap |
|---|---|---|---|
| 29 December 2026, `52622360905` <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> | Manual start, Learning Hub, `0d73f75` | Passed, smoke check HTTP 200. Current result: [Runs](https://github.com/diginsight/smartdocs/actions/workflows/01.DeployLearnHub.yml) <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> | Step log only |
| 29 December 2026, `52599105581` <!-- ^[smartdocs-web/devops-run-verification-blocked-20261229] --> | Push, documentation site, `0d73f75` | Run succeeded. Current result: [Runs](https://github.com/diginsight/smartdocs/actions/workflows/02.DeployDocsSite.yml) <!-- ^[smartdocs-web/devops-run-verification-blocked-20261229] --> | Step log only |
| 29 December 2026, `52599105649` <!-- ^[smartdocs-web/devops-run-verification-blocked-20261229] --> | Push, Learning Hub, `0d73f75` | Failed at publication check; smoke check skipped. Current result: [Runs](https://github.com/diginsight/smartdocs/actions/workflows/01.DeployLearnHub.yml) <!-- ^[smartdocs-web/devops-run-verification-blocked-20261229] --> | Step log only |
| 29 December 2026, `52539404045` <!-- ^[smartdocs-web/devops-run-deploy-failures-20261229] --> | Workflow of that date, Learning Hub, revision not recorded | Failed at publication check. Current result: [Runs](https://github.com/diginsight/smartdocs/actions/workflows/01.DeployLearnHub.yml) <!-- ^[smartdocs-web/devops-run-deploy-failures-20261229] --> | Step log only |
| 29 December 2026, `52531933115` <!-- ^[smartdocs-web/devops-run-deploy-failures-20261229] --> | Workflow of that date, documentation site, revision not recorded | Failed at deployment. Current result: [Runs](https://github.com/diginsight/smartdocs/actions/workflows/02.DeployDocsSite.yml) <!-- ^[smartdocs-web/devops-run-deploy-failures-20261229] --> | Step log only |

## 🔗 Dependencies

The smoke check needs the steps before it to succeed and a deployed site to answer. <!-- ^[smartdocs-web/devops-deploy-gate-order] -->

| Depends on | Kind |
|---|---|
| Deployment of the zipped build to the hosting service <!-- ^[smartdocs-web/devops-12] --> | Required |
| Host name looked up while the hosting service is configured <!-- ^[smartdocs-web/devops-17,smartdocs-web/devops-19] --> | Required |

## 🚦 Where it gates

The smoke check is the last step of a deployment. A failure marks the run as failed, but the new build is already live. <!-- ^[smartdocs-web/devops-19] -->

## 🔗 Related

- [Content publish checks](02-content-publish-checks.md)
- [Recorded results](08-recorded-results.md)
- [Deploying the application](../04.00-use-cases/04-deploying-the-application.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.80-doc-validation-unit@2.1.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
