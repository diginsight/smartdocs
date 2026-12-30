---
title: "Application development artifacts"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, other-components]
description: "The guidance behind application development and repository documentation runs."
source_sets:
  - invocation-surface
  - artifact-composition
  - artifact-bindings
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.30-doc-artifact-family@1.2.5"
  evidence:
    - {dossier: "_evidence/pe-artifacts/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/_discovery.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Application development artifacts

Use this family when you develop the application or write documentation from the repository. <!-- ^[code-10] --> This page shows where to start and what a documentation run declares.

- **Priority**: 🟡 Tooling <!-- ^[_discovery:component-registry] -->
- **Grouped by**: declared domain <!-- ^[code-10] -->
- **Roots**: `.github/` and `.copilot/context/` (folders `10.00` and `10.20` to `10.22`) <!-- ^[code-10] -->
- **Members**: 130 (47 templates, 44 context files, 26 prompts, 11 agents, 1 instruction file, 1 skill); 1 of the prompts is a support file you can't call <!-- ^[code-10,code-02] -->

## 🎯 Purpose

These artifacts declare the `application-development` domain. <!-- ^[code-10] --> Two manager agents are declared: one for documentation and one for robustness scanning. <!-- ^[code-25] -->

## 🧭 Behaviour

The documentation manager is declared to delegate all investigating, writing and verifying. <!-- ^[code-documentation-agents] -->

```mermaid
flowchart TB
    Manager["<i class='bi bi-person'></i> Documentation manager"] -->|"delegates research"| Investigators["<i class='bi bi-search'></i> Six investigators"]
    Investigators -->|"record"| Dossiers["<i class='bi bi-folder2-open'></i> Evidence dossiers"]
    Dossiers -->|"are read by"| Writer["<i class='bi bi-person'></i> Page author"]
    Writer -->|"writes"| Pages["<i class='bi bi-filetype-md'></i> Documentation pages"]
    Pages -->|"are checked by"| Verifier["<i class='bi bi-patch-check'></i> Verifier"]
```

*The declared route of a documentation run.*

Six investigators cover code, configuration, data, development and operations (DevOps), environment and security. <!-- ^[code-documentation-agents] --> An author writes pages from their dossiers, and a verifier checks the gates without repairing anything. <!-- ^[code-documentation-agents] -->

This page describes what these files declare, not what happens when they run. <!-- ^[code-documentation-agents,code-25] -->

## ▶️ Invocation surface

| To | Invoke | Example |
|---|---|---|
| Plan and run whole-set documentation <!-- ^[code-25] --> | an agent <!-- ^[code-25] --> | `10.20-app-documentation manager` <!-- ^[code-18,code-25] --> |
| Scan robustness and plan fixes <!-- ^[code-25] --> | an agent <!-- ^[code-25] --> | `10.00-app-development robustness-manager` <!-- ^[code-18,code-25] --> |
| Document a small, unplanned change <!-- ^[code-documentation-routes] --> | a slash command <!-- ^[code-19] --> | `/update-documentation-from-changes` <!-- ^[code-19,code-documentation-routes] --> |
| Scan for hardening, then plan it <!-- ^[code-10] --> | two prompts <!-- ^[code-19] --> | `/investigate-dev-harden-scan`, `/create-dev-harden-plan` <!-- ^[code-10,code-19] --> |
| Update Diginsight logging or concurrency <!-- ^[code-10] --> | a prompt <!-- ^[code-19] --> | `/update-diginsight-project-logging`, `/update-diginsight-concurrency-control` <!-- ^[code-10,code-19] --> |
| Analyze or refresh a work item <!-- ^[code-10] --> | a prompt <!-- ^[code-19] --> | `/investigate-work-item`, `/update-work-item` <!-- ^[code-10,code-19] --> |

Two supporting scripts plan work from your latest commit and working changes, and record exact page bytes for review. <!-- ^[code-documentation-change-planning,code-documentation-review-fingerprints] --> Run them from the repository root; replace `index.md` with your page.

```powershell
python scripts/docs/doc_change_planner.py plan --base HEAD~1 --docs-root src/docs
python scripts/docs/review_fingerprints.py freeze --docs-root src/docs `
  --page index.md --output artifacts/review-manifest.json
```

## 🔗 Composition

Prompts also cover the component registry, one investigation, one page, verification and a class reference. <!-- ^[code-documentation-routes] --> Eleven chapter prompts share one chapter-run contract. <!-- ^[code-documentation-routes] -->

## ⚙️ Bindings

The family's one instruction file loads for files that match its `applyTo` pattern. <!-- ^[code-10,code-20] -->

## 📤 Outputs

The declared outputs are evidence dossiers and documentation pages, and, on the robustness route, a remediation plan. <!-- ^[code-documentation-agents,code-25] -->

## ⚠️ What can go wrong

- The change-driven route is only for a small unplanned change. Take whole-set work to a manager session. <!-- ^[code-documentation-routes] -->
- No workflow references the `scripts/docs` checks, so run them yourself. <!-- ^[code-checks-outside-ci] -->

## 🔗 Related

- [Other components](index.md)
- [Prompt engineering artifacts](01-prompt-engineering-artifacts.md)
- [Maintain the documentation](../10.00-devops/09-maintain-the-documentation.md): how this guidance is used to keep these pages current
