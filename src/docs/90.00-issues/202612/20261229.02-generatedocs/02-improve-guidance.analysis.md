---
title: "Why the first SmartDocs pages needed another reader pass"
description: "Compare the first documentation delivery with the owner's revisions and trace missing product messages and pictures back to the writing process."
analysis_status: current
remediation_status: not-started
documentation_status: pending
last_verified_at: "2026-12-30"
goal: "Identify how documentation creation could have caught the SmartDocs chapter and illustration corrections before handoff."
scope:
  covers: ["Generation and editorial follow-ups", "Chapter focus and tone", "Concept illustrations at chapter openings and pictures within steps", "Reviewable changes to shared guidance"]
  excludes: ["Product appearance and settings changes", "Changing guidance or reader pages now", "Publishing, deployment and product fixes"]
boundaries: ["Keep product claims local and qualified.", "Use public-safe evidence and distinguish completed work from requests."]
success_criteria:
  - "revision-trace: Separate initial delivery, committed changes, working edits and outstanding requests by chapter."
  - "reader-fit: Contrast chapter voices and show where a newcomer needs an opening illustration, a step result or an input/output comparison."
  - "prevention: Map each failure to an earlier decision, responsible artifact and falsifiable check in the companion plan."
rationales: []
decisions:
  - {id: editorial-scope, decision: "Limit the comparison to editorial choices that affect understanding.", reason: "The owner narrowed the review to content, focus, tone and useful pictures.", impact: [scope, success_criteria], by: user, state: active, date: "2026-12-30", evidence: "#request"}
severity: medium
component: "Repository documentation creation"
framework: "GitHub Copilot"
domain: prompt-engineering
categories: [issue, analysis, documentation]
request: "#request"
work_item_id: "20261229.02-generatedocs"
author: "GitHub Copilot"
date: "2026-12-30"
publish: false
---
# Why the first SmartDocs pages needed another reader pass

The first Home page told readers they could search Markdown without building a site. It mentioned Desktop and automatic refresh, but didn't lead with what sets SmartDocs apart. The [repository introduction](../../../../../README.md) already named **hyper-scale, dynamic, multisource Markdown rendering**. The follow-up turned those labels into reasons to choose SmartDocs.

## 📚 Table of contents

- [Decision brief](#decision-brief) · [Request](#request) · [Description](#description)
- [Context information](#context-information) · [Analysis](#analysis) · [Reproduction steps](#reproduction-steps)
- [Solution proposed](#solution-proposed) · [Additional information](#additional-information) · [Resolution status](#resolution-status)
- [Documentation closure](#documentation-closure-todo) · [Lessons learned](#lessons-learned) · [References](#references)

## 🧭 Decision brief

**The missing check was upstream.** The team could account for each planned picture without accounting for each idea a reader needed to see. The same happened with messages: the plan assigned somebody to write Home, but didn't name the product claims that Home had to explain.

**Target picture.** A writer explaining a space first shows how one folder becomes a named collection. Before explaining all the settings, the writer shows which title wins when two files disagree. A reviewer can point to the winning value and explain why. A generic screenshot of the collection can't answer that question.

The choices differ in what the next run can catch:

| Approach | Cost | What it catches or misses |
|---|---|---|
| Keep the local picture note | Lowest | Helps a writer who sees it. Doesn't tell discovery which claims or screens to collect. |
| Require more pictures per page | More captures and maintenance | Still accepts the wrong screen. Penalizes useful text-only pages. |
| **Map reader questions to evidence before writing** | Extend the existing map, briefs, and review | Exposes a missing claim or state while somebody can still collect it. Preserves useful text alternatives. |

**Recommendation:** Use the third option in the [implementation plan](./02-improve-guidance.plan.md). At the start of a chapter, show what the main idea means. Inside a procedure, show what just happened before telling the reader to continue. These are separate decisions, even when both concern the same screen.

## 💬 Request

December 30, 2026. The two workstation prefixes are omitted for public handling. The original conversation retains the exact paths.

> look at the session
> 20261229.02-generatedocs
>
> that was used to generate the documentation for smartdocs repository
>
> after completion a few improvements were requested by the user to correct style and messages for the individua chapters
>
> in general for better focus on the repository goal and user understandability, by adding images for clarification where possible
>
> please investigate the case
> understand what changes were done after documentation creation
> understand how the guidance could be improved to ensure such details could have been cought upfront
>
> create an analysis and plan that we can review and execute to update the guidance for documentation creation
>
> `02-improve-guidance.analysis.md`  
> `02-improve-guidance.plan.md`

**Scope clarification, December 30, 2026.** The owner excluded product appearance changes and specified:

> only  consider changes about content, focus and tone and understandability
> (eg use of images in steplists and use of images at the beginning of chapters for illustration of concepts)
>
> are the analysis and plan clear, unambiguous and actionable?
> in case yes please make the plan actionable so that we can start with the first session

## 📝 Description

The [original request](./01-generate-smartdocs-documentation.analysis.md#request) called for complete documentation and real images. The first delivery included both. The owner then asked for a different emphasis, more context around actions, and immediate illustrations of major concepts. These are different problems: **what matters**, **where to look**, and **what changed because of my input**.

## 🔍 Context information

The cut-off is the first completion response in `20261229.02-generatedocs`, not the latest wording of its closing report. Turn numbers below count the main conversation from one. The comparison uses local Git history and the working files on December 30, not a live site.

| Evidence point | What it establishes |
|---|---|
| `5f1ba91`, the original plan's verified basis | [README](../../../../../README.md), line 3, already named hyper scale, dynamic, and multisource Markdown rendering. The line dates to `0307238`. It establishes intent, not capacity. |
| Turn 6 and `6e8fd65` (first implementation) | A coordinator and 16 sessions delivered Home plus ten chapters: 85 pages, 45 updated and 40 new, **30 new pictures**. Two independent reviews reported 15 blockers, 79 major and 141 minor findings before handoff. After repairs, 73 pages passed and 12 passed with gaps. Not every minor fix received a second browser check. |
| Merge `3e711cb` through `a13e905` | The committed comparison includes two installer illustrations with generic alt text. Three Desktop illustrations in Architecture were already in the first commit. These changes aren't all attributable to a single assistant turn. |
| Turns 7–9, working tree over `a13e905` | The [amended run account](./01-generate-smartdocs-documentation.analysis.md#solution-implemented) reports 47 pictures. The reader image folders contain **33 → 35 → 47** PNG files at first commit, current commit, and working snapshot. Two installer additions, 13 untracked additions, and removal of the old Home image explain the net 14. Replacements don't change that total. |
| Turn 10, still open at inspection | The owner wanted to create a folder, render locally, configure the target, publish, and see the result before learning automation. [Host and publish](../../../02.00-getting-started/05-host-and-publish.md) hadn't changed since the first implementation. This is a request, not a completed revision. |

The amended account calls 47 pictures “new.” The inventory supports 47 **total** in reader-facing `images` folders, not 17 new captures after delivery. It excludes a loose PNG outside those folders. The revised pages and untracked assets may move independently; neither commit alone reproduces the working snapshot.

## 🔬 Analysis

### Request coverage

Each row names the part of the request it proves. The [plan](./02-improve-guidance.plan.md#target-picture) carries the implementation rows forward.

| Item | Quote | Interpretation | Owner | Criterion |
|---|---|---|---|---|
| Session evidence | “look at the session” | Identify the original handoff and later turns. | This analysis | `revision-trace` |
| Chapter changes | “what changes were done after documentation creation” | Compare versions, including pending files and unfinished requests. | This analysis | `revision-trace` |
| Product emphasis | “style and messages for the individua chapters” | Translate the repository goal into distinct chapter jobs. | Plan | `reader-fit` |
| Reader clarity | “user understandability” | Test the next action and the visible result against one example. | Plan | `reader-fit` |
| Useful visuals | “adding images for clarification where possible” | Place useful evidence at the point of need, with safe alternatives. | Plan | `reader-fit` |
| Early prevention | “cought upfront” | Detect omissions before capture, writing, and sign-off. | Plan | `prevention` |
| Reviewable pair | “an analysis and plan that we can review and execute” | Separate the investigation from the proposed guidance changes. | This analysis and linked plan | `prevention` |
| Editorial scope | “content, focus and tone and understandability” | Compare voice and emphasis, not product appearance. | Plan | `reader-fit` |
| Placement | “images in steplists” and “at the beginning of chapters” | Check both locations independently, not just the page's final result. | Plan | `reader-fit` |
| Launch | “make the plan actionable” | Validate a standalone start without executing it. | Plan readiness | `prevention` |

### What changed for readers

The first implementation and the working copy differ on **21 reader pages**. Counts exclude work items, menu files, cached output, and images. The table groups related changes rather than treating a reused image as a new request.

The owner first asked for the product story across Home, Getting started, and Architecture (turn 7). Next came specific instructions: show the whole browser immediately after opening the site and the folder after adding relative links (turn 8). The spaces example turned these corrections into a general rule: “after describing a major concept => the concept should be illustrated with an image for best understandability” (turn 9).

| Chapter | First delivery | Follow-up and why it matters |
|---|---|---|
| [Home](../../../index.md) (1) | A site without a build, an overview picture, and a capability list. | Readers see four outcomes before secondary features: edit a file and see the change without compiling, open an article in a large library, combine storage accounts and folders, and use the same content on a searchable site or in a local client. |
| [Getting started](../../../02.00-getting-started/index.md) (5) | Choose a path. Run locally ended with an article pane. Prepare Markdown showed the result, not the files. Spaces had two later pictures. | Turns 7–9 connect paths to benefits. [Desktop](../../../02.00-getting-started/06-open-local-folders.md) shows download, install, folder command, window, and saved edit. [Run locally](../../../02.00-getting-started/02-run-smartdocs-locally.md) shows the browser at step 3 and a named selection at step 4. [Prepare Markdown](../../../02.00-getting-started/03-prepare-markdown.md) pairs relative links with actual files. [Spaces](../../../02.00-getting-started/04-create-a-documentation-space.md) adds four explanations before setup. |
| [Architecture](../../../03.00-architecture/index.md) (6) | A guide to system parts and layers. | The introduction now links benefits to mechanisms, though the generic lead remains. [System architecture](../../../03.00-architecture/01-system-architecture.md#how-it-scales) separates latency from indexing and memory. Rendering explains refresh, storage shows mixed sources, Desktop shows two actions, and access shows the signed-out result. |
| [Use cases](../../../04.00-use-cases/01-reading-a-document.md) (1) | Reading an article implied a visible title. | Turn 8 removes that implication. A menu label isn't a body heading. |
| [Reference](../../../06.00-reference/index.md) (6) | Rules and tables didn't always show the resulting interface. | Four new pairs show folder metadata, front matter, navigation, and access. The unified contract and spaces pages reuse illustrations to show which value wins and which defaults remain. |
| [Validation](../../../08.00-validation/05-performance-cache-and-regression.md) (2) | The first run hadn't measured scale. | Performance and [search](../../../08.00-validation/04-search-and-indexing.md) now distinguish later local measurements from tests and prior results. The scale story changed what other pages could truthfully say. |

### How the same idea changes voice

“This chapter explains how SmartDocs works” names the subject but gives no reason to keep reading. These proposed openings use **one fact** without repeating one slogan:

| Reader's question | Suggested opening | What to show immediately |
|---|---|---|
| Home: Why use it? | “Keep writing in your editor. When you save, the open page shows your changes.” | The same sentence in the watched file and browser. |
| Getting started: What do I do? | “Open the local site. Before you select an article, find the menu on the left.” | The browser with its address and menu inside that numbered step. |
| Architecture: How does it happen? | “When the host notices a file change, it drops the cached copy and notifies connected browsers.” | A short file → host → browser diagram when the sequence needs explaining, not another generic homepage. |

For an opening concept, **define → illustrate → explain what to notice** before the chapter index or setup details. A step instead needs **action → visible result → next action**. The [chapter overview](../../../../../.github/templates/10.20-app-documentation/10.40-doc-chapter-overview.template.md) and [task template](../../../../../.github/templates/10.21-app-documentation-chapters/20.21-doc-getting-started-task.template.md) are separate places to carry those cues. Neither a late gallery nor an image at the top without an explanation satisfies both.

### What the pictures uncovered

The original example claimed that `title` named the article “in the menu and on the page.” Following the actual steps exposed a missing heading. The corrected [front matter explanation](../../../06.00-reference/05-article-front-matter.md) makes the distinction explicit. This simplified example deliberately uses different text so a reviewer can tell the sources apart.

```mermaid
flowchart LR
    A["1 · title: Rooms"] --> B["1 · Menu and tab: Rooms"]
    C["2 · # Book a room"] --> D["2 · Article heading: Book a room"]
```

*How [article metadata and Markdown](../../../02.00-getting-started/03-prepare-markdown.md) affect different parts of the result. This is an explanatory diagram, not a capture.*

Removing the second line leaves the label, not a generated heading. An attractive picture of a different article could conceal that error. The review needs the **same input, action, and result**, not just a similar-looking page.

The spaces revision shows the same pattern at four levels: folder → collection; content-root `metadata.yml` plus site settings → effective title and remaining defaults; `Site:Spaces` → hosted choices; `.spaces` → Desktop choices. The content root isn't necessarily the repository root. The title example describes presentation, not permission to loosen access restrictions. Matching numbers connect each input to its effect, while nearby copyable examples keep the page useful without the image.

### Where the workflow lost the intent

The following are gaps in the handoff or in the rule itself, not evidence that reviewers skipped their work.

| Stage | What already existed | What could still pass, and the earliest correction |
|---|---|---|
| Discovery | The [Home contract](../../../../../.copilot/context/10.21-app-documentation-chapters/40.01-home-chapter-contract.md) calls for an outcome-first opening. The [page map](./asset/run/page-map.md), line 29, cites the README but assigns generic capabilities and one reading view. | **Handoff gap.** No named differentiators to reconcile. Compare the provisional opening with owner wording and repository purpose before assigning chapters. Record supported wording, evidence still needed, and each chapter's part. |
| Capture planning | The [web and desktop profiles](../../../../../.copilot/context/10.20-app-documentation/10.25-repository-type-profiles.md) already call for captures per goal concept. The [foundation brief](./asset/run/session-1.brief.md) suggested about 30–40 shots. The [shot list](./asset/run/shot-list.md), lines 25–33, specified an article pane and final states. | **Coverage gap.** A slot count doesn't identify missing concepts or transitions. Derive the list from what readers must recognize, compare, or predict. The original framing advice to crop browser controls was wrong for learning which address opened, not for every capture. |
| Authoring | The [writer guide](./asset/run/writer-guide.md), lines 49–54 and 176–184, already said concept then picture, examples beside schemas, and explained callouts. [Getting started](../../../../../.github/templates/10.21-app-documentation-chapters/20.20-doc-getting-started-build-and-run.template.md) makes orientation optional. [Reference](../../../../../.github/templates/10.21-app-documentation-chapters/20.70-doc-reference-entry.template.md) specifies configuration fields but no input/result pair. | **Specificity gap.** The first representation of a page doesn't cover every important concept inside it. Define the trigger and location, including intermediate states. Authors flag missing evidence to the manager instead of inventing a result or investigating independently. |
| Verification | The [review brief](./asset/run/session-15.brief.md) required whole-page inspection, claim checks, and two journey walks. [Reviewers](./asset/run/rendered-review-1.md) caught hidden console output and a prerequisite mismatch. The [message lens](../../../../../.copilot/context/10.20-app-documentation/20.20-page-set-verification.md) already compares the opening with the page question. | **Acceptance gap.** A locally coherent question can miss the repository goal. Compare the set against the original intent, then ask a reviewer to predict the outcome from the sample and identify it in the result. A valid file, caption, or stamp can't make that judgment. |

The [concept-pictures signal](./02-signals.md) correctly identifies a placement problem. Its broad reading needs qualification: guidance already covered goal concepts, presentation, and captions. The new [local configuration row](../../../../../tests/validation/bindings/10.00-documentation-config.md) captures the owner's preference, but [root instructions](../../../../../AGENTS.md) still declare the documentation configuration and binding root as `none`. The original run explicitly supplied that file. Its existence doesn't guarantee future loading or authorize changing those roles.

### What could reasonably have been caught upfront

The README, example mismatch, intermediate screens, and missing input/result pairs were discoverable. The exact emphasis on Desktop, the preferred framing, and manual-first teaching order became explicit later. An early preview could have surfaced those preferences, not guaranteed them. The initial draft couldn't presume the later measurements.

In particular, **intent isn't proof**. A December 30 release build on one laptop, with logging and telemetry off, took 7–11 milliseconds versus 7–9 milliseconds to open an uncached article among 1,000 versus 100,000 generated articles. Memory after background work grew from 185 MB to 2.4 GB. The revised Home heading “a virtually unlimited number of articles” goes beyond that comparison. A footer shows count, not latency or unlimited capacity.

Likewise, three local folders don't demonstrate cloud storage. The [mixed-source settings](../../../03.00-architecture/10-sources-and-storage.md) explain that case. Saving in an external editor isn't an in-app editor, and running the same host locally isn't browser-side Markdown conversion. Review the revised pages as evidence, not as a perfect answer key.

## 🔄 Reproduction steps

From the repository root, these read-only comparisons separate the stages. The last command includes files a normal diff misses.

```powershell
git --no-pager show 5f1ba91:README.md
git --no-pager show 6e8fd65:src/docs/index.md
git --no-pager diff --stat 6e8fd65 a13e905 -- src\docs
git --no-pager diff 6e8fd65 -- 'src\docs\*.md' ':!src/docs/90.00-issues/**'
git ls-files --others --exclude-standard -- 'src\docs\*.png'
```

Compare the original [page assignments](./asset/run/page-map.md) with the examples above. If the checkout has moved, report the new comparison separately. Don't replace the first response with the edited completion totals.

## 🧩 Solution proposed

Use one extra question in the existing page map: **What should a reader now be able to recognize or predict?** For example, the local tutorial needs two distinct observations:

| Reader checkpoint | Evidence to request before writing | Failure to catch |
|---|---|---|
| Step 3: “Did I open the right site?” | Safe browser frame, address, landing page, and menu directly after the instruction. | Only a cropped article appears after step 4. |
| Step 4: “Did I pick the right article?” | Name the menu entry. Show it selected beside the corresponding article. | The sample doesn't identify a reproducible selection. |

The [Session 1 changes](./02-improve-guidance.plan.md#documentation-closure-todo) implement this rule for product benefits, procedures and configuration. The manager assigns evidence before writing. Review now starts with the expected reader answer, even when no picture is present.

## 📎 Additional information

The review used conversation text, versioned pages, run records and asset inventory. It didn't replay the application, inspect private originals or repeat the benchmark. The pasted specification isn't reproduced.

## 📍 Resolution status

The timeline establishes `revision-trace`. Offline replay still rejects the revised Home scale headline and the selected-article picture after step 5. The owner's independent answers are pending. A future generation run is not yet proven.

## 📚 Documentation closure (🟡 todo)

| Evidence | Outcome |
|---|---|
| Change set and behavior | Shared editorial guidance now binds product priorities, opening concepts and step results. Product pages were not changed. |
| Execution, impact, propagation, and verification | See the [plan's closure record](./02-improve-guidance.plan.md#documentation-closure-todo). Offline checks passed; owner review remains pending. |

## 🎓 Lessons learned

The useful unit of review is a question the reader can answer. “Which title wins, and where will I see it?” catches more than “Does the page have a screenshot?”

## 📚 References

- **[Generation plan](./01-generate-smartdocs-documentation.plan.md)** 📘 [Official] — Records the original checks and execution. Read the first committed version for the handoff baseline.
- **[Documentation authoring criteria](../../../../../.copilot/context/10.20-app-documentation/10.40-documentation-authoring-criteria.md)** 📘 [Official] — Defines first representations, reuse, and figure safety. These constraints still apply to the proposed examples.
- **[Verification responsibilities](../../../../../.copilot/context/10.20-app-documentation/30.50-criterion-check-map.md)** 📘 [Official] — Separates structural diagnostics from semantic review. This distinction determines what the plan asks a reader to demonstrate.

<!--
work_item_metadata:
  version: "1.2.0"
  last_updated: "2026-12-30"
  verified_commit: "a13e905ad20846ff340f420505306bc019ac004c+dirty"
  origin_conversation: {conversation_id: "1835102b-2dd9-4e6d-a470-c46858743107", conversation_link: "agent-host-session://ahp-session/1835102b-2dd9-4e6d-a470-c46858743107"}
  derivation_context:
    - {ref: "20261229.02-generatedocs, main turns 1–10, December 30 cut-off", role: "Requests, handoff, and reported edits; turn 10 in progress", kind: snapshot, unavailable: "Conversation and pasted images not copied into the public tree."}
    - {ref: "Current request", role: "Exact destination paths", kind: snapshot, unavailable: "Local path prefixes retained only in the conversation."}
  execution_history: []
-->
