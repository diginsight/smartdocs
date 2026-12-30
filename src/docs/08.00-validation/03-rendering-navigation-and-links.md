---
title: "Rendering, navigation and link checks"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, validation]
description: "What checks rendering, navigation and links in SmartDocs, how to run them and when they last passed."
source_sets: [test-surface, release-gates]
---

# Rendering, navigation and link checks

A console tool in the repository, `MetadataChecks`, checks stored renderings, navigation and metadata files. Use this page to pick the right command and to see when it last passed. <!-- ^[metadata-checks/code-command-line] --> No command checks the links inside your articles, so follow them yourself. <!-- ^[smartdocs-content/devops-metadata-gate] -->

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

Each command asserts one area of behaviour in code, without opening a browser. Browser behaviour is covered only by the dated manual sequences listed below. No application test ran for this documentation. <!-- ^[metadata-checks/code-group-navigation,metadata-checks/code-group-prerender,metadata-checks/code-results-suites] -->

- **Kind**: integration checks and manual browser sequences <!-- ^[metadata-checks/code-command-line] -->
- **Component under test**: the web host's rendering, navigation and metadata handling <!-- ^[metadata-checks/code-group-prerender,metadata-checks/code-group-navigation] -->
- **Defined in**: `eng/metadata-checks/` <!-- ^[metadata-checks/code-command-line] -->

## 📋 Covered behaviours

The table lists the automated commands. A date means a validation record reports a pass, not that the current code passes. <!-- ^[metadata-checks/code-results-suites] -->

| Check | What it proves | Last recorded run |
|---|---|---|
| `test-prerender` | The stored-rendering format, its read path, write-back, providers and generator behave as asserted. <!-- ^[metadata-checks/code-group-prerender] --> | Passed, 26 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| `test-navigation` | Navigation and article previews behave as asserted, including refresh races, cold live-update delivery, visible folder levels and disabled warm-up. <!-- ^[metadata-checks/code-group-navigation] --> | Passed, 28 December 2026: 60 assertions <!-- ^[metadata-checks/code-results-suites] --> |
| `test-metadata` | Metadata parsing, policy, folder tree and space composition reject and accept what the cases expect. <!-- ^[metadata-checks/code-group-metadata] --> | Passed, 26 December 2026 <!-- ^[metadata-checks/code-results-suites] --> |
| `validate-tree` | The metadata files under a content folder are valid. <!-- ^[metadata-checks/code-command-validate] --> | Passed in the publication workflow, 30 December 2026 <!-- ^[metadata-checks/devops-observed-ci-validation] --> |
| `validate-file` | One `metadata.yml` file is valid. <!-- ^[metadata-checks/code-command-validate] --> | No run recorded <!-- ^[metadata-checks/code-results-none] --> |

Two browser sequences add what console checks can't see: what a reader's window actually showed.

| Check | What it proves | Last recorded run |
|---|---|---|
| Article navigation and live saves | On a local host and in SmartDocs Desktop, saving the open file updated the page and kept the reading position. | Passed, 28 December 2026 ([record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md)) |
| Instant article previews | On a local host, a revisited article showed at once and was then confirmed with the server; fragment links scrolled within the page. | Passed, 16 December 2026 ([record](../90.00-issues/202612/20261205.01-search-support/_validation/20261216.01-validation-sequence.md)) |

## 🚫 What it does not prove

Passing these checks leaves several things open.

- **Diagrams draw correctly.** The host emits the diagram source and the browser draws it, which a console check doesn't do. <!-- ^[smartdocs-web/code-render-mermaid] -->
- **Links in your articles work.** The publication check doesn't follow article hyperlinks, so open changed pages and select their links. <!-- ^[smartdocs-content/devops-metadata-gate] -->
- **A deployed site behaves the same.** The [28 December sequence](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md) used a local host and no production deployment or other browser engine.

## ▶️ Where execution is defined

Run the commands from the repository root. A normal build restores the locked packages; run `eng\Download-Dependencies.cmd` only if a version isn't on the public gallery yet. <!-- ^[metadata-checks/code-repository-root,smartdocs-web/devops-upstream-inventory,smartdocs-web/devops-upstream-selection] -->

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- test-navigation
```

Replace `test-navigation` with `test-prerender` or `test-metadata`. The other two commands need a path: `validate-tree <content-folder>` or `validate-file <metadata.yml>`. The tool exits 0 on success, 1 on a failed check and 2 on an unknown argument. <!-- ^[metadata-checks/code-command-line,metadata-checks/code-exit-codes] -->

## 📊 Dated result details

The records differ in how much context they give. The results weren't produced again for the current code. <!-- ^[metadata-checks/code-results-suites] -->

| Date and run | Mode and environment | Result | Sequence or evidence gap |
|---|---|---|---|
| 28 December 2026, `test-navigation` <!-- ^[metadata-checks/code-results-suites] --> | Debug build, local, working tree based on `952bc8e` | Passed. Current result: none later recorded <!-- ^[metadata-checks/code-results-suites] --> | [Record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md) |
| 26 December 2026, `test-prerender`, `test-metadata` <!-- ^[metadata-checks/code-results-suites] --> | Isolated build, local, revision not recorded | Passed. Current result: none later recorded <!-- ^[metadata-checks/code-results-suites] --> | [Record](../90.00-issues/202612/20261222.03-client-authmetadata/_validation/20261226.01-validation-sequence.md) |

## 🔗 Dependencies

The commands run locally and need the repository's own fixtures.

| Depends on | Kind |
|---|---|
| .NET 10 build and the upstream packages <!-- ^[metadata-checks/devops-build-shape] --> | Required |
| The repository root as current folder, for the commands above <!-- ^[metadata-checks/code-repository-root] --> | Required |

## 🚦 Where it gates

Only `validate-tree` from this page gates anything: it blocks publication. No workflow runs the `test` commands, so run them by hand. <!-- ^[metadata-checks/devops-ci-validate-tree,metadata-checks/devops-hand-only-groups] -->

## 🔗 Related

- [Search and indexing checks](04-search-and-indexing.md)
- [Rendering](../03.00-architecture/06-rendering.md)
- [Case catalogue](06-case-catalogue.md)
- [Coverage by route and page](07-coverage.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.80-doc-validation-unit@2.1.0"
  evidence:
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
