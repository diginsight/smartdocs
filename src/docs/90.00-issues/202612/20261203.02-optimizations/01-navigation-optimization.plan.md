---
title: "Navigation optimization: implementation plan"
author: "Dario Airoldi"
date: "2026-12-03"
categories: [plan, performance, navigation]
description: "Retires obsolete metadata and article-protocol compatibility while keeping one shared metadata snapshot and one article cache, and measures warm navigation latency independently."
goal: "Retire genuinely obsolete metadata and protocol compatibility while preserving one shared metadata snapshot and one server-rendered article cache, and measure and address warm navigation latency independently"
status: in-progress
---

# Navigation optimization: implementation plan

Date: 2026-12-03  
Status: metadata retirement implemented locally; performance and hosted rollout work remain separate.  
Evidence and rationale: [analysis](01-navigation-optimization.analysis.md).

## Implementation update (2026-12-03)

The subsequent request to retire all legacy metadata supersedes the phased
compatibility rollout described below:

- Converted 344 flat navigation files in the multi-space overlay's content roots and 11 local documentation files,
  preserving their effective navigation projections and all seven modern root policies.
- Removed legacy flat/access parsers, compatibility acquisition/merge logic and
  the compatibility option. Explicit schema identity remains supported for future versions.
- Introduced `metadata-v3` snapshots to prevent old lenient cache values from
  bypassing strict parsing. Article rendering/cache behavior is unchanged.
- Added the current-checkout `eng\metadata-checks` validator and strict
  parser/provider/publication regression checks.
- Made publication validate metadata before writes and adoption, and remove
  retired remote carriers instead of treating them as retained required policies.
- Added the [conversion appendix](../../../11.00-appendix/02-legacy-metadata-conversion.md)
  and refreshed the current metadata references.

The checklists below are the original broader optimization plan, not a claim
that benchmarks, article-protocol cleanup or Azure deployment have been performed.

## 1. Objective and boundaries

Retire genuinely obsolete metadata/protocol compatibility while preserving one shared metadata snapshot and one server-rendered article cache. Measure and address warm navigation latency independently.

Do not replace `article-v2`, introduce another metadata cache, change the organization's role-provider plugin, or alter candidate precedence as an incidental cleanup. Do not interpret shorter logs as proof of faster execution.

## 2. Completed investigation

- [x] Trace `metadata-v2-legacy`, canonical acquisition, policy projection and folder hierarchy.
- [x] Separate legacy access-carrier support from unversioned flat metadata parsing.
- [x] Trace `article-v2`, head/full promotion, rendering, cached JSON and authorization.
- [x] Identify obsolete raw-page/probing fallbacks and distinguish live asset delivery.
- [x] Inventory the seven configured local content roots of the multi-space overlay and this checkout's documentation.
- [x] Identify publication, test-harness and reference-documentation migration gaps.
- [x] Write analysis and this phased plan.

## 3. Workstreams and dependencies

| Phase | Deliverable | Prerequisite |
|---|---|---|
| A | Current-source validation target and controlled baseline | None |
| B | Disable legacy access-carrier reads for validated content roots | A: policy/delivery checks |
| C | Strictly versioned folder metadata and updated publishers | A; can proceed independently of B |
| D | Canonical-only runtime metadata implementation | B and C across every supported deployment |
| E | Rendered-only application navigation and obsolete fallback removal | A: article/protocol characterization; independent of metadata migration |
| F | Profile-driven warm-path optimization and final acceptance | A baseline; compare B/E changes independently; final rollout includes D |

Do not wait for migrating hundreds of folder files to disable old access-carrier reads on already validated roots. Conversely, do not claim B eliminates flat parsing.

## 4. Phase A: validation and baseline

- [ ] Establish a test target referencing **this checkout's** application projects. Reuse relevant checks from the sibling product checkout's `eng\metadata-checks` harness rather than inventing a parallel framework. That harness is not currently included here and references a different checkout.
- [ ] Characterize canonical root policy, missing/invalid/unreadable metadata, policy conflicts, folder-local overrides and no nested policy inheritance.
- [ ] Characterize article cold fill, head-only promotion, unchanged ETag reuse, missing candidates, candidate addition/deletion and hidden-candidate no-fallback.
- [ ] Record all effective deployment roots/publishers, including deployments outside the multi-space overlay and actual Blob stores. Use read-only inspection; no production cache flush or configuration change during inventory.
- [ ] Validate the seven local root policies through the current parser and compare effective requirements/role mappings with compatibility on/off, including optional-policy spaces.
- [ ] Establish repeatable latency measurements for the exact route in the supplied trace: at least 20 unmeasured warm-ups and 200 measured sequential warm requests per configuration, with three runs and median/p95 reported. Measure concurrent/coalescing behavior separately.
- [ ] Separate rendered API latency from full-document/SSR, hydration and shell navigation. Capture cache source, article/metadata read counts, render counts, allocations/CPU and wall time.
- [ ] Compare the same build/environment/reader with current DEBUG/TRACE logging versus production-like logging, then debugger attached versus detached where practical. Do not change multiple variables in one comparison.
- [ ] Separate FileSystem and Blob measurements. Count durable publication-manifest verification independently from article/metadata object reads.

Baseline acceptance: preserve reproducible commands, configuration differences, route/reader identity category, data set size, cache state and results. Absolute millisecond targets must be chosen from those measurements; none is proven by the supplied trace alone.

## 5. Phase B: stop legacy access-carrier probing

Primary change points: the multi-space deployment overlay, [metadata provider](../../../../Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs), the content publish script.

- [ ] Confirm every selected root has a valid versioned `metadata.yml` with the intended access section, not merely a matching text marker.
- [ ] Where legacy carriers actually exist in another deployment, migrate requirements, permissions and role mappings with semantic comparison; reject conflicting dual policies rather than picking a winner.
- [ ] Preserve site default/space floors and `AccessFileRequired`; compare anonymous, signed-in/no-role and mapped-role outcomes.
- [ ] Set `Site:LegacyMetadataCompatibility=false` in the narrow multi-space deployment overlay first. Do not flip the shared default for uninspected environments.
- [ ] Restart all affected hosts so the selected mode and request state are unambiguous. Confirm `metadata-v2` keys are used; leave old-mode entries to expire or evict them through existing mechanisms, never reuse them as canonical-only snapshots.
- [ ] Verify a cold canonical root read performs no `access.metadata.yml` probe and no listing solely to detect that absent legacy file.
- [ ] Verify warm root metadata access performs zero physical metadata reads/parses in both modes.
- [ ] Verify policy changes still invalidate page, menu and live-refresh projections.

Exit gate: all selected spaces have identical effective access and navigation before/after, with no legacy access reads. The analysis inventory makes this a plausible near-term change for the multi-space overlay, not an already completed validation.

Rollback: restore the previous environment setting and restart hosts. Do not delete the original policy/content artifacts until canonical behavior has been accepted.

## 6. Phase C: migrate flat folder metadata and publishers

Primary change points: content repositories, [parser](../../../../Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs), [flat projection](../../../../Diginsight.SmartDocs.Web.Shared/Navigation/FolderMeta.cs), the content publish script.

- [ ] Classify the 344 active-root flat files and 11 local documentation files into live navigation metadata, intentional examples and historical assets. Review nested samples rather than bulk-rewriting them.
- [ ] Inventory custom scalar keys, fences, duplicate keys/aliases, comment-like literal text, null-like strings and invalid typed values before conversion.
- [ ] Convert live files to `schema: smartdocs-metadata/v1` with properly quoted scalar values and supported navigation keys. Preserve the old projected values/order; require an explicit content decision for custom/invalid values that the strict contract cannot represent.
- [ ] Compare pre/post navigation projections: labels, aliases, icon, order, hidden flags, topbar behavior, counts/date seeds and browser-visible values. Confirm there is no newly introduced parent inheritance.
- [ ] Preserve root-only repository/access sections. A directory navigation migration must not introduce or change authorization.
- [ ] Classify the plugin-delivery space's historical repository carrier as documentary material; preserve its raw-delivery denial regardless of any decision to retain the sample.
- [ ] Update authoring templates, generation paths and publishing guidance so new unversioned live metadata is not reintroduced.
- [ ] Add current-parser validation to publication/staging. Replace regex-only policy-presence acceptance with structured validation and reject unsupported legacy carriers once that publishing route is migrated.
- [ ] Publish canonical content using the existing coordinated publication/invalidation protocol; verify all replicas and visible-metadata fingerprints reflect the change.

Exit gate: zero unsupported live metadata inputs across supported deployment roots and publisher outputs, or an explicitly bounded migration window. Historical fixtures must have a deliberate policy before a whole-tree strict validator is enabled.

Rollback: keep a reviewed pre-migration content revision and the matching host version. Old hosts may require original flat navigation and legacy carriers; do not assume any host can consume every migrated format.

## 7. Phase D: remove runtime metadata compatibility

Only after B/C deployment coverage, not just local success with the multi-space overlay:

- [ ] Remove legacy root acquisition/merge/conflict branches and the obsolete switch/mode namespace from the provider.
- [ ] Remove unversioned normalization and the old `FolderMeta.Parse` parser after confirming no callers remain. Keep `FolderMeta`/typed projection and article frontmatter parsing.
- [ ] Make strict versioned metadata the sole supported live format; define explicit handling for missing versus empty schema-less documents and validate publisher output accordingly.
- [ ] Preserve typed access-policy parsing needed by canonical `access` sections. Do not delete `AccessFile` domain types merely because their names reference the old carrier.
- [ ] Preserve private-carrier recognition, raw/head/alias/branding denial, reserved-key filtering, invalidation scope and error reporting.
- [ ] Keep the existing shared metadata snapshot; do not cache effective reader permission globally.
- [ ] Reassess the metadata cache namespace only if accepted payload/validation semantics change. If a stricter host could accept a pre-retirement cached flat snapshot, use a new namespace or deliberate coordinated eviction rather than letting it bypass strict validation.
- [ ] Correct the [metadata contract](../../../06.00-reference/08-unified-metadata-contract.md): supported format, migration/rollback, available validation commands and current invalidation-led 31-day read tolerances.

Exit gate: strict current-source parser/provider tests pass, unsupported inputs fail explicitly, migrated content remains equivalent, and no cold compatibility work remains.

## 8. Phase E: one supported article delivery path

Primary change points: [PageLoader](../../../../Diginsight.SmartDocs.Web.Shared/Services/PageLoader.cs), [HTTP source](../../../../Diginsight.SmartDocs.Web.Client/HttpContentSource.cs), [shared protocol](../../../../Diginsight.SmartDocs.Web.Shared/IContentSource.cs), [endpoints](../../../../Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs).

- [ ] Confirm supported application/library/test consumers of `PageLoader`, `IContentPathResolver`, `ContentResolution` and `X-Content-Key`; explicitly retire old-server protocol support instead of silently breaking a promised consumer.
- [ ] Require rendered resolution in application `PageLoader`; remove optional raw renderer/probing branches where no supported consumer remains.
- [ ] Remove obsolete `HttpContentSource.ResolveAsync` and raw-page header protocol. Preserve the existing `/_page` JSON/status contract.
- [ ] Keep one candidate-selection helper shared by the server; extract it only if removing loader fallback makes its current location misleading.
- [ ] Preserve candidate order and explicit `.md` behavior. Characterize `.qmd` asymmetry and record any extension-support change separately.
- [ ] Keep `article-v2` source/head/page/JSON co-location, conditional validation, miss coalescing, origin/generation protection and invalidation.
- [ ] If simplifying endpoint serialization fallback, introduce a precise server delivery result guaranteeing response bytes/ETag; do not cast or silently substitute an invalid result.
- [ ] Audit raw Markdown consumers separately. Keep `/_content` image/asset delivery and its authorization/HTTP-cache semantics.
- [ ] Remove the unreferenced `BackgroundRevalidationCache` only after a solution-wide consumer check and build; it is not part of the current article cache.
- [ ] Update stale comments describing client-side Markdown rendering/raw `/_page` responses. Keep client Mermaid processing and prerender/bootstrap reuse.

Exit gate: no browser Markdown rendering or candidate-probe round trips during supported navigation; SSR and interactive navigation show equivalent HTML/title/TOC; existing denial/status/asset behavior remains intact.

## 9. Phase F: optimize measured warm cost

- [ ] Compare B and E independently with A's baseline; report cold I/O savings separately from warm latency.
- [ ] Attribute remaining time to SmartCache checks, observability, serialization, reader evaluation, bootstrap processing or external revision validation using spans/counters and CPU evidence.
- [ ] Only change the measured dominant work. Do not bypass cache freshness/invalidation with a direct-memory shortcut.
- [ ] Do not add request-local policy memoization without evidence: `ReaderAccess` already has it. If full-page guard and component resolution repeat work, measure it and preserve selected-file authorization semantics before deduplicating.
- [ ] If Blob revision checks dominate, preserve fail-closed publication recovery; any reduced polling guarantee requires an explicit design decision and replica-loss tests.
- [ ] Repeat the baseline matrix after cleanup and document the achieved improvement. For unchanged warm paths, require p95 not to regress by more than 10% across repeated controlled runs; investigate noise before accepting or rejecting. An optimization must improve its targeted metric beyond run-to-run variance.

## 10. Required validation matrix

| Case | Required outcome |
|---|---|
| Warm canonical metadata, FileSystem | Zero physical metadata reads and zero parser calls after warm-up. |
| Cold canonical root, compatibility off | No legacy access probe; no legacy-absence listing when canonical metadata exists. |
| Legacy-only optional/required root | Before retirement: characterized compatibility behavior. After retirement: explicit unsupported-policy handling; never accidental public access. |
| Invalid/unreadable/conflicting policy | Fail closed; no page/metadata leakage or success-shaped fallback. |
| Folder overrides and article frontmatter | No parent-field/ACL inheritance introduced; existing labels/visibility retained. |
| Warm full article hit | Zero source reads, renderer calls and page-JSON serializations; Blob manifest checks counted separately. |
| Head-only record then page | One valid full promotion; no head-only value mistaken for a rendered page. |
| Unchanged source validation | Existing rendered bytes/ETag reused; Blob body not redownloaded on not-modified. |
| Change during fill; remote/Redis stale value | Pre-change work cannot repopulate the current visible revision. |
| Preferred candidate added/deleted | New precedence observed after invalidation; cached miss does not pin old route choice. |
| Denied selected file with alternative candidates | No fallback to a different candidate; no protected payload or 304. |
| API outcomes | Found JSON, visible no-page folder 204, unavailable policy 503, appropriate 401/403/404 unchanged. |
| Full-page/interactive entry | Branded status pages and hydration preserved; no duplicate browser render/raw probes. |
| Carrier aliases/raw/head/branding | Canonical and legacy carrier names remain private even after parser retirement. |
| Invalidation/replicas | Policy/body/navigation updates reach local and remote projections; missed Blob companion recovery remains correct. |

Run the smallest new/current-source metadata and article tests first, then affected web/client builds. Finally build both existing solutions and run provider integration tests if shared delivery/authorization contracts changed. Exercise both FileSystem and representative Blob behavior; do not run destructive production tests.

## 11. Completion criteria

- [ ] Accepted live metadata format is documented and publisher-enforced.
- [ ] Selected deployments no longer execute legacy carrier or flat-parser branches.
- [ ] One supported rendered-page application path remains; current consolidated article cache is retained.
- [ ] Policy, invalidation, candidate, HTTP-status and raw-carrier privacy tests pass against this checkout.
- [ ] Both solutions build; affected regression suites pass.
- [ ] Controlled measurements substantiate any claimed speedup and meet the agreed regression gate.
- [ ] Migration/rollback instructions and operational diagnostics match actual behavior.

Unchecked items are intentionally future implementation work, not claims that changes were made by the investigation.

## 📚 References

- `src/docs/90.00-issues/202612/20261203.02-optimizations/01-navigation-optimization.plan.internal.md` — the original text with the real space names, local paths and environment identifiers.
