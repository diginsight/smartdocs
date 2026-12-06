---
title: "Keep shared fills fresh and put readers ahead of discovery"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [performance, scalability, caching, navigation]
description: "A release order and test gates for fresh shared fills, cheaper full refreshes, and bounded discovery under reader traffic on one or more replicas."
goal: "Prioritize SmartDocs scalability work so equivalent misses share one current result, discovery doesn't crowd out readers, and the largest measured foreground costs fall first."
status: actionable
publish: false
---

# Keep shared fills fresh and put readers ahead of discovery

## 🎯 Goal

Fix the [reproduced stale navigation fill][race] first. For speed, start with the repeated folder and policy work on a full page refresh. Run the discovery/reader overlap comparison immediately; move scheduling ahead of the refresh optimization only if the comparison shows contention. **Ready for review; no implementation step has been executed.** This plan owns the cross-layer cache tests and release order. The four sibling plans own their respective changes; don't execute the same work twice.

## 📚 Table of contents

- [🎯 Goal](#goal)
- [🔑 Make shared fills safe across changes](#make-shared-fills-safe-across-changes-todo)
- [📄 Remove repeated foreground work](#remove-repeated-foreground-work-todo)
- [⚖️ Decide when discovery needs a budget](#decide-when-discovery-needs-a-budget-todo)
- [🧪 Acceptance and rollback](#acceptance-and-rollback-todo)
- [🔎 Discovery](#discovery-todo)
- [❓ Open decisions](#open-decisions)
- [🅿️ Park lot](#park-lot)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🔑 Make shared fills safe across changes (🟡 todo)

<!-- 1. **Turn the held-read control into a regression test.** Extend the [provider fixtures][checks] with real SmartCache and the [coordinated wrapper][wrapper], not a dictionary standing in for the cache. For each of raw listing, built level, and flat index: capture membership A in a cold factory; hold it; change to B; invalidate the affected branch; start a second reader; release the factory; then make a fresh ordinary read. Parameterize local and received invalidations. Keep the existing article test as a positive control. The current non-Blob baseline returns A for all three navigation readers; the acceptance result is **B for all three**, with one fill per necessary generation for this single edit. Also complete the old producer *after* a newer one where distinct generation keys permit it. (🟡 todo) -->
2. **Reject a superseded result, not just a resident entry.** In the [listing][listing] and [navigation cache][nav], stamp each envelope with the branch generation observed **before** its inputs are read. Check the producer origin and generation on return, including ordinary hits and joined calls. Reuse the [article/metadata pattern][article]; reread only if superseded, and don't let a late old value be accepted as current. A leaf edit affects the containing branch and the root index, not unrelated sibling levels. Process-local counters from different hosts aren't comparable. Preserve Blob revision keys, input deadlines, missing-entry semantics, and existing branch invalidations. Version the envelope/cache kind if older serialized entries can't be validated. (🟡 todo)
3. **Prove coalescing still works.** With stable input, hold a producer and issue eight equivalent reads: expect one source read/build per kind, identical results, and zero extra reads on the next hit. Hold key A and require unrelated key B to finish before release. Cancel one waiter while another survives; fault one producer and require all remaining waiters to see the failure and the next call to retry successfully. Exercise head-first and full-first ordering: up to one head plus one full read for the former; a completed full read must satisfy a later head. Restart and re-run with two independent caches; record fills **per replica** and never require a global winner from the default configuration. (🟡 todo)

## 📄 Remove repeated foreground work (🟡 todo)

1. **Ship request-local folder reuse first, then policy reuse.** Execute the prerender projection stage of the [sidebar plan][sidebar-plan], followed by the request-local policy stage of the [navigation plan][nav-plan]. Use the already-authorized row rather than looking it up in its parent again. Let all consumers in one request await its per-space outcome. On the deep replay, require **zero duplicate standalone parent lookups for known children**, at most one projection per distinct prefix, and **seven rather than 14 policy resolutions** for seven stable spaces. A one-space article GET must still check just its owner. Don't share personalized markup, visible rows, or grants between readers. (🟡 todo)
2. **Close the small browser gap independently.** Add a per-tab in-flight task for an unseeded [standalone folder fetch][client]. Two overlapping calls must issue **one HTTP GET**, a seeded call zero. A waiter may leave without canceling another. Key work by normalized prefix and the tab's current refresh generation; only the owning task may install records or remove its pending entry. Test a failed old request finishing after a replacement, a stale success after a newer push/refresh, retry after a transient fault, and two different prefixes progressing independently. Preserve the existing one-request children path and don't cache a transient failure as an empty folder. (🟡 todo)

## ⚖️ Decide when discovery needs a budget (🟡 todo)

1. **Run an overlap control alongside the cache tests.** Follow the [shared Release measurement protocol][protocol] on disposable hosts: same corpus, provider, logging, and cache limits. Compare cold/seeded startup with demand arriving *during* a wide level against the same demand without competing discovery; separately test a quiet start, an idle open hub, and two replicas starting together. Record first useful page/menu and warm switch p95, time to the last exact count per root, origin calls and peak in-flight by demand/background, queue wait, CPU, and evictions. Separate logical calls, joined waiters, producer starts, actual storage transactions, and Blob marker checks. Use bounded labels rather than file names or reader identities. (🟡 todo)
2. **If the overlap control shows contention, move scheduling up.** Execute the scheduling stage of the [startup plan][startup-plan]. Start with one shared **background** origin slot per replica; leave capacity for demand. Admit work at individual storage reads inside a wide level, not around an entire recursive walk that needs more permits. Rotate required roots and include startup, whole-site rediscovery, I/O-producing drains, and speculative fingerprint reconciliation. A reader joining a queued background fill promotes that producer instead of starting another or waiting for the background queue to drain. Current access/publication verification stays on the demand path. Never make different reader keys wait behind a single global mutex. (🟡 todo)
3. **Require progress in both directions.** With a background read held, a different demand read must start before release. When demand joins the same queued key, observe **one producer**. Under sustained readers, every required root must continue to advance; make a due background slice eligible at least once per second when its slot is free. Drop expired hints under pressure, not required reconciliation. A canceled or obsolete scan mustn't prune or persist a completed snapshot. Test [checkpoint folding][startup-plan] separately: at least 50% fewer nonempty discovery-attributed drain passes on the unchanged seeded fixture, without more physical reads or any loss of count coverage. (🟡 todo)
4. **Take the cold hub next; skip the scheduler change if readers didn't regress.** Execute the missing-baselines stage of the [status plan][status-plan]: collect missing visible spaces together, use the existing shared fingerprints outside the delivery gate, then recheck current visibility before sending. With seven stable spaces, target **at most two** all-space evaluations instead of eight, and one walk per missing space/generation across waiters. Measure time to first verified status, not transport lifetime or page latency. With known digests, require no new walks. (🟡 todo)

## 🧪 Acceptance and rollback (🟡 todo)

- **Freshness is a release gate, not a benchmark.** Run the [provider and Blob fixture entry points][commands] (`test-authorization` and `test-blob-recovery`). On an isolated filesystem host, add, rename with unchanged count, and delete an article during discovery. Compare settled listings, index, counters, root-own contribution, and unknown/partial/complete states to a clean walk. Verify unchanged sibling hits. On two Blob hosts retain missed-publication recovery, denial after revocation even with an old validator, bodyless authorized `304`, and `503` during incomplete publication. A server read after invalidation mustn't return old membership. No hidden counts, paths, or events may reach the other reader. (🟡 todo)
- **Promote speed changes separately.** Use at least three matched batches of 100 successful actions per interactive scenario; report failed/canceled actions separately. Compare the median batch p95 and control spread per the [shared protocol][protocol]. Require removal of the targeted work plus lower reader latency or attributable CPU beyond matched variation, with no reader regression beyond that band. Require complete convergence no slower than the slowest matched complete control plus its range. Validate the following in a visible browser: full refresh, warm switch, first/repeat expand, open menu after an edit, and current status after reconnect. Record sanitized results and screenshots under `_validation/` when executing. (🟡 todo)
- **Keep the changes independently reversible.** On a freshness or visibility failure, block release; if incompatible shared entries are involved, disable reuse of the affected representation and revalidate it rather than serving known-obsolete values. Revert a regressing request projection, client change, or scheduler independently; keep the freshness guard, authorization, revision checks, and required reconciliation. Don't flush the whole site, loosen a freshness limit, or disable current-policy checks to pass a timing gate. (🟡 todo)

## 🔎 Discovery (🟡 todo)

- If the shared control shows no foreground regression or origin pressure outside matched variation, don't ship a scheduler solely to shorten the startup stopwatch. If only folding demonstrates a gain, ship folding alone. If the slower workload is simultaneous replica starts, prioritize origin admission before prerender savings. If no representative Blob topology is available, mark cloud throughput and distributed miss sharing **unverified**; keep the per-host result. (🟡 todo)
- Replay hot hits with zero and with 1,000 disjoint recorded changes on the larger fixture. If the [branch-generation lookup][generation] pushes foreground time outside matched variation, bound the lookup cost before shipping the guard; don't remove the check. If it stays within variation, keep the simpler tracker. (🟡 todo)

## ❓ Open decisions

None block the local work. Queue sizes and timing controls are trial settings, not production service-level commitments.

## 🅿️ Park lot

- A distributed fill lock or publisher-built navigation index → defer until simultaneous cold replicas show material duplicate origin cost after local fixes; invalidation messages alone don't justify either.
- Footer rendering and initial connection retry → [04-optimize-statusinformation.plan.md](04-optimize-statusinformation.plan.md); neither requires footer polling.

## 💡 Conclusion

The first release should guarantee **one current answer**, not just one producer. The first speed release should remove the work a reader demonstrably pays for. Use active-reader measurements to choose between scheduling and notification work after that. Previous: [scale priorities analysis][analysis].

## 📚 References

- **[Analysis and isolated probe results][analysis], [provider fixtures][checks], and [Blob recovery controls][blob-test]** 📘 [Repository]. These define the baseline, the new regression case, and the invariants that must survive.
- **[Startup][startup-plan], [sidebar][sidebar-plan], [navigation][nav-plan], and [status][status-plan]** 📘 [Repository]. These plans own the detailed implementations and their independent rollback points.

[analysis]: 05-optimize-scale-priorities.analysis.md
[race]: 05-optimize-scale-priorities.analysis.md#what-happens-when-a-folder-changes-mid-read
[article]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L151
[listing]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L196
[nav]: ../../../../Diginsight.SmartDocs.Web/Navigation/CachedDynamicNavBuilder.cs#L84
[wrapper]: ../../../../Diginsight.SmartDocs.Web/Caching/CoordinatedSmartCache.cs#L44
[generation]: ../../../../Diginsight.SmartDocs.Web/Caching/MetadataInvalidationTracker.cs#L23
[client]: ../../../../Diginsight.SmartDocs.Web.Client/HttpNavProvider.cs#L50
[checks]: ../../../../../eng/metadata-checks/ProviderChecks.cs#L547
[commands]: ../../../../../eng/metadata-checks/Program.cs#L26
[blob-test]: ../20261126.02-performance-analysis/_validation/20261130.04-validation-sequence.md
[protocol]: 01-optimize-startup.plan.md#shared-measurement-protocol
[startup-plan]: 01-optimize-startup.plan.md
[sidebar-plan]: 02-optimize-navbar.plan.md
[nav-plan]: 03-optimize-navigation.plan.md
[status-plan]: 04-optimize-statusinformation.plan.md

<!--
article_metadata:
  filename: "05-optimize-scale-priorities.plan.md"
  type: "plan"
  created: "2026-12-02"
  last_updated: "2026-12-02"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
