---
title: "Maintain the documentation"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, devops]
description: "How these documentation pages are regenerated when the source changes, which checks are declared for them and who runs those checks."
source_sets: [documentation-guidance, documentation-tooling]
---

# Maintain the documentation

The pages under `src/docs` are kept current with AI agent definitions, prompts and Python tools held in this repository. This page shows how a source change can become an updated page and which checks you run yourself. <!-- ^[code-documentation-agents,code-documentation-routes,code-checks-outside-ci] -->

## 📚 Table of contents

- [🎯 Delivery model](#delivery-model)
- [📦 Delivery steps](#delivery-steps)
- [🗺️ Destination and progression](#destination-and-progression)
- [🔗 Related](#related)

## 🎯 Delivery model

This page covers writing documentation: what you produce is Markdown pages in the repository. Getting those pages onto a site is [content publication](04-publish-content-pipeline.md), which is a separate step from deploying the application. <!-- ^[smartdocs-web/devops-publication-kinds] -->

Start the documentation tools and guidance checks yourself or through an agent. <!-- ^[code-checks-outside-ci] --> The two enabled hooks start their own scripts when an agent session stops. <!-- ^[code-04] -->

## 📦 Delivery steps

### Who does what

The documentation manager agent is declared to delegate, and never to investigate, write or verify pages itself. <!-- ^[code-documentation-agents] -->

| Role | Declared job |
|---|---|
| Documentation manager | Takes plan-driven or whole-set work from discovery to verification, for example a regeneration of all chapters <!-- ^[code-25] --> |
| Six investigators (code, configuration, data, devops, environment, security) | Record what the sources show <!-- ^[code-documentation-agents] --> |
| Author | Writes pages from those records <!-- ^[code-documentation-agents] --> |
| Verifier | Checks the gates without repairing <!-- ^[code-documentation-agents] --> |

The diagram shows the declared order after a source change.

```mermaid
flowchart TB
    Change["<i class='bi bi-github'></i> Source changes"] -->|"you start a route"| Plan["<i class='bi bi-terminal'></i> Plan the affected pages"]
    Plan -->|"investigators record"| Records["<i class='bi bi-database'></i> Source records"]
    Records -->|"author writes"| Pages["<i class='bi bi-filetype-md'></i> Updated pages"]
    Pages -->|"verifier checks"| Gates["<i class='bi bi-patch-check'></i> Documentation gates"]
```

*After a source change, you start the update; records feed the pages, and the pages are then checked.* <!-- ^[code-documentation-agents,code-documentation-routes,code-documentation-change-planning] -->

### Pick a route

Regeneration routes are prompts. They're declared for the component registry, one investigation, one page, verification, a change-driven update, the whole set and a class reference, plus eleven chapter prompts that share one chapter-run contract. <!-- ^[code-documentation-routes] -->

| Your situation | Route |
|---|---|
| A small, unplanned source change | `/update-documentation-from-changes changes="working-tree"`, or name a commit range <!-- ^[code-documentation-routes,code-19] --> |
| Work across the whole set | Select the `10.20-app-documentation manager` agent for the session <!-- ^[code-documentation-routes,code-25] --> |
| One page | `/create-or-update-documentation-page` <!-- ^[code-documentation-routes,code-19] --> |
| One investigation | `/investigate-component-evidence` <!-- ^[code-documentation-routes,code-19] --> |

Type a command in agent chat with the default agent. A prompt's file name without its number prefix is its slash command. <!-- ^[code-19] -->

### Tools you can run

The tools are in `scripts/docs`. <!-- ^[code-documentation-renderer-tools] --> From the repository root, install their pinned dependencies, plan from a baseline and run one test module. <!-- ^[code-documentation-renderer-tools,code-documentation-change-planning,code-tooling-tests] -->

```powershell
python -m pip install -r scripts/docs/requirements.txt
python scripts/docs/doc_change_planner.py plan --base origin/main
python -m unittest scripts.docs.test_page_moves
```

| Tool | What it's for |
|---|---|
| `doc_change_planner.py` | `plan` maps changes since a baseline to documentation work; `coverage` and `inputs` check the declared catalogue <!-- ^[code-documentation-change-planning] --> |
| `review_fingerprints.py` | `freeze`, `verify` and `handoff` commands bind the exact page bytes for staged review <!-- ^[code-documentation-review-fingerprints] --> |
| `page_moves.py` | Moves, retitles and relinks pages from a reviewed mapping, and declares redirects <!-- ^[code-documentation-renderer-tools] --> |
| `portable_syntax.py` | Finds and converts theme-only Markdown to a portable subset <!-- ^[code-documentation-renderer-tools] --> |
| `mkdocs_smartdocs_nav.py` | Shares navigation with a MkDocs rendering <!-- ^[code-documentation-renderer-tools] --> |

Six `test_*.py` modules sit beside these tools in `scripts/docs`. <!-- ^[code-tooling-tests] -->

### What gets checked, and when

The repository instructions require documentation traceability and coverage gates. <!-- ^[smartdocs-web/devops-no-test-gate] --> Before you merge, verify your pages with this command, which reports findings without repairing them: <!-- ^[code-documentation-routes,code-documentation-agents] -->

```text
/run-documentation-verification scope="set" target="src/docs"
```

**Image unavailable**: the output of a documentation check isn't captured (30 December 2026).

<!-- capture-gap: slot=docs-local-run; missing=output of a documentation check or regeneration run; why=no recorded result exists for these tools; date=2026-12-30 -->

The publication workflow checks the staged folder's `metadata.yml` files and symbolic links. Check article text, front matter and hyperlinks yourself. <!-- ^[devops-metadata-gate] -->

## 🗺️ Destination and progression

Updated pages land in `src/docs`. A push to `main` that touches that folder starts the publication workflow. <!-- ^[smartdocs-web/devops-20] --> Approval rules are set on the GitHub environment. <!-- ^[smartdocs-web/devops-27] --> Review your pages before they reach `main`.

## 🔗 Related

- [Publish content pipeline](04-publish-content-pipeline.md): what happens after your pages reach `main`
- [Content publish checks](../08.00-validation/02-content-publish-checks.md): the checks publication does run
- [Prompt engineering artifacts](../07.00-other-components/01-prompt-engineering-artifacts.md): the guidance behind the agents and prompts

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.63-doc-devops-delivery.template.md@1.2.0"
  evidence:
    - {dossier: "_evidence/pe-artifacts/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
