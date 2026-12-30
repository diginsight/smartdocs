---
title: "Prerender tool"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, other-components]
description: "Render Markdown pages and build search data ahead of publication."
source_sets:
  - entry-points
  - composition-root
---

# Prerender tool

The prerender tool renders Markdown pages and builds a search index ahead of time, into a local output folder. Run it to see which pages render, or to prepare that data for publication. <!-- ^[code-generate-output,code-search] -->

- **Priority**: 🟡 Tooling <!-- ^[_discovery:component-registry] -->
- **Path**: `eng/prerender` <!-- ^[_discovery:component-registry] -->
- **Deployed**: no; it's a console project outside the application solution <!-- ^[devops-build-shape] -->

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [⚙️ What it does](#what-it-does)
- [▶️ How it is used](#how-it-is-used)
- [🧾 Commands and options](#commands-and-options)
- [🖥️ A typical run](#a-typical-run)
- [📦 Outputs](#outputs)
- [⚠️ What can go wrong](#what-can-go-wrong)
- [🔗 Dependencies](#dependencies)
- [🕳️ Open questions](#open-questions)

## 🎯 Purpose

It renders staged Markdown and builds search data before publication. <!-- ^[_discovery:component-registry] --> It renders through the same code that a host uses on demand. <!-- ^[code-shared-renderer] -->

- **Derived from**: entry-point analysis of `Program.cs` <!-- ^[_discovery:component-registry] -->

## ⚙️ What it does

It has three commands: one prints the renderer's version id, one renders pages, and one builds the search index. <!-- ^[code-command-line,code-pipeline,code-generate-output,code-search] -->

## ▶️ How it is used

You run it from the command line; no public workflow runs it. <!-- ^[devops-workflow-absence,code-command-line] -->

## 🧾 Commands and options

With the [.NET 10 software development kit (SDK)](../02.00-getting-started/02-run-smartdocs-locally.md#prerequisites) installed, put `dotnet run --project eng\prerender\Prerender.csproj --` before each command. <!-- ^[devops-build-shape,code-command-line] -->

| Command | Use it when | Result |
|---|---|---|
| `pipeline` <!-- ^[code-command-line] --> | You need the renderer's version id, for example `p2-markdig-0.45.0.0` <!-- ^[code-pipeline] --> | Prints the id <!-- ^[code-pipeline] --> |
| `generate --source src\docs --list names.txt --out out` <!-- ^[code-command-line] --> | You want stored renderings <!-- ^[code-render-per-page] --> | A `.render` file per rendered page, plus `generated.json` <!-- ^[code-render-per-page,code-generate-output] --> |
| `search --source src\docs --list names.txt --out out --settings search.json` <!-- ^[code-command-line] --> | You want the search index <!-- ^[code-search] --> | `index.sqlite`, `index.sqlite.gz` and `artifact.json` <!-- ^[code-search] --> |

The names file (`names.txt`) lists paths relative to `--source`, one per line: <!-- ^[code-generate-arguments] -->

```text
metadata.yml
index.md
<folder>/metadata.yml
<folder>/<page>.md
```

List the `metadata.yml` files too: `search` applies a folder's label, order, and `hidden` setting only from listed files. <!-- ^[code-search] --> `generate` keeps only `.md` and `.qmd` names and ignores other lines without a warning. <!-- ^[code-generate-arguments] -->

The settings file for `search` needs all four keys: <!-- ^[code-search] -->

```json
{
  "spaceId": "<space-id>",
  "routeBase": "/<mount>",
  "mounts": [],
  "assetFolders": []
}
```

Use `/` as `routeBase` for a root-mounted space, list other spaces' mount paths in `mounts`, and list extra asset folder names, which aren't searched, in `assetFolders`. <!-- ^[code-search] -->

Options change what these commands do.

| Option | Effect | Example |
|---|---|---|
| `--route-base` (`generate`) | Sets the mount path that links are built for; a stored rendering belongs to one mount <!-- ^[code-shared-renderer,code-command-line] --> | `--route-base /docs` <!-- ^[code-command-line] --> |
| `--min-source-bytes` (`generate`) | Leaves smaller articles to on-demand rendering <!-- ^[code-generate-arguments] --> | `--min-source-bytes 2000` <!-- ^[code-command-line] --> |
| `--render-dir` (`search`) | Reuses renderings you already generated <!-- ^[code-search] --> | `--render-dir out` <!-- ^[code-search] --> |

## 🖥️ A typical run

First, ask for the pipeline id:

```powershell
dotnet run --project eng\prerender\Prerender.csproj -- pipeline
```

```text
p2-markdig-0.45.0.0
```

*The renderer's pipeline id in a local build (as of 30/12/2026).*

Then render the pages listed in the names file:

```powershell
dotnet run --project eng\prerender\Prerender.csproj -- generate `
  --source <content-folder> --list <names-file> --out <output-folder>
```

```text
Pipeline p2-markdig-0.45.0.0: 45 rendering(s), 0 below the size threshold, 0 failed.
```

*A local run over a sample copy of 45 pages (as of 30/12/2026).*

## 📦 Outputs

`generate` puts renderings under `.smartdocs/render/<pipeline>/` in the output folder and uploads nothing. <!-- ^[devops-generate-output] --> Its `generated.json` lists generated, below-threshold, and failed pages. <!-- ^[devops-generate-output] --> `search` prints article, passage, and compressed byte counts. <!-- ^[code-search] -->

## ⚠️ What can go wrong

- **A successful exit can hide failed pages.** `generate` warns about each page it can't render and still exits 0, so read the `failed` count. <!-- ^[code-exit-codes,code-generate-output] -->
- **Exit code 2** means wrong usage, such as a missing option or a negative size. <!-- ^[code-exit-codes] -->
- **Exit code 1** prints `Prerender failed: …` for an input, access, data, or database error. <!-- ^[code-exit-codes] -->

## 🔗 Dependencies

| Depends on | For |
|---|---|
| `smartdocs-web` <!-- ^[_discovery:application-project-dependencies] --> | Rendering and index building <!-- ^[code-shared-renderer,code-search] --> |

- [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md)
- [Metadata checker](05-metadata-checks.md), whose `test-prerender` group checks the rendering code, not this command line <!-- ^[devops-library-check] -->

## 🕳️ Open questions

> **Not established** (30/12/2026): whether the private publisher script runs `generate` or `search` during publication, so don't assume that publishing prepares these files for you. <!-- ^[gap] -->

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.50-doc-component-minor@1.3.0"
  evidence:
    - {dossier: "_evidence/prerender-tool/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/devops.md", observed: "2026-12-30"}
  gates: "pass-with-gaps"
  open_gaps: 1
-->
