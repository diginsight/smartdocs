---
title: "Article navigation: quieter checks and stable reading positions"
description: "Keep fast article previews, avoid unnecessary update messages, cancel superseded work, and preserve the visible passage through refresh and resize."
status: in-progress
documentation_status: blocked
goal: "Check saved previews after a pause, cancel obsolete work, refresh open files on save, and preserve the passage and surviving selection through replacement, history traversal and resize."
decisions: [{id: live-save, title: "Verify real saves and both preview modes in one session", status: active}]
categories: [issue, plan, navigation]
request: ./overview.md
source_analysis: ./03-pages-navigation-refresh-improvement.analysis.md
work_item_id: 20261222.03-client-authmetadata
author: "GitHub Copilot"
date: "2026-12-28"
executor: {agent: Copilot, host: VS Code, runs_as: standalone, entry: Steps, delegates: [], model_tiers: host-selected, state: Steps}
topology: standalone
budget: {sessions: 1, minutes_per_session: 120, delegate_runs_per_session: 0, ai_units_per_session: 1200, reason: "live-save: Local builds, replay and repair allowance; estimates only."}
publish: false
---

# Article navigation: quieter checks and stable reading positions

## 🎯 Goal and scope

Delay saved checks, not first visits. Keep the visible passage through edits, history traversal and resizing.

The [baseline](./03-pages-navigation-refresh-improvement.analysis.md#position-baseline) showed a 600 px jump without a change in `scrollTop`. The [validation run](./_validation/20261228.01-validation-sequence.md) now shows a stable passage and one GET for five rapid saved selections. **Five of six steps passed.** Only generated documentation remains open.

Scope: hosted and desktop WebAssembly, one visibility-filtered hub event. No changes to HTTP APIs, cache budgets, permissions, sign-in, role providers or installation. No persistent history.

## 📚 Table of contents

- [🎯 Goal and scope](#goal-and-scope)
- [🚦 Readiness](#readiness)
- [🚀 How to run this plan](#how-to-run-this-plan)
- [🧪 Checks](#checks)
- [📋 Open decisions](#open-decisions)
- [🧱 Steps](#steps)
- [⏱️ Request ownership and feedback](#request-ownership-and-feedback-done)
- [📖 Reading position and history](#reading-position-and-history-done)
- [🔄 Replacement and reflow](#replacement-and-reflow-done)
- [🧪 Browser validation](#browser-validation-done)
- [🚦 Exit criteria and rollback](#exit-criteria-and-rollback-todo)
- [📚 Documentation closure](#documentation-closure-todo)
- [🗂️ Park lot](#park-lot)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🚦 Readiness

Actionable: yes — local implementation and acceptance.

| Criterion | Result | Evidence or blocker |
|---|---|---|
| Goal fit | ✅ done | 3/3 request items traced: execute, mark progress, verify live replacement including scroll and caret. |
| Clear | ✅ done | See the timing and position matrix. |
| Unambiguous | ✅ done | Arrival intent and fallback order are explicit. |
| Consistent | ✅ done | Save signals bypass only the ordinary delay. |
| Executable | ✅ done | Local build, browser and watcher available. Generated reference edits require separate authority. |
| Efficient | ✅ done | Reuse the watcher and hub rather than polling. |
| Safe | ✅ done | Disposable local content, no live identity or deployment. |

## 🚀 How to run this plan

| Session | Agent | Model · effort · tier | Starts after | Minutes | AI units | Delegate runs | State |
|---|---|---|---|---|---|---|---|
| 1 | Copilot | host-selected · default · default | — | 120 | 1200 | 0 | 🟡 todo — `close` needs the documentation manager |

```text
Execute 03-pages-navigation-refresh-improvement.plan.md, session 1, as standalone executor.
Run the steps in dependency order, then the browser matrix. Preserve unrelated edits and hold closure if generated references can't be updated.
```

| Deliverable | Session | Producer steps | Outputs | Acceptance checks | External evidence |
|---|---|---|---|---|---|
| Reader | 1 | `requests`, `refresh`, `positions`, `reflow`, `verify` | `./_validation/20261228.01-validation-sequence.md` | `reader-matrix` | `./03-pages-navigation-refresh-improvement.analysis.md` |
| Record | 1 | `close` | `./03-pages-navigation-refresh-improvement.analysis.md` | `verify-record` | `./overview.md` |

## 🧪 Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `reader-matrix` | `verify` | Focused suites and browser matrix pass | Repair failing scenario and repeat |
| `verify-record` | `close` | Claims match evidence and links resolve | Correct claims or record the blocker |

## 📋 Open decisions

| Decision | Status | Resume condition |
|---|---|---|
| Generated pages | 🟡 todo | Repository owner confirms the documentation binding and starts `@10.20-app-documentation manager` or authorizes an equivalent with independent verification. Resume only `close` against the recorded evidence. |

The reader uses these arrival rules:

| Intent | Position rule | Example |
|---|---|---|
| Valid fragment | Follow until reader input or expiry, including on Back. | `…/settings#members` opens **Members**. |
| Fresh link | Start at the top, even on a hit. | Next doesn't inherit an offset. |
| Back or Forward | Restore the matching entry or use top. | Two visits remember different passages. |
| Update or resize | Keep relative height unless a fragment is active. | Scrolling during a check updates the target. |

## 🧱 Steps

| Step | What it does | Mechanism | Needs | Session | Priority | Estimate | Done when | State |
|---|---|---|---|---|---|---|---|---|
| `requests` | Request items 1–4 | edit | none | 1 | high · medium risk | 15 min · 150 AIU | Timing and cancellation checks pass | ✅ done |
| `refresh` | Refresh the open file via the hub | edit | `requests` | 1 | high · medium risk | 15 min · 150 AIU | Connected readers see matching edits without polling | ✅ done |
| `positions` | Position items 1–4 | edit | none | 1 | high · medium risk | 15 min · 150 AIU | Arrival follows the intent table | ✅ done |
| `reflow` | Reflow items 1–3 and caret | edit | `requests`, `positions` | 1 | high · medium risk | 20 min · 200 AIU | No jump, blank frame or selection of unrelated text | ✅ done |
| `verify` | Browser items 1–3 and rollback in `./_validation/20261228.01-validation-sequence.md` | edit | `refresh`, `reflow` | 1 | high · low risk | 20 min · 200 AIU | Matrix recorded with measurements | ✅ done |
| `close` | Reconcile `./03-pages-navigation-refresh-improvement.analysis.md` and references | edit | `verify` | 1 | medium · low risk | 10 min · 100 AIU | Affected pages verified | 🟡 todo — generated pages blocked |

**Execution amendment (2026-12-28).** On a connected local viewer with watching enabled, allow two seconds from quiet save to visible text. Test startup, previews, bursts, atomic replacement, races, unrelated edits and deletion on disposable fixtures. Preserve identifiable carets and directional ranges only. This isn't a deployment guarantee.

## ⏱️ Request ownership and feedback (✅ done)

1. **Lock down requests.** [Manual-clock checks](../../../../../eng/metadata-checks/ArticlePreviewChecks.cs) cover immediate misses, zero checks through 999 ms, one at 1,000 ms, Retry, invalidation, mixed selections and stale denials on returning to the same URL. (✅ done)
2. **Keep one owner.** Both browser modes use [cancellable selections](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewController.cs#L32) and [view identity checks](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L248). Disabling previews bypasses cache lookup and admission, not cancellation. Server prerender and shared navigation tasks stay independent. (✅ done)
3. **Delay feedback only.** [CheckAsync](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewController.cs#L84) starts a 200 ms feedback timer at dispatch. A 100 ms response shows nothing. A slow ordinary check qualifies at 1,200 ms. (✅ done)
4. **Finish once.** Completion, cancellation and disposal stop the timer. [Inline status](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor#L79) preserves geometry, immediate failure and Retry. Cold loading, `204` and host outcomes remain separate. (✅ done)

**Live saves.** [ArticleChanged](../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L114) carries a permitted mounted key. A [matching save](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L199) supersedes pending work even on the initial article. Temporary `.tmp` files no longer cause lean-mode reloads during atomic saves. (✅ done)

## 📖 Reading position and history (✅ done)

1. **Capture the passage.** [Sample the reading pane](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L671) at 15% height, at most once per scroll frame. Keep block type, ID, 80 normalized text characters, preceding headings, relative offset and progress. (✅ done)
2. **Separate visits.** Keep 32 [entry keys and mounted routes](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L860) in tab memory, independent of preview eviction. Clear withdrawn routes and reset with the runtime. No persisted text or server transmission. (✅ done)
3. **Resolve the anchor.** Use a unique ID, then unique type and prefix in the same section, then the nearest surviving heading, then clamped progress. Don't guess between duplicates. (✅ done)
4. **Apply intent once.** [OnAfterRenderAsync](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L350) calls [articleArrived](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L886) for the displayed route. Without a matching history record, use fragment or top. Later breadcrumb renders don't reset it. (✅ done)

**Example:** At `90 / 600 = 0.15` relative height, an 800 px pane targets 120 px. Correct a 720 px offset by `720 − 120 = 600` px. Clamp to the scroll extent. Progress is `scrollTop / (scrollHeight − clientHeight)`, or zero without overflow.

## 🔄 Replacement and reflow (✅ done)

1. **Capture before replacing.** [Synchronous capture](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L266) keeps the latest passage and selection. No extra GET, loading frame or replacement on `304` or equal tags. (✅ done)
2. **Correct before paint.** Mutation and resize observers apply the remaining delta without smooth scrolling. [Selection matching](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L773) preserves surviving endpoints and direction without moving external focus. (✅ done)
3. **Bound late corrections.** Layout changes can realign the passage for two seconds after a swap, history return or final resize. Fragment alignment takes priority. Reader input, navigation and disposal stop automatic correction. (✅ done)

## 🧪 Browser validation (✅ done)

1. **Build and check.** [Commands and results](./_validation/20261228.01-validation-sequence.md#environment): clean builds, 60 navigation assertions plus regressions and 359 authorization/provider assertions. (✅ done)
2. **Run visible Edge.** Five hosted runs per schedule in each mode, desktop traversal, real filesystem saves and controlled network responses passed. The lean atomic-save rerun passed after correcting the `.tmp` reload. (✅ done)
3. **Record evidence.** [Measurements and screenshots](./_validation/20261228.01-validation-sequence.md#sequence-and-results) distinguish requests, cancellations, wire statuses, frame samples and navigation traffic. (✅ done)

| Scenario | Acceptance target |
|---|---|
| Rapid / mixed / deliberate | 1 / 2 / 5 GETs versus 5 / 5 / 5 disabled. All 25 rapid headings appear. Correct settled destination, zero superseded results. |
| Five first visits; saved → cold → saved | Five and two starts respectively. Immediate misses. No stale cache write, redirect or paint. |
| Timer, delayed response, Retry, invalidation | Skip unstarted checks, abort obsolete fetches, wait 200 ms before feedback. One wake or Retry. |
| Equal tag, insertion, lost or duplicate anchor | Same node on confirmation. Otherwise one swap, no blank frame. Surviving anchors within 4 CSS px throughout or use fallback/clamp. |
| Links, Previous/Next, history, eviction | Fresh visits start at zero. Restore repeated visits independently even after eviction. Isolate readers and mounts. |
| Fragment and delayed layout | Top within 4 px or scroll limit. No same-page GET. Input stops correction without stealing focus. |
| Resize while reading or away | 1,366 × 850 → 930 × 850 → 760 × 700 and back, plus pane drag. Within 4 px, no observer loop. |
| `204`, `401`, `403`, `404`, `503` and reset | Correct landing or host status. Reload clears previews and positions. No saved preview or checking indicator when disabled. |

## 🚦 Exit criteria and rollback (🟡 todo)

1. **Complete documentation.** The reader matrix passed. To do: update and verify the generated pages below before marking the plan `done`. (🟡 todo)
2. **Exercise rollback.** Restarting with `Site__ArticlePreviewEnabled=false` restored blocking navigation, not the old positioning code. Rolling back positioning requires a matched client and script build or the previous desktop package. (✅ done)

## 📚 Documentation closure (🟡 todo)

| Evidence | Outcome |
|---|---|
| Implementation change set | The [validation record](./_validation/20261228.01-validation-sequence.md) lists 11 files and scoped fingerprints. Only the reader, notification and corresponding check changes belong to this work. |
| Execution reference | `20261228T121404Z-article-refresh`, standalone session 1. |
| Resulting behavior | Fast checks stay quiet. Matching saves refresh the displayed article. Browser history and reflow retain the passage. |
| Work-item analysis | Update: [analysis](./03-pages-navigation-refresh-improvement.analysis.md) distinguishes baseline from current results. Skip: original request and sibling access analyses, whose settings and permissions didn't change. |
| Impact assessment | Behavior and use cases: live reading and history. Logical architecture: watcher, hub and shared reader. Reference: feedback timing and event payload. Validation: [33 scenarios](./_validation/20261228.01-validation-sequence.md). Security: existing role-set visibility and server authorization retained. Physical architecture, DevOps and other: no new service, deployment, storage or setting. |
| Propagation | `plan_run.py dependents`: zero edges, zero linked-only consumers. Skip [navigation rules](../../../06.00-reference/06-navigation-rules.md): lean edits still invalidate and notify without eager rebuilding. |
| Product documentation | Update: [desktop instructions](../../../../../devops/client/README.md#install-and-open). Generated pages blocked: update [configuration](../../../06.00-reference/01-configuration-settings.md#L77) for 1,000 ms dispatch plus 200 ms feedback and [endpoints](../../../06.00-reference/02-http-endpoints.md#hub) and [hub contract](../../../06.00-reference/03-navigation-hub-contract.md) for `ArticleChanged(string mountedKey)`. Extend [browser client](../../../03.00-architecture/03-browser-client.md) and [caching](../../../03.00-architecture/05-caching-and-invalidation.md) for passage restoration and targeted eviction. |
| Verification | SmartDocs rendered all five edited documents. All 256 local links resolved and 44 images passed integrity checks. Generated source-only update blocked: [repository roles](../../../../../AGENTS.md#repository-roles) leave configuration unbound. No manager or authorized alternate was available. No generated pages, dossiers or stamps changed. See [open decisions](#open-decisions). |
| Signals | [Two new findings](./03-signals.md): standalone brief lint and desktop icon loading. Generated-page work remains in `close`. |

## 🗂️ Park lot

- Cold delay → deferred without a measured load problem and first-content budget.
- Persistent history → excluded to limit reader data lifetime.
- Larger cache or freshness grace → deferred without evidence of capacity pressure or permission to skip checks.

## 💡 Conclusion

The performance target is fewer unnecessary **starts**, not merely correct final content. The reading target is the same **visible passage**, not the same scroll number. Both can be tested independently.

## 📚 References

- 📘 [Analysis](./03-pages-navigation-refresh-improvement.analysis.md) and [validation](./_validation/20261228.01-validation-sequence.md) [Repository]. Compare baseline and implementation. Include browser limitations and source identities.
- 📘 [Timed replay](../../../../../scripts/performance/replay-timed-articles.js) and [preview checks](../../../../../eng/metadata-checks/ArticlePreviewChecks.cs) [Repository]. Define reproducible schedules and clock boundaries. Cover invalidation and request races.

<!--
work_item_metadata:
  execution_history:
    - execution_id: "20261228T121404Z-article-refresh"
      session: 1
      conversation_id: "f8eeeb39-e37e-4cae-b095-e12245d0479d"
      conversation_link: null
      executor_agent: Copilot
      host: VS Code
      model_tiers: host-selected
      intake: "Manual intake: standalone legacy narrative plan, scoped to this checkout and local fixtures. Added the dependency table and live-save amendment before implementation."
      started_at: "2026-12-28T12:14:04Z"
      ended_at: "2026-12-28T15:35:21Z"
      outcome: blocked
      cost: "unavailable — no host cost report"
      variance: "Planned 120 min and 1200 AIU; elapsed 201 min (+81), AIU unavailable. Verification included asset-map recovery, repeated browser runs and lean atomic-save repair. No per-step clock."
      stop: "Only close remains. See Open decisions for the owner-confirmed binding and manager run. Standalone preflight also reports brief-start-message; no processing brief was fabricated. Zero steps gated by the helper."
      evidence: ["./_validation/20261228.01-validation-sequence.md"]
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
article_metadata:
  filename: "03-pages-navigation-refresh-improvement.plan.md"
  created: "2026-12-28"
  last_updated: "2026-12-28"
-->
