---
title: "Prerendering optimization: persisted rendered articles"
author: "Dario Airoldi"
date: "2026-12-03"
categories: [analysis, performance]
description: "Analysis and as-implemented design of persisting rendered articles so a cold process or cache miss can skip Markdown rendering, with local measurements and a rollout acceptance rule."
---

# Prerendering optimization: persisted rendered articles

Date: 2026-12-03  
Status: investigation complete and the feature is **implemented behind default-off flags** (2026-12-03; section 11 lists what was verified). Nothing is committed, published or deployed. Numbers in section 2 are local-workstation measurements; **remote storage latency was not measured**, so the hosted benefit is still unproven (section 10).  
Companions: [implementation plan](02-prerendering-optimization.plan.md). Batching is a separate workstream: [batching analysis](03-batching-optimization.analysis.md).

Scope: persisting the rendered form of **individual articles** so a cold process or a cache miss can skip Markdown rendering. Multi-article reads, bundles and prefetch are deliberately out of scope here and live in the batching workstream.

## 1. Answers and recommendation

| Question | Finding |
|---|---|
| Is the request clear and actionable? | Yes. After the review decisions (section 1.1) every open point is settled and the feature was built as specified. |
| Does it make sense? | **Yes, as an optional capability that is off by default.** It is sound for large articles, small or busy instances and the first request after a process start. It does not reduce round trips, so it is not the main answer to storage latency. |
| Is it valuable given that storage is slower than the local file system? | **Moderately, and unproven remotely.** A stored rendering is still one remote GET per article, exactly like fetching the source. It saves render, serialize and tag CPU: **0.74-0.83 ms mean per article, 0.34 ms median, 5-7 ms at p99** on this workstation (section 2), plus the first-render cost of a fresh process. Because the publisher generates renderings at upload time, the extra 404 that worried the first draft is the exception, not the steady state (with the one threshold caveat in section 4). The remote round-trip time is still a measurement to take at rollout. |
| Where is the real cold-start cost? | In **the first render inside a fresh process**: 300-690 ms for the first article versus 8-19 ms to deserialize an artifact (section 2.2). A startup warm-up (`Site:Rendering:WarmupOnStart`, shipped) removes the same one-time cost for every article without a new storage format. |
| Other strategies? | Warm-up (shipped), ReadyToRun/tiered settings, reusing the 64 KiB head read, folder head bundles, bounded prefetch, batch prune. They are assessed in the [batching analysis](03-batching-optimization.analysis.md) and section 5. |
| Must it work for every storage provider? | Yes, as an **optional capability**: a provider that does not implement it behaves exactly as today (render on miss). Blob and File System implement it; no provider is required to. |
| Layout | **One reserved root folder `.render`** per storage root: `.render/<pipelineId>/<mirrored key>.render` (section 6.5). |
| Who creates renderings? | The **publisher, at upload time**, by default. **Lazy write-back** by the reader is available but off by default and needs blob data-write for the host identity (section 6.6). |
| Where are the switches? | `Site:Prerender` (`Enabled`, `WriteBack`, `MinSourceBytes`) with a per-space `Prerender` override, `Site:Rendering:WarmupOnStart`, and the publisher's `-Prerender` / `-PrerenderMinSourceBytes` (section 6.9). Everything is off, and behaves exactly as before, unless enabled. |
| Recommendation | Publish with renderings and enable `Site:Prerender:Enabled` on one staging space first, then compare p95 first-article and large-article miss latency flag-on versus flag-off using the protocol in plan section 7. Enable `WriteBack` only after the identity has been granted blob data-write. |

### 1.1 Review decisions and how they were applied

| Decision | Applied as |
|---|---|
| Minimum article size should be configurable | `Site:Prerender:MinSourceBytes` (default `0`, every article), overridable per space, and `-PrerenderMinSourceBytes` on the publisher. It governs what the publisher generates and what write-back stores. **Trade-off:** the reader cannot know an article's size before reading it, so with a threshold above zero a below-threshold article still costs one 404 probe the first time a process reads it (section 4). |
| Prerender at upload time, so the fallback is rare | The content publish script, run with `-Prerender Auto\|On\|Off`, runs the generator (`eng\prerender`) on the validated staging tree, uploads each rendering after its sources and before the publication is marked ready, and verifies it. In steady state a rendering exists for every article at or above the threshold. |
| The prerender flow is optional and, when disabled, nothing changes | Default off at every level. A regression test pins that with the flag off the request pattern to the source is identical to before; the publisher with prerender off still produces the same plan, uploads and output as before (apart from removing leftover renderings, below). |
| Reserved root folder `.render` | Implemented as `.render/<pipelineId>/...`. `ContentKeyGuard` rejects it as content, listings and navigation skip it, the File System watcher already ignores dot-prefixed names, and publisher prune handles it explicitly. |
| Lazy write-back optional but available | `Site:Prerender:WriteBack` (and per space). When the identity has write rights, a conclusive miss or an invalid rendering is written after the response is sent. A missing right is counted, logged once and backed off for ten minutes; it never fails a request. |
| Authorization is unchanged | Renderings are only read from the cache layer, after the existing visibility decision has chosen the key. `/_content` still refuses `.render`. |
| The upload must reset `.render` | The publisher owns the lifecycle: it adds new renderings, replaces changed ones, and **always** removes stale ones (deleted or now-below-threshold sources, superseded pipeline ids, or prerender switched off), even with `-SkipPrune`. |
| Flags in the `Site` section, or per space | `Site:Prerender`, `Site:Spaces[n]:Prerender`, `Site:Rendering:WarmupOnStart`; see section 6.9. |
| Service identity gets write permission | Treated as a **required operator action before enabling `WriteBack`**; nothing in the code changes role assignments. Without it the reader keeps working and write-back is skipped. |
| Extra storage (+51 MB for this corpus) and publish work | Accepted. The existing MD5 compare skips unchanged renderings. |

## 2. Evidence

### 2.1 Method

A throw-away harness (not committed; plan task P0.1 promotes it to `eng\render-bench`) referenced `Diginsight.SmartDocs.Web.Shared` and walked the eight content roots: the seven content roots of the multi-space overlay plus this repository's `src\docs`. It applied the host's own `NavRules.IsExcludedName` and processed **3,165 Markdown articles**. For each article it measured, median of 5 repeats: file read plus SHA1, head parse, `MarkdigMarkdownRenderer.Render`, `JsonSerializer.SerializeToUtf8Bytes(RenderedPage)`, the response SHA256 tag, and deserialization of the serialized page (the cost of loading an artifact). Process-cold numbers come from five separate fresh processes, first article only.

Caveats: Windows developer workstation, plain `Release` build with default tiered JIT, local SSD, no remote storage, no concurrent requests. The hosted App Service has a different CPU, memory and JIT configuration. Two complete warm runs differed by about 1.5x at p99 and 1.7x at the maximum; ranges below cover both.

### 2.2 Results

| Corpus | Value |
|---|---|
| Articles / source bytes | 3,165 / 33.3 MB |
| Source size p50 / p90 / p99 / max | 6,375 / 19,949 / 72,277 / 538,142 bytes |
| Articles at or under 64 KiB | 3,127 of 3,165 (98.8 %) |
| Rendered HTML total | 36.3 MB |
| Serialized page (`/_page` payload) total | 51.4 MB, **1.54 x the source bytes** |

| Warm, per article (milliseconds) | Result |
|---|---|
| Render p50 / p90 / p99 / max | 0.34 / 1.28 / 5.0-7.3 / 35.8-60.2 |
| Head parse p50, serialize p50, tag p50 | 0.022, 0.048, 0.014 |
| Cache-miss CPU (head + render + serialize + tag), mean | 0.74-0.83 |
| Artifact load (deserialize), mean / p99 | 0.11-0.12 / 0.9-1.1 |
| **Saved per article by an artifact, mean** | **about 0.6-0.7** |

| Process-cold, first article only (6,375 bytes), five fresh processes | Milliseconds |
|---|---|
| Head parse | 68-177 |
| Render | 180-382 |
| Serialize | 41-133 |
| Head + render + serialize | **298-692** |
| Deserialize an artifact instead | 8-19 |

The warm per-root means vary: the desktop-client space (717 articles) costs 1.4-1.8 ms mean per miss, the plugin-delivery space (1,429) 0.62 ms, and every other root 0.3-1.0 ms. In the second warm run the slowest render was 60 ms for a 165 KB security article; the next four were 19-48 ms (140 KB, 97 KB, 71 KB and 538 KB). The first-article cost is consistent with one-time initialization (JIT, Markdig pipeline construction, type and regex loading); it was not profiled further, so the exact split is unattributed.

## 3. Current request pattern and what an artifact changes

Blob-backed host. `R` is the per-request conditional read of `_smartdocs/revision.json` done by [BlobRevisionCoordinator][blob-revisions]; it is identical in every row and is excluded from the comparison. Counts come from reading [CachedContentSource][articles] and [BlobContentSource][blob-source], not from a trace.

| Scenario | Today | Artifact present | Artifact absent (not generated, or below the size threshold) |
|---|---|---|---|
| Warm, record fresh in cache | R only | R only | R only |
| Article opened from a cold process | 1 source GET + head/render/serialize/tag CPU | 1 artifact GET + deserialize CPU | 1 artifact **404** + 1 source GET + render CPU |
| Article opened after navigation created a head-only record | 1 source GET (promotion re-downloads a blob the 0-64 KiB head read already covered for 98.8 % of articles) | 1 artifact GET | as above |
| Raw `.md` through `/_content` | 1 source GET + render (the full record is promoted) | unchanged in the first release | unchanged |
| Article that changed in the source | conditional source GET (304 or 200) + render when changed | the publisher replaces the rendering in the same publication; the reader does not compare it with the source (section 6.2) | n/a |

Conclusions that follow from the table:

1. **No scenario saves a round trip.** An artifact replaces one GET with one GET, and a missing artifact adds a 404. Anything that must beat storage latency has to remove requests, which is what the head-body reuse and bundle options in the [batching analysis](03-batching-optimization.analysis.md) do.
2. The artifact object is **larger** than the source (1.54x in aggregate, mostly the JSON-escaped HTML). For small objects Microsoft documents that latency is dominated by request handling, not transfer, so the size difference is minor for typical articles. It matters for the few large ones.
3. After navigation, **reusing the head read's bytes** (0 further GETs, render CPU only) would beat an artifact (1 GET, deserialize only) for 98.8 % of articles. The two strategies overlap on that path.

## 4. Where it helps and where it hurts

| Helps | Evidence |
|---|---|
| First article in a fresh process (restart, deploy, scale-out, idle recycle) | 300-690 ms versus 8-19 ms. **But** a startup render of a sample document removes the same cost for every article (section 5). |
| Large or heavy articles | p99 render 5-7 ms; 19-60 ms for the five heaviest. Matters when a handful of pages are visited often. |
| CPU-constrained or bursty instances | Saves 0.6-0.7 ms mean CPU and the associated allocation per cache miss. A burst of 1,000 misses is about 0.7 s of CPU on this workstation. |
| Cache-miss bursts after invalidation or revision change | Same per-article saving; the publisher regenerates the renderings in the same publication (section 6.6). |

| Costs and risks | Detail |
|---|---|
| Extra 404 round trip when a rendering is absent | **Rare by design**: the publisher generates renderings at upload time, so every article at or above the threshold has one. It is still paid (a) for articles published before the feature was enabled, until the next publish or a write-back, and (b) once per cold article below `MinSourceBytes`, because the reader cannot know the size before reading. With `MinSourceBytes = 0` (the default) case (b) does not exist. The cost of one probe is one Blob round trip, expected to exceed the ~0.7 ms of CPU it tries to save; confirm at rollout. |
| More storage and publish work | +51 MB for this corpus and one extra PUT per article on first publish (accepted); the existing MD5 compare skips unchanged renderings. |
| Freshness | Owned by the publisher: it replaces and prunes renderings with the sources (sections 6.2 and 6.6). The residual is an edit made directly in storage, outside the publisher. |
| Authorization surface | None added. Renderings are fetched by the cache layer after the existing visibility check, and `.render` is never deliverable as content (section 6.4). |
| Write permission | Only lazy write-back needs blob data-write on the host; it is optional and the code runs without it (section 6.6). |

## 5. Alternatives and the rollout acceptance rule

These target the same cold-start symptom. The first draft made them a blocking gate before any artifact code; the review decided to build the artifact path behind default-off flags instead, so the comparison becomes the **rollout acceptance rule** below.

| Alternative | Why it might be enough | Status |
|---|---|---|
| **Startup render warm-up**: render one embedded sample document (heading, link, image, table, fenced code, mermaid fence, front matter) after the host has started | The 300-690 ms is paid once per process; this moves it off the first reader's request for every article | **Shipped**, `Site:Rendering:WarmupOnStart`, default off. It runs in the background once `ApplicationStarted` fires, so a request arriving in the first moments can still pay the cost; a failure is not caught as a startup failure because nothing waits on it |
| ReadyToRun / tiered-compilation settings for the web app | Reduces JIT work for all code, including rendering. No `ReadyToRun` or `TieredCompilation` setting exists in the repository's project, props, workflow, script or Bicep files searched | Not done; needs a build/deploy experiment (plan P0.5) |
| Existing navigation warm-up (`NavigationWarmupService`) | Already walks the tree after the first response; a hook could also pre-render a hot set | Not done; see the batching workstream |
| Head-body reuse | Removes the second GET after navigation for 98.8 % of articles | Not done; see the batching workstream |

Rollout acceptance rule (reviewable): keep `Site:Prerender:Enabled` on a space only if, **with warm-up on in both arms**, hosted measurements show at least one of: (a) at least 20 % lower p95 first-article latency in a freshly started instance, or (b) at least 5 ms lower p95 for the largest 1 % of articles on a miss, or (c) a measured CPU saturation problem during miss bursts that the flag removes. These thresholds are proposals, not requirements.

## 6. Design (as implemented)

### 6.1 Stored rendering contents and identity

One blob per article, format `smartdocs-render/v1`: **one JSON header line, a line feed, then the article's `/_page` response body byte for byte.** Storing the exact response bytes (decision D5, resolved) makes the served body and its ETag identical to an on-demand render by construction: the reader recomputes the ETag with `HttpValidators.Tag(body)`, and there is no re-serialization to keep stable.

| Header field | Purpose |
|---|---|
| `Schema` (`smartdocs-render/v1`) | Format version. An unknown or malformed value is treated as invalid: render from the source, never an error. |
| `Pipeline` | The renderer identity, `p<PipelineVersion>-markdig-<Markdig assembly version>` (today `p1-markdig-0.45.0.0`), also the folder name. `MarkdigMarkdownRenderer.PipelineVersion` ([source][renderer]) is the knob: bump it when rendering output changes. |
| `Key` | The **mounted** content key. The cache wraps the mounted source (`CachedContentSource` over `SpaceMountedContentSource`), so a different mount of the same container is a different identity. |
| `ContentDir` | The directory used for link rewriting; rendered links are `/_content/<mounted key>`, so the route base is baked into the HTML. A mismatch is invalid. |
| `SourceLength`, `SourceMd5` | Provenance of the source the rendering was made from. Used by the publisher and write-back; **not** compared by the reader (section 6.2). |
| `Head` | The parsed `ArticleHead` (title, hidden, author, date), so a hit needs no source bytes. |

A reader accepts at most 32 MiB per rendering. A golden test pins the SHA-256 of the serialized page for a fixed document: if a Markdig upgrade changes the output, the test fails until `PipelineVersion` is raised and the hash re-pinned, which abandons every stored rendering at once.

### 6.2 Freshness without fetching the source

Reading the source to validate a rendering would remove the benefit, so the **publisher owns freshness**:

1. **Same publication.** The publisher uploads sources first, then renderings, then marks the revision `ready`. Cached records follow the existing publication-revision invalidation. A rendering-only change (for example a pipeline upgrade) does not invalidate navigation, because no source or listing changed.
2. **Envelope checks, free.** Schema, pipeline id, mounted key and `ContentDir` must match the running host; otherwise the reader renders from the source and (with write-back) replaces the rendering.
3. **Publisher lifecycle.** Every publish compares each rendering by length and MD5, uploads new and changed ones and **always** removes stale ones: renderings whose source was deleted, fell below the threshold or was excluded, superseded pipeline folders, and everything when prerender is switched off. A publish with prerender off therefore leaves no rendering that could outlive its source.
4. **Residual (accepted).** An edit or delete made directly in storage, outside the publisher, is not noticed by the reader while a rendering exists (it does not read the source). The remedy is to republish or delete the article's `.render` blob. With write-back on, the reader never overwrites a valid rendering, only a rejected one.

### 6.3 Integration point

The hook is the factory inside `GetArticleRecordAsync` in [CachedContentSource][articles]. A stored rendering is only requested when the cache holds no source bytes for the key (`previous?.Content is null`) and the policy allows it for that space. What changed:

- `CachedArticleRecord` now has an `ArtifactETag`; "exists" is `Content is not null` **or** an artifact-backed page with its response bytes. An artifact-backed record carries no source bytes.
- Head-only records keep their `MaxAge = 0` forcing, so opening a navigated article promotes it through the rendering exactly as it promoted through the source.
- Revalidating an artifact-backed record is a conditional GET of the rendering on its ETag.
- A raw `/_content/x.md` request for an artifact-backed record falls back to an uncached source read.
- With the flag off the code path is the old one: a regression test pins the identical request pattern.

### 6.4 Authorization and exposure

- Authorization is unchanged. [AuthorizingRenderedPageResolver][authorized] authorizes the selected source key before the cache layer is reached; the rendering read is a data-fetching optimization behind that decision.
- Renderings are not content. `ContentKeyGuard.IsSafe` rejects `.render` (and `_smartdocs`) in any path segment, including mixed case and trailing-dot or space variants, so `/_content` can never deliver one. A test covers each variant.
- Renderings embed HTML of possibly private articles and live in the same container as their sources, so they inherit the container's access.

### 6.5 Layout

Decided: one reserved root folder, `.render`, per storage root (the reviewer's choice), with the pipeline id in the path so a renderer change is a clean break:

`.render/<pipelineId>/<mirrored source key>.render`, for example `.render/p1-markdig-0.45.0.0/sub/a.md.render`.

| Concern | Outcome |
|---|---|
| Publisher prune | Handled explicitly: `.render/` is excluded from the normal source prune and from the large-prune guard, and is pruned by its own always-run step. |
| Reserved-name guard | `ContentKeyGuard` rejects `.render` in any segment. |
| Listings and navigation | Blob and File System listings skip `.render`. The File System listing is covered by a regression test; the Blob listing change is a one-line prefix filter exercised only by review, because the repository has no fake of the Azure hierarchy listing (section 10). |
| File System provider | Renderings go to `<root>/.render/...` in the content root itself. `FileSystemContentWatcher` ignores dot-prefixed segments, so writing them raises no change events. |
| Renderer upgrades | A new pipeline id is a new folder; the old one is stale and pruned by the next publish. |

The earlier recommendation of `_smartdocs/render/...` was replaced by `.render` at the reviewer's request; both are reserved and unreachable as content.

> **Superseded (December 2026).** Renderings now live at `.smartdocs/render/<pipelineId>/<mirrored source key>.render`, beside the publication marker and the search index in the single reserved root folder `.smartdocs/`. The guard, listing and prune rules above apply to that folder. The host still reads containers in the old `.render/` layout until their next publication. See the [search plan](../20261205.01-search-support/01-smartdocs-search.plan.md) for the migration.

### 6.6 Who generates renderings

| Approach | Status |
|---|---|
| **Publish-time generation (default path).** The [`eng\prerender` generator][generator] renders the validated staging tree with the same renderer; the content publish script verifies each source has not changed since staging, uploads sources then renderings with its existing parallel upload and MD5 compare, and checks them again in the final alignment verification. | Implemented. The reader needs no write permission. |
| **Lazy write-back (optional, off by default).** After a conclusive miss or an invalid rendering, the host renders (as it already must), serves the response, and then stores the rendering from a bounded background queue (256 entries, two workers; when the queue is full the work is dropped and counted). | Implemented, `Site:Prerender:WriteBack`. It writes **create-only** (`If-None-Match: *`) or replaces exactly the rejected version (`If-Match`), re-validates the source ETag and the invalidation generation first, skips articles below `MinSourceBytes`, never fails a request, and after a refused write (typically a missing role) backs off for ten minutes. |
| Host-side prerender job with its own writer identity | Not built: it would add a second writer and a scheduling surface. |

Write-back fills the gap when a publisher run forgot or could not create a rendering, so the render cost is not paid on every cold read of such an article. It needs blob data-write for the host's service identity, which is an operator action (section 6.9).

### 6.7 Provider-neutral capability

Both interfaces live in [RenderedArtifacts.cs][artifacts] beside the source capabilities.

| Capability | Contract |
|---|---|
| `IRenderedArtifactReader` | `SupportsArtifacts(key)` (default true) and `ReadArtifactAsync(key, pipelineId, ifNoneMatchETag, ct)` returning the bytes, `Unchanged` for a matching ETag, or `Missing`. Never throws for an absent or malformed rendering. |
| `IRenderedArtifactWriter` | `SupportsArtifacts(key)` and `TryWriteArtifactAsync(key, pipelineId, bytes, replaceETag, ct)`: create-only without an ETag, replace-that-version with one. Returns false when the condition failed or the store refused. |

`BlobContentSource` and `FileSystemContentSource` implement both; `SpaceMountedContentSource` forwards them, maps keys and blocks carrier keys exactly as for source reads. The cache layer discovers the capability with a type test, so a provider without it keeps today's behavior and also needs no change to run.

### 6.8 Failure handling and diagnostics

| Failure | Behavior |
|---|---|
| Rendering absent, unreadable, truncated, oversized, wrong schema, pipeline, key or `ContentDir` | Render from the source; count `miss` or `invalid`; never fail the request |
| Storage throttling or timeout on the rendering read | Counted as `error`, same fallback; the pre-existing source behavior applies next |
| Rendering left behind for a deleted source | Served until the next publish, which removes it in the same publication that deletes the source. Only an out-of-band delete in storage can leave one (the residual in section 6.2: republish or delete the `.render` blob). The reader does not read the source to check |
| Rendering of a hidden article | The header stores the parsed head, so `hidden` is preserved; the existing resolver still decides visibility on the selected key before the cache layer is reached |
| Corrupt rendering written by a bug | Bump `PipelineVersion`; the new folder is used and the old one pruned |
| Write refused (for example no data-write role) | Counted, logged, ten-minute backoff, request unaffected |

Counters (meter `Diginsight.SmartDocs.Prerender`): `smartdocs.prerender.reads` by outcome (`hit`, `unchanged`, `miss`, `invalid`, `error`) and `smartdocs.prerender.writes` by outcome (`stored`, `skipped`, `rejected`, `dropped`, `error`). No article content or tokens are logged.

### 6.9 Configuration and operations

| Setting | Default | Meaning |
|---|---|---|
| `Site:Prerender:Enabled` | `false` | Read stored renderings on a miss. Off means the request pattern is identical to before. |
| `Site:Prerender:WriteBack` | `false` | Also store a missing or invalid rendering after serving. Needs blob data-write. |
| `Site:Prerender:MinSourceBytes` | `0` | Smallest source (bytes) that gets a stored rendering at publish or write-back. `0` is every article. Negative values fail startup. |
| `Site:Spaces[n]:Prerender` | none | Per-space overrides of the three keys above; an unset key inherits the site value. |
| `Site:Rendering:WarmupOnStart` | `false` | Render a built-in sample once after the host has started. |
| Publisher `-Prerender Auto\|On\|Off` | `Auto` | `Auto` reads the destination space and `Site:Prerender` from the multi-space deployment overlay and public `appsettings`; `On` and `Off` override it. |
| Publisher `-PrerenderMinSourceBytes` | from settings | Overrides the threshold for this run. |

`Spaces` is an array and configuration arrays merge by index, so an environment override of one space is addressed by its position (for example `Site__Spaces__1__Prerender__Enabled`) and silently targets another space if the list is reordered. The publisher's `Auto` resolution reads only the destination space and the overlay files; it does not merge such index-keyed partial overlays, so pass `On` or `Off` explicitly when in doubt. A wrong route base degrades gracefully: the host treats a mount-mismatched rendering as invalid and replaces it.

Operator actions, none of which the code performs:

1. Grant the host's service identity blob data-write (for example the Storage Blob Data Contributor role scoped to the container) **only if** `WriteBack` will be enabled.
2. Publish with prerender on, so renderings exist.
3. Enable `Site:Prerender:Enabled` (and `WriteBack`) per environment or space, and `Site:Rendering:WarmupOnStart` if wanted.
4. Measure, per the plan's rollout phase, before widening.

### 6.10 Publisher behavior

| Aspect | Behavior |
|---|---|
| Plan output | The existing `Plan:` line counts sources only, unchanged. A second line, `Stored renderings: N new, M changed (X MB), K unchanged, S stale (always removed)`, appears only when renderings are involved. |
| Order and safety | Policy, then sources, then renderings, then verification, then `ready`. A source that changed after staging stops the run before any write. A generator failure stops the run before any write. Dry run (`-WhatIf`) writes nothing and removes its temp folder. |
| Prune | Normal prune ignores `.render`. The rendering prune runs even with `-SkipPrune` and prerender off, deleting stale blobs and then empty `.render` folders deepest first. |
| Navigation invalidation | A rendering-only change does not invalidate navigation. |
| Verification | Alignment compares length and MD5 of every source and rendering and fails if a stray `.render/*` blob this run did not produce remains. |

## 7. Risks

| Risk | Mitigation |
|---|---|
| Net slowdown from an extra 404 probe | Publish-time generation makes misses rare; `MinSourceBytes = 0` removes the below-threshold probe; the flag is default off and per space; rollout measures it |
| Wrong links when the mount base differs | `ContentDir` and the mounted key are stored and verified; a mismatch renders from the source and write-back replaces it |
| Stored renderings outliving a renderer change | Pipeline id in path and header; a golden test fails when output changes without a `PipelineVersion` bump |
| Stale rendering after a direct storage edit | Accepted residual (section 6.2): republish, or delete the `.render` blob |
| Cache-record regressions | Flag-off request pattern pinned by a test; no change to authorization order or candidate precedence; `Content` stays authoritative for raw `/_content` |
| Reader permission creep | Write-back is separately flagged and needs an explicit role; a refused write backs off and never fails a request |
| Warm-up failure stopping the host | The warm-up catches and logs any failure (regression-tested) |
| Memory | Artifact-backed records retain no source bytes; not measured on the hosted runtime |
| Storage cost | 1.54x the source bytes of each rendered article (accepted); superseded pipeline folders are pruned by the next publish |

## 8. Decisions

All nine decisions requested by the first draft are settled.

| ID | Decision | Outcome |
|---|---|---|
| D1 | Rendering location | Root `.render/<pipelineId>/<mirrored key>.render`, for Blob and File System alike (reviewer's choice; section 6.5) |
| D2 | Generation | Publish-time by default; lazy write-back optional and available |
| D3 | Reader write permission | Granted to the service identity by the operator when `WriteBack` is wanted; not required otherwise |
| D4 | Freshness | Publisher-owned; reader checks the envelope only; direct storage edits are a documented residual |
| D5 | Payload | Header line plus the exact response bytes, so the response and ETag are identical by construction |
| D6 | Renderer identity | `PipelineVersion` constant plus the Markdig assembly version, in the path and the header |
| D7 | Flags | `Site:Prerender:{Enabled, WriteBack, MinSourceBytes}` with a per-space override, `Site:Rendering:WarmupOnStart`; all default off or `0` |
| D8 | Raw Markdown requests | Unchanged: an artifact-backed record falls back to an uncached source read |
| D9 | Gate thresholds | Kept as the **rollout acceptance rule** in section 5, no longer a blocker to building |

## 9. Boundary with the batching workstream

The workstreams are independent. This one owns the stored-rendering format, identity, freshness rules and the single-article read/write capabilities. The batching workstream owns multi-key reads, bundles and prefetch. Either ships without the other. Their only contact point is optional: a future multi-read primitive may fetch several renderings at once.

## 10. Not measured

- Round-trip latency of Blob reads and 404 probes from the hosted App Service, and from other regions. This is the figure that decides whether a stored rendering beats rendering from the source.
- Blob behavior of the conditional writes (`If-None-Match: *`, `If-Match`), the role requirements, and the `.render` hierarchy listing against a real storage account. The repository's checks use in-memory fakes of the capability and a fixture of the storage REST surface for the publisher.
- Startup behavior on the hosted runtime, including whether anything already renders during startup, and the real effect of `WarmupOnStart`.
- CPU contention under concurrent requests.
- Process-cold cost with ReadyToRun or different tiered-compilation settings.
- Memory effect of artifact-backed records.

## 11. Verification status

Run on this workstation on 2026-12-03, with the local plugin launcher's prepare step switched off.

| Check | Result |
|---|---|
| `dotnet build src\Diginsight.SmartDocs.slnx` | 0 errors (12 warnings, pre-existing package advisories) |
| `dotnet eng\metadata-checks\bin\Debug\net10.0\MetadataChecks.dll test` | exit 0; includes the rendered-artifact checks: options and per-space policy, format and key guard, pinned pipeline and golden hash, flag-off request pattern, hit without a source read, miss with write-back, conservative write-back, invalid and unreadable renderings, revalidation, navigation-head promotion, the File System provider, warm-up, and the generator |
| the content publish script's own test suite, run with `pwsh -NoProfile -File` | exit 0 (about 125 s); covers default off, `Auto` via the overlay, unchanged rerun, source edit order, rendering-only repair, always-prune with `-SkipPrune`, the size threshold, space-level overrides and route base, negative thresholds, source drift and tool failure before any write, dry run, and no leftover temp folders |

Nothing was published, deployed or run against a hosted storage account.

## 📚 References

- `src/docs/90.00-issues/202612/20261203.02-optimizations/02-prerendering-optimization.analysis.internal.md` — the original text with the real space names, local paths and environment identifiers.

[articles]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs
[artifacts]: ../../../../Diginsight.SmartDocs.Web/ContentSources/RenderedArtifacts.cs
[blob-source]: ../../../../Diginsight.SmartDocs.Web/ContentSources/BlobContentSource.cs
[blob-revisions]: ../../../../Diginsight.SmartDocs.Web/Caching/BlobRevisionCoordinator.cs
[authorized]: ../../../../Diginsight.SmartDocs.Web/Authorization/AuthorizingRenderedPageResolver.cs
[renderer]: ../../../../Diginsight.SmartDocs.Web.Shared/Rendering/MarkdigMarkdownRenderer.cs
[generator]: ../../../../../eng/prerender/Program.cs
