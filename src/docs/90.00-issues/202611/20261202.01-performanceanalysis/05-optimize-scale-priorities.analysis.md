---
title: "What to fix first for SmartDocs scalability"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [performance, scalability, caching, navigation]
description: "Which SmartDocs reads share a cache fill, where discovery competes with readers, and why folder freshness and full-page navigation come first."
publish: false
---

# What to fix first for SmartDocs scalability

**Is discovery low priority?** It waits for the server to listen and yields between folders, but it doesn't reserve capacity for readers or interrupt a wide folder already being scanned. **Do two misses for the same key share the work?** Yes for the main server caches on one replica: eight overlapping readers caused one fill in each of five tested operations. That guarantee doesn't extend to every layer or across independent replicas by default.

**Fix folder freshness first; optimize full page refreshes next.** In two isolated runs, a folder edit during a cache fill left the *next* reader with the old listing, menu level, and search index. On the reader's critical path, the strongest measured waste was different: a deep page refresh made 44 standalone folder calls for 17 prefixes **without touching the filesystem**. Another cache lock wouldn't fix either problem.

## 📚 Table of contents

- [⏱️ When discovery yields to a reader](#when-discovery-yields-to-a-reader)
- [🔑 Which callers share a fill](#which-callers-share-a-fill)
- [🔄 What happens when a folder changes mid-read](#what-happens-when-a-folder-changes-mid-read)
- [🧭 Order of changes](#order-of-changes)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## ⏱️ When discovery yields to a reader

The [startup service][warmup] waits for `ApplicationStarted`, then for the first completed response **or** a two-second grace period. It loads a snapshot of counts, dates, and coverage; it doesn't load current folder membership or pre-render every article. It reads the site root, then walks each mounted root depth-first, one root at a time. Listings, metadata, and parsed Markdown heads warm the inputs used by menus. The walk reconciles counters, then prunes unreachable folders and saves. Skipping verification because a snapshot exists would leave edits made while the host was down undetected by the counters.

The [foreground gate][gate] waits for requests to finish **or for two seconds to elapse** before admitting another level. In an isolated test with a request lease held continuously, the production gate admitted background work after **2.014 s and 2.008 s**, before the lease was released. Once admitted, a [level build][builder] scores siblings concurrently. `MediumConcurrency` limits that *one build*, not the combined reads from discovery, page requests, and hub verification. A reader arriving halfway through a level can't reclaim I/O already issued. Conversely, an idle long-lived transport can hold the [request-wide lease][lease] without reading content.

The 400 ms [metrics drain][drain] can fetch a level independently. A [whole-site change][rediscover] coalesces rediscovery requests but calls the walker without startup's foreground callback. The shallow hint queue is already bounded (32 pending, one consumer, 30-second age); reader prefetch is off by default. Lowering a thread's priority wouldn't reserve storage capacity for a reader.

**What the log proves:** the [December 2 startup trace][startup] measured **7.037 s to listen**, then **182.737 s of discovery**, including 2,338 filesystem head reads, 493 listings, and 429 gets. It restored 267 complete count cells and finished with 1,798 articles. All 169 nonempty fold summaries reported zero changes. The first recorded reader arrived **after** discovery. This shows an opportunity to batch folds, not a three-minute user stall. The gate test demonstrates possible overlap, not its latency cost.

## 🔑 Which callers share a fill

Here, *one fill* means one caller fetches or builds a missing value while other callers await that result. The [server key][key] distinguishes operation kind, mounted path, and, for Blob, verified publication revision. Slash normalization doesn't make all differently cased storage keys equivalent. A raw listing, an ordered menu level, and a reader-filtered folder record answer different questions; sharing by path alone would be incorrect.

| Operation and scope | What happens on an overlapping miss | Limit of that evidence |
|---|---|---|
| Markdown head or full article, per server cache (`article-v2`) | Eight full reads → **one origin get**, one response validator. With a head fill first and eight full readers waiting → **one head read plus one full get**; all eight got rendered bytes. | A head can't satisfy a body request. A missing entry, a changed generation, or an expired validator can legitimately require another check. Raw header text and binary downloads bypass this [article cache][article]. |
| Raw folder children (`children-v2`), menu level (`nav-level-v3`), and flat search index (`nav-index`), per server cache | Eight callers **per kind** → **one listing**, **one level build**, or **one index build**, respectively. The [listing][listing] and [navigation caches][nav] each opt in. | One level build can still need many **different** heads. A cached level also respects its earliest input deadline. Eight calls to the wrapper aren't eight origin reads. |
| Folder metadata (`metadata-v2`, or its legacy-compatible kind), per server cache | Eight callers → **one canonical source read** in the probe. The [repository fixture][metadata-test] also asserts 100 concurrent callers use one read and one parse. | A missing or legacy carrier can require extra origin checks *inside* the [same metadata fill][metadata]. A metadata snapshot isn't a reader's permission verdict. |
| Folder data and visibility during server-side rendering, per request | [ReaderAccess][reader] shares point evaluations for a given space. But all-space evaluation is separate, and the [server menu provider][ssr] asks for standalone records even when it already holds their rows. | The deep refresh made 50 cached level calls for three prefixes and resolved seven policies twice. This is repeated work on **hits**, not a miss stampede. |
| Folder data in one browser tab | Two overlapping unseeded calls to the [actual client provider][client] issued **one HTTP request for children, two for the standalone folder**. Children retain the task; folders retain only the completed value. | An in-memory HTTP handler counted requests; this wasn't another live-browser timing. Bootstrap usually supplies the site-root record. Two HTTP requests needn't mean two storage reads. |
| Hub fingerprints and Blob freshness | A [fingerprint][digest] shares a per-space, per-generation task. The [Blob coordinator][revision] shares a marker check for a space **within one request**. | Independent requests enter a per-space semaphore and may each issue a conditional marker read. **Serializing** checks isn't the same as **sharing** their result. A required current marker isn't speculative work. |

**Probe scope.** Two fresh local test processes used the December 2 host assemblies, [SmartCache 3.8.0.2][package], the [production cache wrapper][wrapper], and held synthetic sources/builders. No traffic went to the running application or cloud storage. Each group started with one cold key, held its producer open, then issued the other calls before release. A canceled article waiter left without canceling two surviving readers; a different key completed while the first was held. Both callers saw a synthetic producer failure, and a later retry succeeded (two total origin attempts, including the failure).

Two independent service containers with the same held origin and **no distributed companion or backing store** started two producers for the same article, one per cache. SmartDocs makes Redis and Service Bus [optional][wiring]. The [two-replica Blob validation][blob-test] proves missed-publication recovery, **not** cluster-wide miss suppression. No deployment-wide single-producer guarantee or production throughput was measured.

## 🔄 What happens when a folder changes mid-read

Sharing one producer is desirable only if its answer is still current. The following control used a non-Blob mount and ordinary synthetic labels. A producer captured **Before** and paused. The source changed to **After**, a normal branch invalidation completed, and a second caller asked for the same key. The producer was then released. A third caller read after both returned.

| Cached operation | Original caller | Caller after invalidation | Next ordinary read | Producer calls across all three |
|---|---|---|---|---:|
| Full article (positive control) | After | After | After | 2 |
| Raw folder listing | Before | Before | Before | 1 |
| Built menu level | Before | Before | Before | 1 |
| Flat search index | Before | Before | Before | 1 |

Both runs gave the same result. [Article records][article-fill] and [metadata snapshots][metadata] carry the producing instance and branch generation; the reader checks them after awaiting the cache. The three navigation results lack the equivalent local check. Evicting a resident value doesn't invalidate a value that hasn't been stored yet. The next cache hit can therefore return old membership even though the notification already arrived. The test establishes the cache behavior, not how long a live user saw it, nor an authorization failure.

This is distinct from a tab retaining an old membership list after a count push. Fixing the [client refresh signal][sidebar] alone can make the tab fetch the same old server list. Blob has an additional [revision before and after the cache read][wrapper]; don't generalize the non-Blob result to that path.

There's one cost to watch in the fix: the [branch-generation lookup][generation] scans the recorded changed paths under a lock. Many edits on different branches increase the work of that check on a hit. Compare a clean history with a long edit history before extending it to every navigation read; the December log didn't measure contention there.

## 🧭 Order of changes

| Order | Change | Why it goes here |
|---|---|---|
| 1 — Correctness before more warming | Reject superseded fills for listings, levels, and the index. Keep one producer **per current generation**. | Reproduced on all three. Without this, more prefetch can increase the opportunity to retain obsolete membership. |
| 2 — First latency change | Project known visible rows once per prerender request; then let point and shell checks reuse that request's per-space outcome. | The [same deep article][navigation] had a **7,334 ms** full-refresh trace envelope vs **215 ms** on a warm link selection, with zero filesystem calls in both. The 44/17 folder and 14/7 policy counts give concrete removal targets; the timings aren't predicted savings. |
| 3 — Protect busy restarts **if overlap costs readers** | Start the overlap measurement alongside step 1. If readers regress under discovery, reserve demand capacity at the physical read, pace background work inside wide folders, and let a reader promote queued work for its key. | Move this ahead of step 2 for a restart/scale-out workload with demonstrated interference. Otherwise keep the current scheduler and proceed to the cold hub. |
| 4 — Next measured steady-host cost | Batch missing [hub baselines][publisher] outside the delivery gate; retain a final current visibility check. | [First connect][status] took **66.638 s after the page**, with seven walks and eight all-space evaluations. Warm connects took about 1.2–1.6 s with no new walks. This isn't article load time. |
| Small independent client fix | Join simultaneous standalone folder GETs per tab and make refresh ownership explicit. | The 2-to-1 request gap is verified. Fix it with the menu work; don't make it a prerequisite for server improvements or treat it as the cause of the deep refresh. |

The [earlier hot-path scan][prior-scan] and a cross-check of the six cache/revision files support that order: five explicit coalescing opt-ins for the five cache factory sites; no synchronous `.Wait()`, `.Result`, or `.GetAwaiter().GetResult()` call in those six files. That's a source check, not a CPU profile. No cache-size increase, cluster lock, longer freshness window, or footer polling is justified by these observations.

## 💡 Conclusion

Keep the existing single-producer behavior. Make it safe across changes, remove repeated work for the current reader, and measure foreground latency during discovery before tuning scan speed. Previous: [status-information analysis][status]. Next: [scale priorities execution plan][plan].

## 📚 References

- **[Startup trace][startup], [sidebar replay][sidebar], [navigation replay][navigation], and [hub traces][status]** 📘 [Repository]. These distinguish listening, reader-visible work, and later background processing.
- **[Cache wiring][wiring], [article fills][article-fill], [menu fills][nav], and [metadata fills][metadata]** 📘 [Repository]. These identify the scope of each key and the freshness checks on its result.
- **[Counting provider and race fixtures][fixture] and [two-replica Blob validation][blob-test]** 📘 [Repository]. These provide deterministic test patterns and the independent controls for publication correctness.

[warmup]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs#L50
[gate]: ../../../../Diginsight.SmartDocs.Web/Navigation/ForegroundRequestGate.cs#L32
[builder]: ../../../../Diginsight.SmartDocs.Web/Navigation/DynamicNavBuilder.cs#L98
[lease]: ../../../../Diginsight.SmartDocs.Web/Program.cs#L391
[drain]: ../../../../Diginsight.SmartDocs.Web/Navigation/FolderMetricsIndex.cs#L171
[rediscover]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L205
[key]: ../../../../Diginsight.SmartDocs.Web/Caching/ContentPathCacheKey.cs#L24
[article]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L52
[article-fill]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L151
[listing]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L196
[nav]: ../../../../Diginsight.SmartDocs.Web/Navigation/CachedDynamicNavBuilder.cs#L84
[metadata]: ../../../../Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs#L53
[metadata-test]: ../../../../../eng/metadata-checks/ProviderChecks.cs#L536
[reader]: ../../../../Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs#L146
[ssr]: ../../../../Diginsight.SmartDocs.Web/Navigation/ServerNavProvider.cs#L19
[client]: ../../../../Diginsight.SmartDocs.Web.Client/HttpNavProvider.cs#L50
[digest]: ../../../../Diginsight.SmartDocs.Web/Navigation/VisibleMetadataFingerprint.cs#L57
[revision]: ../../../../Diginsight.SmartDocs.Web/Caching/BlobRevisionCoordinator.cs#L24
[package]: ../../../../Diginsight.SmartDocs.Web/packages.lock.json#L155
[wrapper]: ../../../../Diginsight.SmartDocs.Web/Caching/CoordinatedSmartCache.cs#L20
[wiring]: ../../../../Diginsight.SmartDocs.Web/Program.cs#L173
[generation]: ../../../../Diginsight.SmartDocs.Web/Caching/MetadataInvalidationTracker.cs#L23
[publisher]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L321
[fixture]: ../../../../../eng/metadata-checks/ProviderChecks.cs#L1593
[blob-test]: ../20261126.02-performance-analysis/_validation/20261130.04-validation-sequence.md
[startup]: 01-optimize-startup.analysis.md
[sidebar]: 02-optimize-navbar.analysis.md
[navigation]: 03-optimize-navigation.analysis.md
[prior-scan]: 03-optimize-navigation.analysis.md#what-the-evidence-supports
[status]: 04-optimize-statusinformation.analysis.md
[plan]: 05-optimize-scale-priorities.plan.md

<!--
article_metadata:
  filename: "05-optimize-scale-priorities.analysis.md"
  type: "explanation"
  created: "2026-12-02"
  last_updated: "2026-12-02"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
