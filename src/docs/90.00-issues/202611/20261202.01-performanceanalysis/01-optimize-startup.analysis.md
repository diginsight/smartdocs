---
title: "Startup: listening, discovering folders, and serving the first reader"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [performance, startup, navigation]
description: "Separates host startup from background discovery and first-reader work using the December 2 trace, the saved counts, and the November baseline."
publish: false
---

# Startup: listening, discovering folders, and serving the first reader

**SmartDocs listened after 7.037 seconds; it didn't take three minutes to start serving.** A separate background pass took 182.737 seconds to verify navigation counts. The first recorded reader arrived *after* that pass and still triggered a 66.638-second metadata check on the navigation hub. These are three different clocks with different remedies.

## 📚 Table of contents

- [⏱️ Startup timeline](#startup-timeline)
- [🌳 What the background pass did](#what-the-background-pass-did)
- [⚖️ What changes at scale](#what-changes-at-scale)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## ⏱️ Startup timeline

The source is the December 2 Development host's `Diginsight.SmartDocs.Web.20261202.log`, compared with checkout `78047b0`. Times below are UTC. To reproduce the counts, group records by trace ID, count method **starts**, and pair named starts and ends. Early startup records were buffered; file order isn't always time order. A tagged record is not an I/O operation, and an inclusive duration is not CPU time.

| UTC | Event | What it establishes |
|---|---|---|
| 18:29:12.869 → 18:29:19.906 | `Program.Main` first activity → first HTTPS listen | 7.037 s from the first application marker, **not** from OS process creation. Host construction, branding resolution, and filesystem watcher initialization have different owners; the log doesn't attribute all seven seconds to any one of them. |
| 18:29:19.909 → 18:29:21.919 | Application started → warm-up announced | The service waits for the first completed response **or** a two-second grace after startup. It doesn't require a first visitor. |
| 18:29:21.926 → 18:32:24.663 | `RunStartupWarmupAsync` | The snapshot seeded **267** cells in about 40 ms. Discovery then reached **266** section prefixes plus the retained site root, pruned none, and saved the result. |
| 18:32:24.645 | Persisted snapshot write | Format 2 contained **267 complete cells**, a root count of **1,798**, and a complete root-own count of **0**. The browser later showed 1,798. A zero root-own contribution here doesn't mean it can be omitted elsewhere. |
| 18:37:07.535 → 18:37:11.263 | First observed reader document trace | 3.728 s between its first and last tagged records; seven filesystem listings and 14 gets. No evidence that this reader waited for discovery. |
| 18:37:12.777 → 18:38:19.415 | First `NavHub.OnConnectedAsync` | 66.638 s **after** the document request. Its seven metadata fingerprints aren't part of startup discovery; see the [status analysis][status]. |

## 🌳 What the background pass did

The [startup service][warmup] loads last-known count, latest date, and coverage—not folder membership, article heads, or proof of the current content revision. It requests the site root, then [walks each root depth-first][metrics]. The seven branch durations, in traversal order, were about **42.9, 8.13, 52.9, 39.9, 26.0, 10.0, and 2.09 seconds**. After all branches it prunes unreachable cells, folds the root, and saves. The unconditional second tree walk was already removed.

| Counter in the startup trace | Observed | Interpretation |
|---|---:|---|
| Filesystem `ReadHeadAsync` / `ListChildrenAsync` / `GetAsync` | 2,338 / 493 / 429 | Calls at the physical provider boundary, not unique files, bytes, or OS disk misses. A count snapshot doesn't make these inputs resident. |
| Cached level requests / actual level builds | 523 / 267 | A second call to the level cache isn't necessarily a second build. Discovery already passes same-version levels to its branch-end fold. |
| Drain starts / nonempty fold summaries | 173 / 169 | The summaries account for 268 folder folds and **all 169 reported zero values changed**. Verification is necessary; scheduling and scanning repeatedly are the candidates for removal. |
| Counts-ready publication calls / tagged log records | 9 / 61,502 | Nine calls aren't nine client deliveries. No reader was observed during this walk. Verbose instrumentation makes these useful work counts, not a Release benchmark. |

## ⚖️ What changes at scale

A [level build][builder] lists a folder and scores its entries, sometimes looking into a child to decide whether to collapse it to an article. The concurrency limit applies **per build**, not per replica. A previous [counting fixture][nov-analysis] needed 256 head keys for one wide level. The [foreground gate][gate] yields between levels, not between those reads. Running more roots in parallel could shorten the background clock by making an unrelated reader slower. Conversely, an idle long-lived transport holds a request lease; it isn't sustained demand for disk or CPU.

The [metrics drain][metrics] scans tracked cells, sorts eligible ones deepest first, and may run on a 400 ms timer without the discoverer's level inputs. Under a slow walk, many small drains can repeat the scan. Each new replica also has to establish its own process state. The live test didn't overlap a reader with startup or run Blob storage; interference and multi-replica origin load are risks to **measure**, not observed outages.

November already delivered shallow, deduplicated hints (one consumer, 32 slots, 30-second expiry), demand-built search, and change-driven invalidation. Reader prefetch is off by default. The [November 30 proposal][nov-plan] for fair scheduling, checkpoint folds, and published artifacts was a plan, not a shipped speedup. Its older 1,171-second trace used a different corpus and profile; dividing it by 182.737 would be misleading.

## 💡 Conclusion

Count the first correct page and the last verified folder separately. An unchanged count is evidence of a successful check, not permission to skip future verification. Across the four plans, the review order is:

| Priority | Candidate | Why this order |
|---|---|---|
| First: foreground work with a direct counter | [Sidebar projections](02-optimize-navbar.plan.md), then [document policy reuse](03-optimize-navigation.plan.md) | The same deep reload did 44 folder lookups for 17 prefixes and resolved seven policies twice. Both changes can be tested independently on the reader's critical path. |
| Next: time until live updates are reliable | [Cold notification baseline](04-optimize-statusinformation.plan.md) | The first connect was slow even after discovery finished. Remove repeated visibility passes, then measure how much time the required metadata walks still take. |
| Independent startup trial | [Checkpoint folds and fair scheduling][plan] | The work is measurable now; whether it delays an active reader needs an overlap test. Start here first if the deployment problem is restart or scale-out pressure rather than document refresh. |

The [sidebar analysis][sidebar] follows the first recommendation from the server through the existing browser.

## 📚 References

- **[Startup service][warmup], [metrics index][metrics], [level builder][builder], and [foreground gate][gate]** 📘 [Repository]. These implement the grace period, traversal, fold, and scheduling boundaries measured here.
- **[November cold-navigation investigation][nov-analysis] and [advanced startup plan][nov-plan]** 📘 [Repository]. These separate previously measured work from experiments still awaiting execution.
- **[Matched Release replay][release]** 📘 [Repository]. The smaller fixture supplies a control method, not a target for this Development host.

[warmup]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs#L96
[metrics]: ../../../../Diginsight.SmartDocs.Web/Navigation/FolderMetricsIndex.cs#L171
[builder]: ../../../../Diginsight.SmartDocs.Web/Navigation/DynamicNavBuilder.cs#L88
[gate]: ../../../../Diginsight.SmartDocs.Web/Navigation/ForegroundRequestGate.cs#L34
[nov-analysis]: ../20261126.02-performance-analysis/05.02-advanced-optimization-startup-&-cold-nav.analysis.md
[nov-plan]: ../20261126.02-performance-analysis/05.02-advanced-optimization-startup-&-cold-nav.plan.md
[release]: ../20261126.02-performance-analysis/_validation/20261129.02-validation-sequence.md
[status]: 04-optimize-statusinformation.analysis.md
[sidebar]: 02-optimize-navbar.analysis.md
[plan]: 01-optimize-startup.plan.md

<!--
article_metadata:
  filename: "01-optimize-startup.analysis.md"
  type: "explanation"
  created: "2026-12-02"
  last_updated: "2026-12-02"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
