---
title: "Batching optimization: grouping, reuse and prefetch of article operations"
author: "Dario Airoldi"
date: "2026-12-03"
categories: [analysis, performance]
description: "Investigation of strategies that change how many storage requests an article or navigation operation costs: multi-key reads, byte reuse, folder bundles, prefetch and write-side batching."
---

# Batching optimization: grouping, reuse and prefetch of article operations

Date: 2026-12-03  
Status: investigation complete; **proposal for review, nothing implemented**. Every strategy is optional and, if built, sits behind a default-off feature flag.  
Companions: [implementation plan](03-batching-optimization.plan.md). Separate workstream: [prerendering analysis](02-prerendering-optimization.analysis.md).

Scope: strategies that change **how many storage requests** an article or navigation operation costs, or when they are issued: multi-key reads, reuse of bytes already read, folder-level bundles, prefetch and warm-up, and write-side batching. Persisting rendered output for a single article is the prerendering workstream.

## 1. Answers and recommendation

| Question | Finding |
|---|---|
| Is batching useful? | **Partly, and not in the form the word suggests.** Azure Blob Storage has **no batch read**. What helps is **removing requests** (reusing bytes already fetched, collapsing 1 + N reads into one) rather than grouping them. |
| Can reads be batched on Blob? | Not natively. Blob Batch accepts only **Delete Blob** and **Set Blob Tier**, up to 256 subrequests of one type per call. A "multi-get" on Blob is bounded parallel single GETs, a prefix listing, or an application-level bundle written by the publisher. |
| Can it work for every storage provider? | Yes, as **optional capabilities with a default fallback**. A provider without a capability keeps today's behavior; the File System provider gets the same API with local reads. |
| Should it be optional under feature flags? | Yes. A master flag and one flag per strategy, all default `false`, each independently reversible (section 6). |
| Which strategies are worth building? | In order: (1) reuse the ranged head read, (2) a publish-time folder head index, (3) batch delete in the publisher. Prefetch and warm-up are conditional on measured hit rates. Article packs are not recommended (section 4). |
| Recommendation | Build a request-counting harness first, then strategy 1 (smallest, provider-neutral, no storage-format change), then decide on strategy 2 using hosted measurements. Nothing here depends on prerendering. |

## 2. What the code does today

Findings from reading [CachedContentSource][articles], [BlobContentSource][blob-source], [DynamicNavBuilder][nav-builder] and the content publish script; not yet confirmed with request traces.

1. **Cold navigation level costs 1 + N requests.** One listing per level, then each child is scored in parallel with `MediumConcurrency` (bounded). Per child folder: one further listing, shared by the metadata lookup and the classification; a `metadata.yml` read happens only when that file exists; a collapsed single-article folder adds one head read. Per article: one ranged GET created by `ReadArticleHeadAsync`.
2. **The head read throws away what it fetched.** `BlobContentSource.ReadHeadAsync` issues a ranged GET for bytes 0-64 KiB, but returns only the front-matter text (`Task<string?>`): no ETag, no body, no total length. For the 3,127 of 3,165 measured articles (98.8 %) that are 64 KiB or smaller, the range already covers the **entire blob**.
3. **Opening an article re-downloads it.** A head-only `article-v2` record has no content, so the page access loop forces a refresh with `MaxAge = 0` and the origin fetch downloads the same blob again. For a resident **full** record the head read returns the record `with { FullNeedsValidation = true }`, because the head read has no ETag to prove the full record is still current. The next page open therefore revalidates with a conditional GET. This is the "cache hit, then cache miss on the same item" sequence explained earlier: a navigation head read followed by a page open.
4. **The publisher deletes one blob per request.** The prune loop calls `Remove-Blob` sequentially for each stale file and each empty directory. Uploads are already parallel (`ThrottleLimit`) with transactional MD5.
5. **Every Blob-backed access pays `R`**, the conditional read of `_smartdocs/revision.json`, coalesced per request per space. It is constant across all strategies below and is excluded from comparisons.

Corpus shape (rough walk of the same eight roots; it does not apply the host's exclusion rules and counts about 3,277 files against the benchmark's authoritative 3,165):

| Measure | Value |
|---|---|
| Folders with at least one article | 571 |
| Articles per folder p50 / p90 / p99 / max | 2 / 12 / 46 / 234 |
| Folders with 20 or more articles | 36, holding about 1,692 articles (roughly half) |
| Subfolders per folder p50 / p90 / max | 0 / 2 / 31 |

So the 1 + N cost is small for most folders and large for a few folders that hold half of all articles.

## 3. Strategies

Each strategy states the request effect, provider behavior and risk. Request effects are derived from the code, not measured.

### S1. Reuse the ranged head read (recommended first)

Two independent increments, each behind its own flag:

| Increment | Change | Request effect |
|---|---|---|
| **S1a: ETag capture** | The head read also returns the blob ETag. If a resident full record has the same ETag, keep it as fresh instead of setting `FullNeedsValidation` | A page open after navigation saves the conditional revalidation GET when the article is already cached in full (1 request saved) |
| **S1b: body reuse** | When the response reports the whole blob (ranged response total length is within the range), keep the bytes and ETag so the later "full" promotion needs no download | A page open after navigation costs **0** source GETs instead of 1 for 98.8 % of this corpus; the render still happens on first open |

Provider behavior: a new optional capability, for example `IHeadSnapshotReader`, returns the head text, ETag, whether the snapshot is complete and (when complete) the bytes. Blob gets all of it from the same ranged response (ETag in the details, total length in `Content-Range`; the plan verifies both against the SDK). The File System provider already reads whole files, so it returns a complete snapshot at no extra cost. A provider without the capability falls back to today's `ReadHeadAsync`.

Risks and constraints:

- Memory: S1b retains up to 64 KiB per head-read article. If every head is read, the retained total is below the 33.3 MB corpus size; the cache already sizes records (`ISizeableHeuristically`), so eviction still applies. Measure before and after.
- S1b introduces a "source retained, not yet rendered" state. The factory's reuse check requires `Page` and `ResponseBytes`; `RenderedPageProvider` treats `Content != null` as an existing article. Rendering must therefore happen lazily on first page access. This touches the same `CachedArticleRecord` shape that the prerendering workstream would change (section 7).
- Correctness: freshness is proven by the ETag captured in the same response, never assumed.
- Reading the full ranged stream, instead of stopping after the front matter, adds local CPU and memory per head read; measure.

### S2. Multi-read primitive with a universal default

A helper such as `BatchReads.GetManyAsync(source, keys, options)` that uses a provider's native `IBatchContentReader` when present and otherwise performs bounded parallel single reads with a concurrency cap, per-key results and per-key failures. On Blob there is no native batch read, so this saves **no** wire requests; it centralizes concurrency limits, cancellation and error shape. Build it only when a consumer (S3 or S6) needs it. It is a seam, not an optimization.

### S3. Sibling prefetch after a page open (conditional)

After an article opens, read neighboring articles of the same folder in the background with a byte and concurrency budget. Value depends entirely on hit rate: a wrong guess spends a storage request and cache memory. Only worthwhile if measured next-article hit rates are high. Authorization still applies when serving; prefetch only warms the cache. Flag-gated, off by default, with metrics for issued, used and wasted prefetches.

### S4. Publish-time folder head index (recommended to evaluate)

The publisher writes one small object per folder, under the reserved `_smartdocs` namespace, listing each child article's head fields (title, hidden, author, date) and the folder's article names. A cold navigation level then costs a listing plus **one** read instead of 1 + N, regardless of N, which matters for the 36 folders that hold about half the articles.

| Aspect | Design |
|---|---|
| Provider behavior | Optional capability, for example `IFolderHeadIndex`. Blob reads the generated object; File System can skip it or generate a local file; others fall back to per-article head reads |
| Freshness | Same model as prerender artifacts: publication generation, renderer-independent but schema-versioned; entries can carry source ETag and MD5 and be checked against listing identity when the listing exposes it (today `ChildEntry` carries only name, folder flag and path). Out-of-band edits are a documented residual, corrected when the article is opened |
| Publisher | Generated from the validated staging tree; uploaded before the revision flips to `ready`; pruned with the folder |
| Overlap | Directly serves the navigation optimization (workstream 01). It does not need prerender artifacts, and it does not render anything |
| Risk | A stale index could show a wrong title or reveal a hidden article's name. Access and `hidden` decisions must still be made from live metadata and authorization, never from the index alone. Needs the authorization review before any build |

### S5. Article packs (not recommended)

Packing several articles or artifacts into one blob would turn many reads into one, but: any change rewrites the whole pack (write amplification and publish diff noise); a reader fetches bytes it does not need; invalidation becomes pack-wide; and the existing per-blob MD5 and prune protocol no longer maps to files. An offset index with ranged reads avoids over-fetch but needs the index first, which is a round trip. Revisit only if S1 and S4 prove insufficient.

### S6. Eager hot-set warm-up (conditional)

Extend the existing post-first-response warm-up (`NavigationWarmupService`, `FolderMetricsIndex`) to promote a bounded set of likely pages with S2. It needs a hotness signal; none was identified in this investigation, so the first version would be configuration-driven. Costs N source GETs, so cap bytes and concurrency and run only after the first response.

### S7. Write-side batching

| Operation | Finding |
|---|---|
| Publisher prune | Replace one `DELETE` per stale blob with Blob Batch delete: up to 256 subrequests of the same type per call, each subrequest carrying its own authorization; HNS directory deletes and non-existent blobs need per-item result handling. The publisher-only change affects publish duration, not reader latency, and grows in value if artifacts or indexes double the object count |
| Uploads | Put Blob cannot be batched. The publisher already uploads in parallel; no change |
| Lazy write-back (prerender Phase 3) | Wire-level batching does not exist; a "batch" is a bounded queue drained with capped concurrency. Owned by the prerender plan |

## 4. Verdict per strategy

| ID | Strategy | Request effect | Provider support | Verdict |
|---|---|---|---|---|
| S1a | Head ETag capture | saves 1 conditional GET per page open of a resident full article | Blob native; FS trivial; others fall back | **Build first** |
| S1b | Head body reuse | saves 1 source GET per page open after navigation (98.8 % of corpus) | same | **Build after S1a, measure memory** |
| S2 | Multi-read primitive | none on Blob; consolidation only | default for all | Only with a consumer |
| S3 | Sibling prefetch | adds speculative requests | needs S2 | Conditional on hit rate |
| S4 | Folder head index | 1 + N to 1 + 1 per level | Blob native; FS optional | **Evaluate with hosted data, then design review** |
| S5 | Article packs | fewer, larger reads | publisher change | Not recommended |
| S6 | Hot-set warm-up | moves requests off the user path | needs S2 | Conditional |
| S7 | Batch delete in publisher | fewer prune calls | Blob only (publisher) | Low priority; worthwhile for large prunes |

## 5. Request effect summary (derived, to be confirmed by measurement)

| Scenario | Today | With S1a | With S1a + S1b | With S4 |
|---|---|---|---|---|
| Cold expand of a folder with N articles | 1 listing + N ranged GETs | same | same | 1 listing + 1 index read |
| Page open after navigation, record resident and full | 1 conditional GET | **0** | 0 | 0 |
| Page open after navigation, head-only record, article of 64 KiB or less | 1 GET | 1 GET | **0 GETs** | 1 GET |
| Page open with a warm, fresh full record | 0 | 0 | 0 | 0 |

## 6. Provider-neutral capability and flags

| Capability (names proposed) | Blob | File System | Provider without it |
|---|---|---|---|
| `IHeadSnapshotReader` (S1) | ranged response ETag and `Content-Range` | whole-file read | current `ReadHeadAsync` |
| `IBatchContentReader` (S2) | none native; helper uses bounded parallel GET | none native; helper uses bounded parallel reads | helper uses bounded parallel `GetAsync` |
| `IFolderHeadIndex` (S4) | publisher-generated object | optional | per-article head reads |
| Batch delete (S7) | Blob Batch, publisher only | not applicable | not applicable |

Discovery uses a type test on the physical source, forwarded by `SpaceMountedContentSource` with key mapping and carrier blocking, and is logged once at startup so an operator can see which capabilities are active.

| Flag (proposed) | Default | Controls |
|---|---|---|
| `Site:Batching:Enabled` | `false` | Master switch; nothing below applies when off |
| `Site:Batching:HeadEtagReuse` | `false` | S1a |
| `Site:Batching:HeadBodyReuse` | `false` | S1b |
| `Site:Batching:FolderHeadIndex` | `false` | S4 reads |
| `Site:Batching:Prefetch:Siblings` plus `MaxBytes` and `MaxConcurrency` | `false` | S3 |
| `Site:Batching:WarmHotSet` | `false` | S6 |
| Publisher `-BatchDelete` | off | S7 |

Flags are read per operation where the existing options pattern allows, so a bad rollout can be switched off without a restart; the plan verifies the pattern in use.

## 7. Coupling with the prerendering workstream

The two plans are independent and either can ship alone. They share one touchpoint that must be sequenced: S1b adds a "source retained, render pending" record state, and prerender artifacts add an "artifact-backed, no source bytes" state. Both reshape `CachedArticleRecord` and the `Content != null` existence rule in `RenderedPageProvider`. Whichever lands second rebases on the other; the characterization tests (prerender P1.1 and batching P1.1) cover both. S1b also lowers the value of artifacts on the navigation-to-article path, so the prerender gate must be re-run if S1b ships first.

## 8. Risks

| Risk | Mitigation |
|---|---|
| Memory growth from retained bodies | Flag, cache size accounting, before and after memory measurement, hard cap on retained bytes |
| Stale index or snapshot served | ETag-proven reuse for S1; publication generation and live authorization for S4; metrics for mismatches |
| Hidden-article leakage through an index | S4 never decides visibility; review before build |
| Speculative prefetch waste | Budgets, hit-rate metrics, default off |
| Record-state complexity | Characterization tests first; one state machine shared with the prerender work |
| Throttling from parallel fan-out | Bounded concurrency shared with existing navigation limits; honor retry-after |

## 9. Decisions requested

| ID | Decision | Recommended default |
|---|---|---|
| B1 | Build S1a and S1b | Yes, S1a first, both behind flags |
| B2 | Evaluate S4 | Yes, after hosted measurements and an authorization review |
| B3 | S2, S3 and S6 | Only when a measured consumer justifies them |
| B4 | S5 | Do not build |
| B5 | S7 | Defer until prune volume or publish time is a stated problem |
| B6 | Flag naming and defaults | As in section 6 |

## 10. Not measured

- Actual storage requests per user action; the figures above come from code reading.
- Blob GET, ranged GET and 304 latencies from the hosted App Service.
- Memory impact of S1b on a real instance.
- Whether the SDK exposes ETag and total length from the ranged streaming response as expected (the plan's first verification task).
- Bearer-token support for Blob Batch subrequests in the publisher's authentication model.
- Next-article hit rate, required to justify S3.

[articles]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs
[blob-source]: ../../../../Diginsight.SmartDocs.Web/ContentSources/BlobContentSource.cs
[nav-builder]: ../../../../Diginsight.SmartDocs.Web/Navigation/DynamicNavBuilder.cs
