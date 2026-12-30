---
title: "Session 1 amendment 1: dossier ownership and check commands"
description: "Corrects the evidence layout, records a format finding on existing pages, and binds the check rules to runnable commands."
publish: false
---

# Session 1 amendment 1

Issued 2026-12-30 by Session 0. It changes units `discover-registry` and `map-pages-and-slots`. `seed-bindings` is unaffected. Everything else in the brief stands.

## 1. One dossier per component and area

The dossier schema allows only `_evidence/{component-id}/{area}.md`. Don't plan `environments/`, `delivery/` or `security/` evidence folders. Existing record ids stay in their current files. Use this ownership in the registry and in the page map's `Dossiers` column:

| Session | Dossiers it refreshes or creates |
|---:|---|
| 2 | `smartdocs-web/code`, `smartdocs-web/configuration`, `smartdocs-web/data`; every applicable area of `smartdocs-authorization` |
| 3 | Every applicable area of `smartdocs-web-client`, `smartdocs-web-shared`, `smartdocs-content`, `metadata-checks`, `prerender-tool` and `sample-role-provider`; `desktop-installer` except `devops` |
| 4 | `smartdocs-web/environment` |
| 5 | `smartdocs-web/devops`, `desktop-installer/devops`, `pe-artifacts/code` |
| 6 | `smartdocs-web/security` |

**Example.** The page `src/docs/05.00-infrastructure/02-testmcdocs-environment.md` lists `smartdocs-web/environment`, `smartdocs-web/devops` and `smartdocs-web/configuration`, not a new `environments/` folder.

## 2. Existing pages: a format finding

All 45 existing pages show evidence markers such as `^[code-04]` to readers, 1,218 in total outside code. Current guidance requires hidden comments, and no existing stamp records its template. A script converts the markers, so treat this as mechanical:

- `update`: the page's evidence drifted, or its bound template changed enough to need a rewrite.
- `check`: only the marker conversion and stamp are needed.

Add a `Drift` note of at most twelve words to each existing page's row, for example `search and access missing from request flow`.

## 3. Figures

Use this shape in the check rules. The file name is the slot id.

```markdown
![The search overlay listing three matching pages](./images/sl-search-overlay.png)
<!-- capture: slot=sl-search-overlay; asset=images/sl-search-overlay.png; date=2026-12-30 -->

*The [search overlay](../06.00-reference/02-http-endpoints.md) listing three matching pages.*
```

A figure that cannot be captured leaves `<!-- capture-gap: slot=sl-search-overlay; missing=overlay capture; why=search index unavailable; date=2026-12-30 -->` beside its text.

## 4. Check rules are commands

Bind the rules to the run's checker, `tools/checks.py` in the state folder (a `smartdocs-docgen` folder under the local application-data folder). Refer to it by that role in the page map, never by a workstation path.

| Check | Command |
|---|---|
| `ownership-disjoint` | `checks.py map` |
| `dossier-anchors` | `checks.py dossiers <component folders>` |
| `figure-trace` | `checks.py pages <chapter folder>` |
| `disclosure-scan` | `checks.py disclosure <paths>` |
| `structure-check` | `checks.py pages src/docs`, then the metadata checker's `validate-tree` on a copy |

`checks.py map` reads the page-map tables by their `Page`, `State` and `Writer` columns, so keep those header names and write each page as a repository path in backticks. Run it before you finish.
