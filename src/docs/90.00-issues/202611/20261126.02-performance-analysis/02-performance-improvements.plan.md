---
title: "Reduce the cost of navigation cache hits and background work"
author: "GitHub Copilot"
date: "2026-11-29"
categories: [performance, navigation, caching]
description: "A staged plan to remove redundant navigation work, test cache freshness boundaries, and select retention and capacity under production logging."
status: in-progress
goal: "Improve article and folder navigation at Warning-level logging by reducing competing work and true-hit overhead, then select measured cache ages, expirations, and quotas without weakening freshness or access."
scope:
  covers: ["Hub initialization and publication", "Startup and speculative warming", "Metrics and folder projections", "Article and metadata freshness", "Cache capacity and Release measurement"]
  excludes: ["New access policy syntax", "Changing sign-in lifetime", "Fleet-wide infrastructure changes"]
publish: false
---

# Reduce the cost of navigation cache hits and background work

## 🎯 Goal

Make a reader's warm article visit independent of unrelated tree walks. Make a folder visit pay for the requested level, not repeated parent lookups or a backlog of speculative reads. Keep article bytes, metadata, counts, and permissions correct on a single host and across cooperating hosts.

**Execution started November 29, 2026.** The [investigation][analysis] found that all 38 records on a three-hit request were Debug. **Warning is the baseline**, not a proposed optimization. This plan extends the [November 26 plan][previous] to cover startup, hub, and queue contention; reuse its wire, authorization, and release gates rather than reimplementing its completed article-cache changes.

**The six code stages have passed their local correctness checks; the release gates are still open.** The [validation sequence][run] records the 1,500 selections, before/after counts, old-validator denial, executable checks and screenshots. Median batch p95 improved beyond control variation with an overlapping connection, not conclusively for a quiet article. No deployment, access-window increase or quota increase was made.

**November 30 update.** At the owner's direction, the [follow-up analysis][follow-up] replaced timed read tolerances with change-driven invalidation. Global `MaxAge` and the `Content`, `Structure`, `NavLevel`, `Missing`, and `Access` tolerances are now `31.00:00:00`; sliding expiration, absolute expiration, `SizeLimit`, and prefetch are unchanged. The configuration guidance below that keeps the shorter tolerances is marked as superseded rather than deleted.
## 📚 Table of contents

- [🎯 Goal](#goal)
- [📏 Baseline and decision rule](#baseline-and-decision-rule-todo)
- [🛠️ Code changes in delivery order](#code-changes-in-delivery-order-done)
- [⚙️ Configuration trials](#configuration-trials-todo)
- [🧪 Acceptance and rollback](#acceptance-and-rollback-todo)
- [🔎 Discovery](#discovery-todo)
- [❓ Open decisions](#open-decisions)
- [🅿️ Park lot](#park-lot)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 📏 Baseline and decision rule (🟡 todo)

1. **Build and establish a local control.** The unchanged Release control and candidate used the same filesystem corpus, browser cache policy and Production profile. The [environment record][run] distinguishes application Warning thresholds from process-lifetime Information. Tests exercised two visibility sets; the browser used one anonymous reader before and after a policy change. The [CPU harness][cpu] supplied the idle-adjustment method, not its mixed workload as an article p95. (✅ done)
2. **Replay the local control and candidate.** Three batches of 100 hydrated selections each for Warning control/candidate with and without measured hub overlap, plus three Debug control batches. Startup-only, idle, wide folder, unseen branch, expiry, restart and publication were measured separately. See [measurements and limitations][run]. These are revision comparisons, not six independently deployed stages. (✅ done)
3. **Record the local work counts and resource samples.** Browser latency and TTFB, wire status/bytes, provider reads, fingerprint listings, bounded queue behavior, idle-adjusted request CPU, working set and GC samples are recorded in [the run][run]. No per-hit production logs were added. Use `CPU/request = (load CPU − idle CPU rate × load duration) / successful requests` only for settled, equivalent windows. (✅ done)
4. **Complete promotion-grade attribution.** On an isolated representative replica, repeat with two live reader visibility sets and record its actual memory limit and listener/sampling settings. Collect queue depth/oldest age and foreground gate wait separately; correlate builds/folds, admissions/refills and eviction reasons with demand, hub, startup and publish. Local allocation samples were too uneven to infer per-request allocations; do not treat a synthetic queue bound as a production queue measurement. Repeat quiet and first-unseen p95 batches before claiming a latency win in either case. (🟡 todo)

**Decision rule:** Compare median batch p95s; use the range of the three baseline batch p95s (maximum minus minimum) as the noise band. Keep a performance variant only if its targeted work count falls as specified and its target latency or CPU improves beyond matched baseline variation, with no warm or first-unseen p95 regression beyond its own band. If results overlap, repeat or retain the simpler baseline. A correctness failure vetoes any timing win.

## 🛠️ Code changes in delivery order (✅ done)

1. **Decouple connecting from descendant scans.** [The digest provider][digest] shares in-flight work past 30 s and starts reuse at successful completion. [The publisher][publisher] retains a verified comparison point, checks current authorization separately and uses a capacity-one reconciliation signal. No descendant walk holds the delivery lock. A blocked-listing test verifies a known connect finishes before the scan is released; late waiters, cancellation, invalidation, revocation during cold connect, hidden-only changes and failed-send retry pass. Reconciliation is demand-triggered, not an idle timer. (✅ done)
2. **Make counts publication read-only.** [Publication][metrics-push] no longer invalidates projections. Tests show an empty audience builds no outbound records and sending counts leaves a settled cell unchanged. Root-own state advances on drains without listeners. Named addition and global deletion updated both the active folder and site total in the [visible browser][run]; the intermediate stale hovered-folder count was corrected in the client. (✅ done)
3. **Use one complete discovery at startup.** [Startup][startup] no longer schedules a post-prune full sweep. A branch drain can fold from discovery inputs of the same version; references live only for that discovery. Snapshot/no-snapshot hosts both converged to 160/complete, including root-own. Keep foreground precedence; no transport exemption was justified by a separate gate-wait measurement. (✅ done)
4. **Bound speculative warming separately from invalidation.** The [queue][queue] warms one level per job and never schedules descendants, so an ancestor job cannot cover a child's level. Keys remain pending through completion; stale, superseded and fresh-resident jobs skip the origin. [Children][children] returns `304` before suggesting hints. Both the [local endpoint][local] and [remote worker][remote] suggest only the changed parent; a pathless change still triggers discovery and pruning. With 32 pending slots full, demand succeeded; duplicating an active job caused no extra read. The [bounded-hints trial][run] did not justify enabling reader hints. (✅ done)
5. **Project visible siblings from the fetched level.** [Children][children] uses known visible nodes through the reader and [the same composer][folder], with a metadata fallback for mounts. All ten projections matched their standalone record bytes, and three candidate processes returned an identical ETag. Candidate/control JSON matched; previously unordered metadata keys can cause one transitional `200` on upgrade. The sampled Warning trace didn't identify generation checks or envelope conversion as a leading cost: no new index or object cache. (✅ done)
6. **Test and correct freshness boundaries before splitting caches.** The [fake-clock and race tests][article-tests] verify fallback/missing-head expiry, menu-before-page revalidation without rerendering unchanged full content, an identical head with changed full bytes, invalidation during concurrent fills, and a derived level built from a nearly expired listing. Derived levels now honor their inputs' earliest observation deadline. Keep head and body together; no evidence here justifies a distributed payload split. (✅ done)

## ⚙️ Configuration trials (🟡 todo)

Start from the [bound base profile][settings]. These are **per-deployment trials after the code stages**, not blanket increases or new keys to paste into the current configuration.

| Knob | Baseline to retain | Trial, acceptance condition, and default if inconclusive |
|---|---|---|
| `SmartDocs:Access` and `Missing` | `00:00:30` each | **Superseded November 30:** both are `31.00:00:00`; policy and path changes evict entries ([follow-up][follow-up]). Original guidance: Never lengthen. Only for measurable expiry stalls, stagger early refresh at 20–25 s of a recently demanded root; compare origin calls per active/idle root and expiry p95. No refresh of idle roots and no stale grant on failure. Otherwise use demand refresh. |
| `Content`, `Structure`, `NavLevel` under `SmartDocs` | `00:05:00` each | **Superseded November 30:** all are `31.00:00:00`; publish and the local watcher evict changed paths ([follow-up][follow-up]). Original guidance: Keep these reader freshness ceilings. Run the boundary tests before enabling independently tuned ages; fix inputs/derived age rather than stretching publication lag to save a scan. |
| Global `MaxAge`, `SmartDocs:NavIndex` | `7.00:00:00`, unset respectively | `MaxAge` is `31.00:00:00` since November 30 ([follow-up][follow-up]). Keep invalidation-led search. Measure first search after a branch/global publish when removing full-index prewarm. If it regresses beyond the band, restore a coalesced **index-only** warm, not a full level walk. |
| `SlidingExpiration`, `AbsoluteExpiration` | `7.00:00:00`, `31.00:00:00` | Only if cold residents displace active entries: trial sliding `1.00:00:00` alone; restore baseline, then trial absolute `7.00:00:00` alone. Replay a representative reuse-age distribution across days; a five-minute load test cannot select a seven-day expiry. |
| `SizeLimit` per replica | `64000000` estimated units | Record occupied units, hot admissions/refills, `Capacity` vs `Replaced`, peak process memory, and the deployment memory budget. If active entries churn **and** headroom permits, test `96000000` with expirations unchanged. If memory is tight, test `48000000` instead. Reject if peak memory exceeds the deployment budget or hot p95 worsens. Without evidence of pressure, keep 64 million. |
| Speculative quotas (new behavior) | Control: no reader-triggered prefetch | Trial 1 active folder warm per host, 32 pending hints, depth 1 beyond the requested level, age ≤30 s. Include burst, idle, deep tree, and full queue. Prefer no hints unless first-unseen-folder p95 improves beyond noise with no warm regression. Don't change the global `MediumConcurrency` to enforce this quota. |

- **Local decision.** Retain 30 s access/misses, 5 min content/structure/levels, 7-day global MaxAge/sliding, 31-day absolute, and 64 million estimated units. The [base configuration][hints-setting] declares `Site:NavigationPrefetch=false`; setting it to `true` enables reader hints (one active folder per host, 32 pending, depth one, 30 s). Reset to `false` to roll back the trial. Corrected the HotPath/size-floor comments without changing logging. [Recorded trial][run]. (✅ done — the November 30 [follow-up][follow-up] superseded the 30 s and 5 min tolerances and the 7-day `MaxAge` with 31 days; the sliding expiration, absolute expiration, size limit and prefetch decisions still stand)
- **First search after publish.** Compared immediate and 20-second-delayed first reads after named and global changes, with three rounds per profile. All returned the expected 160 articles; neither workload established a first-search regression beyond control variation. Leave search demand-built, not prewarmed. [Search timings](_validation/20261129.02-validation-sequence.md#first-search-after-publication). (✅ done)
- **Generated reference.** Update the [configuration reference][config-doc] with the option above when its owning configuration dossier is available. The dossier named in the page's verification stamp is absent from this checkout; the existing page was not re-stamped without its evidence. (🟡 todo)
- **Deployment decision.** Obtain a representative multi-day reuse distribution, per-replica budget and capacity-eviction data before trialing different limits. Do not change retention on the strength of the local replay. (🟡 todo)

## 🧪 Acceptance and rollback (🟡 todo)

- **Local protocol and UX.** The [browser sequence][run] distinguishes initial shell/representation load from conditional navigation. All 1,500 selections reached the matching URL/H1 with automatic `If-None-Match` and wire `304`; raw revalidation returned zero body bytes. The local fixture verifies full-record/validator reuse without new origin reads; it does not count allocations or hashes on each browser click. The active branch and site counts changed 4/160 → 5/161 → 4/160 without a reload. (✅ done)
- **Local freshness and access.** The original Release checks passed: 219 authorization/provider assertions, 419 total. Two reader visibility sets, missing/unreadable policy, named/global changes, failed send, missed notification, foreign notifications and in-flight invalidation ran in fixtures. Revocation in a live browser returned `403` with no body or ETag for the old tag; restoring access allowed `304` again. The later [Blob-emulator validation][validation-04] also passed with 31-day tolerances and a signed-in fixture cookie on a host that missed the notification. (✅ done)
- **Cooperating hosts.** With approved test credentials and the actual broker/storage topology, repeat named/global invalidation, two-reader isolation, missed notifications and mixed-version rollback on two connected replicas. Independent local processes verified stable bytes, not real inter-host delivery. (🟡 todo)
- **Rollout:** Land code stages independently with their focused tests. Canary one stage or setting at a time; retain the preceding build and configuration. On a correctness failure revert immediately; on a latency/CPU/memory regression revert the candidate and replay the baseline. For a changed serialized cache shape, version its key and test mixed-version rollout/rollback before promotion. Mark done only with the work-count, latency, memory, and correctness gates recorded. (🟡 todo)

## 🔎 Discovery (🟡 todo)

- **Distributed payload and fixtures.** With an authorized two-host fixture and optional Redis enabled, evict L1 on the test replica only and measure backend bytes for head, `304`, and `200`. If full payload transfers materially dominate `304` or menu cost, trial a compact revision/tag pointing to immutable payload bytes; test independent body eviction, mixed versions, and remote invalidation. If Redis isn't deployed, skip the split. If representative Blob or cooperating-host fixtures are unavailable, record the gap and block rollout to that topology, not local measurements. (🟡 todo)
- **Legacy reads.** Verify every mounted root before disabling `Site:LegacyMetadataCompatibility` in any deployment. If all use canonical, equivalent policies, compare policy-expiry I/O and two-reader outcomes with compatibility off. If any root depends on legacy, conflicts, or can't be checked, keep compatibility on; don't claim those reads as savings. (🟡 todo)

## ❓ Open decisions

None block execution. Missing deployment budgets, access to a second host, and trial outcomes have explicit negative branches. They don't justify changing defaults in advance.

On November 30, the owner decided to rely on change-driven invalidation instead of timed read tolerances; the [follow-up][follow-up] records the change and its validation.

**Durable-recovery follow-up:** the [two-host Blob validation][validation-04] now covers a signed-in fixture reader, an article edit, policy revocation before `304`, skipped notifications/revisions, and a delayed fill. These local correctness subcases are complete; the actual broker/storage topology, identity-provider, mixed-version, Redis, and release-performance gates above remain open. (✅ done)

## 🅿️ Park lot

- **A positive browser `max-age` or shared authorized page response** → closed: it would let the browser bypass the next authorization check.
- **Permanent per-reader response caches or fixed memory partitions per cache kind** → defer: first measure the cost after projection reuse and collect admission/eviction data by kind.

## 💡 Conclusion

The local candidate reduces contention without a larger cache. The [validation sequence][run] supports the hub-overlap result, not a general quiet-host speedup. Since November 30, read tolerances match the 31-day retention and rely on change-driven invalidation; the [follow-up validation][validation-03] measured zero origin reads on warm filesystem switches. Blob requests verify a durable publication marker and recover missed notifications without Service Bus; [validation 04][validation-04] measured one marker check and zero unchanged article/policy reads. Retention and capacity defaults are unchanged. Promote only after the open deployment and performance gates pass.

## 📚 References

- **[Performance investigation][analysis] and [browser measurements][browser]** 📘 [Repository]. Distinguish observed work counts from proposed acceptance thresholds.
- **[Original navigation optimization plan][previous]** 📘 [Repository]. Retains the release requirements for conditional GET, candidate precedence, invalidation, and access.
- **[Provider checks][tests] and [CPU measurement harness][cpu]** 📘 [Repository]. Supply local fixtures and an idle-corrected CPU method; neither alone measures browser selection-to-heading.
- **[Standard navigation performance follow-up][follow-up] and [its validation][validation-03]** 📘 [Repository]. Records the November 30 switch to change-driven invalidation and 31-day read tolerances.

[analysis]: 02-performance-improvements.analysis.md
[run]: _validation/20261129.02-validation-sequence.md
[browser]: 01-standard-navigation-performance.analysis.md
[previous]: 01-standard-navigation-optimization.plan.md
[follow-up]: 03-standard-navigation-performance.analysis.md
[validation-03]: _validation/20261130.03-validation-sequence.md
[validation-04]: _validation/20261130.04-validation-sequence.md
[config-doc]: ../../../06.00-reference/01-configuration-settings.md
[cpu]: ../../../../../scripts/Smartdocs.Local.CpuCost.ps1#L75
[tests]: ../../../../../eng/metadata-checks/ProviderChecks.cs#L736
[article-tests]: ../../../../../eng/metadata-checks/ProviderChecks.cs#L1016
[settings]: ../../../../Diginsight.SmartDocs.Web/appsettings.json#L123
[hints-setting]: ../../../../Diginsight.SmartDocs.Web/appsettings.json#L18
[digest]: ../../../../Diginsight.SmartDocs.Web/Navigation/VisibleMetadataFingerprint.cs#L32
[publisher]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L321
[metrics-push]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L224
[metrics]: ../../../../Diginsight.SmartDocs.Web/Navigation/FolderMetricsIndex.cs#L182
[startup]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs#L96
[queue]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs#L28
[gate]: ../../../../Diginsight.SmartDocs.Web/Navigation/ForegroundRequestGate.cs#L33
[children]: ../../../../Diginsight.SmartDocs.Web/Endpoints/NavEndpoints.cs#L60
[local]: ../../../../Diginsight.SmartDocs.Web/Endpoints/NavEndpoints.cs#L145
[remote]: ../../../../Diginsight.SmartDocs.Web/Navigation/RemoteNavigationInvalidationService.cs#L14
[reader]: ../../../../Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs#L120
[folder]: ../../../../Diginsight.SmartDocs.Web/Navigation/FolderRecordProvider.cs#L29
[route]: ../../../../Diginsight.SmartDocs.Web/Rendering/RenderedPageProvider.cs#L19
[head]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L126

<!--
article_metadata:
  filename: "02-performance-improvements.plan.md"
  type: "implementation-plan"
  created: "2026-11-29"
  last_updated: "2026-11-30"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
