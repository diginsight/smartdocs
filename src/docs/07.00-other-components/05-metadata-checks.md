---
title: "Metadata checker"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, other-components]
description: "Check the metadata of a content folder before you publish it, and run the repository's verification checks."
source_sets:
  - entry-points
  - composition-root
---

# Metadata checker

The metadata checker is a command-line tool that tells you whether the `metadata.yml` files of a content folder are valid before you publish it. It also holds the repository's verification checks. <!-- ^[code-command-validate,code-command-line] -->

- **Priority**: 🟡 Tooling <!-- ^[_discovery:component-registry] -->
- **Path**: `eng/metadata-checks` <!-- ^[_discovery:component-registry] -->
- **Deployed**: no; `dotnet run` builds it when it's needed <!-- ^[devops-build-shape] -->

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [⚙️ What it does](#what-it-does)
- [▶️ How it is used](#how-it-is-used)
- [🧾 Commands and options](#commands-and-options)
- [🖥️ A typical run](#a-typical-run)
- [📦 Outputs](#outputs)
- [⚠️ What can go wrong](#what-can-go-wrong)
- [🔗 Dependencies](#dependencies)

## 🎯 Purpose

It validates a content tree and hosts the repository's verification checks. <!-- ^[_discovery:component-registry] -->

- **Derived from**: entry-point analysis of `Program.cs` and the publication workflow <!-- ^[_discovery:component-registry] -->

## ⚙️ What it does

It validates a whole content folder or one `metadata.yml` file, and reports what a space's root file declares. <!-- ^[code-command-validate,code-command-describe-space] --> Its other commands test or measure the product's own code. <!-- ^[code-command-line] -->

## ▶️ How it is used

The `03 · Publish docs content` workflow runs `validate-tree` on the staged content and stops the publication, before cloud sign-in, when it fails. <!-- ^[devops-ci-validate-tree] --> It also runs `describe-space` to identify the space it publishes to. <!-- ^[devops-ci-describe-space] --> As the workflows are defined, the checker gates publication, not merging. <!-- ^[devops-no-pr-gate] --> You run the test and measurement groups by hand. <!-- ^[devops-hand-only-groups] -->

## 🧾 Commands and options

You need the [.NET 10 software development kit (SDK)](../02.00-getting-started/02-run-smartdocs-locally.md#prerequisites). <!-- ^[devops-build-shape] --> Run from the repository root, and put `dotnet run --project eng\metadata-checks\MetadataChecks.csproj --` before each command. <!-- ^[code-repository-root,code-command-line] -->

| Command | Use it when | Result |
|---|---|---|
| `validate-tree src\docs` <!-- ^[code-command-line] --> | Before you publish a content folder <!-- ^[devops-ci-validate-tree] --> | A `PASS:` line, or the problems found <!-- ^[code-command-validate] --> |
| `validate-tree src\docs --require-access` <!-- ^[code-command-line] --> | The content root must declare an access policy <!-- ^[code-command-validate] --> | Fails when the root policy is missing <!-- ^[code-command-validate] --> |
| `validate-file src\docs\metadata.yml --root` <!-- ^[code-command-line] --> | You edited one file; `--root` treats it as the content root's file <!-- ^[code-command-validate] --> | A `PASS:` line, or the problem <!-- ^[code-command-validate] --> |
| `describe-space src\docs\metadata.yml` <!-- ^[code-command-line] --> | You want to see what a root file declares <!-- ^[code-command-describe-space] --> | One JavaScript Object Notation (JSON) line per file; fails unless every file is valid <!-- ^[code-command-describe-space] --> |

The next commands check the product itself, not your content.

| Command | Use it when you changed | Result |
|---|---|---|
| `test` <!-- ^[code-command-line] --> | Metadata, access, search or stored renderings <!-- ^[code-group-test] --> | Runs the metadata, access, search, prerender and navigation regression checks; `test-navigation` and `test-login` run on their own <!-- ^[code-group-test] --> |
| `test-metadata`, `test-prerender`, `test-search` <!-- ^[code-command-line] --> | Metadata, stored renderings, or search <!-- ^[code-group-metadata,code-group-prerender,code-group-search] --> | The checks for that area only <!-- ^[code-group-metadata,code-group-prerender,code-group-search] --> |
| `test-authorization`, `test-login` <!-- ^[code-command-line] --> | Role providers or the sign-in entry <!-- ^[code-group-authorization,code-group-login] --> | A `PASS:` line with the number of assertions <!-- ^[code-group-authorization,code-group-login] --> |
| `test-navigation` <!-- ^[code-command-line] --> | Navigation or article previews <!-- ^[code-group-navigation] --> | Navigation and regression checks <!-- ^[code-group-navigation] --> |
| `test-blob-recovery` <!-- ^[code-command-line] --> | How several hosts recover when they read Blob storage <!-- ^[code-group-blob-recovery] --> | Needs a storage emulator and local ports, then ends; with `--serve` it keeps both hosts running <!-- ^[devops-hand-run-needs,code-group-blob-recovery] --> |
| `measure-search 1000` <!-- ^[code-command-line] --> | You want search size and timing figures <!-- ^[code-group-search] --> | Build time, sizes, memory and query timings for synthetic articles <!-- ^[code-group-search] --> |
| `test-document-telemetry`, `measure-document-telemetry` <!-- ^[code-command-line] --> | Document telemetry <!-- ^[code-group-telemetry] --> | Checks of what is recorded and exported <!-- ^[code-group-telemetry] --> |

## 🖥️ A typical run

Check a content folder:

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj `
  -- validate-tree <content-folder>
```

```text
PASS: canonical metadata validated under '<content-folder>'.
```

*A clean run of the metadata checker on a local copy (as of 30/12/2026).*

When a file is wrong, the output names the file and the problem. <!-- ^[code-command-validate] --> In this sample, the root file spells `access.requires` as `require`:

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj `
  -- validate-tree <content-folder>
```

```text
<content-folder>\metadata.yml: Unknown key 'require' in 'access'.
```

*A failing run on a small local sample (as of 30/12/2026).*

## 📦 Outputs

A successful validation prints a `PASS:` line; problems go to standard error. <!-- ^[code-command-validate] --> The checker returns exit code 0 on success, 1 when validation or a check fails, and 2 for arguments it doesn't recognize. <!-- ^[code-exit-codes] -->

## ⚠️ What can go wrong

- **A pass isn't a full content review.** The checker reads `metadata.yml` files and doesn't check article front matter. <!-- ^[code-command-validate] -->
- **A misspelled top-level key passes.** Write `acces` instead of `access` and the key is skipped, so it adds no restriction. <!-- ^[security-access-misspelled-section] --> Set `space.access-file-required: true` to hide the space when its policy is missing. <!-- ^[security-access-misspelled-section] -->
- **A mistyped command does nothing.** The checker prints a usage line that lists the commands. <!-- ^[code-command-line] -->

## 🔗 Dependencies

| Depends on | For |
|---|---|
| `smartdocs-web` <!-- ^[_discovery:application-project-dependencies] --> | The code under check <!-- ^[devops-build-shape] --> |
| `sample-role-provider` <!-- ^[_discovery:application-project-dependencies] --> | The role provider loading checks <!-- ^[code-group-authorization] --> |

- [Content publish checks](../08.00-validation/02-content-publish-checks.md)
- [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md)
- [Unified metadata contract](../06.00-reference/08-unified-metadata-contract.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.50-doc-component-minor@1.3.0"
  evidence:
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
