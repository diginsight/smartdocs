---
title: "Prompt engineering artifacts"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, other-components]
description: "The guidance you use when you create, change or check agents, prompts, instruction files and skills."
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

# Prompt engineering artifacts

Use this family when you create or change the repository's AI guidance: agents, prompts, instruction files and skills. <!-- ^[code-09] --> This page shows how to call it and check your work.

- **Priority**: 🟡 Tooling <!-- ^[_discovery:component-registry] -->
- **Grouped by**: declared domain <!-- ^[code-09] -->
- **Roots**: `.github/` and `.copilot/context/` <!-- ^[code-09] -->
- **Members**: 146 (72 context files, 32 prompts, 16 instruction files, 12 templates, 9 agents, 5 skills); 3 of the prompts are support files you can't call <!-- ^[code-09,code-02] -->

## 🎯 Purpose

These artifacts declare the `prompt-engineering` domain. <!-- ^[code-09] --> A declared domain takes precedence over the folder when families are derived. <!-- ^[code-05] -->

## 🧭 Behaviour

The repository declares that each rule has one owner that others link to. <!-- ^[code-artifact-composition] --> Instruction files activate by path, agents and prompts are entry points, and hooks are declared to enforce rules at lifecycle events. <!-- ^[code-artifact-composition] -->

```mermaid
flowchart TB
    Author["<i class='bi bi-person'></i> Author"] -->|"edits"| File["<i class='bi bi-filetype-md'></i> Guidance file"]
    Rules["<i class='bi bi-gear'></i> Instruction files"] -->|"load for matching paths"| File
    File -->|"checked on request"| Checks["<i class='bi bi-terminal'></i> Check scripts"]
    File -->|"session stops"| Hooks["<i class='bi bi-patch-check'></i> Two Stop hooks"]
    Hooks -->|"declared to reconcile"| Meta["<i class='bi bi-folder2-open'></i> Metadata companions"]
```

*Declared ways a guidance file is authored and checked.*

The check scripts are declared for local, hook or agent use. <!-- ^[code-checks-outside-ci] --> Two hooks are enabled on `Stop`: a line-ending check with repair, and a metadata reconcile. <!-- ^[code-04] --> Audit history sits in companion files under `.metadata/`. <!-- ^[code-metadata-companions] -->

This page describes what these files and hooks declare, not what happens when they run. <!-- ^[code-artifact-composition,code-04] -->

## ▶️ Invocation surface

| To | Invoke | Example |
|---|---|---|
| Create or change an artifact <!-- ^[code-09] --> | a prompt, by slash command <!-- ^[code-19] --> | `/create-or-update-pe-artifact` <!-- ^[code-09,code-19] --> |
| Update one that exists <!-- ^[code-09] --> | a prompt <!-- ^[code-19] --> | `/update-pe-artifact` <!-- ^[code-09,code-19] --> |
| Investigate without changing it <!-- ^[code-09] --> | a prompt <!-- ^[code-19] --> | `/investigate-pe-artifact` <!-- ^[code-09,code-19] --> |
| Align shared guidance with peer repositories <!-- ^[code-peer-alignment-tool] --> | a prompt <!-- ^[code-19] --> | `/align-pe-artifacts` <!-- ^[code-19,code-peer-alignment-tool] --> |
| Check artifact coherence <!-- ^[code-13] --> | a skill, found by its description <!-- ^[code-21] --> | `pe-artifact-coherence-check` <!-- ^[code-13] --> |
| Check category folders <!-- ^[code-guidance-check-tools] --> | a script <!-- ^[code-guidance-check-tools] --> | `python scripts/pe/guidance_checks.py check-categories` <!-- ^[code-guidance-check-tools] --> |
| Check metadata companions <!-- ^[code-metadata-tooling] --> | a script <!-- ^[code-metadata-tooling] --> | `python scripts/pe/doc_metadata.py check` <!-- ^[code-metadata-tooling] --> |

On 30 December 2026 the metadata companions check reported known leftovers, old change-log files under `.copilot/legacy` and one duplicate identifier, and ended with exit code 1, so compare its list with the previous run instead of expecting a clean result. <!-- ^[code-metadata-tooling,code-legacy-archive] -->

To preview a rebuilt context index, run this from the repository root and compare the result with that category's `README.md`: <!-- ^[code-generated-indexes] -->

```powershell
python scripts/pe/guidance_checks.py generate-readme `
  --structure .copilot/config/guidance/structure-register.yml `
  --category 09.00-artifact-engineering `
  --version 1.0.4 --last-updated 2026-12-30 `
  --output artifacts/readme-preview.md
```

You can also pick an agent by name: `09.10-artifact-engineering researcher`, `builder` or `validator`, and for guidance about guidance, `09.90-artifact-engineering-meta designer`, `builder`, `optimizer` or `validator`. <!-- ^[code-09,code-18] -->

## 🔗 Composition

Prompts, agents and skills use templates to shape output. <!-- ^[code-23] --> Context files hold contracts and methods and have no callable name. <!-- ^[code-22] -->

## ⚙️ Bindings

Each instruction file declares an `applyTo` pattern and loads for matching files. <!-- ^[code-20] --> `.github/copilot-instructions.md` directs a session to load `AGENTS.md`, which is the authority for roles and safety limits. <!-- ^[code-repository-bootstrap] -->

## 📤 Outputs

You get guidance files, plus a capability map and context indexes that are declared generated. <!-- ^[code-artifact-composition,code-generated-indexes] --> Don't edit the generated files by hand. <!-- ^[code-generated-indexes] -->

## ⚠️ What can go wrong

- No workflow references these checks, so run them before you share a change. <!-- ^[code-checks-outside-ci] -->
- The registers can lag: one states 487 artifacts (19/11/2026), another 445 (07/11/2026). <!-- ^[code-guidance-registers] -->
- Four other hook declarations are disabled, including health and staleness checks. <!-- ^[code-04] -->
- Some roles in `AGENTS.md` are declared `none`, which blocks actions that depend on them. <!-- ^[code-repository-bootstrap] -->

## 🔗 Related

- [Other components](index.md)
- [Application development artifacts](02-application-development-artifacts.md)
- [Article writing artifacts](03-article-writing-artifacts.md)
