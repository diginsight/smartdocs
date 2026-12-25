---
title: "Full-text search for SmartDocs: implementation plan"
author: "Dario Airoldi"
date: "2026-12-05"
categories: [plan, search]
description: "A staged plan for publish-time indexes, authorized queries, and lazy client search."
goal: "Deliver full-text search over one static section index per space, queried on the server or lazily in the browser, with authorization enforced before any bytes are served."
status: in-progress
---

# Full-text search for SmartDocs: implementation plan

See the [analysis and local measurements](./01-smartdocs-search.analysis.md) for the choice of one static section index per space, queried either on the server or in the browser. Local querying is a second delivery path for small public spaces, not a second index format. Implementation and production enablement are tracked separately below.

## 1. Establish the corpus, links, and relevance contract

- [x] Extract passages from the actual renderer output and TOC with [RenderedSearchText](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/RenderedSearchText.cs). Reuse a source- and pipeline-verified prerender when available; otherwise render the staged Markdown. The `RenderedPage` and `.render` formats and their existing regression fixtures remain unchanged.
- [x] Prove the winning **mounted source key and canonical route** using the registry, navigation exclusions and page-loader candidates. Check ancestors, hidden/draft status, aliases and competing mounts; skip/report unresolved `.qmd`. See [SearchCorpus](../../../../Diginsight.SmartDocs.Web/Search/SearchCorpus.cs). Private source keys are not stored in the database.
- [x] Store one article and its intro/title plus H2/H3 passages. Lists, subordinate headings and code contribute body text. The portable FTS5 file stores text for snippets; article titles contribute ranking weight once.
- [x] Use the same bounded, parameterized query grammar on the host and worker: Unicode, all ordinary tokens, quoted phrases, a final-token prefix and technical identifiers including `.NET` and `C#`. Limit input to 128 characters and eight tokens.
- [x] Weight title, heading and body, group **before** the 20-article page boundary, and return at most two matching passages per article. Merge spaces by exact-match tier and within-space rank rather than comparing raw BM25. Functional ranking and capacity timings are separate checks.
- [x] Prefer articles that appear earlier in the menu, keeping all existing rules. Add the tier "the article title contains every query term" after exact title and exact heading. Within a tier, multiply BM25 by the bounded menu-position boost `1 + 15 / (10 + navOrder)`. The [builder](../../../../Diginsight.SmartDocs.Web/Search/SearchIndexBuilder.cs) stores `navOrder` (depth-first menu position, as computed by [SearchCorpus](../../../../Diginsight.SmartDocs.Web/Search/SearchCorpus.cs)), and the rules become `…-rank3-title-nav`. Existing indexes are rejected as incompatible until their space is republished. See [How results are ranked](./01-smartdocs-search.analysis.md#how-results-are-ranked).

**Exit:** a golden fixture checks article-only, section-only, list/code-only, no headings, duplicate/explicit IDs, Unicode, renamed headings, `index` vs. sibling article, collapsed folder and competing mount. Each emitted route resolves to the expected source and each non-null anchor exists exactly once in its rendered HTML; hidden text has no postings. Include the [real navigation-section example](../../../06.00-reference/02-http-endpoints.md) from the analysis.

## 2. Generate and activate a trustworthy index

- [x] Add `search` to the [publisher CLI](../../../../../eng/prerender/Program.cs): deterministic, compacted and verified SQLite FTS5, gzip, counts, schema/rules/pipeline, byte lengths and SHA-256 **of the decoded file**. No native SQLite dependency is added to the Blazor or shared assembly.
- [x] Publish `.smartdocs/search/v1/objects/<digest>.sqlite.gz` and `.smartdocs/search/v1/revisions/<ready-revision>/manifest.json`. Bind to the exact space, configuration, pipeline and ready revision; reuse identical objects. No `latest` pointer and no access via the ordinary content endpoint.
- [x] Integrate with the content publish script. Verify a private source copy against the staged inventory. Under the lease, check storage alignment, upload/verify the object and manifest, then commit/read back `ready`. Retained unstaged Markdown or metadata means **no manifest**. A generation error aborts before mutation; a failed upload cannot advertise a ready index. After ready readback, collect only unreachable v1 search files under the same lease.
- [x] Add the request-coalesced **per-space ready revision** to [BlobRevisionCoordinator](../../../../Diginsight.SmartDocs.Web/Caching/BlobRevisionCoordinator.cs). [SearchIndexStore](../../../../Diginsight.SmartDocs.Web/Search/SearchIndexStore.cs) coalesces cold fills, bounds streaming/decompression and disk use, checks identity/integrity and atomically activates read-only files. Retire stale generations and drain existing leases. A cold request waits at most 200 ms for its fill before a retryable response.
- [x] FileSystem uses the same builder on demand and tracks the existing local/distributed invalidation generations. Adds, edits, both ends of renames, deletes, metadata changes and full resets invalidate the affected baseline. Require a running watcher or an explicit immutable snapshot contract; no startup search walk.
- [x] Consolidate the service files of a space under one reserved root folder, defined once in [StorageLayout](../../../../Diginsight.SmartDocs.Web/ContentSources/StorageLayout.cs). The publication marker, search index and stored renderings were previously split across `_smartdocs/` and `.render/`.

  ```text
  .smartdocs/
    revision.json                                   publication marker
    search/v1/objects/<sha256>.sqlite.gz            search databases
    search/v1/revisions/<revision>/manifest.json    per ready revision
    render/<pipeline>/<key>.render                  stored renderings
  ```

  `ContentKeyGuard`, listings and navigation reject `.smartdocs`, `_smartdocs` and `.render` in any segment, including mixed-case and trailing-dot or trailing-space variants. The File System provider writes renderings to `<root>\.smartdocs\render`.
- [x] Migrate without downtime. The host reads `.smartdocs/revision.json` first. On a 404 it falls back to the legacy `_smartdocs/revision.json` and pins that layout for the ready revision, so the search manifest and renderings are read from the same layout as the marker. A current `publishing` marker always wins over a legacy `ready` one. The publisher writes only `.smartdocs/`. Its first run on a legacy container creates the new marker with `previousRevision: null`, which forces a full host reset. After the ready readback, it deletes the legacy blobs: files first, the legacy marker last, then empty folders deepest first. A failed delete is retried on the next run. `-CheckOnly` accepts a ready legacy marker and rejects an incomplete one.

Start with full rebuilds **of the changed space**, not of the entire site. Measure build time, publish bytes, local disk and cold activation before adding incremental extraction or smaller shards. Keep control files out of nav/`/_content`, changed-article lists and ordinary source prune. Define retention/garbage collection for unreachable generations under publisher coordination before broad rollout; a reader never writes back to Blob.

## 3. Serve a small, authorized contract

Same-origin API, mapped only when at least one space has search enabled:

| Operation | Contract |
|---|---|
| `GET /_search/manifest?space=<id>` | Point lookup, not a site dictionary. Return `{spaceId, revision, mode}`. For `mode: "local"` only, add `{indexUrl, sha256, encodedBytes, decodedBytes, schema}`. Select local only for a currently public, verified space within budget; otherwise `mode: "server"`. The host decides, not a client flag. |
| `GET /_search/index/<spaceId>/<revision>/<digest>` | Serve only the vetted current **local-mode** artifact. Map IDs through the private manifest, never to caller-provided filesystem/blob paths. Check access, current revision, digest and budget even for known URLs and conditional requests. Versioning is not authorization. |
| `POST /_search/query` | `{scope: "space", spaceId, text}` or `{scope: "all-visible", text}`, optionally with the previous response's `continuation`. The host resolves authorized spaces; return `{complete, articles:[{spaceId, title, href, matches:[{heading, href, excerpt}]}]}` and optional `continuation`. `heading` is nullable for an intro/title hit; `href` is a rooted article route with an encoded fragment only when applicable. Excerpts are plain text. No global counts or vocabulary are required. |

- [x] Wire [SearchEndpoints](../../../../Diginsight.SmartDocs.Web/Endpoints/SearchEndpoints.cs) only when enabled. Bypass navigation bootstrap buffering. Authorize via [ReaderAccess](../../../../Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs) before bytes, snippets, ETags or `304`; no first-page index/pointer. Space-wide authorization relies on uniform policy and verified content-key ownership. Mixed per-article ACLs would require a different partition or pre-ranking filter.
- [x] Restrict the query targets **before opening or querying any index**, not by removing forbidden hits afterward. The server derives the allowed spaces from the authenticated reader's effective permissions (site default, space floor, and root access policy with its role mapping). Each space has a separate SQLite database, so selecting only authorized databases is the repository-level pre-query filter; no client-supplied permission list or SQL filter over a global database is needed. Inaccessible spaces cannot influence ranking, page boundaries, snippets, or completeness. Direct point queries and manifest/index requests use the same authorization boundary, including when an index is already cached.
- [x] Both GETs revalidate privately; queries and failures use `private, no-store`. A hidden or unknown space is indistinguishable. Recheck policy and generation on warm requests, including conditional downloads.
- [x] Bound federation and concurrent database readers to four, with cancellation, a three-second query deadline and rate limiting. No visible searchable space: `204`; visible but none ready: `503`/`Retry-After`; some ready: `complete:false`. Unresolvable policy is not evidence of visibility.
- [x] Page every match rather than silently truncating after twenty. Read up to 21 article groups per authorized space for lookahead; return at most 20 plus an optional `{tier,rank,spaceId,version}` continuation. Recheck permissions on every page and reject changed query/scope/roles/generations with `409`. No continuation on partial results. The continuation is not an access grant. Existing v1 indexes remain readable: fall back to exhaustive FTS when a legacy top-20 materialization cannot prove the lookahead; new builds retain 21 groups. Later pages use exhaustive FTS within the existing deadline, not unbounded responses.

## 4. Wire the top-bar box, then enable client search

- [x] [SearchOverlay](../../../../Diginsight.SmartDocs.Web.Client/Layout/SearchOverlay.razor) defaults to the active searchable space or All visible spaces on generated home. Its [code-behind](../../../../Diginsight.SmartDocs.Web.Client/Layout/SearchOverlay.razor.cs) waits for two characters and a 250 ms quiet interval, cancels superseded requests and distinguishes partial, unavailable/retry and confirmed empty results.
- [x] Group results as real article/heading links with breadcrumbs and escaped plain-text excerpts. The native dialog supports keyboard selection, Enter, single-Escape dismissal, focus restoration and announced results. [ContentView](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs) and [the anchor handler](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js) wait for the destination article's actual ID on same-page/cross-page selection, reload and history navigation.
- [x] For eligible public spaces, load the pinned self-hosted SQLite module in a [dedicated worker](../../../../Diginsight.SmartDocs.Web/wwwroot/js/search-worker.mjs). Validate the manifest, decoded hash and read-only database in bounded memory. Keep one worker/index per tab, no persistent store; fallback uses the guarded server API. Native and WASM return the same ordered passages on the shared fixtures.
- [x] Apply the [traffic and freshness schedule](./01-smartdocs-search.analysis.md#loading-request-frequency-and-freshness). Revalidate on the next eligible input after reopen/resume, visible changes, reconnect, or 60 seconds of active use. Sign-out, scope and reader changes discard old results; there is no idle polling or offline search from stale bytes.
- [x] Add **Show more** in both worker and server modes, append whole articles, and say "Showing N matching articles" until exhausted. Make one server POST per requested page (or zero query calls in warm local mode). Restart instead of appending after a `409`, changed local revision or local-to-server fallback.

## 5. Acceptance and rollout

| Gate | Evidence required before enabling |
|---|---|
| Relevance and links | Reviewed queries for exact title, heading, body-only, phrase, prefix, accent and code identifier. Expected article/section appears in the first five for each golden query; every returned fragment exists, no duplicated article groups. Same ordered results and navigable links for a single space on server and worker. |
| Access and update isolation | Anonymous, two readers with disjoint spaces, role removal/sign-out in the same browser, stale ETag and old index URL, public-to-private transition, mount collision, unresolvable policy. No unauthorized term, snippet, link, space ID, count, artifact byte or `304`. Add/edit/delete/rename, draft/hide and mount changes retire old hits; publishing/interrupted/invalid generation never serves mixed results. |
| Traffic and responsiveness | Trace home, deep link, empty-open, rapid typing, reopen and revision change. **Zero** extra startup search requests/bytes/source reads; one manifest + one cold local index (also count lazy engine assets); **zero** warm local query calls inside the verification window. One server query per settled change, including global scope; no per-result origin reads. On a reference low-end device at 10 Mbit/s, 80 ms RTT, target p95 first local results within **1.5 s** of dispatch and warm local within **75 ms**. For a warm host target p95 scoped query within **300 ms**; benchmark federation separately (initial target **500 ms**). These are rollout gates, not guarantees. |
| Capacity and operations | Compare section JSON + worker-built search vs. prebuilt FTS on the small local set, a representative multi-space publication, and a 100k-article **single space**. Include engine bytes, decoded DB, peak worker/host memory, cold replica disk fill, source/marker transactions, build lag and concurrent readers; separate cold from warm. Log counts/timings/failures by mode, not query text, snippets or user identity. Exceeding the local caps selects server mode, not a larger default download. |

### Verification record

| Verified locally | Evidence |
|---|---|
| [x] Corpus, relevance and links | [Engine fixtures](../../../../../eng/metadata-checks/SearchIndexChecks.cs) exercise mounted routes, hidden content, renderer IDs, phrases, technical names, grouping and deterministic builds. The body-only phrase `flattened article index` links to `/06.00-reference/02-http-endpoints#navigation` in the root-mounted docs. [Worker checks](../../../../../eng/search-client-checks/search-worker.test.mjs) compare results from the restored native SQLite engine with the actual shipped WASM, including ordering and excerpts. |
| [x] Host access, delivery and revocation | [HTTP checks](../../../../../eng/metadata-checks/SearchHostChecks.cs) use anonymous and two disjoint readers, change roles/policy on warm requests, retry stale URLs/validators, and distinguish hidden, empty, partial and unavailable results. An observed store proves that forbidden indexes are never opened or queried, rather than merely absent from the response, for cold/warm federation, direct requests, sign-out, public-to-private changes and invalid policies. [Storage checks](../../../../../eng/metadata-checks/SearchStorageChecks.cs) exercise the Azure SDK against an in-memory transport: six simultaneous opens in one request read one ready marker and one object; bad bindings, incorrect counts, oversize/truncation, interrupted publications and retired handles cannot expose unverified bytes. |
| [x] Managed publication lifecycle | The content publish script's tests exercise the real generator and a simulated storage account: publication ordering, no-op content reuse, revision binding, retained `-SkipPrune` inputs, failed uploads, recovery and garbage collection. No live account was changed. |
| [x] Browser navigation, traffic and rollback | [Chromium check](../../../../../eng/search-client-checks/browser-smoke.py): no search requests or lazy engine assets on entry/empty/one-character input; one verified cold index, no warm local query calls, one settled federated POST. A client reporting 3G makes one manifest request and one guarded POST, with no worker/index download. Tested a body-only section link, Enter, single Escape, focus restoration, reload, same-page, back/forward and removal of already-visible hits after a public-to-private policy change. With search disabled, the top-bar control is disabled, the POST is unmapped and the article and sidebar title filter still work. |
| [x] Results beyond the first page | Native fixtures cover complete ordering, article grouping, lookahead and old top-20 materializations. Worker fixtures exercise 42 internal rows (21 two-passage articles). HTTP fixtures cover tied ranks across authorized spaces, forbidden-index isolation on later pages and stale/invalid continuations. Chromium retrieves 45 distinct articles over three pages in both local and server mode and restarts a stale cursor. On a real private product-documentation snapshot (322 articles, 2,370 passages), a query for the product name returns all 66 matching articles. With the original ranking, the product's Getting Started Overview was rank 51, on page three; the original top-20 cutoff hid it. Paging alone required only an application deployment. |
| [x] Menu-order ranking | A [native fixture](../../../../../eng/metadata-checks/SearchIndexChecks.cs) checks four properties:<br>• Stored menu order: folder `order` metadata beats alphabetical names, and each index comes first.<br>• Two identical pages rank in menu order, not route order.<br>• A later article whose title contains the term outranks earlier body-only matches.<br>• An early weak mention does not outrank a much stronger later match.<br>The worker tests confirm native and WASM return the same order with the new SQL. On the same private snapshot, the product's Getting Started Overview moves from **51 to 3** for the product-name query, while title-matching articles stay first for specific queries. See the [calibration](./01-smartdocs-search.analysis.md#how-results-are-ranked). |
| [x] Size, capacity and performance | The filesystem generator, native reader, three-space HTTP service and shipped browser worker were measured separately below. Functional acceptance is not a production load test. |

**Pilot measurements.** These are measurements of the implementation, not the earlier JSON/FTS sizing probe. All timings below exclude the deliberate typing debounce.

- **Whole local docs snapshot:** 68 articles, 664 passages, 1,159,168 decoded bytes and 427,081 gzip bytes. The four published engine/worker files total **509,709 bytes gzip** (434,289 Brotli). The conservative combined cold payload is **936,790 bytes**, under 1 MiB. The tiny two-space Chromium navigation fixture actually transferred 435,644 bytes including its index.
- **Three spaces, actual docs split by chapter, Release host and Chromium on loopback:** warm HTTP p95 **35.0 ms scoped / 21.8 ms federated** (20 queries each, alternating a phrase and a common prefix query). These series are sequential, not a claim that federation is faster. Browser p95 **470.3 ms** from cold manifest dispatch to displayed matches in 20 fresh contexts; **52.9 ms** from warm worker dispatch to displayed matches. On a cold FileSystem host, the first manifest for the larger space took **2.33 s including a `503` and its instructed retry**; don't confuse first host fill with first tab load.
- **Constrained-client gate not passed:** same public corpus, Chromium with 4x page CPU slowdown, and every search resource (including the worker's WASM/index) delayed by 80 ms plus its encoded transfer at 10 Mbit/s. Cold/warm p95 was **5.17 s / 710 ms**, above 1.5 s / 75 ms. This is an emulation, not a physical device. Use server search for this profile; being under the byte limit is **not** evidence to enable browser search. SQLite's linear WASM heap is capped at 16 MiB; total worker memory also includes JavaScript and browser overhead. A post-query Chromium sample reported 1.64 MB used JS heap, 1.84 MB embedder heap and 1.55 MB backing storage; those are not a peak process-memory measurement or proof of the 32 MiB device gate.
- **100,000 articles in one space:** [capacity fixture](../../../../../eng/metadata-checks/SearchCapacityCheck.cs), 9.1 MB synthetic Markdown, 200,000 passages. Release build of the index: **223.4 s**, **39,829,504 bytes** SQLite + **5,901,487 bytes** gzip on replica disk; generator peak working set **140,398,592 bytes**. This space is server-only. Warm native p95 (20 runs each): rare identifier **3.20 ms**, common exact heading **2.30 ms**, common body word **1.72 ms**, common prefix `commiss` **2.27 ms**. The same prefix before the bounded prefix rankings took **611.8 ms**. The publisher spends time computing complete answers for frequent labels, words and prefixes; other queries still use exhaustive FTS, **not** approximations. Four synthetic queries are not a latency guarantee for arbitrary broad expressions or concurrent deployments.
- **Why not deliver JSON instead?** Compact UTF-8 `[route,anchor,title,heading,body]` arrays from the same 664 passages were 613,400 bytes, **180,567 gzip** (three chapter partitions: 166,147 / 14,271 / 2,752 bytes gzip). A Node worker comparator inflated and parsed the whole JSON and built a word-to-section/position map in **49.8 ms p95**, about 5.5 MB median retained JS heap growth (20 fresh workers). This lower bound omits full FTS ranking/phrase logic, transfer and UI. Even this minimal JSON for the 100k fixture was **19,700,001 bytes / 1,319,856 gzip** before an engine. A browser-built index can be attractive for tiny public sites; it doesn't remove SmartDocs' need for an authorized server path.

**Repeat from the repository root** with the project's .NET 10 SDK. The browser checks need Python Playwright and Chromium; the Node checks use Node 22+, Python and the restored native SQLite package. These commands use local temporary data only.

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- test
pwsh -NoProfile -File <content-publish-script-tests>
node --test eng\search-client-checks\search-worker.test.mjs eng\search-client-checks\search-dialog.test.mjs
python eng\search-client-checks\browser-smoke.py
python eng\search-client-checks\browser-smoke.py --disabled
python eng\search-client-checks\browser-smoke.py --measure
python eng\search-client-checks\browser-smoke.py --measure --shaped
dotnet run --no-build --project eng\metadata-checks\MetadataChecks.csproj -- measure-search 100000
```

### Enabling and rolling back

1. Normal site profiles inherit `Site:Search:Enabled: true` and `ClientEnabled: false` from the [base settings](../../../../Diginsight.SmartDocs.Web/appsettings.json); no extra search service is needed. FileSystem needs `FileSystem:WatchForChanges: true`, or an explicitly immutable snapshot. For managed Blob, republish existing content with the same effective publisher/host settings so its ready revision includes an index. A missing manifest is `503`, not a fallback to an old publication. To limit a rollout to one space, disable search at the site level and enable `Search:Enabled` on that space.
2. Verify scoped and All visible spaces results with the deployment's own readers. Enable `Search:ClientEnabled` only for public spaces that meet the transfer, device and latency gates. See [configuration](../../../06.00-reference/01-configuration-settings.md) and [HTTP endpoints](../../../06.00-reference/02-http-endpoints.md).
3. Roll back browser delivery by disabling `ClientEnabled`; server search remains available. Disable `Enabled` to remove search entirely. Follow the normal host configuration reload/restart and publisher process. No content migration or rollback to a stale database is required.

### Moving existing spaces to `.smartdocs/`

The order matters, because an older host reads only `_smartdocs/revision.json`:

1. Deploy the host first. It keeps serving every space from the legacy layout, with one extra 404 marker read per check until that space is republished.
2. Republish each Blob space with its usual publisher settings. Each run writes `.smartdocs/` and removes `_smartdocs/` and `.render/`.
3. Once no container has a legacy marker, a later release can remove the legacy fallback.

Do not republish a space before the new host is live: the old host would then find no marker and stop serving that space. A host that rejects indexes built with earlier ranking rules keeps search unavailable for a space until that space is republished.

The same constraint applies to a rollback. Once a space is republished, only a host that reads `.smartdocs/` can serve it: an archived build from before the migration finds no `_smartdocs/` marker and answers publication requests with `503`. Restore a layout-aware build instead.

After a host restart, each replica fills its local search indexes on demand. A cold request waits at most 200 ms, so the first searches can return unavailable or partial results. Retrying once the downloads finish returns complete results; no republish, access change or timeout change is needed.

Deployment-specific rollout records belong to the operating repository, not here.

**Operator gates (not implementation tasks):**

- [ ] In the target deployment, run the first managed-Blob pilot with real storage latency, replica disk and representative reader roles; verify actual sign-in/sign-out.
- [ ] Before enabling browser delivery on constrained devices, pass the latency and peak-memory gates on representative hardware. Until then use server mode.

Changing these repository settings does not deploy the host or publish to a storage account.
