---
title: "Signals — SmartDocs documentation run"
author: "GitHub Copilot"
date: "2026-12-30"
categories: [signals, documentation]
description: "Work that surfaced while the SmartDocs documentation was written and was never part of its goal, in order of priority, each record complete enough to start from."
publish: false
---

# Signals — SmartDocs documentation run

The goal of this work item is to describe SmartDocs as it is. Writing the [documentation](./01-generate-smartdocs-documentation.plan.md) also showed work that belongs elsewhere: in the product, its delivery, the reusable guidance, and two package repositories. Each record below can be carried to its target without this work item.

The [findings register](./asset/run/findings-register.md) lists the evidence in one place. Security findings aren't here; the owner has them outside the repository.

## 📚 Table of contents

- [📡 Signals](#signals)
- [🧭 Reusable guidance](#reusable-guidance)
- [🧩 Product and delivery](#product-and-delivery)
- [📦 Other repositories and routed work](#other-repositories-and-routed-work)

## 📡 Signals

Swept on 30 December 2026. The order is the priority; the number in an identifier is only its name. The target is `diginsight/smartdocs` unless the record names another one. No existing work was found for a pending signal unless its record says so. Source lines are those of commit `5f1ba91`.

| Order | Id | Kind | Relevance, actionability | State |
|---|---|---|---|---|
| 1 | `SIG-1-image-folder-name` | artifact-defect | high, ready | pending |
| 2 | `SIG-2-heading-link-rule` | artifact-defect | medium, ready | pending |
| 3 | `SIG-4-start-after-numbers` | artifact-defect | medium, ready | pending |
| 4 | `SIG-3-gap-before-search` | artifact-defect | medium, bounded | pending |
| 5 | `SIG-5-plan-size-target` | artifact-defect | low, bounded | pending |
| 6 | `SIG-6-hosting-path` | investigation-lead | high, open | pending |
| 7 | `SIG-7-stale-stored-renderings` | investigation-lead | medium, ready | pending |
| 8 | `SIG-8-live-reconnect` | investigation-lead | medium, ready | pending |
| 9 | `SIG-9-pull-request-check` | investigation-lead | medium, ready | pending |
| 10 | `SIG-10-mermaid-licence` | investigation-lead | medium, ready | pending |
| 11 | `SIG-11-client-package-feed` | investigation-lead | medium, ready | pending |
| 12 | `SIG-12-missing-folder-watch` | investigation-lead | medium, bounded | pending |
| 13 | `SIG-13-metadata-typos` | investigation-lead | medium, bounded | pending |
| 14 | `SIG-14-publication-guard` | investigation-lead | medium, bounded | pending |
| 15 | `SIG-15-small-surprises` | investigation-lead | low, ready | pending |
| 16 | `SIG-16-guidance-leftovers` | investigation-lead | low, ready | pending |
| 17 | `SIG-17-package-licence-line` | upstream-feedback | low, ready | pending |
| — | `SIG-18-failed-deployment` | investigation-lead | — | routed → `PL-10-docs-plan-capacity` |

One less defined signal, `SIG-19-learning-hub-links`, is on [Other signals](./03-other-signals.md).

## 🧭 Reusable guidance

### `SIG-1-image-folder-name` — the capture skill and the repository name different image folders

- **Goal:** Pictures land in the folder this repository expects.
- **Scope:** Three lines of `.github/skills/evidence-capture/SKILL.md` (59, 78 and 81) fix the folder name `assets/`. The root instructions, `AGENTS.md:48`, say `images/`.
- **Why it matters:** A session that follows the skill breaks the repository rule, and the other way round.
- **Relevance and actionability:** High, because the skill contradicts the root instructions; ready, because the lines are known.
- **Strategy:** The skill takes the folder name from the documentation configuration, which already holds local layout decisions, and keeps `assets/` for repositories that don't set one.

### `SIG-2-heading-link-rule` — no rule says how the target site forms heading links

- **Goal:** Contents lists work on the site where the pages are published.
- **Scope:** The documentation rules require emoji headings and a contents list (`.copilot/context/10.20-app-documentation/30.40-verification-gates.md:76`). GitHub links `## 🎯 Goal` as `#-goal`; SmartDocs links it as `#goal`.
- **Why it matters:** 234 links in old and new pages led nowhere while every check on the Markdown passed.
- **Relevance and actionability:** Medium, because it affects every page with a contents list; ready, because the two forms are known.
- **Strategy:** The documentation configuration states the form its site uses, and the link check compares links with the headings of the rendered page.

### `SIG-4-start-after-numbers` — the plan tools read any number as a session

- **Goal:** A start condition can hold a time or a count without creating a dependency.
- **Scope:** `session_predecessors` in `scripts/pe/plan_lint.py:870` takes every number in the **Starts after** cell as a session, except after the word "plan".
- **Why it matters:** "2, at least 4 hours before the release" also waits for Session 4. The reader and the tools then disagree about the order.
- **Relevance and actionability:** Medium, because it changes when sessions start; ready, because one function decides it.
- **Strategy:** Accept a plain list of numbers, or numbers after "Session", and report any other number. The example above can serve as a test case.

### `SIG-3-gap-before-search` — a writer can record a gap that another evidence file fills

- **Goal:** A page says "Not established" only when no evidence answers the question.
- **Scope:** The writer agent in `.github/agents/10.20-app-documentation/` works from the evidence files named in its brief and doesn't investigate. When that list is too short, it follows its rule and records a gap.
- **Why it matters:** In this run several pages first claimed not to know facts that a neighbouring file already held. It took correction messages to remove them.
- **Relevance and actionability:** Medium, because false gaps make the documentation look weaker than it is; bounded, because the rule must not turn writers into investigators.
- **Strategy:** Before recording a gap, the writer searches all evidence files of the repository and names that search in the gap.

### `SIG-5-plan-size-target` — the plan size warning ignores the number of sessions

- **Goal:** The size warning means something for a large coordinated plan.
- **Scope:** `scripts/pe/plan_lint.py:28` sets one target of 2,000 words and one limit of 3,000 for every plan.
- **Why it matters:** A plan for 17 sessions stayed above the target after repeated trimming. A warning that never goes away is no longer read.
- **Relevance and actionability:** Low, because work isn't blocked; bounded, because the right numbers need a decision.
- **Strategy:** Let the target grow with the number of session rows, and keep a fixed limit.

## 🧩 Product and delivery

### `SIG-6-hosting-path` — nobody outside the project can host a site from the public repository

- **Goal:** A person with an empty cloud subscription can follow the guide to a site that answers.
- **Scope:** Two pieces are missing: the publisher scripts that `.github/workflows/00.BuildSmartDocsWeb.yml:113` takes from a private repository, and a definition of the cloud resources and role assignments.
- **Why it matters:** [Host a site and publish to it](../../../02.00-getting-started/05-host-and-publish.md) is the only newcomer path that ends with "Not established".
- **Relevance and actionability:** High, because the hosting guide can't be completed without it; open, because the owner has to decide what may become public.
- **Strategy:** The decision about the scripts comes first. The guide is finished when someone who didn't write it can follow it to the end.

### `SIG-7-stale-stored-renderings` — an edited article can keep showing its old text

- **Goal:** A stored rendering is used only for the Markdown it was made from.
- **Scope:** Content read from a folder with stored renderings turned on. `RenderedArtifacts.Matches` (`src/Diginsight.SmartDocs.Web/ContentSources/RenderedArtifacts.cs:151`) compares renderer, key and folder, not the source. The stored header already holds the source length and hash, and the path for sealed Blob releases compares them (`BlobContentSource.cs:157`).
- **Why it matters:** After an edit the old page can come back, and removing the stored file isn't noticed until the article is refreshed or the host restarts. With write-back on, a local host creates these files while you read.
- **Existing work:** the [prerendering plan](../20261203.02-optimizations/02-prerendering-optimization.plan.md) covers published Blob content only.
- **Relevance and actionability:** Medium, because the feature is off by default; ready, because the comparison exists.
- **Strategy:** Use the same comparison for folders. A check that edits a file after its rendering was stored, and expects the new text, proves it.

### `SIG-8-live-reconnect` — an open page stops updating after a longer outage

- **Goal:** An open tab catches up after any outage.
- **Scope:** `src/Diginsight.SmartDocs.Web.Client/NavHubClient.cs:44` uses the library's default retries, which end after about 40 seconds.
- **Why it matters:** After a deployment or a network break, readers keep an old menu and old pages until they reload.
- **Relevance and actionability:** Medium, because live updates are a promised feature; ready, because it's one retry setting.
- **Strategy:** Keep retrying at a slow, slightly random pace, so that many tabs don't return at the same moment.

### `SIG-9-pull-request-check` — nothing checks a change before it reaches `main`

- **Goal:** A change that doesn't build, or breaks the metadata, is visible before it's merged.
- **Scope:** None of the five workflows in `.github/workflows/` starts on a pull request, and none runs the regression checks of `eng/metadata-checks`.
- **Why it matters:** A broken change is found when a site is deployed, or not at all.
- **Relevance and actionability:** Medium, because every change is exposed; ready, because the commands exist and are documented under [Metadata checker](../../../07.00-other-components/05-metadata-checks.md).
- **Strategy:** One workflow on a hosted runner, without secrets, that builds the solution, validates `src/docs` and runs the checks.

### `SIG-10-mermaid-licence` — the bundled Mermaid file comes without its licence text

- **Goal:** Every bundled library ships with its licence text.
- **Scope:** `src/Diginsight.SmartDocs.Web/wwwroot/js/mermaid.bundle.mjs.LEGAL.txt` names the libraries inside the bundle, but not the licence of Mermaid itself.
- **Why it matters:** The notice is incomplete in every copy of the product.
- **Relevance and actionability:** Medium, because it concerns every published copy; ready, because the text is available from the project.
- **Strategy:** Add the text to the notice file, and to the step that creates the bundle, so the next update keeps it.

### `SIG-11-client-package-feed` — the installer's packages can't be restored from the public registry

- **Goal:** Anyone can restore the packages of the desktop installer.
- **Scope:** `devops/client/package-lock.json` points every package at a feed other than the public npm registry.
- **Why it matters:** A contributor without access to that feed may not be able to work on the installer.
- **Relevance and actionability:** Medium, because the repository is public; ready, because one command creates the file again.
- **Strategy:** Create the lock file against the public registry, and compare names and versions with the current one.

### `SIG-12-missing-folder-watch` — a folder created after the start is never watched

- **Goal:** Content that appears later becomes visible without a restart.
- **Scope:** `src/Diginsight.SmartDocs.Web/Navigation/FileSystemContentWatcher.cs:45` writes a warning and stops when a content folder doesn't exist at start. Reproduced on 30 December 2026.
- **Why it matters:** A newcomer who starts the host before creating the folder sees an empty site, and the only hint is a line in the log.
- **Relevance and actionability:** Medium, because it hits people on their first try; bounded, because waiting for the folder and refusing to start are both reasonable.
- **Strategy:** Choose one behaviour, then change the troubleshooting rows that describe today's.

### `SIG-13-metadata-typos` — a misspelled section is accepted in silence

- **Goal:** An author hears about a misspelled name before publishing.
- **Scope:** The parser ignores unknown top-level names on purpose, so newer files stay readable (`src/Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs:117`). `validate-tree` therefore accepts `acces:` and `lable:`. It doesn't read article front matter either.
- **Why it matters:** A misspelled `access` section restricts nothing. The pages warn about it, but no tool does.
- **Relevance and actionability:** Medium, because it can leave content open by mistake; bounded, because the tolerance has to stay.
- **Strategy:** `validate-tree` prints a warning for unknown names that are close to a known one, and still ends with success.

### `SIG-14-publication-guard` — one wrong input can empty most of a site

- **Goal:** A publication never removes far more than its author expects.
- **Scope:** `.github/workflows/03.PublishDocsContent.yml` mirrors the source folder. With a narrower `source-path` (line 57) and the default space (line 79), it deletes everything else that space had stored (line 603).
- **Why it matters:** The run ends green, and readers lose pages until the next full publication.
- **Relevance and actionability:** Medium, because it needs a manual mistake; bounded, because the right limit has to be chosen.
- **Strategy:** Require `space-id` whenever `source-path` isn't the default, or stop above a set share of deletions unless the run confirms it.

### `SIG-15-small-surprises` — eight small behaviours and leftovers

- **Goal:** Newcomers and contributors stop tripping over small things.
- **Scope:** Each of these is a small change of its own:

  | Behaviour | Where |
  |---|---|
  | `> [!NOTE]` blocks have no box or colour, so they hardly stand out | No style for them in `src/` |
  | A folder with only a draft `index.md` stays in the menu | `Navigation/DynamicNavBuilder.cs:248` |
  | The first search of a new folder asks for **Retry** | Seen on a local run |
  | `Site:NotFoundPath` has no reader in the source | `Sites/SiteOptions.cs:17` |
  | `dotnet run` doesn't apply the launch profile `https - Testmc`, because it holds comments | `Properties/launchSettings.json` |
  | Desktop mode from an unpublished build has no styles | Seen on a local run |
  | 15 renderings of an earlier renderer version are committed | `src/docs/.smartdocs/render/` |
  | `.playwright-mcp/` isn't ignored by Git | `.gitignore` |

- **Why it matters:** Each one costs someone a few minutes, and several need a sentence of explanation on a page.
- **Relevance and actionability:** Low, because nothing breaks; ready, because each place is known.
- **Strategy:** Take them one at a time, and remove the sentence that explains the old behaviour from the documentation.

### `SIG-16-guidance-leftovers` — leftovers that check nothing, always fail or lead nowhere

- **Goal:** A guidance check that ends with an error means a new problem.
- **Scope:**

  | Leftover | Where |
  |---|---|
  | Two scripts look for `*.metadata.yml`; the repository has 308 `*.metadata.md` files and none of the other kind | `.copilot/scripts/check-stale-validations.ps1:56`, `validate-metadata.ps1:117` |
  | The companion check always ends with exit code 1: 87 old change logs under `.copilot/legacy` and one duplicate identifier | `python scripts/pe/doc_metadata.py check` |
  | A structure page links a folder that no longer exists | `.github/00.00-repository-structure.md:5` and `:35` |

- **Why it matters:** A check that always fails, or never looks, hides the next real problem.
- **Relevance and actionability:** Low, because the current checks are separate; ready, because each place is known.
- **Strategy:** Retire what has a successor, and let the companion check skip the legacy folder.

## 📦 Other repositories and routed work

### `SIG-17-package-licence-line` — Diginsight packages name another company in their licence

- **Goal:** The licence file of each package names its own copyright holder.
- **Scope:** `LICENSE.md` in the packages `Diginsight.Core`, `Diginsight.Diagnostics` and `Diginsight.SmartCache`, version 3.8.0.2, says "Copyright (c) 2011-2017 GitHub Inc."
- **Why it matters:** Anyone who lists the licences of their dependencies copies a wrong name.
- **Target:** `diginsight/telemetry` and `diginsight/smartcache`.
- **Relevance and actionability:** Low, because the licence type isn't affected; ready, because it's one line.
- **Strategy:** Correct the line in the source of the packages; the next release carries it.

### `SIG-18-failed-deployment` — a deployment that fails its last check stays in place

- **Goal:** A failed deployment is noticed, and the site returns to the version that worked.
- **Scope:** `.github/workflows/00.BuildSmartDocsWeb.yml` has no slot, backup or restore step, and no workflow reports a failure beyond GitHub's own notifications.
- **Why it matters:** The site stays on a failing build until someone corrects it.
- **Existing work:** `PL-10-docs-plan-capacity` in the [first implementation plan](../../202608/20260815.01-smartdocs-firstimpl/01-smartdocs-web-convergence.plan.md) already holds the plan upgrade that would allow deployment slots.
- **State:** routed → `PL-10-docs-plan-capacity`. Its priority is set there.

<!--
article_metadata:
  filename: "02-signals.md"
  created: "2026-12-30"
  last_updated: "2026-12-30"
-->
