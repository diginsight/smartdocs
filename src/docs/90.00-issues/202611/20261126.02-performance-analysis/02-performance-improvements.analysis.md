---
title: "Navigation performance with production logging"
author: "GitHub Copilot"
date: "2026-11-29"
categories: [analysis, performance, navigation, caching]
description: "Which navigation costs survive Warning-level logging, where the server repeats work, and which cache ages, retention limits, and quotas to use."
publish: false
---

# Navigation performance with production logging

**Keep the article cache and the production Warning filter. Remove repeated tree walks before increasing cache lifetimes.** The 38 lines on a fully cached article request were all Debug. None of those records would reach a log sink at Warning. But the same filter won't eliminate a filesystem listing, a folder fold, or a metadata fingerprint. Those operations, not the number of printed lines, make the strongest case for a change.

This analysis revisits the [November 29 browser test][browser] against checkout `193a10e`. It adds a severity count from the original application log, an isolated provider test, and a source trace of each candidate. It does **not** substitute a development timing for a production benchmark. The [implementation plan][plan] gives each change a test and a reason to roll it back.

**Execution update:** The [Release validation sequence](_validation/20261129.02-validation-sequence.md) tests the findings below against the unmodified control. With a hub connection overlapping navigation, median batch p95 fell from **606.4 to 301.5 ms**. Without that overlap the observed improvement stayed within the control's variability. Keep Warning logging, current retention and capacity. The candidate defaults `Site:NavigationPrefetch` to `false`: a reader's folder request doesn't queue its children unless explicitly enabled. A named publish still suggests its affected parent. The remaining discussion describes the **pre-change** implementation at `193a10e`.

## 📚 Table of contents

- [🔎 What Warning removes](#what-warning-removes)
- [🧭 Where the server repeats work](#where-the-server-repeats-work)
- [📦 What to keep together and what to separate](#what-to-keep-together-and-what-to-separate)
- [⚙️ Recommended cache settings and quotas](#recommended-cache-settings-and-quotas)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🔎 What Warning removes

Grouping the **page request's own records by trace ID and level** gives the following results. Background work in the same time window isn't charged to the page.

| November 29 case | Records in the diagnostic log | Of these records, eligible at Warning | Actual demand work |
|---|---:|---:|---|
| Slow conditional request `5627f0c9` | 38 Debug | 0 | Three fresh hits, no physical reads, bodyless `304`. |
| Fourteen fully fresh requests in the two browser batches | 38 Debug each | 0 | One route, one full article, and one owning-space policy hit each. |
| One policy-expired request in each batch | 49 Debug each | 0 | Route and article hit; **two gets and one listing** per policy refresh. No article reread. |

That's **630 Debug records and zero records at Warning or higher** across the 16 batch requests. It is a severity count, **not** a timed Warning replay. In the development run, median selection-to-heading was 2,023.5 ms during a hub initialization and 725.5 ms afterward. All 16 returned a wire `304`. Neither the difference nor the wall time of an individual request is a measurement of logging CPU.

The [base category filters][logs] already select Warning for SmartDocs and SmartCache; `Microsoft.Hosting.Lifetime` at Information is a separate category. There's one important distinction: **suppressing a record isn't the same as disabling an activity**. The [current instrumentation][activity] explicitly uses the normal application source for method spans; `HotPath` is retained for compatibility. Whether a span is created, sampled, or exported depends on the listeners and effective configuration. The older `HotPath=false` comment in [base settings][sources] no longer describes the lookup call sites. Don't extrapolate the [October CPU comparison][october] to this build, remove useful diagnostics, or count 38 formatting/file writes in production. Keep the primary benchmark at Warning; vary only filtering for a diagnostic comparison, and only sampling/listeners for a separate experiment if a profile warrants it.

## 🧭 Where the server repeats work

### Connection setup: a short policy age drives a long metadata walk

The [hub publisher][connect] evaluates current visibility, **awaits a digest for every visible space**, remembers the role group's baseline, then sends visibility and counts. Each [digest][digest] enumerates descendants, collects metadata, sorts it, and hashes it. Cached inputs save some origin calls but don't skip the traversal. Two observed connections made **277 and 270 filesystem listings** and spent **204 and 259 seconds** initializing. Those weren't article handlers.

The per-space task has a freshness window of `min(Access, Structure)` (30 s), measured **from creation**. A computation took 107 s. A second caller after 30 s can therefore start another task for the *same generation* before the first finishes. That overlap is possible from the code; the log doesn't prove it occurred. The existing [synthetic test][fixture] illustrates the distinction: rerunning `test-authorization` passed **205 assertions**; the cold digest used **68 listings and 12 reads/parses**, and **100 warm calls added none**. Another test deliberately advances the clock 31 s and expects a new walk. These are fixture results, not storage latency measurements.

The useful split is **permission now, metadata revision separately**. Keep evaluating current root policy. Reuse an in-flight digest until it completes or is superseded, age completed results from successful completion, and retain the last verified digest per owning space for comparing publications. Known, unchanged spaces shouldn't need a descendant scan to initialize a connection. A whole-site publish with no changed-path manifest still needs reconciliation: a global version bump doesn't say *which* readers saw a change. The [role-group comparison][roles] distinguishes that case from a named carrier change; the [client][client] force-reloads on a refresh or reconnect. Sending indiscriminate refreshes would trade server walks for client reloads.

### Startup and invalidation: several callers ask for the same branches

[Startup][startup] discovers section prefixes through navigation levels, drains counts after each root, prunes unreachable cells, folds the root, and then warms **all levels again**. [Discovery and folding][fold] both obtain a level. The November trace recorded 3,237 physical head reads; **1,461 heads and 137 level builds came after pruning**. These aren't full Markdown renders. A metrics snapshot seeds counts, not current membership. Keep discovery and pruning; remove the unconditional repeat sweep after successful coverage. Don't extend reader freshness to make a 27-minute traversal fit under one TTL.

There are two further sources of speculative work:

- The [children endpoint][children] enqueues the same depth-three warm for a `304` as for a `200`. The [single queue reader][queue] starts after startup and drops the pending key **before** execution. Six jobs ran after startup; the first had waited about 23 minutes. Pending-only deduplication doesn't cover in-flight work, an ancestor job that covers the requested depth, or work already completed by discovery.
- A named-path invalidation [locally][local-publish] **and on a companion node** [remotely][remote-publish] enqueues `All`. That job requests the flat index and recursively warms all levels, even though the cache rule names a branch. Keep invalidation immediate and correct on every node; schedule warming separately. Multiple nodes need not all scan unrelated branches after one file edit.

[Recursive warming][warm-level] limits parallelism **per sibling group**, not across the whole traversal. The [foreground gate][gate] waits for idle **or** a two-second timeout per checkpoint; [the middleware][gate-binding] surrounds long-lived hub transport requests too. A long wall time can include deliberate waits, not just CPU or I/O. Count gate-wait time before changing it. Increasing global parallelism would also affect demand work and is not the first remedy.

### Metrics and folder responses: reads that cause more reads

The [change publisher][push] and [root-record builder][roots] call `folders.Invalidate` before projecting values. Today [that method][folder] **dirties tracked metrics** and [schedules another drain][dirty]; it doesn't clear a cached folder DTO. `OnMetricsChangedAsync` is itself invoked by a drain. Both broadcast paths can build records before they know whether any group is listening. In one observed interval **51 of 63 drain summaries** reported no changes; two pushes built records for zero groups. Some no-change folds are legitimate. The testable waste is **an unchanged projection causing a new invalidation**, not every drain with zero changes.

On `/_nav/children`, the server already holds the classified, reader-filtered level. For each visible section it then [gets the folder independently][reader], re-fetches the same parent level, and searches it for that child. For *k* section children in a parent of *n* nodes, that's up to *k* extra parent lookups and *k × n* comparisons, even on hits. Project directly from the known node and live metrics. Keep the standalone folder lookup, unknown-folder behavior, field filtering, and reader-specific root totals. Unlike the article endpoint, a conditional children response still serializes and hashes the filtered response. Measure that residual cost **after** removing the repeated parent work.

## 📦 What to keep together and what to separate

| Decision | Reason and boundary |
|---|---|
| Keep the route reference separate from the canonical article. Keep head, render, wire bytes, and ETag on one revision by default. | A fully fresh [article][article] avoids source I/O, rendering, serialization, and body hashing. The [page endpoint][page] checks the ETag after authorized resolution. A `304` still costs a round trip; preserve `private, no-cache` rather than trading revocation for a positive browser TTL. |
| Keep physical membership, classified levels, and policy distinct. Share work within a traversal or response, not across readers. | Listing a directory, classifying its children, and authorizing the current reader answer different questions. Don't create a second independently expiring folder or policy cache. Counts and coverage are live projections. |
| Check expiry boundaries **before** tuning ages independently. | A [positive fallback route][route] doesn't take the shorter negative-route check, although it depends on an earlier missing candidate. A [head read][head] checks at `Content` but decides whether to recheck a miss by comparing `Missing` with `Structure`. Different settings expose that mismatch. A head refresh after expiry can replace a full record with a head-only value. Never treat an unchanged prefix as proof that the rest of the article is unchanged. |
| Profile remaining true-hit costs at Warning. | The [generation tracker][generation] scans changed branches under a lock, including route candidates. A valid [metadata envelope][envelope] reconstructs immutable fields and policy comparers; [reporting][report] constructs a diagnostic signature even for an unchanged result. Benchmark an empty and a populated change history. Only optimize measured costs; don't cache a reader's permission verdict on a shared record. |
| Split distributed bytes only if they actually travel. | With the optional Redis store, a local miss and distributed hit may fetch a full article to answer a head or `304`. Measure **backend bytes**, not browser bytes. Only then try a compact header/tag referencing immutable bytes for the same revision. A missing body must recover on a `200`; an old body must never inherit a new tag. |

## ⚙️ Recommended cache settings and quotas

Use the following as the **production starting profile**, not a claim that one set of numbers is optimal for every corpus. Keys below are relative to `Diginsight:SmartCache` unless stated otherwise. The [binding][binding] distinguishes call-specific read tolerances from global retention and the in-process size limit.

| Setting | Recommended now | When to change it |
|---|---:|---|
| `SmartDocs:Access` / `Missing` | **30 s / 30 s** | Hard policy check, including confirmed absence; short true-negative window. Don't extend either. If policy-expiry waits dominate, trial a coalesced refresh at 20–25 s **for recently used roots only**; at the deadline wait for current policy, never serve an expired grant. |
| `SmartDocs:Content` / `Structure` / `NavLevel` | **5 min / 5 min / 5 min** | Preserve the existing missed-notification tolerance per input. A newly filled level may depend on an already-aged listing/head; equal settings don't guarantee five-minute end-to-end visibility. Test an edit near the boundary and bound derived validity by the oldest relevant dependency rather than raising all three. |
| Global `MaxAge` / `SmartDocs:NavIndex` | **7 days / unset (inherits)** | The expensive search index is invalidation-led. This isn't the TTL for ordinary article navigation. Shorten index age only against an explicit missed-publish search freshness objective and a measured rebuild cost. |
| `SlidingExpiration` / `AbsoluteExpiration` | **7 days idle / 31 days maximum** | Retention controls whether a prior value is available for reuse, not whether it is current. Trial **1 day sliding**, then independently **7 days absolute** only if cold entries displace hot data; replay reuse beyond those ages. |
| `SizeLimit` | **64,000,000 estimated units per host** | During startup, all **3,318 reason-bearing eviction callbacks were `Replaced`**; none reported `Capacity` or `Expired`. That's not proof of spare memory over a week. Measure hot-set size, admission/refills, managed heap, working set, and headroom per replica before resizing. The [actual article estimate][size] counts source bytes, response bytes, and strings; it has no universal 20,000-unit floor. |
| Speculative work budget (proposed; not current settings) | **Start with one active folder warm per host, 32 pending hints, depth one beyond the loaded level, and 30 s maximum hint age.** | These are trial limits, not SmartCache options. Count queued plus running coverage. Drop stale/covered hints before I/O, never required invalidation, reconciliation, or demand. Compare *no hints* first; retain speculation only if it improves the first unseen folder without hurting article revisits. |

Don't disable `Site:LegacyMetadataCompatibility` as a general speed setting. [Root refresh][metadata] can require a second carrier lookup and a listing to distinguish absence from misnaming. A deployment with **all** roots verified canonical and equivalent can trial switching compatibility off; a legacy-only, conflicting, or unverified mount means leave it on.

## 💡 Conclusion

The production decision isn't “write fewer than 38 lines.” At Warning those lines are already absent. The best-supported changes are to stop scanning known spaces on connect, stop rebuilding covered branches, and stop marking counts dirty when sending them. Keep the current cache ages and capacity until a matched Release replay shows **which** constraint costs latency or memory. Next: review the [implementation and rollout plan][plan].

## 📚 References

- **[November navigation measurements][browser] and [original navigation plan][original]** 📘 [Repository]. The measurements separate demand from concurrent work. The original plan owns the article response and policy contracts; this follow-up doesn't reopen the implemented stages.
- **[Provider regression cases][fixture] and [current activity-source contract][activity]** 📘 [Repository]. Reproduce cache behavior without using a live deployment and explain why filtering records isn't equivalent to disabling spans.
- **[Cache configuration][settings] and [option binding][binding]** 📘 [Repository]. Use these keys when recording the effective deployment profile; don't infer runtime settings from the diagnostic log alone.

[browser]: 01-standard-navigation-performance.analysis.md
[original]: 01-standard-navigation-optimization.plan.md
[plan]: 02-performance-improvements.plan.md
[october]: ../../202610/20261001.01-perfanalysis/01-startup-and-navigation-optimization.analysis.md
[activity]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Observability.cs#L14
[logs]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/appsettings.json#L158
[sources]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/appsettings.json#L57
[settings]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/appsettings.json#L127
[binding]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Program.cs#L165
[digest]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/VisibleMetadataFingerprint.cs#L27
[connect]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L309
[roles]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/ActiveRoleSets.cs#L59
[client]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor.cs#L108
[fixture]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/eng/metadata-checks/ProviderChecks.cs#L630
[startup]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs#L105
[queue]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs#L28
[fold]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/FolderMetricsIndex.cs#L282
[warm-level]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/CachedDynamicNavBuilder.cs#L152
[gate]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/ForegroundRequestGate.cs#L33
[gate-binding]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Program.cs#L376
[children]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Endpoints/NavEndpoints.cs#L58
[local-publish]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Endpoints/NavEndpoints.cs#L180
[remote-publish]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/RemoteNavigationInvalidationService.cs#L23
[push]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L208
[roots]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L359
[folder]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/FolderRecordProvider.cs#L29
[dirty]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Navigation/FolderMetricsIndex.cs#L132
[reader]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs#L120
[article]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L52
[head]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L124
[size]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L261
[route]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Rendering/RenderedPageProvider.cs#L46
[page]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs#L91
[generation]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Caching/MetadataInvalidationTracker.cs#L17
[envelope]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Metadata/MetadataSnapshotEnvelope.cs#L51
[report]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs#L177
[metadata]: https://github.com/diginsight/smartdocs/blob/193a10e2f7003fc32141771075410040fdd38047/src/Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs#L111

<!--
article_metadata:
  filename: "02-performance-improvements.analysis.md"
  type: "explanation"
  created: "2026-11-29"
  last_updated: "2026-11-29"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
