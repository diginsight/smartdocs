---
title: "Documentation conventions and public references"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, appendix]
description: "How these documents are named, illustrated and kept truthful, and where to find the project's public links."
source_sets:
  - domain-model
---

# Documentation conventions and public references

Read this page to understand how the documents you're reading are organised and how far to trust a statement in them. It also collects the project's public links.

## 📚 Table of contents

- [🎯 Introduction](#introduction)
- [🗂️ Names and order](#names-and-order)
- [🖼️ Pictures and diagrams](#pictures-and-diagrams)
- [🔎 How statements are kept truthful](#how-statements-are-kept-truthful)
- [🌐 Public references](#public-references)
- [🔗 Related](#related)

## 🎯 Introduction

The documents are Markdown files under `src/docs`, and SmartDocs itself publishes them as a site. <!-- ^[smartdocs-content/data-content-tree,smartdocs-content/data-01] -->

## 🗂️ Names and order

Chapters are numbered folders, and the file and folder names decide where a page sits. <!-- ^[smartdocs-content/data-content-folder-conventions] -->

| Convention | Example |
|---|---|
| A chapter folder carries its number and name <!-- ^[smartdocs-content/data-content-folder-conventions] --> | `11.00-appendix` <!-- ^[smartdocs-content/data-content-folder-conventions] --> |
| Pages in a chapter start with a two-digit number, beside an `index.md` landing page <!-- ^[smartdocs-content/data-content-folder-conventions] --> | `03-dependencies.md` <!-- ^[smartdocs-content/data-content-folder-conventions] --> |
| Each chapter's `metadata.yml` gives its menu label, icon and order <!-- ^[smartdocs-content/data-content-folder-conventions] --> | `order: 11` <!-- ^[smartdocs-content/data-key-order] --> |
| Names starting with `_` or `.` are left out of the menu <!-- ^[smartdocs-content/data-10] --> | `_evidence` <!-- ^[smartdocs-content/data-10] --> |

Leaving something out of the menu doesn't keep it private: a hidden file can still be published and requested. <!-- ^[smartdocs-content/data-13] --> The [article front matter reference](../06.00-reference/05-article-front-matter.md) lists the header fields a page can carry.

## 🖼️ Pictures and diagrams

Diagrams are written as text inside the page and drawn by the browser. <!-- ^[smartdocs-web-shared/code-mermaid-render,smartdocs-web-client/code-article-enhancement] --> Screenshots carry a hidden capture note, recording which picture it is and when it was taken, that the repository's scripts can read. <!-- ^[pe-artifacts/code-documentation-change-planning] --> A date in a caption, written "as of" followed by day, month and year, tells you the picture shows that day and may differ from what you see now. For the full caption rules, see the Figures section of the [documentation authoring criteria](https://github.com/diginsight/smartdocs/blob/main/.copilot/context/10.20-app-documentation/10.40-documentation-authoring-criteria.md). <!-- ^[pe-artifacts/code-artifact-composition] -->

## 🔎 How statements are kept truthful

The pages are written from evidence records: separate investigators record what the source shows, an author writes from those records, and a verifier checks the result without repairing it. That is the declared process; it isn't proof that every page has passed. <!-- ^[pe-artifacts/code-documentation-agents] -->

| What you may meet | What it means |
|---|---|
| A hidden comment naming a record, such as `code-01`, in the page source <!-- ^[pe-artifacts/code-documentation-review-fingerprints] --> | The statement before it points to an evidence record <!-- ^[pe-artifacts/code-documentation-review-fingerprints] --> |
| A verification stamp, a hidden block at the end of the page <!-- ^[pe-artifacts/code-documentation-review-fingerprints] --> | When the page was generated, from which records, and whether it has been verified <!-- ^[pe-artifacts/code-documentation-review-fingerprints] --> |
| A **Not established** note | Something nobody could settle from the available sources; don't assume either answer |
| "Declared" or "configured to" | A file says so; it isn't an observation of a running system |

The evidence records aren't part of a normal checkout, so you read the markers as a trail rather than follow them yourself. <!-- ^[smartdocs-content/data-10] --> The [repository documentation instructions](https://github.com/diginsight/smartdocs/blob/main/.github/instructions/repository-docs.instructions.md) hold the full rules.

## 🌐 Public references

These links are public and lead outside the documentation.

| Link | What you find |
|---|---|
| [SmartDocs repository](https://github.com/diginsight/smartdocs) | Source, workflows and these documents |
| [README](https://github.com/diginsight/smartdocs/blob/main/README.md) | A short introduction, the role provider switch and the navigation checks |
| [License](https://github.com/diginsight/smartdocs/blob/main/LICENSE) | The terms for this repository |
| [Releases](https://github.com/diginsight/smartdocs/releases) | Published releases, including the Desktop viewer |
| [Actions](https://github.com/diginsight/smartdocs/actions) | Build, publication and deployment runs |
| [Published documentation site](https://docs-testmc-app-itn-01.azurewebsites.net/) | The site the README points to |

## 🔗 Related

- [Maintain the documentation](../10.00-devops/09-maintain-the-documentation.md): how these pages are kept current
- [Glossary](01-glossary.md): terms used across these pages

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.40-doc-chapter-overview@2.4.1"
  evidence:
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/pe-artifacts/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
