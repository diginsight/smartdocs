---
title: "SmartDocs startup optimization v2 analysis: catalog updates, update frequency and write conflicts"
author: "Dario Airoldi"
date: "2026-12-05"
categories: [analysis, performance]
description: "What must change when articles become updatable, how a catalog behaves under frequent updates, and which conflict-avoidance strategies fit SmartDocs."
---

# SmartDocs startup optimization v2 analysis: catalog updates, update frequency and write conflicts

This is an investigation. Nothing here is implemented. It extends the [v2 catalog plan](./01-startup-firstaccess-optimization.v2.plan.md), which assumes a **publisher-owned** catalog, with the question: *what changes if articles can be updated online (for example `POST`/`PATCH`), possibly at a high rate?*

## 1. Short answers

| Question | Answer |
|---|---|
| What happens when an article is updated today? | There is **no online article-write API**. Content changes come from the PowerShell publisher, or from `POST /_nav/invalidate` after an out-of-band change. A test-only write endpoint exists for the FileSystem source. See [section 2](#2-what-exists-today). |
| What must be invalidated on an update? | The article cache entry, the article head and listing entries on the branch, the **prerendered artifact**, folder aggregates, and any catalog data covering the branch. The cache and aggregate parts already exist. **The artifact and the catalog do not self-invalidate.** See [section 3](#3-what-an-update-must-touch). |
| Is the artifact safe if the source changes? | **No, not without a writer-side action.** The reader trusts a stored artifact after checking only schema, pipeline, key and content directory. It never compares the header's `SourceMd5` or `SourceLength` with the current source. Any online writer must replace or delete the artifact before, or atomically with, the source becoming visible. See [section 3.2](#32-the-prerender-artifact-gap). |
| What if update frequency becomes high? | Three pressures appear: reader invalidation churn, publication-marker churn, and contention on any single shared catalog object. A published-per-revision catalog does not scale to per-edit updates. Online edits need a different mechanism. See [section 4](#4-high-update-frequency). |
| Does an append-only record strategy avoid catalog write conflicts? | **Yes, if records are idempotent facts and one compactor folds them.** It trades write conflicts for read-time merge cost and a compaction job. It is worth it only when update rates justify it. See [section 5](#5-conflict-avoidance-options). |
| Is it only for the root? | **No.** The strong form is a **folder summary** per folder: its own immediate rows plus a rollup of its subtree. The root is just the folder with an empty path. See [section 6](#6-root-only-or-any-folder-level). |
| Recommendation | Do not build any catalog yet. If online edits are introduced, build the **write path first** (conditional write, artifact replace, existing invalidation). Add a dirty-marked append journal only when measured update rates require it. Keep the publisher full rebuild as the repair path. See [section 7](#7-recommendation-for-smartdocs). |

## 2. What exists today

### 2.1 Writers

| Writer | Scope | Notes |
|---|---|---|
| The content publish script | Whole space, Blob | Full sync **with prune**. A renewable 60 s lease on `_smartdocs/revision.json` serializes publishers. The marker moves `ready` to `publishing` to `ready` with `If-Match` and lease headers. It reconciles interrupted publications from the filesystem. |
| `POST /_nav/invalidate` in [NavEndpoints.cs](../../../../Diginsight.SmartDocs.Web/Endpoints/NavEndpoints.cs) | Path list | Optionally guarded by `X-Invalidate-Key`. Accepts a query path and/or `{ "paths": [...] }`. Notifies, does not write content. |
| `/_test/article` in [TestContentEndpoints.cs](../../../../Diginsight.SmartDocs.Web/Endpoints/TestContentEndpoints.cs) | One file, FileSystem | Exists only when `Testing:ContentMutationEnabled` is true. Not a production API. |
| Prerender write-back in [CachedContentSource.cs](../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs) and [BlobContentSource.cs](../../../../Diginsight.SmartDocs.Web/ContentSources/BlobContentSource.cs) | One `.render` artifact | Create-only with `If-None-Match: *`, or replace with `If-Match: <etag>`. Skipped if the source ETag changed or a newer invalidation generation exists. A 403 triggers a backoff. |

Web hosts are read-only for article content. Only the optional artifact write-back writes to Blob.

### 2.2 Invalidation and aggregate machinery

- [ContentChangeNotifier](../../../../Diginsight.SmartDocs.Web/Navigation/ContentChangeNotifier.cs) is the single change entry point. It targets at most 1,000 paths. Empty input, an empty path, or more than 1,000 paths flush everything. It calls `nav.Invalidate(paths)`, `publisher.PublishChangeAsync(path)` and `warmup.SuggestChangedParent(path)`.
- `ContentPathCacheKey.OnSameBranch` in [ContentPathCacheKey.cs](../../../../Diginsight.SmartDocs.Web/Caching/ContentPathCacheKey.cs) matches the article plus every menu level listing an ancestor. Siblings on other branches stay cached.
- [CoordinatedSmartCache](../../../../Diginsight.SmartDocs.Web/Caching/CoordinatedSmartCache.cs) keys entries with the publication revision and retries a fill if the revision changes mid-fill. Cross-node invalidation uses the Service Bus companion (or Redis passive store), configured in `Program.cs`. [RemoteNavigationInvalidationService](../../../../Diginsight.SmartDocs.Web/Navigation/RemoteNavigationInvalidationService.cs) applies remote rules.
- [MetadataInvalidationTracker](../../../../Diginsight.SmartDocs.Web/Caching/MetadataInvalidationTracker.cs) stamps per-path generations so write-back and fills can skip stale work.
- [FolderMetricsIndex](../../../../Diginsight.SmartDocs.Web/Navigation/FolderMetricsIndex.cs) stamps a folder and all ancestors dirty (O(depth)). A 400 ms debounced drain refolds deepest-first and re-lists only changed folders. It is maintained by **invalidation and refold, not by delta accumulation**, so it is idempotent and cannot drift. Cells carry a coverage value (`None`, `Partial`, `Complete`), and a partial value never replaces a complete one.
- [BlobRevisionCoordinator](../../../../Diginsight.SmartDocs.Web/Caching/BlobRevisionCoordinator.cs) polls the `_smartdocs/revision.json` marker per request with a conditional GET (ETag, 304 when unchanged). It applies path-level rules when the marker chain is contiguous and **resets the whole space** when `PreviousRevision` does not match the applied revision, when the path list is empty, or when paths exceed 1,000. [BlobPublication](../../../../Diginsight.SmartDocs.Web/Caching/BlobPublication.cs) defines the marker (`Schema`, `Revision`, `PreviousRevision`, `State`, `Paths[<=1000]`, `Publisher`) and states that readers never write it.

The **refold-not-delta** principle is the most useful existing design fact for a catalog: any derived structure that can be recomputed from a folder listing plus child summaries is self-healing.

## 3. What an update must touch

### 3.1 Checklist for a future `PATCH`/`POST` on one article

| # | Step | Today | Gap |
|---|---|---|---|
| 1 | Conditional source write (`If-Match` on the article ETag; create-only for `POST`). Return the new ETag. | No production writer. | New endpoint, writer RBAC (`Storage Blob Data Contributor`), validation through `ContentKeyGuard`. |
| 2 | Replace or delete the prerendered artifact. | Only the publisher rewrites artifacts. | **Required** before the new source is visible. See [3.2](#32-the-prerender-artifact-gap). |
| 3 | Invalidate article, head, listing and level caches on the branch, locally and across nodes. | `ContentChangeNotifier` plus companion. | Reuse as is. |
| 4 | Refresh folder aggregates. | `NavChangePublisher` stamps, `FolderMetricsIndex` drains. | Reuse as is. |
| 5 | Update catalog data covering the branch. | None. | New. Depends on the strategy in [section 5](#5-conflict-avoidance-options). |
| 6 | Optionally reload (re-render, warm caches) after invalidation. | Warmup `SuggestChangedParent`; write-back on next read. | Optional. A render on the write path adds latency to `PATCH`; deferring it to the first reader keeps `PATCH` cheap. |
| 7 | Authorization and visibility. | `metadata.yml` changes broaden to the folder scope through `MetadataFiles.InvalidationScope`. | A metadata or classification edit can change visibility and counts for a whole branch. Treat it as a branch invalidation, not an article one. |

Order matters. A crash after step 1 and before step 2 serves a stale artifact. The dirty-before-write protocol in [section 5.5](#55-crash-safety-dirty-before-write) addresses this.

### 3.2 The prerender artifact gap

Artifacts live at `.render/<pipeline>/<key>.md.render`: a JSON header line, a newline, then the response body. Header fields are `Schema`, `Pipeline`, `Key`, `ContentDir`, `SourceLength`, `SourceMd5` and `Head`, see [RenderedArtifacts.cs](../../../../Diginsight.SmartDocs.Web/ContentSources/RenderedArtifacts.cs).

- `RenderedArtifacts.Matches` and `CachedContentSource.TryReadArtifactAsync` validate schema, pipeline, key and content directory only.
- `SourceMd5` and `SourceLength` are written by the generator and checked by the publisher's verification step. **No reader compares them.**
- Consequence: if the source blob is edited and the artifact is left in place, navigation serves the old rendering. A reader-side check would need an extra HEAD or the source ETag on every cold read, which is the cost that prerendering exists to remove.

The writer must therefore own artifact consistency. Options:

| Option | Behaviour | Trade-off |
|---|---|---|
| Delete artifact, then write source | Reader falls back to live render until write-back repopulates. | Simple and safe. A reader between the two steps renders the old source and may write back an old artifact. The `If-Match`/`If-None-Match` and generation checks in write-back limit this, but ordering must be tested. |
| Write source, then delete artifact | Window where the new source is paired with the old artifact. | **Unsafe for read-your-writes.** Avoid. |
| Mark dirty, write source, rewrite artifact, mark clean | Readers bypass the artifact for a dirty path. | Safest. Needs a dirty set readers can consult cheaply, which is what the journal in [section 5](#5-conflict-avoidance-options) provides. |
| Store the source ETag in the artifact header and check it at read | Self-invalidating artifact. | Needs the source ETag per cold read. Could ride on a listing that already returns ETags, so it is cheap where a listing is read anyway, and a HEAD otherwise. Worth measuring before choosing. |

### 3.3 The publisher can overwrite online edits

The publisher is a full sync with prune. If a Blob article were edited online, the next publish would revert or prune the edit. Before any edit API ships, decide the **source of truth**:

- Git or filesystem stays authoritative: online edits are drafts or are written back to git. The catalog stays publisher-owned and simple.
- Blob becomes authoritative for some spaces: the publisher must stop pruning those spaces, or must share the lease and marker protocol with the edit writer.

This decision gates everything in the rest of this document.

## 4. High update frequency

| Pressure | Mechanism | Effect |
|---|---|---|
| Marker churn | Each publication flips `_smartdocs/revision.json` to `publishing`, then `ready`, under a 60 s lease. | One flip per edit serializes all writers, makes readers throw `BlobPublicationUnavailableException` while `publishing`, and polls ETags constantly. **Online edits must not each flip the full publication marker.** |
| Chain-gap resets | A node that misses intermediate revisions (idle, restarted, slow poller) has `PreviousRevision != AppliedRevision`. | Whole-space cache reset, even though only a few paths changed. More frequent updates mean more gaps. A multi-revision delta (sequence-numbered journal) would let a lagging node replay instead of reset. |
| Cache churn | Branch-level invalidation of article, head, listing and level entries, broadcast to all nodes. | Bounded per update by branch depth, but a hot folder is invalidated repeatedly. Debounce and coalesce (the 400 ms drain already does this for metrics). |
| Aggregate refolds | Folder and ancestor stamping, drain, re-list. | O(depth) stamps per edit and one re-list per changed folder per drain window, so cost scales with distinct dirty folders, not with edit count. This is already well shaped for bursts. |
| Hot catalog object | Any shared object that every update must rewrite. | A content-addressed tree rewrites every ancestor up to the root on each leaf change, so the root is rewritten on every edit. Conditional-write retries then multiply. |
| Hot storage partition | Storage partitions by account, container and blob name. A single journal or manifest blob receives all writes. | Azure scale targets for one block blob are about 3,000 requests/s. Append-only workloads are called out in hot-partition guidance. A per-space journal is fine at human edit rates but not a bulk import. |
| Append blob cap | An append blob holds at most 50,000 blocks of up to 4 MiB each. | Needs batching and rotation or compaction long before the cap. |

Practical rate classes (to be confirmed by measurement, see [section 8](#8-open-questions-and-measurements)):

| Rate | Strategy that fits |
|---|---|
| Rare (publisher runs, a few edits per hour) | Publisher full rebuild. No journal. |
| Moderate (editors, tens of edits per hour, spread across branches) | Online write path plus existing cache invalidation and refold. Catalog rows for edited paths are bypassed (dirty) until the next rebuild. |
| High (automation, imports, hundreds per minute) | Batch the writes. Fold changes into a snapshot plus journal with a single compactor. Do not publish per edit. |

## 5. Conflict-avoidance options

### 5.1 Option comparison

| Option | How it works | Conflict behaviour | Strengths | Weaknesses |
|---|---|---|---|---|
| **A. No catalog** | Phase 3 counts plus live lazy menus. | None. | Already built. Nothing new to keep consistent. | Cold branch listings still cost storage reads. |
| **B. Publisher-owned rebuild** (the v2 plan) | The publisher builds an immutable manifest and shards per ready revision. | None between writers, since only the publisher writes, under its lease. | Simplest. Immutable objects, no reader coordination beyond the marker. | An online edit invalidates the catalog's coverage of that branch. Needs the dirty/live fallback below. A full rebuild per edit is wasteful. |
| **C. Mutable per-folder summaries with ETag concurrency** | One small blob per folder holds its own rows and subtree rollup. Writers read, change, then `If-Match` write, and retry on 412. | Optimistic. Contention rises toward the root, because every edit touches ancestors. | Direct, no compaction. Works at any level. | Ancestor rewrites cause a hot root. A crash between ancestor writes leaves rollups inconsistent unless they are refolded. |
| **D. Snapshot plus append-only journal plus compaction** | Writers append idempotent records. One compactor under a lease folds the journal into a new immutable snapshot and commits a pointer. Readers load snapshot plus journal tail. | Appends are conflict-free (no read-modify-write). Compaction is single-writer. | Cheap writes, ordered history, path-precise recovery for lagging nodes, natural dirty marks. | Read-time merge cost, a compactor to build and monitor, record schema versioning, partition and block-cap management. |
| **E. Change feed or Event Grid** | Use the platform log of blob events. | Platform-managed. | No custom log. | Change feed records appear within minutes, are ordered per blob only, and are **not supported on hierarchical-namespace (HNS) accounts**. Not suitable for read-your-writes or immediate invalidation. Event Grid is a trigger, not a durable ordered log. |
| **F. External store** (Cosmos DB, Redis, SQL) | Catalog rows in a database with transactions or TTL. | Database-managed. | Real transactions, queries, change streams. | New service, cost, identity and failure modes, and it moves state outside the Blob/publisher model that SmartDocs already relies on. |

### 5.2 Append-only records at load time

The suggested pattern is Option D. It works well if the records are **facts, not deltas**:

```json
{ "seq": 1042, "op": "put",    "path": "guides/setup.md", "etag": "0x8DC...", "facts": { "title": "Setup", "kind": "article", "length": 18342 } }
{ "seq": 1043, "op": "delete", "path": "guides/old.md" }
{ "seq": 1044, "op": "dirty",  "path": "guides/new.md" }
```

Rules that keep it safe:

- **Idempotent, last-writer-wins per path.** Replaying a record, or applying duplicates after a retry, must give the same result. Never write "+1 article" counters. They drift on replay, which is the failure that the existing refold design avoids.
- **Ordered by a sequence number** carried in each record or derived from the append offset. Azure `Append Block` supports `x-ms-blob-condition-appendpos` (the append succeeds only at that offset, so a retry cannot duplicate) and `x-ms-blob-condition-maxsize`, both returning 412 on failure. A committed block is immediately readable.
- **Readers merge at load.** A reader fetches the snapshot, then the tail from a known offset by ranged GET, and folds `put`/`delete`/`dirty` on top. Counts for a folder come from the snapshot rollup corrected by the tail, or from the existing refold when a folder is dirty.
- **One compactor.** A single job under a lease writes a new immutable snapshot, conditionally commits the pointer, then rotates or truncates the journal segment. A snapshot is always rebuildable from the source, so a lost journal is a performance event, not data loss.
- **Bound everything.** Batch appends, rotate segments by size or age, and never approach the 50,000-block cap.

This generalizes the marker's one-revision `Paths` list into a multi-revision delta with sequence numbers. A lagging node then replays from its last seen sequence instead of resetting the whole space, which addresses the chain-gap behaviour in [section 4](#4-high-update-frequency).

### 5.3 Journal granularity

| Granularity | Writer contention | Reader cost | Notes |
|---|---|---|---|
| One journal per space | One hot blob, serial appends. | Every reader tails every edit. | Simplest. Fine at moderate rates. |
| One journal per top-level branch | Edits in different branches never contend. | A reader tails only branches it displays. | Good middle ground. Reuses the branch notion that `OnSameBranch` already uses. |
| One journal per folder | Minimal contention. | Many small blobs and many requests. | Over-fragmented unless folders are large and hot. Use only for hot, wide folders. |

Start with one journal per space only if appends are needed at all. Split by top-level branch when a measured hot spot appears.

### 5.4 Why content-addressed shards fit publication but not edits

The v2 plan names shards by content hash so unchanged objects are reused across publications. That is excellent for a full publish, where hashes are computed once and uploads are skipped for unchanged objects. For online edits, a Merkle layout rewrites every ancestor up to the root per leaf change, so the root becomes the contention point. Two ways to avoid it:

1. **Own facts per folder, rollups folded on read or at compaction.** A folder object holds only its immediate rows. The subtree rollup is computed by folding child summaries, as `FolderMetricsIndex` already does. A leaf edit rewrites one folder object.
2. **Mutable, path-addressed objects with ETag concurrency.** Used for the frequently edited parts only; immutable hashed shards remain for stable parts.

### 5.5 Crash safety: dirty-before-write

Blob storage has no multi-object transactions. A safe write protocol for one article:

1. Append `dirty P` to the journal. Readers now bypass catalog rows and the artifact for `P`.
2. Write the article with `If-Match` (or create-only). Capture the new ETag.
3. Replace or delete the artifact for `P`.
4. Update caches and metrics through `ContentChangeNotifier`.
5. Append `put P` (with new facts and ETag), which clears the dirty state.

A crash between any two steps leaves `P` dirty. Dirty means the reader uses the live path for that path, which is always correct. A periodic scrubber or the compactor reconciles dirty paths against the source and clears them. This is conservative and matches the existing `ContentPathInvalidationRule` semantics.

## 6. Root only or any folder level

The catalog does **not** have to be a root structure. The most general form is a **folder summary**: for a folder `F`, the data needed to render `F`'s menu level and to answer count queries below `F`.

| Field | Meaning |
|---|---|
| `path` | Space-relative folder. Empty for the root. |
| `rows` | Immediate children with kind, route or child reference, and navigation fields. |
| `own` | Counts for rows directly in `F`. |
| `subtree` | Rollup folded from child summaries (articles, folders, latest date). Includes `Coverage` so partial data is never presented as complete. |
| `fingerprint` | Digest for metadata-change detection, comparable with the live path. |
| `seq` / `etag` | Version for conflict checks and journal replay. |

Consequences:

- **It works at every level.** A reader opening a branch loads that folder's summary only. The root is the summary at path `""`. `FolderMetricsIndex` is already this model in memory: per-folder cells, ancestor stamping and deepest-first fold, with a separate `rootOwn` cell for a root-mounted space.
- **Updates are local.** An edit changes the containing folder's own rows. Rollups change for the ancestors. If rollups are folded on read or at compaction, only one folder object is written per edit.
- **Journal records can be addressed per folder** and merged only for folders a reader actually opens. That fits lazy navigation better than a root-oriented catalog.
- **Rollups can be stale by design.** Counts shown in a header can be eventually consistent with a bounded delay, while the row list for an opened folder stays authoritative through the live or journal path. This matches the footer count behavior already shipped.
- **A folder object can be persisted or not.** A purely in-memory folder summary (today's `FolderMetricsIndex`) needs no write path and no conflict strategy. Persisting it is what creates the problems in this document, so persistence should be justified by measured cold cost only.

## 7. Recommendation for SmartDocs

1. **Do not build a catalog now.** Phase 3 (published counts, lazy menus, background reconciliation) already removes the first-access scan. Continue to measure the remaining cold browsing and fingerprint cost.
2. **Decide the edit-authority question first.** Without an answer, a catalog design can be wrong for either answer ([section 3.3](#33-the-publisher-can-overwrite-online-edits)).
3. **If online edits are introduced, build the write path before any catalog:**
   - conditional source write with writer RBAC and `ContentKeyGuard` validation;
   - artifact replace or delete, with ordering tested against write-back;
   - existing notifier, companion and refold for caches and counts;
   - a metadata/visibility edit class that triggers branch invalidation;
   - do not flip the full publication marker per edit.
4. **If measured rates are rare to moderate, stop there.** Edited paths are served through the live path until the next publication, and the publisher full rebuild repairs the catalog.
5. **If measured rates are high or lagging nodes cause frequent resets, add Option D at per-space scope:** idempotent put/delete/dirty records, conditional-append offsets, one compactor under a lease, a sequence-numbered delta so nodes replay instead of reset. Split by top-level branch when a hot spot appears.
6. **Keep the catalog a derived, rebuildable projection.** Authority stays with article blobs. A missing, stale or incompatible catalog falls back to the live path.
7. **Prefer folder-level summaries** over a root-only structure if persistence is justified, folding subtree rollups rather than rewriting ancestors.
8. **Reject** change feed or Event Grid for invalidation (latency, ordering, HNS) and an external store unless requirements outgrow Blob.

## 8. Open questions and measurements

| Question | Why it matters | How to answer |
|---|---|---|
| Do the multi-space deployment's storage accounts have hierarchical namespace enabled? | HNS disables change feed and blob index tags and affects `Append Blob Seal`. It also changes listing and rename costs. | Check the account properties (`isHnsEnabled`). |
| Which system is authoritative for article content, git or Blob? | Decides whether the publisher prunes online edits and who owns the catalog. | Product decision. |
| What are the real update rates and burst shapes? | Selects among the rate classes in [section 4](#4-high-update-frequency). | Measure publisher runs and invalidations per hour, and plan for import bursts. |
| How often do nodes take a whole-space reset today? | Shows whether a multi-revision delta is worth building. | Count reset events from the revision coordinator logs. |
| Do cold branch listings and fingerprint scans remain expensive after Phase 3 on the hosted App Service? | Gate for any catalog work (the v2 plan already requires this). | Hosted benchmark of home, deep link, first expansion and revision change. |
| Is an extra source-ETag check at artifact read acceptable? | Would make artifacts self-invalidating without a writer protocol. | Measure the cost against listing-ETag reuse. |
| Who needs write access, and under which identity? | Hosts currently have read access plus optional artifact write-back. | Define the writer role and review RBAC. |

## 9. Suggested plan changes (not applied)

If the recommendation is accepted, adjust the [v2 plan](./01-startup-firstaccess-optimization.v2.plan.md) as follows:

- [ ] In section 4, state that the marker's changed-path list stays a reader invalidation aid, and that any online-edit design uses a separate sequence-numbered delta, not per-edit marker flips.
- [ ] Add a "dirty path" fallback to the reader contract: a path marked dirty, or newer than the catalog, is served live.
- [ ] Add an artifact-consistency requirement for any writer: replace or delete the artifact in the documented order, and test it against write-back.
- [ ] Record the edit-authority decision as a prerequisite to the pilot's update policy.
- [ ] Prefer folder summaries with folded rollups over a root-only shard layout when persistence is justified.

## Sources

- [Append Block, Azure Storage REST API](https://learn.microsoft.com/rest/api/storageservices/append-block): `appendpos` and `maxsize` conditions, 412 on failure.
- [Understanding block blobs, append blobs, and page blobs](https://learn.microsoft.com/rest/api/storageservices/understanding-block-blobs--append-blobs--and-page-blobs): append-only semantics and the 50,000 block limit.
- [Change feed support in Azure Blob Storage](https://learn.microsoft.com/azure/storage/blobs/storage-blob-change-feed): ordering per blob, latency, and the hierarchical namespace limitation.
- [Manage and find Azure Blob data with blob index tags](https://learn.microsoft.com/azure/storage/blobs/storage-manage-find-blobs): eventual consistency and hierarchical namespace limitation.
- [Specifying conditional headers for Blob service operations](https://learn.microsoft.com/rest/api/storageservices/specifying-conditional-headers-for-blob-service-operations): `If-Match`, `If-None-Match` optimistic concurrency.
- [Scalability and performance targets for Blob storage](https://learn.microsoft.com/azure/storage/blobs/scalability-targets) and [performance and scalability checklist](https://learn.microsoft.com/azure/storage/blobs/storage-performance-checklist): per-blob targets and partition guidance.

These facts reflect the Microsoft Learn pages when read during this investigation. Re-verify limits against the live documentation before relying on them in a design.

## 📚 References

- `src/docs/90.00-issues/202612/20261203.05-startup-optimization/01-startup-firstaccess-optimization.v2.analysis.internal.md` — the original text with the real space names, local paths and environment identifiers.
