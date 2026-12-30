---
title: "Article writing artifacts"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, other-components]
description: "The guidance you use when you write or review an article."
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

# Article writing artifacts

Use this family and the writing folders beside it when you write or review an article. <!-- ^[code-11] --> This page shows how each kind of artifact is reached.

- **Priority**: 🟡 Tooling <!-- ^[_discovery:component-registry] -->
- **Grouped by**: declared domain <!-- ^[code-11] -->
- **Roots**: `.github/` and `.copilot/context/01.00-writing/` <!-- ^[code-11] -->
- **Members**: 13 (9 context files, 3 instruction files, 1 template) <!-- ^[code-11] -->

## 🎯 Purpose

The members declare the `article-writing` domain. <!-- ^[code-11] --> The `01.00-writing` folders also hold 3 agents, 7 prompts and 26 templates that declare no domain. <!-- ^[code-11] --> Their folder name differs from the domain name, so they aren't counted as members. <!-- ^[code-11] -->

## 🧭 Behaviour

The [article creation workflow](https://github.com/diginsight/smartdocs/blob/main/.copilot/context/01.00-writing/workflows/10.10-article-creation-workflow.md) declares these phases in a fixed order. <!-- ^[code-11] -->

```mermaid
flowchart TB
    Plan["<i class='bi bi-person'></i> Plan"] -->|"topic chosen"| Draft["<i class='bi bi-filetype-md'></i> Research and draft"]
    Draft -->|"then"| Validate["<i class='bi bi-patch-check'></i> Validate"]
    Validate -->|"then"| Review["<i class='bi bi-person'></i> Review"]
    Review -->|"then"| Publish["<i class='bi bi-rocket-takeoff'></i> Publish"]
    Publish -->|"later"| Maintain["<i class='bi bi-clock-history'></i> Maintain"]
```

*The declared phases of an article.*

Use `/create-article` for research and drafting. <!-- ^[code-11,code-19] --> In the review phase, check links and code examples yourself; for a series, run `/investigate-article-series`. <!-- ^[code-11] -->

To review a published article, run `/investigate-article`. <!-- ^[code-11] --> The [article review workflow](https://github.com/diginsight/smartdocs/blob/main/.copilot/context/01.00-writing/workflows/10.20-review-workflow.md) declares these steps: check status, prioritize, research whether the content is current, run the stale validations, update, validate again and publish. <!-- ^[code-11] -->

This page describes what these files declare, not what happens when they run. <!-- ^[code-11,code-13] -->

## ▶️ Invocation surface

| Artifact | Invoked as | Example |
|---|---|---|
| Writing prompts <!-- ^[code-11] --> | slash command, from the file name without its number <!-- ^[code-19] --> | `/create-article`, `/investigate-article` <!-- ^[code-11,code-19] --> |
| Writing agent <!-- ^[code-11] --> | its declared name <!-- ^[code-18] --> | `01.00-writing documentation-builder` <!-- ^[code-11,code-18] --> |
| Review skill <!-- ^[code-13] --> | found by its description <!-- ^[code-21] --> | `.github/skills/article-review/SKILL.md` <!-- ^[code-13,code-21] --> |

The skill isn't counted among the family's members. <!-- ^[code-11] -->

## 🔗 Composition

Prompts, agents and skills use templates to shape their output. <!-- ^[code-23] --> Context files hold methods and references and have no callable name. <!-- ^[code-22] -->

## ⚙️ Bindings

The family's three instruction files each declare an `applyTo` pattern. <!-- ^[code-11,code-20] -->

## 📤 Outputs

The templates declare output shapes, not policy. <!-- ^[code-23] -->

## ⚠️ What can go wrong

- Searching by the `article-writing` domain alone misses the writing prompts and agents. Look in the `01.00-writing` folders too. <!-- ^[code-11] -->

## 🔗 Related

- [Other components](index.md)
- [Prompt engineering artifacts](01-prompt-engineering-artifacts.md)
- [Learning Hub artifacts](04-learning-hub-artifacts.md)
