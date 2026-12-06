---
title: "Batching optimization: implementation plan"
author: "Dario Airoldi"
date: "2026-12-03"
categories: [plan, performance]
description: "Phased plan for optional multi-key reads, head-body reuse, folder bundles and prefetch behind default-off flags."
goal: "Reduce the number of storage requests an article or navigation operation costs, with every strategy optional and behind a default-off flag."
status: draft
---

# Batching optimization: implementation plan

Date: 2026-12-03  
Status: **proposal for review; nothing below has been implemented.** Phase 0 is the only unconditional work. Every strategy is optional and ships behind a default-off flag.  
Evidence and rationale: [analysis](03-batching-optimization.analysis.md). Independent companion workstream: [prerendering plan](02-prerendering-optimization.plan.md).

## 1. Objective and boundaries

Reduce the **number of storage requests** (and the waiting they cause) on cold-start and cache-miss paths, by reusing bytes already fetched, collapsing one-per-child reads into fewer reads, and, where a measurement justifies it, prefetching. Blob Storage has no batch read, so most of this is request removal, not grouping.

Boundaries:

- Persisting rendered output for one article is the prerendering plan, not this one.
- Do not change authorization order, `hidden` handling, candidate precedence, response ETag semantics or the `/_page` and `/_nav` payload shapes.
- A storage provider that does not implement a capability behaves exactly as today. No provider is required to support any strategy.
- Do not publish to Azure, change role assignments or deploy as part of implementation. Hosted measurements and rollout are separate, user-approved steps.
- Everything introduced is behind default-off flags (analysis section 6). Turning the master flag off restores today's behavior without a restart where the options pattern allows it.
- No strategy is built without a measurement from its own gate.

## 2. Phases and dependencies

| Phase | Deliverable | Prerequisite | Unconditional? |
|---|---|---|---|
| 0 | Request-counting harness, hosted measurements, verification of SDK facts, gate decisions | None | Yes |
| 1 | Head ETag capture and body reuse (S1a, S1b) | Phase 0 gate; decision B1 | No |
| 2 | Publish-time folder head index (S4) | Phase 0 gate; authorization review; decision B2 | No |
| 3 | Publisher batch delete (S7) | Decision B5 | No, low priority |
| 4 | Multi-read primitive, sibling prefetch, hot-set warm-up (S2, S3, S6) | A measured consumer (decision B3) | No, conditional |
| 5 | Rollout per flag | The phase that delivered it | No |

Phases 1, 2 and 3 are independent of each other and can ship in any order. Phase 4 items are individually conditional. S5 (article packs) is intentionally absent.

## 3. Phase 0: evidence and facts

- [ ] **P0.1** Add request counting at the content-source boundary: a decorator that counts source operations by kind (list, ranged head read, full read, conditional read, revision check) per user action, exposed as metrics and as a test-only API. This is the instrument every later phase uses to prove "N requests removed". Build with the existing observability conventions; no new dependency.
- [ ] **P0.2** Record baseline request counts for named scenarios on a fixed local corpus (and later a test container): cold expand of a folder of 2, 12 and 46 articles; page open after navigation with a head-only record; page open after navigation with a resident full record; page open on a cold instance; warm repeat. Commit the table to the analysis section 5 as measured figures, replacing the derived ones.
- [ ] **P0.3** Verify with a small program against a test container, and record the answer: does `DownloadStreamingAsync` with `Range = 0-64 KiB` expose the blob **ETag** and **total length** (via `Details.ContentRange` or equivalent)? Is the ETag the same value a later conditional GET uses? What happens for an empty blob (the existing 416 branch) and for a blob of exactly 64 KiB? If any answer is no, S1b is limited to what the SDK can prove and the analysis is updated.
- [ ] **P0.4** Hosted latency measurements, same protocol as the prerender plan P0.2 (share the data, do not repeat): single GET, 304, 404, 0-64 KiB ranged GET, listing with N children, and N parallel ranged GETs at the host's `MediumConcurrency`. Report p50/p95/p99 from the host's region. This answers whether per-child head reads or the listing dominate cold navigation.
- [ ] **P0.5** Measure the memory cost of retaining up to 64 KiB per head-read article, using the corpus article-size distribution, before and after, in a running host.
- [ ] **P0.6** Capture next-article behavior (which article follows which) from existing telemetry, if it exists, to estimate a sibling-prefetch hit rate. If no usable signal exists, record that S3 and S6 remain unjustified.
- [ ] **P0.7** Gate review. Per strategy: go if the measured request or latency saving on a named scenario is material (proposed bar: at least one source request removed per page open, or a p95 cold-navigation reduction of at least 20 %), memory is within an agreed budget, and no authorization concern is open. Record go/no-go with numbers in the analysis. A strategy with no-go is dropped, not deferred silently.

Acceptance for Phase 0: reproducible request counts, answers to P0.3, hosted latencies recorded, and a written go/no-go per strategy. P0.1 stays in the product.

## 4. Phase 1: head ETag capture and body reuse (S1)

Flags: `Site:Batching:Enabled` plus `Site:Batching:HeadEtagReuse` (S1a) and `Site:Batching:HeadBodyReuse` (S1b). S1a ships and is measured before S1b starts.

- [ ] **P1.1** Characterization tests of today's record transitions in `CachedContentSource`: head-only record then page open; resident full record then head read (`FullNeedsValidation`); missing article; failed origin read; head read of a zero-length blob. These pass before any change and are the safety net for this and the prerender work.
- [ ] **P1.2** Add the optional capability (working name `IHeadSnapshotReader`): returns head text, ETag, a "complete" flag and, when complete, the bytes. Provide an adapter implementation for the Blob source from the same ranged response, and for the File System source from its whole-file read. Forward it through `SpaceMountedContentSource` with key mapping and the same carrier blocking; a type test discovers it. Log active capabilities once at startup.
- [ ] **P1.3** S1a: in `ReadHeadRecordAsync`, when the capability is present and the flag is on, compare the returned ETag with the resident full record and keep the full record fresh on a match; set `FullNeedsValidation` only on mismatch or when no ETag is available.
- [ ] **P1.4** S1b: when the snapshot is complete, store source bytes and ETag in the head record so that promotion to a full record needs no source read. Render lazily on first page access; do not render on the navigation path. Enforce a hard byte cap on retained bodies and size the record through `ISizeableHeuristically` so eviction works.
- [ ] **P1.5** Tests, written once: parity (page output and response ETag identical with and without the flags); an ETag mismatch refreshes; incomplete snapshots (article over 64 KiB, truncated response) fall back to the full read; an unsupported provider is unchanged; the flag-off path makes the same requests as today (asserted with P0.1 counters); concurrent head read and page open of the same key; cache eviction of retained bodies.
- [ ] **P1.6** Re-run P0.2 with the flags on and record the removed requests. Re-run the prerender Phase 0 gate if that workstream is active.

Acceptance: flag-off behavior and request counts are unchanged; flag-on removes at least the requests predicted in the analysis section 5 for the named scenarios; memory within the P0.5 budget; no output difference in the parity test.

## 5. Phase 2: publish-time folder head index (S4)

Flag: `Site:Batching:FolderHeadIndex`. Do not start without the authorization review in P2.1.

- [ ] **P2.1** Authorization and visibility review. The index must carry only data already exposed to a user who can list the folder, and must never decide visibility: `hidden` articles, folders opted out by `metadata.yml`, and per-space authorization are evaluated from live data. Record the review outcome in the analysis; a failure ends this phase.
- [ ] **P2.2** Define the index schema (`smartdocs-folder-index/v1`) under the reserved `_smartdocs` namespace: schema id, folder key, publication generation, and per child article name, title, date, author, hidden flag and source ETag or MD5 when available. Decide stable ordering and size limits (the largest measured folder holds 234 articles).
- [ ] **P2.3** Publisher: generate indexes from the validated staging tree before the revision flips to `ready`, upload them with transactional MD5, and make prune delete indexes of removed folders. Opt-in switch `-FolderIndex`. Parity is generated by the same head-parsing rules the host uses; share the parser or test equivalence on the corpus.
- [ ] **P2.4** Host: optional capability (working name `IFolderHeadIndex`) on the Blob source; the navigation builder asks for an index when the flag is on, uses it for the head fields and falls back per article to `ReadArticleHeadAsync` on a missing, stale or version-mismatched entry. Generation mismatch means ignore the index.
- [ ] **P2.5** Tests: index versus per-article head parity across the corpus; a stale generation is ignored; a missing index falls back; `hidden` and `metadata.yml` opt-outs behave identically with and without the index; provider without the capability unchanged; request counts for the folders of 2, 12, 46 and 234 articles (target: listing plus one read).
- [ ] **P2.6** Hosted measurement of cold expansion for the large folders with and without the index; keep only if the P0.7 bar is met.

Acceptance: identical navigation output with the flag on and off; the request counts of P2.5; publisher dry run lists index uploads and prunes.

## 6. Phase 3: publisher batch delete (S7), low priority

- [ ] **P3.1** Confirm the publisher's authentication model supports Blob Batch subrequests (analysis section 10); if not, record and stop.
- [ ] **P3.2** Replace the sequential prune with batches of at most 256 same-type delete subrequests behind `-BatchDelete`, with per-item result handling (already-deleted, forbidden, directory deletes on hierarchical namespaces) and the existing retry behavior. Keep the sequential path as the default and the fallback.
- [ ] **P3.3** Compare publish duration with and without the switch on a large prune; keep only if the saving is meaningful. Dry run and verification output must be identical.

## 7. Phase 4: conditional items (S2, S3, S6)

Each item starts only with a named, measured consumer.

- [ ] **P4.1** S2 multi-read helper: bounded concurrency, per-key results, cancellation, default fallback for every provider, optional native capability. Delivered together with its first consumer, not before.
- [ ] **P4.2** S3 sibling prefetch: only if P0.6 shows a high hit rate. Byte and concurrency budgets, `Site:Batching:Prefetch:Siblings`, metrics for issued, used and wasted, authorization applied when serving, never run while the host is under load.
- [ ] **P4.3** S6 hot-set warm-up: only with a hotness signal. Runs after the first response, caps bytes and concurrency, shares the S2 helper.

## 8. Phase 5: rollout and acceptance

Per flag, in order: developer machine, test environment, a canary instance, then the fleet. For each: record baseline and after request counts (P0.1) and latency, check logs for fallbacks and capability mismatches, hold at least one publication cycle, and keep the previous flag state ready. Rollouts of Azure resources, settings and publisher use require the user's explicit approval at the time.

## 9. Test and validation approach

- Use the repository's existing test projects and runners, with the local plugin launcher's prepare step switched off for the build. Add cases to existing files where coverage exists; new files only for the new capabilities and the index.
- Request counts are asserted with the P0.1 instrument: every strategy is proven by requests removed, and flag-off is proven by requests unchanged.
- Capabilities are tested against fakes. No test depends on an external Azure account; Blob behavior is verified against a test container only in explicitly approved hosted steps.

## 10. Rollback

| Layer | Rollback |
|---|---|
| Any strategy | Turn off its flag, or the master `Site:Batching:Enabled`; the pre-existing path runs |
| Retained bodies (S1b) | Turn off `HeadBodyReuse`; retained bytes are evicted by normal cache behavior |
| Folder index (S4) | Turn off `FolderHeadIndex`; omit `-FolderIndex` and remove the derived `_smartdocs` objects (regenerable) |
| Batch delete (S7) | Omit `-BatchDelete` |
| Counting (P0.1) | Stays; it has no behavioral effect |

## 11. Interfaces with the prerendering workstream

The plans are independent. The shared surface is the `CachedArticleRecord` shape and the `Content != null` existence rule: S1b adds a "source retained, render pending" state and prerender artifacts add an "artifact-backed" state. Land the P1.1 characterization tests first (shared with prerender Phase 1), then whichever plan lands second rebases on the other. If S1b ships first, re-run the prerender gate. An optional S2 helper may later fetch several artifacts together, but neither plan requires it.

## 12. Definition of done

- Phase 0 request counts, hosted latencies and a go/no-go per strategy are recorded.
- For each strategy that goes: a flag-gated implementation, tests that prove requests removed and unchanged behavior with the flag off, documentation of the flag, and a rollout record with the measured effect.
- Strategies with no-go are recorded as such with their numbers, and no code for them remains.
