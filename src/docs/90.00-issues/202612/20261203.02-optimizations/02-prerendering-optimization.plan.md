---
title: "Prerendering optimization: implementation plan"
author: "Dario Airoldi"
date: "2026-12-03"
categories: [plan, performance]
description: "Phased plan for persisting rendered articles behind default-off flags, with publisher integration, optional write-back, rollout and rollback."
goal: "Let a host load a previously rendered article instead of rendering Markdown, with the standard read-and-render path always available as the fallback."
status: in-progress
---

# Prerendering optimization: implementation plan

Date: 2026-12-03  
Status: **implemented behind default-off flags; the code, the publisher and their checks are done (ticked below).** Open: hosted measurement, the role grant for write-back, rollout and the optional build-setting experiment, all of which need an Azure environment or an explicit approval. Nothing is committed, published or deployed.  
Evidence and rationale: [analysis](02-prerendering-optimization.analysis.md). Independent companion workstream: [batching plan](03-batching-optimization.plan.md).

## 1. Objective and boundaries

Reduce cold-start and cache-miss latency for **individual articles** by letting a host load a previously rendered article instead of rendering Markdown, with the standard read-and-render path always available as the fallback.

Boundaries:

- Single-article renderings only. Multi-article reads, bundles and prefetch belong to the batching plan.
- Do not change authorization order, candidate precedence (`PageLoader.Candidates`), the `article-v2` cache contract for callers, response ETag semantics, or `/_page` payload shape.
- Do not require any storage provider to support stored renderings. A provider without the capability must behave exactly as today.
- Reader hosts write only when `Site:Prerender:WriteBack` is on **and** the operator has granted the identity blob data-write; neither is the default.
- Do not publish to Azure, change role assignments or deploy as part of implementation. Hosted measurements and rollout are separate, user-approved steps.
- Everything introduced is off by default, and with it off the behavior and request pattern are those of before.

Review decisions already applied (analysis section 1.1): configurable minimum size, publish-time generation, optional flow, reserved root folder `.render`, optional lazy write-back, unchanged authorization, publisher-owned reset of `.render`, flags in `Site` with a per-space override.

## 2. Phases and dependencies

| Phase | Deliverable | Status |
|---|---|---|
| 0 | Startup warm-up (done); benchmark promotion, hosted measurement protocol and build-setting experiment (open) | Warm-up done; measurements open, need a hosted environment |
| 1 | Stored-rendering model, provider capability, cache-layer read path, flags | **Done** |
| 2 | Publish-time generation in the publisher | **Done** |
| 3 | Optional lazy write-back | **Done** (off by default); the role grant is an operator action |
| 4 | Staged rollout and acceptance | Open, needs approval |

## 3. Phase 0: evidence and cheap alternatives

The first draft made this a blocking gate. The review replaced the gate with default-off flags, so these items now **inform the rollout** instead of blocking the build.

- [ ] **P0.1** Promote the throw-away harness to `eng\render-bench`: take roots from arguments, apply `NavRules.IsExcludedName`, report cold first-article and warm percentiles, and write a machine-readable summary. No hard-coded personal paths. *Not done: the harness still lives outside the repository; its numbers are in analysis section 2.*
- [ ] **P0.2** Write and run the hosted measurement protocol. Measure from the same region as the storage account, with the host's real identity and from the developer workstation for contrast: single GET latency for blobs of about 2 KB, 6 KB, 20 KB and 70 KB; a conditional GET returning 304; a GET returning 404; a 0-64 KiB ranged GET; and the per-request revision-marker check. Use at least 200 samples per case, report p50/p95/p99 and the requesting instance size. Record results in analysis section 10. *Needs a hosted environment.*
- [ ] **P0.3** Measure first-article latency in a freshly started hosted instance (restart, then one request per article class: small, medium, 70 KB, 160 KB) with warm-up off. Confirm whether anything already renders during startup. *Needs a hosted environment.*
- [x] **P0.4** Startup renderer warm-up: one embedded sample document (heading, table, fenced code, mermaid fence, relative link and image, front matter) rendered once after the host has started, in the background, guarded by `Site:Rendering:WarmupOnStart` (default off). A failure is caught and logged and never stops the host. Test: the sample renders once; a failing renderer is swallowed; a host that never starts renders nothing. *Repeating P0.3 with it on is open.*
- [ ] **P0.5** Experiment (branch only) with ReadyToRun and tiered-compilation settings; record startup, first-article latency, memory and steady throughput. Merge only if clearly better and approved.
- [ ] **P0.6** Rollout review against the acceptance rule in analysis section 5, using P0.2-P0.5. Record the decision in the analysis with the measured numbers. **If the rule is not met, leave the flags off: the warm-up (P0.4) is independent and stays.**

Acceptance for Phase 0 as built: the warm-up has its test. The measurements are open.

## 4. Phase 1: stored-rendering model and read path (done)

All Phase 1 behavior is off unless `Site:Prerender:Enabled` is `true` (site-wide) or the space turns it on. The checks named below live in [PrerenderChecks.cs][checks] and run with `dotnet eng\metadata-checks\bin\Debug\net10.0\MetadataChecks.dll test`.

- [x] **P1.1 Characterization first.** The flag-off test builds a reference record without the feature and proves, with a stored rendering present and the flag off (site-wide, and per space), that no rendering is requested or written, the source is read exactly as before, and the record and its response ETag are identical. The head-only to full promotion through a stored rendering is tested too. The pre-existing mount-identity, key-guard, metadata and tree checks run unchanged and still pass. *Not added: new tests for candidate ordering and hidden-`index.md` authorization, because the change sits below those layers and does not touch them.*
- [x] **P1.2 Renderer identity.** `IMarkdownRenderer.PipelineId` and `MarkdigMarkdownRenderer.PipelineVersion` (1); the id is `p<version>-markdig-<assembly version>` (today `p1-markdig-0.45.0.0`). `PipelineIsPinnedAsync` renders a golden document, checks determinism, and compares a SHA-256 of the serialized page, so a pipeline change fails the check until the version is raised and the hash re-pinned. A hash of the extension list was not added: the golden document and the assembly version cover it.
- [x] **P1.3 Format.** `smartdocs-render/v1` is one JSON header line, a LF, then the **exact `/_page` response bytes** (decision D5), so parity is by construction and the ETag is that of the bytes. Limit 32 MiB; malformed, truncated and unknown-schema inputs are rejected without throwing. Tested in `FormatAndKeys` and in the read-path checks (artifact-backed record equals the freshly rendered one, ETag included). *Not run: a parity sweep over the real 3,165-article corpus; the sweep would be a Phase 4 acceptance step.*
- [x] **P1.4 Capability and providers.** `IRenderedArtifactReader` and `IRenderedArtifactWriter` ([RenderedArtifacts.cs][artifacts]). Blob and File System implement both; File System stores under `<root>\.render\<pipeline>\`, outside the watched tree. `SpaceMountedContentSource` forwards the capabilities and maps keys. `ContentKeyGuard` now rejects `.render` and `_smartdocs` segments (all case, trailing dot and space variants), the File System listing skips the reserved folder (tested), and the Blob listing skips it by prefix (**not covered by a test**: there is no fake of the Azure hierarchy listing).
- [x] **P1.5 Cache-layer integration.** `CachedContentSource` asks the capability only for a cold, policy-enabled key, validates schema, pipeline, mounted key and mount, then serves the record from the rendering with `ArtifactETag`; otherwise it falls through to the standard path. Revalidation is a conditional rendering GET. A raw `/_content` request for a rendering-backed article reads the source uncached. Authorization stays ahead of any rendering read.
- [x] **P1.6 Failure matrix tests.** Covered: hit with no source read; miss, with and without write-back; garbage, wrong-mount and wrong-pipeline renderings replaced conditionally; read errors fall back and write nothing; revalidation unchanged, republished and removed; navigation head promoted through the rendering; provider without the capability; a source changed, invalidated or published in the meantime is never overwritten; refused writes; no queue; threshold. Not tested, by design: a concurrent-read coalescing case beyond the existing cache coalescing.
- [x] **P1.7 Diagnostics.** Meter `Diginsight.SmartDocs.Prerender`: `smartdocs.prerender.reads` (`hit`, `unchanged`, `miss`, `invalid`, `error`) and `smartdocs.prerender.writes` (`stored`, `skipped`, `rejected`, `dropped`, `error`). No content or tokens are logged. *No read-latency histogram was added.*

Acceptance for Phase 1: **met.** With the flag off the request pattern is identical and the existing checks pass; with it on against fake and File System providers every case above passes.

## 4a. Configuration (as implemented)

| Setting | Default | Meaning |
|---|---|---|
| `Site:Prerender:Enabled` | `false` | Read stored renderings (the whole feature) |
| `Site:Prerender:WriteBack` | `false` | After a conclusive miss or an unusable rendering, store one in the background (needs blob data-write) |
| `Site:Prerender:MinSourceBytes` | `0` | Smallest source worth storing; `0` stores all. Above `0`, a cold article below it costs one extra 404 probe |
| `Site:Spaces[n]:Prerender:{Enabled,WriteBack,MinSourceBytes}` | unset | Per-space override; unset values inherit the site |
| `Site:Rendering:WarmupOnStart` | `false` | Render a sample once, in the background, after the host has started |

Negative thresholds fail at start-up. Defaults are in `appsettings.json`.

## 5. Phase 2: publish-time generation (done)

Primary path: renderings are produced when the source is uploaded, so readers almost always find one.

- [x] **P2.1 Generator tool.** [`eng\prerender`][prerender-cli] (`pipeline`, `generate --source --list --out [--route-base] [--min-source-bytes]`) renders the validated staging tree with the same renderer the host runs, writes `<out>\.render\<pipeline>\<name>.render` and `generated.json`, and exits nonzero on any failure. Deterministic, no network. `RenderedArtifactGenerator` is exercised by `GeneratorAsync`: threshold, non-article files, an unreadable article, the exact bytes a host would store, and a host over a File System serving a generated rendering without reading the Markdown.
- [x] **P2.2 Publisher integration** in the content publish script: `-Prerender Auto|On|Off` (`Auto` reads the destination space, the multi-space deployment overlay and the public `appsettings`; explicit `On`/`Off` wins) and `-PrerenderMinSourceBytes`. Renderings join the same manifest as `Derived` entries, use the existing parallel upload and transactional MD5, upload **before** the revision marker flips to `ready`, and are verified by the alignment check. The plan prints a `Stored renderings: N new, N changed, N unchanged, N stale (always removed)` line and honors `-WhatIf`.
- [x] **P2.3 Safety.** A generator failure, or a source that changes during rendering, aborts before any upload. Stale renderings are **always** pruned, even with `-SkipPrune` or prerender off, and never count against the large-prune guard. A publish with prerender off removes every rendering (write-back repopulates them if on). A rendering-only change does not invalidate navigation. The temporary stage is removed on every exit path (`trap`/`finally`).
- [x] **P2.4 Script tests.** The content publish script's own test suite covers: off unless configured (flow unchanged); `Auto` from the destination overlay; one rendering per article under the root route base; unchanged renderings not re-uploaded; sources uploaded before renderings and navigation invalidated only by source changes; a rendering-only repair; `-Prerender Off -SkipPrune` removing renderings and their folders (and a failed prune blocking the publication); `-PrerenderMinSourceBytes`; a space-level override with its route base; a generator failure; a source edited during rendering; and removal of the temporary stage after success, failure and `-WhatIf`. Passes (about 125 s).
- [x] **P2.5 Documentation.** There is no separate publishing reference in the repository; the script's comment-based help documents `-Prerender`, `-PrerenderMinSourceBytes` and the pruning behavior, and the analysis (sections 6.9-6.10) documents operator actions.

Known limitation: `Auto` does not merge index-keyed partial overlays of the `Spaces` array (config arrays merge by index); use an explicit `-Prerender On|Off` in that case.

Acceptance for Phase 2: **met** against the test container double used by the publisher tests (no real Azure account).

## 6. Phase 3 (optional): lazy write-back (done, off by default)

Meant for the rare article the publisher did not render: with the identity granted blob data-write, the host stores what it just rendered so the cost is paid once.

- [x] **P3.1** `IRenderedArtifactWriter.TryWriteArtifactAsync`: create-only (`If-None-Match: *`) for a missing rendering; for an unusable one, replace **only the version that was rejected** (`If-Match`). A lost race is success, never an overwrite.
- [x] **P3.2** Bounded queue (capacity 256, 2 workers) behind the response; the work is dropped, and counted, when the queue is full; a refused write backs off for 10 minutes (`WriteDeniedBackoff`) and never fails a request. *Not built: per-key coalescing beyond the cache's own, and retry with backoff for transient errors (a failed write is counted and left for the next miss).*
- [x] **P3.3** Before writing, the source ETag and the invalidation generation are re-validated, and writes below `MinSourceBytes` are skipped; a publisher's rendering stored in the meantime is never replaced (all tested). Renderings are produced from the shared, already-authorized cache record, never in a user context.
- [x] **P3.4** The File System provider writes into `<root>\.render`, which the watcher ignores, so no change event is raised.
- [x] **P3.5** Tests: changed source, invalidation, publisher race, threshold, refused writes, no queue, version-conditional replacement (`WriteBackIsConservativeAsync`, `UnusableArtifactsAreReplacedAsync`). *Not tested: shutdown mid-write and throttled storage.*
- [ ] **P3.6** Operator action: grant the service identity **Storage Blob Data Contributor** (or an equivalent write right) on the content container before enabling `Site:Prerender:WriteBack`. Nothing here changes any role assignment. `WriteBack` stays `false` by default.

## 7. Phase 4: rollout and acceptance (open, needs approval)

1. Staging environment, one space: publish with `-Prerender On`, set `Site:Prerender:Enabled` on a single instance (and `Site:Rendering:WarmupOnStart` if P0.3 showed a gain).
2. Repeat the P0.3 and P0.2 protocols against that space, flag on and off, same instance size and time window. Record the `smartdocs.prerender.reads` split, first-article and large-article miss latencies, and the error rate.
3. Accept when: p95 first-article latency and large-article miss latency improve by the figure agreed from the P0.2 numbers; the `invalid` and `error` read counts are understood and low; no authorization or content-parity regression; no rise in error rate. If not met, leave the flags off; nothing else needs undoing.
4. Only then enable `WriteBack` (after the role grant, P3.6) and expand space by space. Production rollout and any role change follow the normal approval process.
5. Check on real storage what the tests cannot: conditional writes, the 10-minute write-refusal backoff, and that the Blob listing hides `.render/`.

## 8. Test and validation approach

- Existing runners; build with the local plugin launcher's prepare step switched off, build first, then run `dotnet eng\metadata-checks\bin\Debug\net10.0\MetadataChecks.dll test` (three PASS lines) and the content publish script's own test suite with `pwsh -NoProfile -File`.
- The read path is verified against fakes of the capability and a real File System provider; the publisher against the test container double. Nothing depends on an Azure account.
- Last run: full solution build 0 errors (12 existing warnings); eng checks pass, including the warm-up check added after a missing exception handler was found in `RenderingWarmupService` (a failing warm-up would have stopped the host; now swallowed and logged); publisher test passes.

## 9. Rollback

| Layer | Rollback |
|---|---|
| Reader | Set `Site:Prerender:Enabled` to `false` (site or space); stored renderings are ignored at once and the standard path runs |
| Write-back | Set `Site:Prerender:WriteBack` to `false` |
| Publisher | Publish with `-Prerender Off`: renderings are not generated and every stored one is pruned (derived data, regenerable) |
| Bad renderings | Raise `MarkdigMarkdownRenderer.PipelineVersion`; renderings under the old pipeline folder are ignored and pruned on the next publish |
| A stuck stale rendering | Republish, or delete that blob under `.render/` |
| Warm-up | `Site:Rendering:WarmupOnStart` to `false` |

## 10. Interfaces with the batching workstream

The two plans do not depend on each other. The batching plan's head-body reuse removes the second source GET after navigation for most articles; if it ships first, repeat the P0.3 measurements with it enabled. If both ship, an optional multi-read primitive may fetch several renderings together, but neither plan requires it.

## 11. Definition of done

- [x] Flag-gated stored-rendering reads, off by default, with the flag-off request pattern proven identical.
- [x] Failure-matrix tests, a pinned pipeline identity and a publisher that generates, uploads, verifies and prunes renderings.
- [x] Optional write-back with conditional writes, a bounded queue and a refusal backoff.
- [x] Optional warm-up with a failure-safe host service.
- [x] Flags in `Site`, with per-space override; defaults in `appsettings.json`; validation at start-up.
- [x] Documentation: analysis and this plan updated; publisher help updated.
- [ ] Hosted measurements (P0.2, P0.3), the role grant (P3.6) and the staged rollout record (Phase 4) showing the measured improvement. **These need a hosted environment and an explicit go-ahead.**
- [ ] Optional: promote the benchmark harness (P0.1) and the build-setting experiment (P0.5).

[prerender-cli]: ../../../../../eng/prerender/Program.cs
[checks]: ../../../../../eng/metadata-checks/PrerenderChecks.cs
[artifacts]: ../../../../../src/Diginsight.SmartDocs.Web/ContentSources/RenderedArtifacts.cs
