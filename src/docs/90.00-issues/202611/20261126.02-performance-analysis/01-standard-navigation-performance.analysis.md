---
title: "Navigation performance: what a cache hit saves and why the server stays busy"
author: "GitHub Copilot"
date: "2026-11-29"
categories: [analysis, performance, navigation, caching]
description: "Live browser revisits and correlated server traces separate article-cache performance from startup scans, metadata fingerprints, and policy refreshes."
publish: false
---

# Navigation performance: what a cache hit saves and why the server stays busy

**The article cache works. The expensive part in the screenshots isn't repeated rendering of the open article.** The selected Overview request ended at **20:43:54.950**. At **20:49:50**, one trace was still doing startup work; another was walking folders to compute a metadata fingerprint for a hub connection. Startup took **27 min 2 s**, after which the server began processing queued prefetches.

**A cache hit saves work, not necessarily time waiting to run.** In two batches of eight browser revisits on the same host, all 16 sent a validator and received `304` with no article body. Fourteen needed no storage calls at all. Median link selection to the new heading was **2.024 s** with a metadata walk active and **0.726 s** in a quieter window. That's a reason to reduce competing work before increasing cache lifetimes, not a production latency estimate.

## 📚 Table of contents

- [🧭 What the browser actually did](#what-the-browser-actually-did)
- [🔍 What generated the screenshot logs](#what-generated-the-screenshot-logs)
- [📦 What the caches hold](#what-the-caches-hold)
- [⏱️ Which settings matter](#which-settings-matter)
- [🛠️ Where to remove work first](#where-to-remove-work-first)
- [🧪 How to reproduce and judge a change](#how-to-reproduce-and-judge-a-change)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🧭 What the browser actually did

On November 29, 2026, the test used the **already-running local multi-space host**, with its existing cache settings and verbose diagnostics. No restart, cache flush, configuration change, or sign-in was performed. The test browser didn't have the screenshot reader's session. It followed **Prerequisites** and **Configuration** in a readable filesystem-backed space on the same host. The original signed-in Overview trace is analyzed separately below. Times in this report are UTC.

| Browser observation | Result | Interpretation |
|---|---|---|
| An early visit to Configuration | Browser resource timing recorded a route HTML fetch of **117.290 s** (170,521 encoded body bytes) and a separate `/_page` fetch of **3.830 s** (5,931 encoded body bytes). | A visit that fetches the personalized shell isn't a steady-state article revisit. The two requests overlap; don't add their durations or charge the HTML to the article cache. |
| Return to Configuration, 21:09:25 | Browser sent `If-None-Match`; **wire `304`**, Fetch `200`, **7.169 s** resource duration. Server trace `5627f0c9` had three hits, zero fills, and zero physical provider calls. | The browser reused stored JSON. Its transfer-size estimate of 300 bytes is **not** a 300-byte article body. A server hit and a slow click can coexist. |
| Prerequisites → Configuration, 21:10:41–21:10:46 | First leg: no validator, `200`, **2.609 s** to the Prerequisites heading. Second leg: automatic `304`, **1.656 s** to Configuration. | Previously *seeing* a page doesn't guarantee that this browser has a stored `/_page` response. Prerender/bootstrap and the HTTP cache are different. |

With HTTP copies of both articles available, the test alternated the same links eight times per batch. A DOM observer stopped at the **correct URL and matching article H1**, not merely the URL change. Chromium's network events supplied the actual status and conditional header. Resource timing supplied request duration and time to first byte (TTFB).

| Same two articles, same settings | While a hub fingerprint was running | After that hub initialization completed |
|---|---:|---:|
| UTC window | 21:11:05–21:11:23 | 21:12:01–21:12:09 |
| Correct headings / automatic wire `304`s | 8/8 / 8/8 | 8/8 / 8/8 |
| Selection → H1, median (range), ms | 2,023.5 (1,328–3,273) | 725.5 (604–1,076) |
| `/_page` resource duration / TTFB, medians, ms | 1,989.5 / 1,943 | 697 / 691 |
| Page traces: entirely fresh / required root-policy refresh | 7 / 1 | 7 / 1 |
| SmartCache fills on **other** traces in the measured window | 25 | 0 |

In each batch the seven entirely fresh traces each recorded **one route hit, one article hit, and one root metadata hit**; no physical reads, listings, or cache fills. The eighth also reused the article but did two filesystem gets and one listing to refresh the root metadata. Most measured time was **before the first response byte**, not in transferring HTML or updating the heading. The quieter batch wasn't a logging-off experiment. These observations don't separate scheduler, logging, GC, and storage contention, or establish a production p95.

A separate sequential HTTP control on the same host removed DOM, browser-cache, and compression differences from its own three requests. It sent the returned ETag explicitly on the third GET:

| Request | Wire status / body bytes | End-to-end | Server work |
|---|---:|---:|---|
| A, no validator (`5f34e580`) | `200` / 14,324 | 37.140 s | Route and article hit; root policy refreshed. |
| B, no validator (`d3c15773`) | `200` / 22,908 | 23.831 s | All three keys hit; no storage calls. A server hit doesn't by itself produce a `304`. |
| A, same ETag (`9aa97ca0`) | `304` / 0 | 16.869 s | Route and article hit; policy expired between visits. Two root gets and one listing, **no article read**. |

These are individual requests during the post-startup prefetch backlog, not storage benchmarks. A separate back-to-back control returned two more bodyless `304`s in **8.251 s** and **3.337 s**, both with three fresh hits and no storage calls. The browser test, not the explicit-header control, proves automatic revalidation.

## 🔍 What generated the screenshot logs

The application log identifies work by trace ID. The table uses unique eight-character prefixes and counts **physical provider method starts**, not nested cache calls, network packets, or log lines. The line numbers refer to the supplied November 29 application log.

| Trace and log anchor | Operation | What happened |
|---|---|---|
| `c229f0e2`, lines 111566–111704 | Screenshot article: `ResolvePageAsync`, 20:43:53.923–20:43:54.950 | One owning policy scope; one filesystem get for the Overview Markdown. A head hit was promoted to a full article, and the route was filled. The preceding space landing request (`4a61fd29`) also read one Markdown file. Neither request walked the tree. |
| `3521c495`, lines 91247–217555 | Startup, 20:40:08.212–21:07:10.538 | Seven root discoveries. The startup trace made **795** cached level calls, **290** actual level builds, and **3,237** physical filesystem head reads. These were navigation heads, not 3,237 page renders. |
| `6ab515dc`, hub counts start/end lines 105178/126823 | First pictured hub initialization, **204.441 s** | Six visible-space fingerprint requests, six computations. **155** filesystem gets + **277** listings; **4** Blob gets + **2** listings. This is the metadata work still running *after* Overview opened in image 2. |
| `73bbef46`, lines 132539–163007 | Second pictured hub initialization, **258.638 s** | Six fingerprint requests, five computations. **173** filesystem gets + **270** listings; **6** Blob gets + **3** listings. No page handler, physical article-head read, or navigation-level build in this trace. |
| `e48339dd`, lines 162122–230701 | Another hub initialization, 20:51:39.088–21:11:40.130 | Outlived startup and the initial queued warms. Its fingerprint work overlapped the first eight-revisit batch. These are distinct connections; the log doesn't say whether a reload, another tab, or a reconnect caused each one. |

**Image 3 shows two different keys on two different traces.** At 20:49:50 the five-minute cutoff was **20:44:50**. On the hub trace the `children` entry was from **20:44:07** (5 min 43 s old): SmartCache rejected it and the filesystem listed the folder. On the startup trace the `nav-level-v2` entry was from **20:45:14** (4 min 36 s old): it hit. Lines 150492–150499 interleave the two decisions. The adjacent “Fetched in 48 ms” belongs to the hub trace, not to the hit. Neither line says the reader was waiting for that listing.

**Why startup lasts longer than the freshness window.** [Startup][warm] loads a metrics snapshot, discovers each root through cached navigation levels, drains counts, and then **walks all levels again**. [Discovery and folding][metrics] both call `GetChildrenAsync`. Before pruning (20:54:35), the startup trace built 153 levels and physically read 1,776 heads. From pruning to completion it built **another 137 levels and read 1,461 heads**. At least **63 distinct, untruncated mounted head paths** occurred in both phases. Many keys had aged past five minutes before the second pass reached them. A snapshot provides early counts; it doesn't skip discovery.

**Why work continues even after “warm-up completed.”** A [children request][nav-api] enqueues the requested prefix at depth three *before* checking its HTTP validator. The single queue reader doesn't consume these jobs until startup ends. The first queued job started at **21:07:10.597**, about **23 minutes after** the level request for that space; it ran until **21:08:47.449**. Six queued jobs ran through **21:09:40.996**. Deduplication covers an identical pending prefix/depth, not overlapping ancestors, completed coverage, or the currently executing key (removed at dequeue). A five-minute `MaxAge` isn't a periodic refresh timer: these walks are **callers** asking for the entries.

## 📦 What the caches hold

| Layer | What a fresh hit avoids | What it still costs |
|---|---|---|
| Browser article | A private HTTP copy with a matching ETag avoids the response body. [The client][client] sends an ordinary GET. | One round trip and current authorization, then JSON decoding and component rendering. The [view][view] can instead reuse its current persisted/bootstrap route without that GET; it isn't a multi-article history. |
| Server route and article | [`page-route-v1`][route] maps a route to its winning mounted file. [`article-v1`][article] holds a bounded head or a full record: Markdown bytes, source ETag, head, rendered page, serialized bytes, and response ETag. On a fresh full hit there's no origin call, Markdig render, JSON serialization, or body hash. | Two distinct lookups and generation checks; on a route fill the winner is also looked up again. At expiry, a resident full record can reuse its render if the source tag matches. Filesystem validation still reads and hashes the file; Blob can conditionally download. A cold browser still needs the bytes. |
| Metadata and access | [One parsed snapshot][metadata] per mounted folder and compatibility mode. Root authorization and navigation read the same revision. Ordinary nested reads don't check the legacy access carrier. | A valid [envelope][envelope] reconstructs immutable values and, if present, access data on a hit. At root expiry, compatibility can mean two file gets and a listing to distinguish missing from misnamed metadata. [Point authorization][reader] is memoized per request for the owning space; a shared article never carries a reader's permission. |
| Listings, levels, and folders | `children` holds physical membership; `nav-level-v2` holds the classified, ordered level. A [folder record][folder] projects the parent description plus live counts rather than maintaining a second cached DTO. The [client nav provider][client-nav] shares in-flight and completed level requests. | Per-reader filtering and projection still run on the server. `/_nav/children` builds records, serializes, and hashes even for a `304`. Projecting each sibling can fetch and search the **same parent level** again. The client also materializes child lists on a cached level hit. |
| Hub metadata fingerprint | [One process-local digest task per space][fingerprint] can be shared across readers for the same generation. It's **not** the policy cache or a navigation-level cache. | [On connect][hub], the publisher awaits [fingerprinting of all visible spaces][publish] **before** sending visibility and counts. A computation breadth-first lists folders, reads metadata, sorts records, and hashes them. Cached inputs save I/O, not the traversal. Spaces are awaited sequentially. |

The server [authorizes the selected file][authorize] before [comparing its response ETag][endpoint]. Keep this ordering and `private, no-cache`; a positive browser `max-age` or shared authorized response could bypass a revocation. Keep heads cheap, too: a menu shouldn't render every sibling to make a possible future visit faster.

## ⏱️ Which settings matter

The [base configuration][settings] and [binding][binding] distinguish **read freshness** from **retention**. The dated minimum-creation timestamps in this run independently confirm the 300- and 30-second per-read windows. They don't verify every deployment override. Empty per-operation expiration fields in the screenshots aren't evidence that global expiration is disabled.

| Setting | Base value | Assessment |
|---|---:|---|
| `SmartDocs:Content` / `Missing` | 5 min / 30 s | Keep for now. Found route, article, and head reads use `Content`; genuine misses are rechecked with `Missing`. Returning a found fallback path is still a **positive** route record: without invalidation, a newly added higher-priority candidate isn't guaranteed to win in 30 s. Test this before promising that bound. |
| `SmartDocs:Structure` / `NavLevel` | 5 min / 5 min | Reasonable safety nets for missed publication events; ineffective as a cure for a 27-minute double walk. A freshly built derived level can consume an older still-valid listing or head: equal ages aren't an end-to-end freshness guarantee. Test a missed invalidation near the boundary. |
| `SmartDocs:Access` | 30 s | Keep the hard bound for root policy, including absence. Don't extend it to speed navigation. If expiry waits persist after reducing background work, validate only recently used roots *before* the deadline, share the fill, and fail closed at the deadline. |
| Fingerprint age | `min(Access, Structure)` = 30 s | **Poor fit for a whole-space walk.** Age starts when the task is created. One space computation took **107 s** in the first hub trace. A same-generation task can be replaced while still running, or already be too old for reuse on completion. Caller cancellation stops waiting; it doesn't cancel the shared walk. These are code paths, not proof that the two pictured traces duplicated the same in-flight task. |
| Global `MaxAge` / `SmartDocs:NavIndex` | 7 days / unset (inherits) | Not the age for article, policy, listing, or level reads. The flat index serves menu search; breadcrumb and previous/next use branch levels. Increasing global `MaxAge` won't change either pictured decision. |
| Sliding / absolute expiration; `SizeLimit` | 7 days idle / 31 days maximum; 64,000,000 estimated units | Retention and capacity, not permission to serve week-old data. During the measured startup all **3,318** logged eviction callbacks with a reason were `Replaced`, none `Capacity` or `Expired`. No evidence here for raising the cap or shortening retention. The limit isn't process bytes; the actual [article size estimate][article-size] includes source, response, and rendered strings, not a guaranteed 20,000-unit floor. |

Don't count every “creation date validation failed” as an expired resident. The startup trace had **2,265** failures with a dated prior value and **2,301** with `older: 0001-01-01T00:00:00`. That sentinel is not evidence that an entry lived past its TTL. Count physical reads and fills separately; one coalesced fill can serve multiple failed lookups.

## 🛠️ Where to remove work first

| Priority | Candidate and reason | Test that would justify keeping it |
|---:|---|---|
| 1 | **Separate hub synchronization from recursive metadata discovery.** Send currently authorized visibility/counts without waiting for a full-space walk. Maintain a per-space navigation-metadata revision or incrementally updated digest from membership/metadata changes. Keep the 30 s policy check independent. Share an in-flight computation by generation regardless of elapsed time; never publish an invalidated or unreadable result as current. | A connect/reconnect to an unchanged, known space causes **zero descendant listings**. Two connections during a slow fill don't duplicate it. A metadata edit, deletion, role change, missed notification, or reconnect during a publish still refreshes the right readers without revealing hidden changes. Test ordering against the [role-set baseline][roles]; don't just move the existing await after the send. |
| 2 | **Make discovery, folding, and warming reuse one traversal.** Use levels already visited during discovery; skip the unconditional final sweep unless coverage is missing. Prioritize visible branches. Expire obsolete queued prefetch requests, coalesce overlapping and in-flight work, and bound total concurrency rather than only sibling concurrency. | Measure heads and builds in the post-prune phase against **1,461 / 137**. Verify complete counts, additions/deletions, snapshot recovery, first unseen-folder latency, and that idle work drains. The [foreground gate][gate] waits at most 2 s per checkpoint; [middleware][gate-binding] includes long-lived hub requests. Measure gate waits separately from CPU and I/O before changing it. |
| 3 | **Stop projections from dirtying the metrics they read.** On metrics-changed and connect/count publication, [the publisher][publish-metrics] calls `folders.Invalidate`, which now calls `metrics.InvalidateIfTracked` rather than clearing a folder DTO. That restamps ancestors and schedules a drain. Build no outbound DTOs when no groups are listening, while retaining internal bookkeeping. | Reading/sending unchanged counts shouldn't schedule a fold. In 20:40:08–20:51:53, **51 of 63 logged drain summaries** reported no changes; two pushes built records for zero groups. Not every no-change drain is redundant. Compare before/after and verify all real count changes still reach authorized clients. |
| 4 | **Reduce the cost of a true hit before introducing more caches.** Compare diagnostic and production-like logging on the same replay: a three-hit request emitted **38 trace lines** here. Project all folder children from the parent already fetched. Profile metadata envelope reconstruction and [generation checking][generation] before adding a process-local fast path; benchmark allocation and locking as changed paths accumulate. | Warm requests have zero origin I/O and less CPU/allocation at the same authorization and freshness guarantees. Measure selection-to-heading and TTFB separately. The current trace shows log volume, not the fraction of CPU spent logging. |
| 5 | **Split payloads only where a measurement pays for it.** Keep route aliases separate from one article revision, listings separate from policy, and live counts separate from authored metadata. If Redis-only hits move large bodies for a menu or validator, test a compact head/tag pointing to immutable bytes for the same revision. A stale head read can currently replace a full record with a head-only fill; test menu → expiry → revisit before assuming promotion is permanent. | Measure distributed bytes per `304` and head read, unchanged-source renders, eviction, and promotion races. Keep one revision/invalidation decision and recover if the body is evicted. Don't introduce another independently expiring HTML cache. |

## 🧪 How to reproduce and judge a change

Use the same reader and corpus. Leave the browser's **Disable cache** unchecked. Open two readable sibling articles, wait until each has returned a `/_page` `200`, then alternate their links. Record the route **and H1** before/after, `If-None-Match`, wire status, resource duration, and TTFB. Keep a separate row for shell HTML, an unseen branch, a warm article, the first policy read after 30 s, and the first content read after 5 min. A `403`, a missing landing page, and bootstrap reuse are not successful HTTP article revisits.

For the server comparison, bracket each `ContentEndpoints.ResolvePageAsync` start/end by **trace ID**, not a contiguous slice of log lines. Count `Cache hit: valid creation date`, `Fetched in`, and physical `FileSystemContentSource`/`BlobContentSource` method **starts**. Record hub, warm-up, and other-trace fills over the same wall-clock window. For a protocol-only control, GET `/_page/A`, GET `/_page/B`, then GET `/_page/A` with `If-None-Match` set to the exact `ETag` returned by the first response.

The [November 26 analysis][previous] identified unrelated policy reads on the old point path. Today's page traces support its scoped-policy and article-reuse findings; they also establish automatic browser `304`s. The [plan][plan] deliberately excluded startup and diagnostic logging, and mentioned speculative prefetch. **It didn't account for the hub fingerprint walks or measure their overlap with navigation.** Its Release gate remains open: repeat three batches of at least 100 warm visits on a dedicated host, with production-like logging, one change at a time. Include a second principal, missed invalidation/revocation, Blob and distributed hits, heap/eviction counters, and CPU/allocation profiles. Don't use these two eight-click batches to choose a universal TTL or claim a release p95 improvement.

## 💡 Conclusion

Keep the article representation cache, conditional GETs, and short policy deadline. The best-supported improvements are **fewer whole-tree reads on connect**, **one purposeful startup traversal**, and **no metrics invalidation merely to send a projection**. After those changes, compare a quiet `304` with one under load. Tune retention only if capacity or expiry measurements—not the number of log lines—show a problem.

## 📚 References

- **[November 26 baseline][previous] and [optimization plan][plan]** 📘 [Repository]. Pre-change observations, implemented cache contracts, and remaining release criteria.
- **[Server cache configuration][settings] and [freshness options][freshness]** 📘 [Repository]. Retention defaults and the per-read tolerances that override global age.
- **[Article response handler][endpoint], [navigation endpoint][nav-api], and [hub fingerprint][fingerprint]** 📘 [Repository]. Three different callers with different costs even when all of their inputs are cached.
- **Runtime evidence** 📘 [Local observation]. November 29 application log, `Diginsight.SmartDocs.Web.20261129.log`; launch already in progress, source checkout `193a10e`. Screenshot correlation: lines 111566–111704 and 150492–150499. Browser batches: lines 228645–229332 and 231280–231592. The public report uses counts and trace prefixes; it doesn't reproduce the signed-in screen or raw log.

[previous]: 01-standard-navigation-optimization.analysis.md
[plan]: 01-standard-navigation-optimization.plan.md
[settings]: ../../../../Diginsight.SmartDocs.Web/appsettings.json#L127
[binding]: ../../../../Diginsight.SmartDocs.Web/Program.cs#L169
[freshness]: ../../../../Diginsight.SmartDocs.Web/Caching/ContentFreshnessOptions.cs#L19
[client]: ../../../../Diginsight.SmartDocs.Web.Client/HttpContentSource.cs#L21
[view]: ../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L42
[client-nav]: ../../../../Diginsight.SmartDocs.Web.Client/HttpNavProvider.cs#L69
[route]: ../../../../Diginsight.SmartDocs.Web/Rendering/RenderedPageProvider.cs#L29
[article]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L52
[article-size]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L261
[reader]: ../../../../Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs#L63
[authorize]: ../../../../Diginsight.SmartDocs.Web/Authorization/AuthorizingRenderedPageResolver.cs#L24
[endpoint]: ../../../../Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs#L91
[metadata]: ../../../../Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs#L54
[envelope]: ../../../../Diginsight.SmartDocs.Web/Metadata/MetadataSnapshotEnvelope.cs#L51
[folder]: ../../../../Diginsight.SmartDocs.Web/Navigation/FolderRecordProvider.cs#L29
[generation]: ../../../../Diginsight.SmartDocs.Web/Caching/MetadataInvalidationTracker.cs#L17
[warm]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs#L105
[metrics]: ../../../../Diginsight.SmartDocs.Web/Navigation/FolderMetricsIndex.cs#L282
[gate]: ../../../../Diginsight.SmartDocs.Web/Navigation/ForegroundRequestGate.cs#L33
[gate-binding]: ../../../../Diginsight.SmartDocs.Web/Program.cs#L376
[nav-api]: ../../../../Diginsight.SmartDocs.Web/Endpoints/NavEndpoints.cs#L58
[hub]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavHub.cs#L29
[publish]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L309
[publish-metrics]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L208
[fingerprint]: ../../../../Diginsight.SmartDocs.Web/Navigation/VisibleMetadataFingerprint.cs#L27
[roles]: ../../../../Diginsight.SmartDocs.Web/Navigation/ActiveRoleSets.cs#L59

<!--
article_metadata:
  filename: "01-standard-navigation-performance.analysis.md"
  type: "explanation"
  created: "2026-11-29"
  last_updated: "2026-11-29"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
