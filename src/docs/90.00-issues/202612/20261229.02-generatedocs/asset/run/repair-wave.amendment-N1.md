---
title: "Repair wave amendment N1"
description: "How each writing session repairs the defects that the two independent reviews found, with the decisions that settle open points."
publish: false
---

# Repair wave amendment N1

Two independent reviewers opened all 85 pages, looked at every screen, and checked claims against source. Each writer now repairs its own pages once, and Session 0 retests the result. Your brief's write set, checks and authority stay the same. Target: 20 minutes, at most three delegate runs, with a delegate for each group of pages if that is faster.

## What to repair

| Your session | Your defects |
|---|---|
| 8, 9, 10, 14 | Rows with your number in the `Owner` column of [rendered-review-1.md](rendered-review-1.md) |
| 11, 12, 13, 14 | Rows with your number in the `Owner` column of [rendered-review-2.md](rendered-review-2.md) |

1. **Fix every blocker and every major defect.** The reviewer's suggestion is a proposal: use better words if you have them, but solve what the reader runs into.
2. **Fix the minor ones too**, unless the fix makes the page longer without helping its reader. Skip those and list them.
3. **Confirm before you change a fact.** You may open the source or workflow file that a row names. If the row is wrong, leave the page and say why.
4. **Where a row asks for something nobody can settle**, tell the reader what to do instead of adding a gap note.
5. **Don't let a page grow.** Replace weak text rather than adding beside it. A table row or a link is often enough.

## Decisions

| Topic | Decision |
|---|---|
| Code that scrolls sideways | The site shows about 88 characters per line. `checks.py pages` now names longer code lines. Break JSON over several lines, break long PowerShell commands with a backtick, and shorten log output by replacing columns the reader doesn't need with `…`; say in the caption that columns were left out. The line a reader must wait for has to be visible. |
| `Open in SmartDocs` on Windows 11 | Right-click the folder or file, select **Show more options**, then **Open in SmartDocs** (devops/client/README.md). |
| What `test` runs | The metadata, access, search and prerender checks, and the navigation regression checks. `test-navigation` and `test-login` run on their own. |
| Publishing another folder | The source folder replaces the space's whole stored content. Name the matching space whenever you change the folder. Say this wherever `source-path` appears. |
| Notification key | "Set a notification key for every hosted site; requests to refresh its content must then present it." Drop every form of "once a value is configured", "when supplied" and "optional". |
| Folder that doesn't exist yet | If a space's folder is missing when the host starts, the host logs a warning, never watches the folder, and new pages stay missing until a restart. Record: `smartdocs-web/code-live-watch-missing-root`. |
| Packages on a fresh clone | All locked packages were on the public gallery on 30 December 2026, so a normal build restores them. `eng\Download-Dependencies.cmd` is needed only when a version hasn't reached the gallery yet. Say it as a fallback, not as a first step. |
| Mermaid licence | The version is 11.17.2 and its package declares MIT. The notices file covers the libraries inside the bundle; Mermaid's own licence text isn't in the repository. |
| Links to a work item | Link a dated validation record, not a plan or an analysis. If only a plan holds a figure, name the date and the figure without a link, or leave it out. |
| Diagrams with small text | Lay the diagram out top to bottom, shorten labels, or split it. |

## Finish

1. Run both checks on your chapters. They must end with 0 findings.
2. Serve a fresh copy, run the render check with `--shots --full`, and look at every page you changed.
3. Log `done` for your unit with counts: fixed by severity, skipped, and rejected with the reason. Log a new `end` event.
