---
title: "Reduce startup reconciliation work without delaying readers"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [performance, startup, navigation]
description: "An isolated comparison of checkpoint folding and fair background discovery, with independent gates for reader latency and exact count convergence."
goal: "Improve startup performance and scalability by bounding background work, while preserving first useful navigation, warm switches, and exact counts across all spaces."
status: actionable
publish: false
---

# Reduce startup reconciliation work without delaying readers

## 🎯 Goal

Reduce the repeated work in the [182.737-second discovery pass][analysis]. Don't move it ahead of listening, optimize for snapshot completion at a reader's expense, or mistake restored counts for current membership. This plan implements the scheduling and folding portion of the [November proposal][prior]; don't execute both as separate projects. **Ready for review; no step has been executed.**

## 📚 Table of contents

- [🎯 Goal](#goal)
- [📏 Shared measurement protocol](#shared-measurement-protocol)
- [⚙️ Startup trials](#startup-trials-todo)
- [🧪 Acceptance and rollback](#acceptance-and-rollback-todo)
- [🔎 Discovery](#discovery-todo)
- [❓ Open decisions](#open-decisions)
- [🅿️ Park lot](#park-lot)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 📏 Shared measurement protocol

The four plans use the same comparison rule; they don't depend on first shipping a startup change. Use isolated Release hosts, a visible console, and a visible browser with normal caching. Pin revision, build, logging, exporters, cores, storage provider, and memory limit. Give the [corpus generator][generator] a **new disposable root** for each size: `-Areas 2 -GroupsPerArea 2 -SectionsPerGroup 10` with `-ArticlesPerSection 4` or `40` produces **160 or 1,600 articles**. As in the [Release replay][release], remove `publish: false` **only from generated articles**. Require the exact full-visibility total before measuring. Include separate deep-branch fixtures and two synthetic readers with different visible spaces. Keep cache limits and reader hints unchanged.

Run cold/seeded restarts at least three times per variant; report each restart, not a p95 of three. Never restart, populate, or load-test the shared host for these trials.

For repeated interactions use at least **three matched batches of 100 successful actions** per scenario, alternate control/candidate order, and report failures, canceled requests, and timeouts separately. Compare the median of the three batch p95s; the control band is the largest minus smallest control batch p95. Promote a performance change only when it removes the targeted work **and** improves reader time or attributable CPU beyond matched variation, with no reader regression beyond the matched band. Widen the sample or retain the simpler control if inconclusive. Functional correctness isn't negotiable for a faster result. Record sanitized measurements and visible UI checks under `_validation/` when executing.

## ⚙️ Startup trials (🟡 todo)

1. **Instrument the control.** Use the [startup harness][measure] for listening and first page. Add clocks for first usable heading/menu, first result from each space, and final exact counts after pruning. Count physical reads by owner, in-flight demand/background work, fold invocations, cells examined, and level reuse. Sample CPU, allocations, working set, and cache evictions. Run seed absent, seed present, quiet, and readers active during discovery; distinguish idle hub transport from actual request work. (🟡 todo)
2. **Batch discovery-only folds.** In the [metrics index][metrics], keep levels for a bounded checkpoint (trial: up to 32 completed levels, or branch end). Fold children before parents using only inputs from the same generation. Don't schedule a timer for every discovery-only addition while that checkpoint owns it. Real watcher/publish invalidations still advance their stamps and schedule a drain; leave unfinished or superseded cells dirty. Compare this change alone against step 1. (🟡 todo)
3. **Rotate roots and bound origin reads.** In [warm-up][warmup] replace the uninterrupted root walk with resumable work per root, round-robin among required roots. Give background origin work one shared slot per replica in the first trial; yield after eight admissions or 25 ms, inside a wide level. Include hints and background rediscovery/folds that perform I/O. Put active demand and its verification outside that queue; promote a demanded shared fill rather than waiting on its own pause. Never expose a partly sorted level. (🟡 todo)
4. **Prevent starvation.** Make a due mandatory slice eligible at least once per second while the background slot is free. Don't treat an idle connected hub as permanent busy time. Required dirty scopes coalesce by generation; queue pressure may discard *hints*, not required work. Keep hints off for ordinary readers. Add a blocked-background-read test: a different demand read must start before the held read completes. (🟡 todo)

## 🧪 Acceptance and rollback (🟡 todo)

- On the unchanged seeded corpus, require at least **50% fewer nonempty discovery-attributed drain passes** without additional physical head/list/get calls. On changed data, compare every settled cell, coverage, newest date, and root-own contribution against a clean complete walk. No lost edit on a mid-fold invalidation; no prune or completed snapshot from a canceled or obsolete traversal. (🟡 todo)
- With an idle hub, continuous readers, and simultaneous replica starts, require every configured root to advance and ultimately converge. Test warm switches and first-unseen off-branch clicks against the shared rule. Bound convergence by the slowest matched complete control plus its run-to-run range. Replay missing/corrupt snapshot and missed Blob publication on isolated hosts before proposing a rollout for that topology. (🟡 todo)
- Compare folding and scheduling as separate changes. On any freshness, access, memory-budget, or latency failure, revert that stage to the previous timer/scheduler, preserve invalidation and reconciliation, and rerun the failing scenario. Don't restore old data over a newer revision. (🟡 todo)

## 🔎 Discovery (🟡 todo)

- If checkpointing reduces invocation counts but not CPU or reader wait outside noise, keep the current drain. If competing background reads cannot be demonstrated, retain demand scheduling as-is; don't increase parallelism to shorten a standalone stopwatch. If no representative Blob fixture or replica limit is available, mark deployment claims untested. (🟡 todo)

## ❓ Open decisions

None block the local trials. The example budgets are experiment controls, not proposed production defaults.

## 🅿️ Park lot

- Managed Blob head shards and publish-time rendering → defer to the [existing conditional trials][prior]; no new publication format is needed to test scheduling.
- First-reader metadata verification → [04-optimize-statusinformation.plan.md](04-optimize-statusinformation.plan.md); its clock starts after the document.

## 💡 Conclusion

Ship fewer folds or fairer scheduling only if readers benefit and all roots still settle. Previous: [startup evidence][analysis]. Next: [sidebar plan](02-optimize-navbar.plan.md).

## 📚 References

- **[Startup measurement harness][measure], [corpus generator][generator], and [Release replay][release]** 📘 [Repository]. These provide comparable fixtures and browser controls.
- **[Warm-up service][warmup] and [metrics index][metrics]** 📘 [Repository]. These are the implementation and rollback boundaries.

[analysis]: 01-optimize-startup.analysis.md
[prior]: ../20261126.02-performance-analysis/05.02-advanced-optimization-startup-&-cold-nav.plan.md
[warmup]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs#L96
[metrics]: ../../../../Diginsight.SmartDocs.Web/Navigation/FolderMetricsIndex.cs#L171
[measure]: ../../../../../scripts/Smartdocs.Startup.Measure.ps1
[generator]: ../../../../../scripts/Smartdocs.ContentTree.Generate.ps1
[release]: ../20261126.02-performance-analysis/_validation/20261129.02-validation-sequence.md

<!--
article_metadata:
  filename: "01-optimize-startup.plan.md"
  type: "plan"
  created: "2026-12-02"
  last_updated: "2026-12-02"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
