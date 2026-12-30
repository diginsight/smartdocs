---
title: "Learning Hub artifacts"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, other-components]
description: "A small set of guidance that declares the learning-hub domain."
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

# Learning Hub artifacts

Use this small family when your task concerns Learning Hub conventions. <!-- ^[code-12] --> It has an agent, prompts and context files. <!-- ^[code-12] -->

- **Priority**: 🟡 Tooling <!-- ^[_discovery:component-registry] -->
- **Grouped by**: declared domain <!-- ^[code-12] -->
- **Roots**: `.github/`, `.copilot/context/90.00-learning-hub/`, and one context file each in `00.00-core/` and `01.00-writing/` <!-- ^[code-12] -->
- **Members**: 15 (10 context files, 4 prompts, 1 agent) <!-- ^[code-12] -->

## 🎯 Purpose

The members declare the `learning-hub` domain. <!-- ^[code-12] --> A fifth prompt, `/update-learning-hub-broken-links`, fixes broken internal links but declares no domain. <!-- ^[code-12,code-19] -->

## 🧭 Behaviour

Context files carry portable contracts, methods or references and have no callable name. <!-- ^[code-22] -->

This page describes what these files declare, not what happens when they run. <!-- ^[code-12] -->

## ▶️ Invocation surface

| To | Invoke |
|---|---|
| Summarize a public conference session catalog <!-- ^[code-12] --> | `/create-or-update-conference-session-content` <!-- ^[code-19] --> |
| Investigate a question and add the result to Learning Hub <!-- ^[code-12] --> | `/create-or-update-learning-hub-from-observation` <!-- ^[code-19] --> |
| Repair path names to lowercase, hyphenated form <!-- ^[code-12] --> | `/update-learning-hub-kebab-paths` <!-- ^[code-19] --> |
| Nothing: this navigation check is deprecated <!-- ^[code-12] --> | `/investigate-quarto-navigation-status` <!-- ^[code-19] --> |
| Investigate one observation with an agent <!-- ^[code-12] --> | `90.00-learning-hub observation-investigator` <!-- ^[code-18] --> |

Context files have no callable name; read them from the folders above. <!-- ^[code-22] -->

## ⚠️ What can go wrong

The family has no instruction file among its members, so don't expect its conventions to load by file path. <!-- ^[code-12,code-20] --> Name the file you need in your request.

## 🔗 Related

- [Other components](index.md)
- [Article writing artifacts](03-article-writing-artifacts.md)
