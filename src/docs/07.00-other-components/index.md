---
title: "Other components"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, other-components]
description: "The tools and AI guidance files beside the application: what each one works on, when, and where to find it."
source_sets:
  - invocation-surface
  - artifact-composition
  - artifact-bindings
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.40-doc-chapter-overview@2.4.1"
  evidence:
    - {dossier: "_evidence/pe-artifacts/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Other components

Find the tools and guidance files that sit beside the SmartDocs application, and see when each one is used. <!-- ^[_discovery:component-registry] -->

## 📚 Table of contents

- [🎯 Introduction](#introduction)
- [🗺️ Pages in this section](#pages-in-this-section)
- [🧰 Which tool works on what](#which-tool-works-on-what)
- [📊 The guidance files](#the-guidance-files)
- [🔑 Key points](#key-points)
- [🔗 Related](#related)

## 🎯 Introduction

This chapter covers what sits beside the application: the command-line tools, the Desktop installer files, and the guidance files for artificial intelligence (AI) assistants. <!-- ^[_discovery:component-registry] --> Use it to find a tool, know when it's used, and open its page. The application solution has no test project; the Metadata checker holds verification checks. <!-- ^[_discovery:stack-profile,_discovery:component-registry] -->

## 🗺️ Pages in this section

| Page | Covers |
|---|---|
| [Prompt engineering artifacts](01-prompt-engineering-artifacts.md) | The rules and tools for writing guidance files; 146 files declare the `prompt-engineering` domain <!-- ^[pe-artifacts/code-09] --> |
| [Application development artifacts](02-application-development-artifacts.md) | Guidance for building and documenting applications; 130 files declare the `application-development` domain <!-- ^[pe-artifacts/code-10] --> |
| [Article writing artifacts](03-article-writing-artifacts.md) | Guidance for writing articles; 13 files declare the `article-writing` domain; more in its folders declare none <!-- ^[pe-artifacts/code-11] --> |
| [Learning Hub artifacts](04-learning-hub-artifacts.md) | Guidance about the Learning Hub content site; 15 files declare the `learning-hub` domain <!-- ^[pe-artifacts/code-12] --> |
| [Metadata checker](05-metadata-checks.md) | Validating `metadata.yml` files and running the repository's checks <!-- ^[metadata-checks/code-command-line] --> |
| [Prerender tool](06-prerender-tool.md) | Rendering pages and building search data ahead of publication <!-- ^[prerender-tool/code-command-line] --> |
| [Desktop installer assets](07-installer-assets.md) | The installer script and what setup changes on a computer <!-- ^[desktop-installer/code-payload,desktop-installer/code-context-menu] --> |

The [sample role provider](../11.00-appendix/04-sample-role-provider.md), an example that the checks load, is in the Appendix. <!-- ^[_discovery:component-registry] -->

## 🧰 Which tool works on what

Each tool has its own input and its own moment. The metadata checker runs on the content before publication, the installer is built by its own workflow, and you run the prerender tool and guidance checks outside the public workflows. <!-- ^[metadata-checks/devops-ci-validate-tree,desktop-installer/devops-pipeline,prerender-tool/devops-workflow-absence,pe-artifacts/code-checks-outside-ci] -->

```mermaid
flowchart LR
    Content["<i class='bi bi-folder2-open'></i> Content folder"]
    Payload["<i class='bi bi-server'></i> Published host"]
    Guidance["<i class='bi bi-filetype-md'></i> Guidance and docs"]
    Content -->|"before publishing"| Checker["<i class='bi bi-patch-check'></i> Metadata checker"]
    Content -->|"by hand"| Prerender["<i class='bi bi-terminal'></i> Prerender tool"]
    Payload -->|"desktop workflow"| Installer["<i class='bi bi-box-seam'></i> Desktop installer"]
    Guidance -->|"local runs"| Scripts["<i class='bi bi-terminal'></i> Guidance checks"]
```

*What each tool works on, and when.* <!-- ^[metadata-checks/devops-ci-validate-tree,prerender-tool/devops-workflow-absence,desktop-installer/devops-pipeline,pe-artifacts/code-checks-outside-ci] -->

The table adds where each tool lives and what starts it.

| Tool | Location | Started by |
|---|---|---|
| Metadata checker | `eng/metadata-checks` <!-- ^[_discovery:component-registry] --> | The content publication workflow, or you <!-- ^[metadata-checks/devops-ci-validate-tree,metadata-checks/devops-hand-only-groups] --> |
| Prerender tool | `eng/prerender` <!-- ^[_discovery:component-registry] --> | No public workflow <!-- ^[prerender-tool/devops-workflow-absence] --> |
| Desktop installer | `devops/client` <!-- ^[_discovery:component-registry] --> | A `desktop-v*` tag or a manual workflow run <!-- ^[desktop-installer/devops-triggers] --> |
| Guidance checks | `scripts/pe`, `scripts/docs`, `.github/hooks/scripts` <!-- ^[pe-artifacts/code-guidance-check-tools,pe-artifacts/code-documentation-change-planning,pe-artifacts/code-guidance-check-scripts] --> | Local, hook or agent runs <!-- ^[pe-artifacts/code-checks-outside-ci] --> |

## 📊 The guidance files

These files tell AI assistants how to work in the repository. These pages describe what the files declare, so check the result of an agent or prompt run yourself. <!-- ^[pe-artifacts/code-artifact-composition] -->

| Kind | Tracked files | Where |
|---|---|---|
| Context files | 170 <!-- ^[pe-artifacts/code-02] --> | `.copilot/context/` <!-- ^[pe-artifacts/code-22] --> |
| Templates | 128 <!-- ^[pe-artifacts/code-02] --> | `.github/templates/` <!-- ^[pe-artifacts/code-23] --> |
| Prompts | 72, plus 4 support documents <!-- ^[pe-artifacts/code-02] --> | `.github/prompts/` <!-- ^[pe-artifacts/code-19] --> |
| Agents | 34 <!-- ^[pe-artifacts/code-02] --> | `.github/agents/` <!-- ^[pe-artifacts/code-18] --> |
| Instruction files | 23 <!-- ^[pe-artifacts/code-02] --> | `.github/instructions/` <!-- ^[pe-artifacts/code-20] --> |
| Skills | 9 <!-- ^[pe-artifacts/code-02] --> | `.github/skills/` <!-- ^[pe-artifacts/code-21] --> |
| Hooks | 6 declarations <!-- ^[pe-artifacts/code-02] --> | `.github/hooks/`; two are enabled, both on `Stop` <!-- ^[pe-artifacts/code-04] --> |
| Prompt snippets | 5 <!-- ^[pe-artifacts/code-02] --> | `.github/prompt-snippets/` <!-- ^[pe-artifacts/code-23] --> |

## 🔑 Key points

- **Start at `AGENTS.md`.** It sets the roles and safety limits, and `.github/copilot-instructions.md` tells assistants to load it. <!-- ^[pe-artifacts/code-repository-bootstrap] -->
- **Look by subject.** Context files, agents, prompts, and templates use numbered subject folders with broadly matching numbers; instruction files, skills, prompt snippets, and hooks don't. <!-- ^[pe-artifacts/code-artifact-categories,pe-artifacts/code-20,pe-artifacts/code-21,pe-artifacts/code-23] -->
- **Smaller topics have no page here.** Rules for testing and validation, and for separating public from internal content, are in the same folders. <!-- ^[pe-artifacts/code-14] -->
- **Change history is kept apart.** Files under `.metadata/` record it and aren't instructions to the assistants. <!-- ^[pe-artifacts/code-metadata-companions] -->

## 🔗 Related

- [System architecture](../03.00-architecture/01-system-architecture.md): the application projects these tools sit beside
- [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md): where the metadata checker runs
- [Desktop build and release](../10.00-devops/06-desktop-build-and-release.md): how the installer is built
- [Glossary](../11.00-appendix/01-glossary.md): the terms used on these pages
- [Sample role provider](../11.00-appendix/04-sample-role-provider.md): the example module the checks load
