---
title: "Make product goals and reader examples part of documentation creation"
description: "Make chapter openings explain the product, put illustrations beside the concepts and steps they clarify, and check the first draft against reader questions."
status: in-progress
documentation_status: pending
last_verified_at: "2026-12-30"
goal: "Make the first documentation draft explain why the repository matters and show readers what to expect before they need to ask."
scope:
  covers: ["Content priorities and chapter-specific tone", "Opening concept illustrations and step-local results", "Independent review of examples and claims"]
  excludes: ["Product appearance and settings changes", "Regenerating chapters", "Application, deployment, tooling or global article-policy changes", "Cross-repository rollout"]
boundaries: ["Keep shared guidance product-neutral.", "Preserve evidence, safety, role, chapter and publication rules.", "Never turn an illustration request into permission to run or publish."]
success_criteria:
  - "reader-fit: Distinguish chapter voices, explain the four Home outcomes, locate each illustration and predict the configured title."
  - "prevention: A first-draft replay rejects missing messages, misplaced or mismatched visuals and unsupported claims before handoff, without forcing decorative images."
  - "safe-adoption: Updated contracts, consuming templates and review checks agree and pass scoped guidance checks."
rationales: []
decisions:
  - {id: bounded-replay, decision: "Budget one extended session for three related edits and an independent offline replay.", reason: "Shared rules and their templates need one consistent review.", impact: [budget], by: agent, state: active, date: "2026-12-30", evidence: "#steps"}
  - {id: editorial-scope, decision: "Prepare the editorial plan for Session 1, without starting it.", reason: "The owner narrowed the focus to reader understanding, tone and illustration placement.", impact: [scope, success_criteria, status], by: user, state: active, date: "2026-12-30", evidence: "./02-improve-guidance.analysis.md#request"}
  - {id: single-writer, decision: "Include the chapter overview and task templates. Use one writer and a final reader review, not a delegate.", reason: "The documentation verifier requires generated pages and the PE validator isn't registered for dispatch. Neither can review isolated examples through this route.", impact: [executor, budget, preconditions], by: agent, state: active, date: "2026-12-30", evidence: "#how-to-run-this-plan"}
  - {id: session-one-model, decision: "Use gpt-6.2-sol for Session 1.", reason: "The owner approved substituting the active model for the originally declared gpt-6-luna.", impact: [executor], by: user, state: active, date: "2026-12-30", evidence: "#how-to-run-this-plan"}
domain: prompt-engineering
categories: [plan, documentation, prompt-engineering]
request: "./02-improve-guidance.analysis.md#request"
source_analysis: "./02-improve-guidance.analysis.md"
work_item_id: "20261229.02-generatedocs"
author: "GitHub Copilot"
date: "2026-12-30"
preconditions:
  - {id: first-delivery, kind: git-commit, repo: "../../../../..", commit: "6e8fd65cf9e099606cc60674b5ce8465e47c1e83", gates: [freeze-scope]}
executor:
  agent: "default"
  host: "VS Code Copilot Chat with repository read, edit and terminal tools"
  runs_as: "Standalone agent applying the existing artifact update contract"
  entry: "How to run this plan"
  delegates: []
  model_tiers: "gpt-6.2-sol, high effort, default context"
  state: "Steps and execution_history in this plan"
topology: standalone
topology_reason: "One writer can update the interdependent files and present the comparison to the owner without another processing session."
budget: {sessions: 1, minutes_per_session: 40, delegate_runs_per_session: 0, ai_units_per_session: 650, minutes_hard_cap_per_session: null, ai_units_hard_cap_per_session: null, reason: "bounded-replay"}
publish: false
---
# Make product goals and reader examples part of documentation creation

Illustrate major concepts where introduced and show intermediate results inside steps. Change the guidance, not the SmartDocs articles.

## 📚 Table of contents

- [Readiness](#readiness) · [How to run this plan](#how-to-run-this-plan) · [Target picture](#target-picture)
- [Steps](#steps) · [Checks](#checks) · [Open decisions](#open-decisions)
- [Risk and rollback](#risk-and-rollback) · [Documentation closure](#documentation-closure-todo) · [Exit criteria](#exit-criteria-todo) · [References](#references)

## 🚦 Readiness

Actionable: yes

| Criterion | Result | Evidence or blocker |
|---|---|---|
| Goal fit | ✅ done | 10/10 requests [traced](./02-improve-guidance.analysis.md#request-coverage), including the narrowed scope and launch. |
| Clear | ✅ done | [Examples](#target-picture) distinguish purpose, tone and placement. |
| Unambiguous | ✅ done | One writer, named outputs and contrasting examples. |
| Consistent | ✅ done | Same four checkpoints and chapter roles. |
| Executable | ✅ done | Standalone setup, existing inputs, no overlapping plan, bounded [checks](#checks). |
| Efficient | ✅ done | Reuse the page map and capture queue. A caption-only edit misses absent illustrations. |
| Safe | ✅ done | Local editorial work only. Preserve existing edits and historical records. |

## 🚀 How to run this plan

Session 1 runs at the repository root with `gpt-6.2-sol`. The owner reviews three pairs before closure. Use this plan, not earlier briefs.

| Session | Purpose | Agent | Model · effort · tier | Starts after | Minutes target | AI units | Delegate runs | State |
|---|---|---|---|---|---:|---:|---:|---|
| 1 | Update and replay | default | gpt-6.2-sol · high · default | — | 40 | 650 | 0 | 🟡 todo |

### Session 1 — update and replay (🟡 todo)

Select these settings, then paste the message below:

- Executor: **default**
- Model: **gpt-6.2-sol**
- Reasoning effort: **high**
- Context tier: **default**

```text
Execute src\docs\90.00-issues\202612\20261229.02-generatedocs\02-improve-guidance.plan.md, Session 1, as the declared standalone executor.
Targets: 40 minutes, 650 AI units, no delegates. No extra time or AI-unit caps. Follow repository execution and safety rules. Use this plan, not the earlier generation briefs.
Read the plan, linked analysis (Request, Analysis and Solution proposed), AGENTS.md, applicable instructions, strict artifact update contract and named targets. Set PYTHONIOENCODING=utf-8. Record started_at before the next-step helper. Check routing, intake, preflight, lint, overlap, cost and active writers once. If blocked, repair within scope once or report the failed gate and resume condition without overwriting edits.
After intake mark in-progress and maintain one execution entry. Reconcile changed paths before editing. Follow Needs, skip verified work, preserve cumulative usage and recheck affected proof after drift. After compaction use the resume record. If no rows remain, verify closure instead of rerunning.
Run the listed editorial updates and offline checks only. Do not change product pages, run application tests, access live systems, stage, commit or publish. Give the owner the unlabelled examples for independent review. Keep acceptance pending until their answers are recorded.
Apply closure and signal rules, check dependents and the handoff, record cost and variance for this session and report completed rows, remaining work and any holds. Never mark an unverified result done.
```

## 🎯 Target picture

Add a reader question and evidence need to the existing page map. These examples stay local.

| Source and reader question | Chapter job | Evidence and acceptance |
|---|---|---|
| “Can I keep writing while I read?” | Home: “Save your file and see the open page refresh.” Getting started: “Change one sentence and save.” Architecture: “The host notifies connected browsers.” | Show the same sentence in the editor and watched page. Don't imply a built-in editor. |
| “Which title wins?” | Introduce a space as a folder with its own menu. Immediately show the folder beside that menu. | Then pair folder title `Handbook` and site title `Team guide` with the displayed `Team guide`. Mark the winning value **1**, inherited description **2**, on both sides. |

**What a numbered procedure should look like.** This outline shows placement, not evidence of a new run:

3. **Open the local site.** Find the menu on the left.

   Show the whole browser here, with its safe address and the landing menu visible. Caption: *The [local site](../../../02.00-getting-started/02-run-smartdocs-locally.md) before you select an article.*

4. **Select Getting started, then Explore an existing site.** Check that the selected entry matches the article.

   Show the selection and the article together here. Caption: *The [selected article](../../../02.00-getting-started/01-explore-a-site.md) beside its highlighted menu entry.*

Apply these editorial requirements separately:

| Item and quote | Interpretation | Producer | Check | Criterion |
|---|---|---|---|---|
| “content, focus and tone” | Distinct chapter voices | `map-messages` | `opening-test` | `reader-fit` |
| “beginning of chapters” | Define, illustrate, interpret | `teach-by-example` | `picture-test` | `reader-fit` |
| “images in steplists” | Action, visible result, next action | `teach-by-example` | `journey-test` | `reader-fit` |
| “cought upfront” | Catch omissions before parallel writing and acceptance | `bind-review` | `blind-replay` | `prevention` |

<details>
<summary>Exact outputs and inputs for Session 1</summary>

| Deliverable | Session | Producer steps | Outputs | Acceptance checks | External evidence |
|---|---|---|---|---|---|
| reader-guidance | 1 | `freeze-scope`, `map-messages`, `teach-by-example`, `bind-review`, `review-and-close` | `.copilot/context/10.20-app-documentation/10.30-discovery-model.md`, `.copilot/context/10.20-app-documentation/20.70-run-model.md`, `.copilot/context/10.20-app-documentation/10.40-documentation-authoring-criteria.md`, `.copilot/context/10.20-app-documentation/30.40-verification-gates.md`, `.copilot/context/10.20-app-documentation/20.20-page-set-verification.md`, `.copilot/context/10.20-app-documentation/30.50-criterion-check-map.md`, `.github/templates/10.20-app-documentation/10.40-doc-chapter-overview.template.md`, `.github/templates/10.21-app-documentation-chapters/10.41-doc-home.template.md`, `.github/templates/10.21-app-documentation-chapters/20.20-doc-getting-started-build-and-run.template.md`, `.github/templates/10.21-app-documentation-chapters/20.21-doc-getting-started-task.template.md`, `.github/templates/10.21-app-documentation-chapters/20.70-doc-reference-entry.template.md`, `./02-improve-guidance.analysis.md`, `./02-improve-guidance.plan.md` | `opening-test`, `journey-test`, `picture-test`, `blind-replay`, `guidance-integrity` | `./asset/run/page-map.md`, `./asset/run/shot-list.md`, `./asset/run/writer-guide.md` |

</details>

## 🧱 Steps

Version six contexts with their histories and five templates with inline histories. Use neutral examples in shared guidance.

| Step | What it does | Mechanism | Needs | Session | Priority | Estimate | Done when | State |
|---|---|---|---|---|---|---|---|---|
| `freeze-scope` | Dry-run declared paths. Record revisions, size, owners and consumers in `./02-improve-guidance.plan.md`. | edit | none | 1 | high · low risk | 4 min · 60 AIU | Inputs present; hold conflicting writes. | ✅ done — 11 guidance files and six matching histories; writers stable. |
| `map-messages` | Add discovery and opening cues to `.copilot/context/10.20-app-documentation/10.30-discovery-model.md`, `.copilot/context/10.20-app-documentation/20.70-run-model.md`, `.github/templates/10.21-app-documentation-chapters/10.41-doc-home.template.md`, `.github/templates/10.20-app-documentation/10.40-doc-chapter-overview.template.md`, with `.metadata/copilot/context/10.20-app-documentation/10.30-discovery-model.metadata.md`, `.metadata/copilot/context/10.20-app-documentation/20.70-run-model.metadata.md`. | edit | `freeze-scope` | 1 | high · medium risk | 7 min · 110 AIU | Every priority has a chapter and example or gap. | ✅ done — map and opening cues verified. |
| `teach-by-example` | Put placement rules in `.copilot/context/10.20-app-documentation/10.40-documentation-authoring-criteria.md`, history in `.metadata/copilot/context/10.20-app-documentation/10.40-documentation-authoring-criteria.metadata.md`, cues in `.github/templates/10.21-app-documentation-chapters/20.20-doc-getting-started-build-and-run.template.md`, `.github/templates/10.21-app-documentation-chapters/20.21-doc-getting-started-task.template.md`, `.github/templates/10.21-app-documentation-chapters/20.70-doc-reference-entry.template.md`. | edit | `map-messages` | 1 | high · medium risk | 8 min · 125 AIU | Both placement checks pass; criteria no larger than 2581 tokens. | ✅ done — both locations distinguished; 2573 tokens. |
| `bind-review` | Compare expected concepts and steps with actual coverage in `.copilot/context/10.20-app-documentation/30.40-verification-gates.md`, `.copilot/context/10.20-app-documentation/20.20-page-set-verification.md`, `.copilot/context/10.20-app-documentation/30.50-criterion-check-map.md`, with `.metadata/copilot/context/10.20-app-documentation/30.40-verification-gates.metadata.md`, `.metadata/copilot/context/10.20-app-documentation/20.20-page-set-verification.metadata.md`, `.metadata/copilot/context/10.20-app-documentation/30.50-criterion-check-map.metadata.md`. | edit | `teach-by-example` | 1 | high · medium risk | 5 min · 80 AIU | Review catches missing explanations, not just broken images; gates no larger than 2505 tokens. | ✅ done — semantic diagnostics bound; 2496 tokens. |
| `review-and-close` | Run checks and present examples. Record answers, impact and proof in `./02-improve-guidance.analysis.md` and `./02-improve-guidance.plan.md`. | edit | `bind-review` | 1 | high · low risk | 8 min · 145 AIU | Independent review and closure recorded. | 🟡 todo — offline checks passed; owner answers required. |

**Discovery.** Compare the owner's priorities and README with supported behavior. At registry record audience, benefit, source, limits, chapter and needed example. At mapping preview Home, the first task and one concept before parallel writing. Flag conflicts. Notify without adding approval.

**Voice.** Lead with reader outcomes. Use plain words before technical terms, direct actions for tasks, causes and limits for Architecture, examples beside definitions for Reference.

**Placement.** Immediately after defining a major concept, show the input beside its effect or a diagram of the relationship. Explain matching labels before navigation or setup details, within permitted sections. In numbered lists, indent the result image and caption under the action before the next number. In step tables put it last. Keep parallel images equally sized, alt text descriptive (≤125 characters), captions short and linked, and details legible at article width.

**Evidence.** Investigators reserve each view once. Authors return missing proof to the manager. Preserve provenance, approved reuse and disclosure checks. Use precise text for nonvisual decisions. Record unavailable views as dated gaps. No screenshot quota.

**Review.** The page reviewer checks that each action and picture show the same example. The set reviewer compares chapter openings with the original priorities, not just with one another. Keep link and asset checks mechanical; assign missing meaning, weak tone and wrong placement to reader review. Preserve existing sampling and recheck other pages using a corrected example.

**Critical path:** Table order. Three batches, map by minute 11. Estimate 32 active minutes and 520 AI units plus 8 minutes and 130 units reserve. Owner response time separate.

**Intake basis:** `a13e905` plus current work-item drafts; editorial baseline `6e8fd65`. Manager owns mapping and reservations; author uses bound templates; verifier owns page and set meaning. Four templates start at 100 lines; three contexts start at 2497–2499 tokens and two at their approved no-growth bounds. Replace or compress in place. No overlapping or changing target writer observed at intake.

Goal forecast v1: {"origin":{"at":"2026-12-30T20:05:17+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T20:05:17+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"minutes":40,"ai_units":650,"tokens":null,"calls":null,"passes":1},"waits":["owner answers at acceptance"],"caps":[{"resource":"minutes","limit":null,"source":"bounded-replay","scope":"session"},{"resource":"ai_units","limit":null,"source":"bounded-replay","scope":"session"},{"resource":"delegate_runs","limit":0,"source":"single-writer","scope":"session"}]}

Recovery v1: {"session":1,"minimum":"reader-guidance","failure":"A misleading sample passes","evidence":"Owner answers","producer":"bind-review","outputs":[".copilot/context/10.20-app-documentation/30.40-verification-gates.md"],"authority":"pending","reviewer":"Owner","alternate":"Contrast a missing step with a complete one","recheck":["blind-replay","guidance-integrity"],"release":"All controls classified correctly","fallback":"Hold acceptance"}

## 🧪 Checks

Apply the updated guidance to the [original and revised examples](./02-improve-guidance.analysis.md#analysis). Record the rule, expected answer, observed answer and location for each case. If a working-copy example has moved, use the dated comparison rather than guessing.

| Check | When | Pass | On failure |
|---|---|---|---|
| `opening-test` | `map-messages` · before briefs | Recover dynamic save, qualified scale, mixed sources, and site versus Desktop. Home gives benefits, Getting started actions, Architecture mechanisms and limits. Reject slogans, generic chapter lists, and “unlimited” based on a count. | Restore omitted rows or qualify claims; refresh briefs. |
| `journey-test` | `teach-by-example` | Step 3 shows safe browser address and landing menu before step 4 shows the named selection. Match relative links to files and distinguish tab title from heading. Reject a final crop alone. | Restore the missing state or correct the example. |
| `picture-test` | `teach-by-example` | Find the folder-to-space comparison immediately after its definition, then title precedence, hosted and Desktop lists beside theirs. Reject galleries and mismatched values. Accept plain command output. | Reposition, replace or mark a gap. |
| `blind-replay` | `bind-review` then `review-and-close` | Use the revised rules to prepare three unlabelled pairs in mixed order: generic versus useful opening, late versus adjacent step image, menu alone versus paired settings. The owner can state the benefit, identify the next screen and predict the title from the improved versions. | Record the confusing part. Repair the responsible rule and repeat failed pairs once. Hold closure for missing answers or remaining failures. |
| `guidance-integrity` | `freeze-scope` and `review-and-close` | Verify paths, histories, links, size, roles and unchanged chapter shapes. Run the three [guidance checks](../../../../../AGENTS.md). Repeat review yields no further edit. | Reconcile drift, repair introduced failures and recheck affected proof or hold. |

**Replay, December 30:** Baseline omits key messages, browser landing and file context. Revised examples distinguish folder/space, title sources, relative links and tab/heading. The `unlimited` claim and the step 4 picture after step 5 still fail. An accurate text result passes without a figure.

## ❓ Open decisions

The owner reviews the three pairs and records the benefit, intermediate screen and rendered title. Resume `review-and-close` on receipt. (🟡 todo)

## 🚧 Risk and rollback

Replace cues in place within 100 lines per template. Reconcile concurrent edits before reversing only this session's changes and histories.

## 📚 Documentation closure (🟡 todo)

| Evidence | Outcome |
|---|---|
| Change set and execution | `20261230T200918Z-editorial-guidance`; exact writes in Steps. Guidance and histories only; other run's manifest changes excluded. |
| Behavior and analysis | Discovery and review now check benefits, chapter voice, concept openings and step-local evidence. Updated the linked analysis. |
| Impact and propagation | Editorial validation changed. No product behavior, logical/physical architecture, use cases, reference contract, security, DevOps or other product impact. Skip product pages; manager, author and verifier read the changed guidance. Zero dependent plans. |
| Verification | Category, portability, six alignment fixtures, scoped structure and size passed. No later session; owner answers still pending. No new generation run or effectiveness entry. |

## 🎯 Exit criteria (🟡 todo)

- `reader-fit`: The independent answers pass all three reader checks. (🟡 todo)
- `prevention`: The replay distinguishes omissions from legitimate exceptions. Report actual generation effectiveness separately on the next authorized run. (🟡 todo)
- `safe-adoption`: Guidance checks and closure pass with no unrelated changes. (🟡 todo)

## 📚 References

- **[Analysis](./02-improve-guidance.analysis.md)** 📘 [Official] — Supplies the version comparison and reader examples. Keep the original generation plan historical.
- **[Repository checks](../../../../../AGENTS.md)** 📘 [Official] — Run the three listed guidance checks from the root. They don't authorize application tests.
- **[Artifact update contract](../../../../../.github/prompts/09.10-artifact-engineering/00.30-update-pe-artifact.prompt.md)** 📘 [Official] — Apply type-specific instructions and metadata rules. Don't create a missing target by guessing.

<!--
work_item_metadata:
  version: "1.2.0"
  last_updated: "2026-12-30"
  verified_commit: "a13e905ad20846ff340f420505306bc019ac004c+dirty"
  origin_conversation: {conversation_id: "1835102b-2dd9-4e6d-a470-c46858743107", conversation_link: "agent-host-session://ahp-session/1835102b-2dd9-4e6d-a470-c46858743107"}
  derivation_context: []
  execution_history:
    - execution_id: "20261230T200918Z-editorial-guidance"
      session: 1
      conversation_id: "ahp-session:/1835102b-2dd9-4e6d-a470-c46858743107"
      conversation_link: "agent-host-session://ahp-session/1835102b-2dd9-4e6d-a470-c46858743107"
      executor_agent: "default"
      host: "VS Code Copilot SDK"
      model_tiers: "gpt-6.2-sol (owner-approved substitution); host did not expose actual effort or context tier"
      intake: "pass — lint 0 errors, 0 warnings; overlap 0; drift 0; own 2 files"
      started_at: "2026-12-30T21:09:18.0362138+01:00"
      ended_at: "2026-12-30T21:16:23.0974212+01:00"
      outcome: blocked
      cost: "7.1 minutes elapsed for this segment, zero delegates; AI units unavailable — exact host session event folder not found."
      variance: "Targets 40 min and 650 AIU; elapsed 7.1 min and AI units unavailable. Owner response and closure still outstanding."
      stop: "owner-input — #open-decisions; resume review-and-close after receiving the three answers. Reuse scoped proof if guidance and examples have not changed."
      judgement: ["Verified guidance: SHA-256 of sorted repository-relative paths, NUL, raw-file SHA-256 and LF for the 17 guidance/history writes: 9eb63bb4d16fd7d09585e25b0c3a06cc23a9dcf0f735b7cd613d296ffeff35f3."]
      evidence: ["#documentation-closure-todo"]
-->
