---
title: "SmartDocs startup optimization v2: shared navigation catalog"
author: "Dario Airoldi"
date: "2026-12-05"
categories: [plan, performance]
description: "Catalog format, publication lifecycle, and incremental update options."
goal: "Decide and, if measurements justify it, build an opt-in publisher-generated navigation catalog for one managed Blob space."
status: draft
---

# SmartDocs startup optimization v2: shared navigation catalog

**Recommendation:** keep [lean startup and published counts](./01-startup-firstaccess-optimization.plan.md) independent. If measurements still show expensive cold browsing or fingerprint scans, build an opt-in catalog for one managed Blob space: **a small ready-revision JSON manifest, a separately loadable root level, and bounded branch shards**. Generate it at publication time. Start with a deterministic full build; optimize uploads before optimizing generation. Search and speculative preload stay off the first-access path.

This is a proposal, not an implemented format. See the [startup analysis](./01-startup-firstaccess-optimization.analysis.md#proposed-format-generated-json-one-manifest-per-space) for the current costs and draft layout. For online article updates (`POST`/`PATCH`), high update rates, append-only journals and folder-level summaries, see the [catalog update and concurrency analysis](./01-startup-firstaccess-optimization.v2.analysis.md); this plan stays publisher-owned until that analysis' decision gates are resolved.

## 1. Choose the layout from measurements

| Option | Advantages | Cost and decision |
|---|---|---|
| Keep Phase 3 counts plus live lazy menus | No catalog reader or new publication dependency; already avoids an exact-count crawl on verified sources. | **Baseline and valid end state.** Keep it if the remaining menu, fingerprint and search costs do not justify more machinery. |
| One JSON document per space | Simplest generator and reader, one GET, no shard lifecycle. | Useful comparison and viable for a small space that fits a measured cold-read and cache budget. Poor default for a large space: downloading the root also downloads closed branches. Do not hide this cost behind compression. |
| Small manifest + root + branch shards | Initial requests read only needed data; unchanged objects can retain their identity across publications. | **Preferred large-space candidate.** More GETs for deep links and some overfetch inside each branch. Start with a root shard and coarse, capped groups; split only where payload or access traces justify it. |
| One object per menu level | Smallest fetch for a single expansion; lowest rewrite scope. | Deep routes, search and Expand All can incur many GETs. Consider selectively for wide/hot branches, not as a universal default. |
| SQLite, a range-readable pack, or an external index | May help if later requirements involve richer queries or exceptionally large catalogs. | Not for the pilot: introduces file download/range management or another service while current access is primarily by folder. Revisit only with workload evidence. |

For the pilot, compare the live/Phase 3 path, monolithic JSON and sharded JSON on the same narrow, deep and wide fixtures. Separate compressed transfer bytes from decoded bytes/memory. Track GETs and bytes for home, deep link, first expansion, search and revision change. Choose measurable limits for manifest/decoded shard size, per-request fetch fan-out and resident cache budget before rollout. Accept branch grouping only if it gives a better latency/GET/memory trade-off than the alternatives, not because it has more shards.

## 2. Define the smallest useful contract

- [ ] Use deterministic, versioned UTF-8 JSON under `_smartdocs/catalog/`. The manifest identifies the space, exact **ready publication revision**, schema, rules/config identity, root aggregates, metadata digest and root object reference. Include a validated lookup/child reference strategy for deep links; direct entry must not require loading every sibling branch. Reuse Phase 3 aggregate semantics, including unknown/partial coverage. The site total is composed at runtime for the reader.
- [ ] A shard contains ordered immediate menu rows keyed by space-relative folder, with classification, source identity, route or child reference, and only fields consumed by navigation (including counts/date where applicable). Keep raw article bodies, raw authorization data and reader-specific decisions out. Bound sizes and validate hashes, normalized paths, space identity and compatible rule settings. Do not make storage keys public routes. [ContentKeyGuard](../../../../Diginsight.SmartDocs.Web/ContentSources/ContentKeyGuard.cs) already reserves the control namespace; retain route/listing exclusions in tests.
- [ ] Keep catalog object identity separate from revision identity: hash canonical serialized bytes for immutable shards so unchanged objects can be reused; never put timestamps or the revision into hashes for otherwise identical shards. Treat a compressed transfer encoding separately from the bytes used for object identity. Keep the metadata comparison digest semantically separate from a shard checksum: it must detect the same relevant canonical metadata changes as the live path, even outside rendered rows. Do not use it as a policy decision.
- [ ] Defer an optional ordered search projection until cold search measurements justify it. If added, store it separately under the same revision and load it only on demand. Preserve search scope/results, collapsed routes and reader filtering; keep Prev/Next and branch expansion behavior unchanged.

## 3. Generate and activate safely

- [ ] Build one deterministic .NET generator from shared navigation/metadata rules, not a second PowerShell implementation of classification. Run against verified staged source inventory; sort deterministically, resolve structure and heads once, then fold aggregates and digests bottom-up. Where the final served inventory is different (retained remote files, adoption or out-of-band edits), use verified inputs that include the retained content or publish without the optional catalog. Never certify a partial inventory as complete.
- [ ] Stage generation outside the publication lease when inputs can be proven stable. Inside the existing publisher lifecycle (the content publish script), revalidate the input identity against the final aligned source. Write immutable objects creation-only (verify/reuse an existing hash), then the revision manifest, then conditionally commit `_smartdocs/revision.json` as `ready`. Use the deterministic revision-specific manifest location for the pilot; no independent `latest` pointer, and no required marker format change. A catalog failure can leave a valid ready publication using the live path if source alignment succeeds; it cannot bypass a publishing/unverified source. Avoid flipping the marker for a verified no-op.
- [ ] Bind each read to the exact ready revision from the [publication coordinator](../../../../Diginsight.SmartDocs.Web/Caching/BlobRevisionCoordinator.cs), not `CurrentVersion(path)`, which is a derived path-cache token and can retain earlier branch versions. Add the ready-revision accessor as needed. Reuse the existing publication check, validate compatible source/rules identity, and reject late results for a superseded revision where detected. Readers must not mix manifests/shards or use a prior revision to mask an unavailable source. For a valid ready source with a missing or incompatible catalog, log once per failure/revision as practical and use the normal live path. Continue applying current policy and per-reader filtering.
- [ ] Start with no automated object deletion in the pilot. Before broad rollout, define a retention and cleanup policy for orphaned objects and inactive manifests, coordinated with publishers and bounded reader lifetimes. Retain all objects reachable from protected manifests. Roll back catalog usage by disabling the reader feature, not by pointing at old catalog files while source files remain newer.

## 4. Update policy: benchmark before adding incremental generation

| Trigger | First implementation | Optional later optimization |
|---|---|---|
| Article add, edit or delete | Deterministic full local rebuild; upload only new object hashes. | Compare verified inventories; rebuild the containing folder, any dependent lookahead/parent classification, then propagate aggregates and references to ancestors. |
| Canonical metadata change, move or rename | Same rebuild; verify updated menu, counts, digest and old-route removal. | Rebuild both old and new ancestry, and route-bearing descendants of moves. Root/mount/rules changes invalidate dependent projections; rebuild the affected space if dependencies are not reliably enumerable. |
| Interrupted publication, inconsistent inventory or change-chain gap | Reconcile source under the publisher, regenerate from verified inventory. Host invalidates the affected space's projections when the revision gap makes path-level recovery unreliable. | Do not replay guessed changes. The marker's bounded changed-path list is for reader invalidation, not a complete generator change journal. |
| Unmanaged/FileSystem source | Continue live lazy reads and watchers/reconciliation. | Optional explicit offline generation only when the snapshot can be tied to verified source state. No background write-on-read or full catalog rebuild per watcher event. |

Add incremental generation only if the full-build publisher time is material after upload reuse. Test that full and incremental builds from the same inputs produce identical logical outputs and stable object hashes, including deletes, moves, metadata-only edits and schema/rule changes. Allow a deliberate full rebuild and keep that path tested.

## 5. Pilot acceptance and rollout

- [ ] Add parity fixtures to [navigation checks](../../../../../eng/metadata-checks/NavigationRegressionChecks.cs) and failure cases to the content publish script's tests. Cover interrupted/competing publications, retained content, bad hashes, concurrent revision changes, denied readers, grant/revoke, old/new host compatibility and precise live fallback.
- [ ] For a healthy managed publication, verify that initial access reads the manifest and only shards for displayed levels/active route. It must not scan the entire source, download the search projection or expose hidden-space metadata. Opening a branch should require only its referenced data; closing should not fetch. Check known counts and menu parity against the live adapter.
- [ ] Compare cold/warm latency, origin work, overfetch, cache headroom and publish/rollback cost against Phase 3. Enable for one space behind a reader flag only if it materially improves the remaining measured bottleneck without regressing visibility, consistency or the publishing window. Leave the Phase 3/live path as the default otherwise. Keep optional hot-set preload as a separate experiment, not a catalog dependency.
