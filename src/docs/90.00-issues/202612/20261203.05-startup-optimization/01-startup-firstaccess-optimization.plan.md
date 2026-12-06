---
title: "SmartDocs startup and first access: implementation plan"
author: "Dario Airoldi"
date: "2026-12-05"
categories: [plan, performance]
description: "Phased changes for cold first access, lazy menus, and publication-time aggregates."
goal: "Make the initial workload proportional to what the reader can see, and move exact counts to publication time."
status: in-progress
---

# SmartDocs startup and first access: implementation plan

Status: tested hub and menu-path changes and an opt-in storage listing probe are implemented. Hosted measurements and publication artifacts remain open. See the [analysis](./01-startup-firstaccess-optimization.analysis.md) for the lifecycle and evidence. The shared catalog is a separate, conditional [v2 plan](./01-startup-firstaccess-optimization.v2.plan.md), not a prerequisite for lean startup or Phase 3 counts.

## Phase 0: baseline and attribution

- [ ] Capture correlated timings for build/plugin staging, process start to listen, authentication callback/role resolution, first authenticated page TTFB and usable menu, hydration, hub connect to first `VisibleSpaces`/available counts, first open and reopen, first search and prev/next. Include work after response, not just request elapsed time.
- [ ] Count directory listings (paths, pages and physical origin calls), head/metadata/full-body reads and bytes by caller; track bootstrap payload, browser requests, CPU/allocation and cache residency by entry kind. Separate L1, configured external tiers, and physical origin. Compare trace-level diagnostics separately from the normal logging profile.
- [ ] Verify each deployed app's actual App Service plan SKU, per-worker RAM, worker count and plan sharing. Record per-instance plan memory percentage, app working set, managed heap and GC at idle, under representative load and during warmup/render bursts. Size candidate L1 budgets against measured per-worker headroom, not corpus size or total RAM across replicas. See the [RAM and cache analysis](./01-startup-firstaccess-optimization.analysis.md#is-the-cache-big-enough).
- [ ] Run paired fresh-process tests with warmup on/off, then repeated access in the same process. Test FileSystem and a representative Blob deployment; run home, deep protected link, an anonymous or restricted reader, a wide folder, first expansion and search. Record source, tree width/depth, article count, configuration and median/p95 over repeated cold runs (target 30 per arm). Exercise simultaneous first readers to detect duplicated work. Use a synthetic tree that exceeds the effective cache budget as a pressure case; do not equate that with proof of production eviction.

**Exit evidence:** timings and cache/IO breakdown tied to specific traces. Record which scan generated the post-login logs before treating that screenshot as attribution.

## Phase 1: fastest safe path to first access

- [x] In [NavChangePublisher](../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs), deliver authorized visible spaces and available site/mount counts without waiting for a fingerprint or enumerating the root menu. Leave normal page guards and role resolution in place.
- [x] Track pending and verified metadata baselines in [ActiveRoleSets](../../../../Diginsight.SmartDocs.Web/Navigation/ActiveRoleSets.cs). Coalesce background reconciliation, preserve a newer invalidation across an in-flight scan, and keep targeted refreshes independent of the scan. Log failures without promoting an unverified digest.
- [x] Add [regression coverage](../../../../../eng/metadata-checks/NavigationRegressionChecks.cs) for a blocked fingerprint, first and concurrent hub deliveries, a missing baseline invalidated during verification, visible versus hidden targeted refreshes, and grant/revoke with current policy.
- [x] Fail the connection if initial visibility delivery fails, clear the failed connection from active-role tracking, and verify locally that a subsequent connection still gets visibility without waiting for the fingerprint.
- [x] Give foreground requests a bounded head start before background fingerprint reconciliation. Count hub setup as foreground work, but not the lifetime of an idle SignalR connection. The Release regression holds a foreground request open; the local SignalR smoke verifies initial visibility and a branch request on an open connection.
- [x] Smoke-test the lean Release host with a local FileSystem fixture: HTTP readiness, first-page prerender, real SignalR handshake and `VisibleSpaces`, and expansion of a folder with two articles.
- [ ] Validate grant/revoke, unreadable metadata, reconnect, failed delivery, and absence of refresh loops in a browser/SignalR run.
- [ ] Run the lean experiment with navigation warmup switched off in the local plugin launcher and equivalent controlled host settings for hosted runs. Check search, sidebar and publication updates. Keep the old warmup path available until count behavior and rollout criteria are satisfied.

**Gate:** zero on-path deep fingerprints, full metrics discovery or flattened-index builds to deliver first HTML/initial menu or hub visibility in lean mode. Report any remaining background scan explicitly. An ordinary first-page visit without search or Expand All should not cause a full origin sweep on a source with reliable revision/change tracking once that source has a verified baseline strategy.

## Phase 2: exact visible menus, minimal lookahead

- [x] During server prerender, project folder records from already classified, filtered nodes and reuse projected records for subsequent folder lookups. Verify a folder lookup after its level does not reread that level.
- [x] Reuse the reader-filtered root count record during hydration. A serialized bootstrap regression verifies no navigation HTTP request for the root count, including when coverage is unknown.
- [x] Stop classification of an already listed folder once a meaningful subfolder or second article proves it is a section. Verify single links, hidden-article/index fallback, asset exclusions and that closed descendants' levels and article heads are not fetched by the tested menu level.
- [ ] Measure remaining duplicate work across [bootstrap state](../../../../Diginsight.SmartDocs.Web.Shared/Navigation/NavigationBootstrapState.cs) and the [browser provider](../../../../Diginsight.SmartDocs.Web.Client/HttpNavProvider.cs) in the cold browser run.
- [ ] Define the initial work precisely: one visible level plus the actually expanded active path; no full child payload or front-matter read for closed sibling subtrees except when required to preserve exact classification of a displayed node. Skip unrelated/unauthorized branches before source work where policy allows. The current route must remain reachable and highlighted, including on deep links.
- [x] Implement an opt-in storage-side probe using the [existing classification rules](../../../../Diginsight.SmartDocs.Web/Navigation/DynamicNavBuilder.cs). Stop only after observing the first matching metadata carrier and conclusive section evidence; otherwise keep the full listing. Full-level consumers cannot use the partial listing. The probe does not decide access or routing.
- [x] Verify FileSystem parity with two fresh local Release hosts on a folder with two articles and 1,200 non-article entries. A simulated paged Blob listing stopped after page 1 instead of reading both pages; expansion fetched both pages, and a folder without metadata required both pages.
- [ ] Measure end-to-end FileSystem and hosted Blob latency and origin page counts with `Site:NavigationListingProbeEnabled` on and off. Account for rereading a partial listing when a reader expands that folder. Do not enable the probe by default until representative measurements justify it.
- [ ] Keep [node interactions](../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNavNode.razor.cs) lazy and equivalent: one requested level on first expansion, no reads on close, reuse on reopen unless stale, branch refresh after invalidation. Cover top menu dropdowns, keyboard and collapse behavior, selected route, breadcrumbs, Prev/Next, search and deliberate Expand All.

**Gate:** with a fixed visible menu and active path, adding deep descendants to closed folders must not increase initial origin work beyond the needed immediate classification inputs; no closed subtree recursion. On the same fixture, compare the menu nodes, ordering, actions and visibility against the current application. Proposed rollout target: at least 20% lower p95 cold authenticated usable-menu time on the representative large fixture, no more than 5% p95 regression on warm page or first expansion, and no correctness regression. Treat targets as release criteria to confirm against phase 0 variability, not measured results.

## Phase 3: accurate counts from publication artifacts

- [ ] Validate a versioned generated aggregate in the content publish script and existing [metadata check harness](../../../../../eng/metadata-checks/Program.cs). Prototype a compact per-space manifest with keyed folder records; split if payload or access patterns demand it. Prefer a sidecar over modifying authored YAML. Bind it to the ready publication revision and navigation rules version. Generate and verify before committing the ready marker; serve only a matching generation. The generator can write; the runtime remains read-only for this path.
- [ ] Feed valid direct/deep counts and latest date into one aggregate path for menus, folder records, hub pushes and reader-filtered totals. Preserve `None`/`Partial`/`Complete`, exact zero handling, mount and `rootOwn` semantics. Refresh/prune changed branches and ancestors on create, move, delete and metadata changes, and reconcile whole-site invalidations without mixing generations.
- [ ] Check parity against a full live fold on synthetic and representative content. Cover unauthorized root totals, missing or malformed artifact, publishing/ready races, failed/partial uploads, rollback, read-only FileSystem, out-of-band edits, and artifact schema changes. Confirm publisher no-op/retry does not generate invalidation churn.

**Gate:** verified counts appear without a live tree walk; stale or unverified counts cannot hide sections or appear authoritative. Enable per source first. Once lean access has acceptable coverage, make no-wide-warmup the default where validated and retain a configuration rollback.

## Follow-up: cache policy and optional preload

- [ ] In a separate SmartCache investigation before preload, verify the deployed library's admission, size accounting and eviction semantics. Replay the same mixed navigation/article trace with the shared baseline, a protected small-entry budget plus a capped body budget, and an oversize-body bypass or reuse-based admission policy where supported. Include a large cold scan, repeated reads of large hot articles, and head-to-body promotion. Compare navigation residency/hits and p95, body read/render latency, origin bytes, working set and GC; validate stale-entry handling and branch invalidation across both representations and enabled tiers. Do not change the production policy unless navigation improves without unacceptable body latency or memory pressure.
- [ ] In a later session only, experiment with bounded hot-level preload using measured navigation patterns. Budget entries/bytes, concurrency and origin requests; yield to foreground demand. Keep it opt-in until higher hit rates and lower next-action latency are demonstrated without first-access latency or cache-residency regressions.

## Validation and rollback

Verified locally: the Release metadata/navigation regression harness, the local plugin launcher's tests, and loopback smoke tests passed. One anonymous fixture run measured 1,375 ms to HTTP readiness, 953 ms for the full first-page response, and 99 ms from WebSocket connect to initial visibility (excluding negotiation). These are smoke observations, not a latency comparison or browser measurement. No hosted latency, live Blob, or full browser UX claims are made. Phase 3 remains open; exact persisted counts must be tied to a verified ready publication before changing warmup defaults.

Hosted verification is blocked: Azure Resource Graph rejected the current session because its refresh token expired under the sign-in frequency policy. No deployed plan data was verified and no hosted settings were changed.

Use the existing `dotnet run --project .\eng\metadata-checks\MetadataChecks.csproj -- test` harness for navigation/metadata regressions and the content publish script's own test suite for publisher behavior when those paths change. Supplement with browser/network traces for cold and warm sessions; builds or unit tests alone cannot demonstrate first-access wins. Record results per phase and keep rollback independent: restore the prior hub path, menu classifier, or metrics source without disabling authorization or forcing a catalog/preload rollout.

## 📚 References

- `src/docs/90.00-issues/202612/20261203.05-startup-optimization/01-startup-firstaccess-optimization.plan.internal.md` — the original text with the real space names, local paths and environment identifiers.
