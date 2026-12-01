---
title: "Standard navigation performance: cache reuse, remaining work, and configuration"
author: "GitHub Copilot"
date: "2026-11-30"
categories: [analysis, performance, navigation, caching]
description: "Separates cold startup discovery from warm page navigation, verifies article and policy cache reuse, and identifies measured and proposed improvements."
publish: false
---

# Standard navigation performance: cache reuse, remaining work, and configuration

**Article caching is working, but a cache hit doesn't guarantee fast navigation.** In 18 visible-browser revisits, every request automatically revalidated with a wire-level `304`. Fifteen requests made **zero origin calls**. Three refreshed only the owning space's policy snapshot. None reread or rendered an article. Nevertheless, median link selection to the correct heading was **2.811 seconds** on this already-running, verbose Debug host.

**The screenshots show cold startup discovery, not the same page repeatedly rendering.** That startup took **19 minutes 31 seconds**, generated 44,137 correlated log records, and read 1,783 filesystem article heads. Nearly every recorded freshness rejection was a cold miss, not an expired resident. Increasing global `MaxAge`, retention, or capacity wouldn't remove that first traversal.

**The later signed-in switch has a different cause.** A Chrome DevTools probe triggered a seven-space access evaluation before the server determined it wasn't a page. That request alone accounts for 177 of the 290 records in the 13:30 burst. The article itself had a resident route and content but reread the file because both were older than five minutes.

This explanation revisits the [original analysis][original-analysis] and [optimization plan][original-plan], using the November 30 source tree, screenshots, application log, and live navigation. It also checks the changes already described by the [later improvements plan][improvements]. All times below are UTC; exact local environment details are retained separately.

**Three of the four recommended navigation changes have since been implemented and validated, and the fourth in part.** A warm filesystem page switch makes **zero** content-store reads, including after the former five-minute window. Blob-backed requests additionally verify a small durable publication marker, but reread no unchanged article or policy. An article change evicts that article and its dependent listings and menu levels. [Implemented changes](#implemented-changes) records each change, its measured effect, and what remains unproven. The measurements in the live-navigation, signed-in, and screenshot sections describe the code *before* those changes.

## 📚 Table of contents

- [🧭 Live navigation results](#live-navigation-results)
- [🔎 Signed-in switch after 13:27:25.874](#signed-in-switch-after-132725874)
- [✅ Implemented changes](#implemented-changes)
- [🔍 Why the screenshot processing continues](#why-the-screenshot-processing-continues)
- [📦 Cache ownership and the warm request](#cache-ownership-and-the-warm-request)
- [⏱️ Freshness, expiration, and capacity](#freshness-expiration-and-capacity)
- [🛠️ Remaining processing and improvement priorities](#remaining-processing-and-improvement-priorities)
- [🧪 Measurement boundaries and acceptance](#measurement-boundaries-and-acceptance)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🧭 Live navigation results

The test used a visible, headed Chromium window against the **existing local multi-space host**, with normal browser caching. It didn't restart the server, clear caches, change logging, sign in, or issue an invalidation. The anonymous browser followed links between **Prerequisites** and **Configuration** in one readable filesystem-backed space.

The initial home navigation exceeded the tool's 60-second wait before eventually completing. That is recorded as a timeout, **not** as a valid home-page latency measurement. Preliminary article selections and shell loading are excluded from the warm samples.

Each measured selection stopped only after both the expected pathname and exact article H1 appeared. Chromium DevTools Protocol events correlated the request, conditional-header presence, and actual wire response by request ID. Browser Resource Timing supplied request duration and time to first byte (TTFB).

| Observation | Batch 1 | Batch 2 | Batch 3 |
|---|---:|---:|---:|
| First selection | 13:06:57 | 13:07:45 | 13:08:24 |
| Samples | 6 | 6 | 6 |
| Correct route and heading | 6/6 | 6/6 | 6/6 |
| Automatic `If-None-Match` / wire `304` | 6/6 | 6/6 | 6/6 |
| Selection-to-H1 median, ms | 3,763.5 | 2,619 | 2,868.5 |
| Selection-to-H1 range, ms | 2,598–5,116 | 2,288–3,851 | 2,578–4,551 |
| Entirely fresh server requests | 5 | 5 | 5 |
| Owning-root policy refreshes | 1 | 1 | 1 |

Across the 18 requests, the server recorded **51 cache hits and three fills**: the route and article hit every time, while policy metadata hit 15 times and refreshed three times. Each policy refresh made two filesystem gets and one root listing. Totals: **six gets, three listings, zero article-head reads, and zero Markdown renders**. The nine physical operations in the overall sample window all belong to these policy-refresh traces; no competing level-build or fingerprint-computation start appears in that window.

A wire `304` has no response body. Browser Fetch can expose a successful `200` with the previously stored JSON; that isn't a failure of revalidation. The three policy refreshes still returned `304` because the representation and current access remained unchanged.

The [validation sequence][validation] preserves every sample and sanitized heading screenshots. These small Debug samples establish behavior and work counts, **not a production p95 or a before/after speedup**.

## 🔎 Signed-in switch after 13:27:25.874

The timestamp marks the **end** of the previous probe, not the start of page processing. That earlier article request recorded three hits and no origin read; the separate probe spent 4.867 seconds evaluating visibility. The next log record is **2 minutes 35.665 seconds later**. Grouping the next burst by trace ID gives three overlapping requests, not a chain of hundreds of page calls:

| Request or callback | Records | First to last record (UTC) | What actually happened |
|---|---:|---|---|
| Article JSON | 56 | 13:30:01.539–05.405 | The route and article existed, both dated 13:24:05. Both missed the five-minute cutoff. Resolving the route reread and hashed the Markdown **once**; the second lookup of the winning article hit. Owning-space policy also hit. No Markdown render start was logged. |
| Space stylesheet | 37 | 13:30:01.581–05.239 | The owning-root policy was older than 30 seconds. Two metadata gets and one listing refreshed it, then one filesystem get read the CSS. Restricted raw assets bypass article caching and use `private, no-store`. |
| Chrome DevTools probe | 177 | 13:30:01.610–09.022 | The component catch-all matched `/.well-known/appspecific/com.chrome.devtools.json`. The global visibility span took **6.611 s** across seven spaces, including a blob-backed root. Only *afterward* did the guard check route existence and return down the missing-file path. No document shell was needed. |
| Cache replacement callbacks | 20 | Interleaved | Ten `Replaced` notifications, each logged twice. These are neither HTTP requests nor capacity evictions. |

Across the burst, **seven root metadata fills caused 21 physical-provider calls**: two gets (canonical metadata and the legacy policy file) and one directory listing per root. The [metadata reader][metadata] uses the listing to distinguish absence from a misnamed file. Six fills ran on the probe; the stylesheet filled the seventh, shared with the probe and later hit by the article. Add **one Markdown get and one CSS get**: 23 provider calls, not 290. The probe also refreshed the mounted site-root listing; no further filesystem or blob listing was logged for that step.

The navigation therefore paid for one page resolution and one stylesheet request, **not** seven sequential authorizations on the page request. The probe did unnecessary work, but it ran concurrently and finished after the article. Its 6.611 seconds aren't time to subtract from the click latency. The signed-in log doesn't establish wire status or time to visible heading. The later 13:32 burst contains a stylesheet and two asset requests, not another page evaluation; only the first refreshed policy.

### Changes that remove work from this switch

These were the four recommendations from this analysis. Items 1, 2, and 4 were implemented afterward, and item 3 in part; [Implemented changes](#implemented-changes) records how each was applied and where the implementation differs from the proposal.

1. **Don't build shell visibility for a request that won't render a shell.** [The pipeline][pipeline] requested all visible spaces for any component endpoint before the [route guard][guard] ran. Keep authentication and the private-site challenge in place, but defer the global evaluation until a real shell needs it. Return a cheap not-found response for the exact unsupported DevTools path without touching the content store; don't blanket-block legitimate `.well-known` endpoints or dotted content routes. Test an unknown route too, so the improvement doesn't depend on a Chrome-specific rule. (✅ done — validation 02: the probe made no cache or storage calls; unknown and restricted routes kept their branded `404` and `403`.)
2. **Let an article update, not elapsed time, invalidate the server copy.** For stores whose writes go through publication, treat a resident article, its route and misses, the listing, and derived navigation as valid until their dependency changes. Under that contract the two age misses and the Markdown get above serve no purpose. Keep idle, absolute, and size eviction for memory management. With the current absolute retention, **31 days is a practical finite server read tolerance** rather than five minutes; longer won't preserve an entry past eviction. Apply it consistently to content, misses, structure, levels, and index defaults—not just global `MaxAge`. Separate the `Content` setting from the [public raw asset HTTP lifetime][raw-assets] first: a server invalidation can't expire an unversioned CSS URL already fresh in a browser for 31 days. (✅ done — validations 03 and 04 cover local change detection and durable Blob recovery after a missed notification.)
3. **Compute access once per sign-in, enforce it on every request.** [Role resolution][signin-roles] already runs at sign-in when a provider is configured. `ReaderAccess.InitializeAsync` reads existing claims; it doesn't call the identity provider. What repeats is [mapping those roles to space permissions][visibility]. Store the resulting visibility and public/restricted decisions in a bounded server-side snapshot for the authenticated ticket. The existing [ticket configuration][ticket] uses a non-sliding cookie (eight-hour default), **not** the ID token's expiry. Bind reuse to that specific session, its actual expiry (including shortened sessions), and the applicable policy/configuration revision. On a normal page or asset request, authenticate the ticket and look up only the owning space, including before `304`. Recompute on a new session or policy change; never copy a reader's verdict into the shared article cache. A deliberate *frozen until next sign-in* policy instead delays revocations until ticket expiry; that's a different access contract. The shell and push channel must apply the same decision. (🟡 todo — To do: the repeated policy reads are gone, but the per-ticket snapshot wasn't added because the remaining role mapping runs in memory. Add it only if profiling shows that mapping matters. Local signed-in fixture revocation passed in validation 04; real identity-provider sign-in and ticket expiry still need validation.)
4. **Avoid fetching identical space CSS on each article switch.** The article component contributed the stylesheet to the document head, but the URL belongs to the space. Keep the link attached while the space and stylesheet revision are unchanged; replace it on a space/revision change and remove it on sign-out. Verify the initiating browser request before attributing every fetch to DOM replacement. This avoids weakening restricted-asset headers. (✅ done — validation 02: three same-space switches reused the same DOM node with no stylesheet request. The related bootstrap-buffering change is listed under [What remains open](#what-remains-open).)

**What must be true before relying on invalidation:** every managed Blob write must participate in the durable publication protocol below. Notifications accelerate eviction; they are no longer the sole source of truth. An uncertain change set falls back to a space-wide flush, and a transient origin failure isn't a confirmed miss. The filesystem watcher is a local-development mechanism, not a production Blob requirement.

## ✅ Implemented changes

Three implementation rounds followed this analysis. [Validation 02][validation-02] covers the page guard and stylesheet; [validation 03][validation-03] covers change-driven invalidation and the 31-day tolerance. [Validation 04][validation-04] uses two independent Blob-backed test hosts and signed-in fixture cookies to verify missed-notification recovery. Its Azure SDK request counters distinguish publication-marker reads from article and policy reads. The [caching architecture page][architecture] retains a gap until its source dossiers are regenerated.

| Recommendation | What changed | Measured effect |
|---|---|---|
| 1. No shell visibility for non-pages | The [route guard][guard] answers the exact DevTools discovery URL with an empty `404` before any lookup. It requests the global space list only after a route resolves to a page. The [pipeline][pipeline] no longer evaluates visibility for every component endpoint. | The probe produced two log records (reader initialization) and **no** cache or storage calls. Unknown and restricted routes kept their branded `404` and `403` without evaluating all spaces. |
| 2. Update-driven invalidation | Every read tolerance — [`MaxAge`][settings], `Content`, `Missing`, `NavLevel`, `Structure`, and `Access` — now defaults to [31 days][freshness], matching absolute retention. A [change notifier][notifier] evicts the changed article plus each ancestor's listing and menu level, publishes the change to connected readers, and queues the dropped levels for rebuild. Three sources feed it: the [publish workflow][change-set] (a computed path batch), `POST /_nav/invalidate` with a JSON `paths` body, and a local [file watcher][watcher] for FileSystem spaces that opt in. | Eight warm switches: **0** reads. More than five idle minutes: **0** log records. Switches after the former window: articles hit; no Markdown reread. An on-disk edit: 5 entries evicted, then **1** read of the changed file. A targeted `POST`: exactly **1** read on the next overview switch. |
| 3. Access evaluated at sign-in | Roles were already captured at sign-in. Root policy metadata now shares the 31-day tolerance. Its Blob publication revision is checked before reuse, and a metadata change invalidates the policy and dependent records. The per-request role mapping remains in memory; no ticket-scoped verdict cache was added. | Validation 04: the same signed-in fixture cookie was denied after revocation on both hosts, including the host that missed the push and requests carrying an old ETag. Real identity-provider sign-in and ticket expiry weren't exercised. |
| 4. Same-space stylesheet | The stylesheet link moved from the article component into the layout as a [space stylesheet][space-css]. The link stays attached while the space is unchanged and is removed when the reader switches to a space without one. Public raw assets got their own browser lifetime, [`PublicAssetMaxAgeSeconds`][raw-assets] (default 300 seconds), separate from server freshness. Restricted assets keep `private, no-store`. | Three same-space switches reused the identical DOM node and made **0** stylesheet requests. |

The second round also changed three related behaviors:

- **One cache entry per article.** The `page-route-v2` route entry was removed. [Route resolution][route] now walks the candidate files through the article records themselves, and a missing candidate is a cached miss on its own path. A change to any candidate therefore invalidates exactly the record it touches, with no separate route alias to keep consistent.
- **Transient failures aren't cached.** A Blob head read now treats only `404` as absence, and `416` as an empty blob. Any other failure propagates instead of being stored as a miss, so a 31-day tolerance can't pin a temporary outage. A menu build that meets such a failure omits that entry and marks the level for rebuild.
- **The watcher ignores metadata-only touches.** Windows raises a change event when only a file's timestamp is rewritten. The watcher now records each file's write time and length and ignores events where neither changed. Before this filter, touching five files produced a spurious eviction and one listing; afterward, the same touch produced none.

A malformed invalidation body is rejected with `400` and logged as a single warning without a stack trace. The red stack trace visible in the terminal at 16:31:57 was the deliberate malformed-body test from validation 03, not a runtime fault.

### Durable Blob publication and missed-notification recovery

The [publisher helper][publication-script] writes `_smartdocs/revision.json` in the same container. It uses conditional ETag writes: first `publishing`, then uploads/deletions, then `ready`. The marker carries a unique revision, its predecessor, and up to 1,000 changed container-relative paths. Unknown changes use an empty list, meaning the whole space. The workflow excludes this reserved directory from its content comparison and deletion sweep.

The [revision coordinator][revisions] conditionally reads that marker before a Blob-backed cache lookup, once per touched space per HTTP request. An unchanged marker answers `304`; the article and policy remain cache hits. Matching predecessor revisions apply targeted invalidation, preserving unrelated articles. A skipped chain or bounded-history reset invalidates the whole space and requests full navigation-projection rediscovery because the complete change set is unknown. Cold marker initialization doesn't enqueue duplicate discovery. Publication revisions also partition the existing cache keys, preventing an old in-flight fill or an older passive-cache entry from becoming the current answer. This doesn't create a second article-body cache.

Missing, unreadable, malformed, or `publishing` markers fail closed. Page reads can't return the old content; authorization can't reuse an old grant. This deliberately makes the affected space unavailable during publication, not only after a failed publication. A failed upload or stale deletion leaves the marker `publishing`, not falsely `ready`. Retry the same workflow run to recover partial writes with a full invalidation; another publisher must not overwrite an unfinished run. Requests already in flight at publication start aren't retroactively cancelled.

**Deployment contract:** complete an initial publication for every Blob container before upgrading serving hosts. Upgrade or drain all old replicas before relying on the protocol. Every writer, including a manual editor, must use the begin/write/complete sequence; an unmanaged Blob edit followed only by a best-effort HTTP invalidation isn't durable. Reader hosts still need only read access. Service Bus remains optional acceleration and push propagation, not a correctness prerequisite. No idle polling or filesystem watcher is needed for Blob recovery.

**Performance trade-off:** strict recovery requires an authoritative check somewhere. This implementation pays one small conditional marker request per touched Blob space per HTTP request, not a policy read, article download, YAML parse, or Markdown render. It doesn't claim zero storage requests or measured production latency improvement. Idle hosts don't poll. First discovery, capacity eviction, retention expiry, genuine changes, and revision gaps still cause misses.

### What remains open

- **Deployment topology.** Missed-notification recovery passed on two isolated Blob-backed Kestrel applications with independent caches in one fixture process. Deployed Azure Storage, separate worker processes, real Service Bus delivery, Redis, and mixed-version rollout remain untested. (📌 next steps)
- **Untested paths.** The real publish workflow, identity-provider sign-in, and ticket expiry weren't exercised. Local validation covered a signed-in fixture cookie, revocation before `304`, skipped revisions, incomplete/missing/malformed markers, and a delayed fill. The publisher's ownership/retry/conditional-write cases passed against a CLI test double. (📌 next steps)
- **Raw assets.** Images and stylesheets bypass the article cache. After the browser's 300-second copy expires, the endpoint reads the bytes from the store before it can answer `304`. A metadata-only ETag check or versioned URLs would remove that read. (📌 next steps)
- **Bootstrap buffering.** The [bootstrap middleware][bootstrap] still buffers every eligible `GET` response, including CSS and image bodies, although it injects only into HTML shell responses. Limiting the buffer to HTML responses would avoid copying asset bytes through a second stream. (📌 next steps)
- **Live sidebar structure.** For an added or deleted article, readers receive updated counts, but sidebar levels already loaded in the browser keep their children until a reload. This predates the change. (📌 next steps)
- **Cold startup and Debug logging.** Neither change affects first discovery of a large corpus (priorities 2 and 3 below) or the cost of verbose diagnostics (priority 1). A warm switch that read nothing still took up to 1,117 ms on the Debug host. (📌 next steps)

## 🔍 Why the screenshot processing continues

### The pictured trace is startup

Both supplied terminal images carry trace `d18346d13879edffbf7e4f7a38d60054`. Its top-level operation is [startup discovery][startup], from log line 678 at **12:34:10.704** through line 44,828 at **12:53:41.732**. No `ContentEndpoints.ResolvePageAsync` or Markdown-render start occurs on that trace.

Startup loads a metrics snapshot, discovers seven configured roots sequentially, folds counts, prunes unreachable cells, folds the site root, and saves the snapshot. The loaded snapshot contained **146 cells**; the completed discovery reported **145 reachable prefixes**, with the root retained separately. The snapshot supplies early counts; it doesn't populate SmartCache article heads or remove the need to verify current membership.

| Work correlated with startup | Count or duration | Meaning |
|---|---:|---|
| Startup duration | 1,171.028 s | Includes navigation construction, asynchronous drains, scheduling, and diagnostic overhead; not disk time alone. |
| Root-discovery durations, configuration order | 316 s; 141 s; 520 s; 1.170 s; 176 s; 2.605 s; 4.484 s | The roots differ greatly in corpus size and construction cost. Rounded durations shouldn't be summed as an exact decomposition. |
| Cached level calls / actual level builds | 293 / 148 | Discovery and folding reuse cached levels. Calling the wrapper isn't equivalent to rebuilding the level. |
| Filesystem head reads | 1,783 | Bounded front-matter/title reads for navigation, not full page renders. |
| Filesystem gets / listings | 283 / 358 | Metadata/provider operations, counted at the physical adapter, not again at the mounted wrapper. |
| Path-key fills | 1,781 article; 361 children; 282 metadata; 148 level | Head-only article records are legitimate cold fills. These are cache-write events, not unique-path counts. |
| Creation-date failures | 2,715 with minimum-date sentinel; 6 with a dated old value | The sentinel means no usable local creation date, not proof of expired retention. |
| Eviction callbacks during original startup | 7 `Replaced`; 0 `Capacity` or `Expired` | No logged evidence of capacity churn or retention eviction driving this startup. |
| Drain summaries | 146; all report zero changed folders | The loaded counts remained unchanged. Work still occurred to verify and settle them. |

At **12:47:31**, the first image shows `article-v2` lookups with a five-minute minimum creation date and `older: 0001-01-01T00:00:00`. At **12:49:30**, the second shows source reads completing and article records being inserted with the current creation date. These are cold head fills within ongoing discovery.

**Repeated truncated text isn't evidence of repeated reads of one article.** Many siblings share the same long folder prefix, and the logger truncates the remainder. Of 1,783 mounted head starts, only 92 paths were untruncated; all 92 were distinct. The other 1,691 can't support a duplicate-file count. The source requests bounded parallel sibling work, so neighboring START/END records may belong to different files.

Only two images were available as separate attachments. The text mentions a third image, but no independently inspectable third attachment was supplied; this report doesn't invent its contents.

### What has already improved

The current [startup implementation][startup] **doesn't perform the old unconditional final full-level sweep**. [Discovery][metrics] retains levels temporarily, and a same-version drain can fold from those discovery inputs. That addresses the double-walk diagnosis in the [November 29 analysis][previous-analysis].

However, discovery still schedules asynchronous drains while a root is being walked. Such a drain can call the navigation cache independently of the discovery-local input dictionary. The 293 calls versus 148 builds show reuse, but also remaining wrapper, projection, logging, and coordination work.

The current queue keeps at most **32 pending hints**, processes one level per job, rejects hints older than 30 seconds, retains pending keys through completion, and skips a fresh resident level. `Site:NavigationPrefetch=false` disables reader hints. It **doesn't disable startup discovery** or the changed-parent hints used after publication.

## 📦 Cache ownership and the warm request

The current source uses newer schema namespaces than the original plan: `article-v2`, `children-v2`, `metadata-v2[-legacy]`, and `nav-level-v3`. These identify payload versions; they aren't extra parallel caches for old and new data on the active path. The separate `page-route-v2` route entry described in the original analysis was removed in this change.

| Owner | Cached value | What a fresh hit avoids | Remaining work |
|---|---|---|---|
| [Article record][article] | Head-only or full article per mounted Markdown path. Full records contain source bytes/tag, parsed head, rendered page, serialized response bytes, and response ETag. | Origin read, head parse, Markdig render, JSON serialization, and response hashing. | A direct-memory inspection, SmartCache lookup, and invalidation-generation check. A head-only record must be promoted before serving a page. |
| [Route resolution][route] | No entry of its own. Each candidate file is an article record, or a cached miss on its own path. | A separate route entry that could disagree with the article it names. | One article lookup per candidate up to the winner. The common case, a direct Markdown match, costs one lookup. |
| [Metadata snapshot][metadata] | Parsed canonical/compatibility outcome per mounted directory. | Metadata origin I/O and YAML parsing. | Envelope-to-domain reconstruction, diagnostic-signature comparison, and generation check. Policy grants aren't stored in a shared article. |
| Children listing | Membership array and source observation time. | Filesystem enumeration or remote listing. | Array/envelope lookup and dependency-deadline observation during a level build. |
| [Navigation level][levels] | Unfiltered ordered children and earliest input deadline. | Membership classification and sibling head/metadata reads. | Freshness check; per-reader filtering and folder projection happen afterward. |
| [Folder record][folders] | No separate SmartCache browser DTO. It projects cached description plus live metrics. | Duplicate independently expiring folder payload. | Standalone folder lookup searches its parent; mount projections may read root metadata. |
| [Browser navigation provider][client-nav] | In-flight/completed level tasks and folder records. | Duplicate HTTP level requests from multiple components and revisits to loaded levels. | Materializes visible child objects again. No browser `MaxAge` is applied to this dictionary. |
| [Metadata fingerprint][fingerprint] | One shared in-flight computation and verified comparison point per configured space. | Duplicate same-generation computations while one is running. | Expired demand can still traverse a whole space, sort metadata records, and hash them. It isn't the access-policy cache. |

The **fully warm article path** is one article lookup per route candidate up to the winner, an owning-space policy lookup, authorization of the selected file, and ETag comparison. The [endpoint][endpoint] then returns `304` or the retained response bytes. Authorization occurs **before returning or validating the response**, although the [authorizing resolver][authorization] resolves the shared article before checking access.

That order preserves the existing behavior. A separate optimization could authorize a known winning path before materializing a cold payload, but it must preserve candidate precedence, mount identity, and error behavior. It isn't a reason to skip authorization on a warm hit.

Keep article responses `private, no-cache`: the browser may retain the JSON but must revalidate it. A positive browser `max-age` would skip the server's next access check, so it isn't an acceptable way to eliminate this round trip. Personalized full-document responses and bootstrap reuse are different paths from a hydrated `/_page` revisit.

The old `BackgroundRevalidationCache` class remains in the tree but has no runtime registration or call site. The active providers **await SmartCache refresh at expiry**; don't apply the retired stale-first-read model to this run.

## ⏱️ Freshness, expiration, and capacity

<mark>Read freshness</mark> is the maximum age a caller accepts; <mark>retention</mark> determines how long an entry can remain resident. They solve different problems.

| Setting | Checked-in value | Assessment |
|---|---:|---|
| Global `MaxAge` | 31 days (was 7) | Default for calls without a narrower tolerance, including unset `NavIndex`. It didn't control the pictured five-minute article reads; the per-kind tolerances below did. |
| `SmartDocs:Content` | 31 days (was 5 minutes) | Found article and head tolerance. The five-minute value caused the physical reread in the signed-in switch. Changes now evict the article instead. |
| `SmartDocs:Missing` | 31 days (was 30 seconds) | Rechecks negative article records, including route candidates that were absent. An added file evicts its own miss. |
| `SmartDocs:Structure` / `NavLevel` | 31 days each (was 5 minutes) | Listings, nested metadata, and levels. Derived levels still check their earliest source-observation deadline, so a new level build doesn't count as proof of fresh inputs. |
| `SmartDocs:Access` | 31 days (was 30 seconds) | Root-metadata and policy bound, including confirmed absence. It's not the sign-in lifetime. A change to a metadata file evicts its folder's policy entry. |
| Fingerprint reuse | `min(Access, Structure)` = 31 days (was 30 seconds) | Age starts at successful completion; same-generation in-flight work is shared regardless of duration. A change to a metadata path invalidates it. |
| `PublicAssetMaxAgeSeconds` | 300 seconds (new) | Browser lifetime of public raw assets and branding. Server invalidation can't evict a browser copy, so this stays short and independent of server freshness. |
| Sliding expiration | 7 days idle | Retains reusable entries across visits; not a freshness extension. |
| Absolute expiration | 31 days | Upper resident lifetime, even for active entries. A longer read tolerance wouldn't keep an entry resident longer. |
| `SizeLimit` | 64,000,000 estimated units | Capacity decision, not a 64 MB process limit. Full article estimates account for source, response, and rendered strings. |
| Reader prefetch | Disabled | Retain absent convincing first-unseen-branch benefit. Startup and publication handling remain active. |

**The 31-day tolerances are retention-aligned reuse bounds, not a freshness plan.** Managed Blob writes use the durable publication marker, so missed push delivery doesn't prolong stale content or grants until expiry. A missing marker fails closed rather than silently reverting to notification-only correctness. Unmanaged storage writes remain outside this contract.

Before this change, the observed cache cutoffs corroborated the five-minute and 30-second per-read windows; eviction messages corroborated the 31-day absolute setting. After it, validation 03 logged article lookups with a cutoff of *now − 31 days*. The declared local overlay files contain no age, expiration, capacity, or prefetch overrides. **Process/secret overrides and every effective runtime option weren't exhaustively captured**, so checked-in/inherited settings aren't claimed as a complete deployment audit.

Empty `absExpiration` and `sldExpiration` fields in a `GetAsync` log mean the caller supplied no per-operation override. They don't mean inherited expirations are disabled.

`MaxAge` isn't a refresh timer. An idle entry never caused a filesystem read every five minutes, and validation 03 confirmed it: more than five idle minutes produced zero records. **A caller**—navigation, startup, a fingerprint walk, publication reconciliation, or search—must ask for it. Under the old settings, retaining a head for seven days didn't authorize using it under a five-minute read tolerance. Now that tolerance and retention are both 31 days, the remaining reason to reread is an invalidation.

The [derived-level deadline][levels] and [article head/full handling][article] still matter: an old listing can't grant a newly built level a fresh window, and refreshing a head retains a resident full representation but marks it for full-source validation. An unchanged full-source tag can then reuse its rendered bytes.

**No evidence establishes globally optimal expirations.** This run logged no capacity eviction during startup and didn't measure multi-day reuse, occupied units, or the replica memory budget. Raising the limit or reducing the 7-day sliding or 31-day absolute retention would be guesswork.

## 🛠️ Remaining processing and improvement priorities

The priorities below target work that remains after the already-implemented changes. They are proposals, not changes made or measured wins; each is a next step.

| Priority | Candidate | Why it matters and what must stay correct |
|---:|---|---|
| 1 | **Measure true hits with production-like diagnostics before adding caches.** (📌 next steps) | Each entirely fresh request emitted **38 Debug records** while doing no origin work. Request TTFB dominated the resource duration. Debug formatting, sinks, instrumentation, scheduler delays, and shared-machine load remain possible costs; this run doesn't isolate their CPU shares. Use the same corpus with application logging at Warning and separately confirm tracing/sampling settings. |
| 2 | **Reduce cold discovery work and pace it globally.** (📌 next steps) | A cold cache can't reuse unseen keys. Discovery still walks all configured roots, including those not visible to the anonymous browser. Keep authoritative global counts if required, but prioritize reader-visible branches, use a bounded startup budget, or persist a revision-validated lightweight head/manifest index. A count snapshot alone isn't a head cache. Don't omit hidden-space counts from the server's authority model merely to accelerate this reader. |
| 3 | **Batch discovery-time folds and reuse inputs without weakening convergence.** (📌 next steps) | All 146 drain summaries found unchanged counts; 293 cached calls supported 148 builds. Prefer one coordinated fold per completed subtree, with explicit readiness for newly discovered sections and correct root-own totals. Zero-change doesn't mean useless: it can confirm snapshot validity or settle dirty cells. Measure avoided calls/folds, not just changed-count messages. |
| 4 | **Keep whole-space fingerprints separate from policy decisions.** (📌 next steps) | [Connect publication][publisher] can use a verified comparison point immediately and reconcile stale metadata later; cold spaces still need an initial verified digest. Reconciliation is demand-triggered, not an idle timer. Use a navigation revision for the digest rather than deriving it from the lifetime of a reader's access decision. |
| 5 | **Reuse metadata/membership work where its age and authority match.** (📌 next steps) | [Metadata reads][metadata] use the physical adapter. Missing canonical/legacy carriers can cause an extra listing even when another layer already has membership. Share a validated observation only when it satisfies metadata's deadline and canonical-name checks. A listing is valid evidence for a policy refresh only if both observations are covered by the same invalidation. Retire legacy probing only after every configured root passes migration/parity checks. |
| 6 | **Profile small warm-hit costs before optimizing them.** (📌 next steps) | Generation checks scan recorded changed branches under a lock. Metadata hits reconstruct immutable values. A fallback route looks up each earlier candidate before the winner; client level hits rematerialize objects. These are real costs but aren't established as leading costs here. Optimize only after allocation/CPU attribution; preserve one revision, concurrency safety, and reader isolation. |
| 7 | **Split large article payloads only if distributed-byte measurements justify it.** (📌 next steps) | A menu or `304` could transfer a full article on an L1 miss if a distributed store is enabled. A compact head/tag referencing immutable response bytes could help that topology. This run didn't measure Redis transfers; adding a second body cache locally would add joins, eviction recovery, and invalidation complexity without a measured benefit. |

**Keep the current logical split:** one article revision shared by head/source/render/response, routes resolved through those article records, membership separate from metadata, access freshness separate from navigation freshness, and live metrics separate from authored YAML. Consolidate repeated *work*, not unrelated consistency domains.

For the navigation endpoints, a `304` still requires reader filtering, folder projection, JSON serialization, and hashing. Unlike article responses, those bytes are reader-dependent and include live metrics. The newer sibling projection already reuses the fetched parent description. A shared pre-authorized response cache would be the wrong shortcut; a bounded revision-aware serialization optimization would need measured benefit and reader-isolation tests.

## 🧪 Measurement boundaries and acceptance

The investigation is complete as a behavioral analysis with a validated implementation. It isn't the optimization plans' release gate.

- Correlated the supplied screenshots with the startup operation and counted physical-provider work separately from mounted wrappers. (✅ done)
- Tested 18 automatic conditional revisits with exact route/H1 checks, raw samples, and screenshots in the work-item sequence. (✅ done)
- Compared the current source with the original and later plans. Their statuses were updated on November 30 to record the implemented changes; the plans' open deployment gates are unchanged. (✅ done)
- Validated the deferred visibility pass, the zero-read DevTools `404`, and same-space stylesheet reuse in a visible browser ([validation 02][validation-02]). (✅ done)
- Validated change-driven invalidation on a local filesystem host: warm switches, idle time, edits, targeted and full invalidation, malformed requests, and added and deleted articles ([validation 03][validation-03]). (✅ done)
- Validated two Blob-backed hosts with independent caches: the unnotified replica served an edit and denied the revoked fixture reader before any `304`; chain gaps and delayed fills recovered safely, and uncertain markers failed closed ([validation 04][validation-04]). (✅ done)
- Repeat warm, unseen-branch, and invalidation cases on an isolated Release replica with Warning logging and known instrumentation settings; collect three matched batches of at least 100 successful selections per scenario before reporting p95. (📌 next steps)
- Attribute CPU/allocation, gate wait, occupied cache units, eviction reasons, and demand versus startup/reconciliation work. A cache-hit ratio alone isn't an acceptance metric. (📌 next steps)
- Verify real identity-provider reader switches and ticket expiry, deployed Azure/Service Bus/Redis behavior, and mixed-version rollout. Local Blob-emulator edit, revocation, missed-notification, and fill-race cases are complete. (📌 next steps)

The anonymous part of the switch acceptance is met. With an unchanged article and policy, validation 03 measured **zero article or policy origin reads** across warm switches, after more than five idle minutes, and past the former five-minute window. Validation 02 measured **zero** content or policy reads for the DevTools probe and **no CSS refetch** within the same space. An edit reread exactly one file, and a targeted invalidation evicted only the path it named.

The signed-in fixture revocation and missed-notification cases now pass in validation 04. Real identity-provider reader switching and ticket expiry remain open. For a discovery change, require lower head/list/fold counts and complete correct metrics without moving the cost to the first unseen branch.

The initial November 30 browser batches were anonymous, and the original signed-in case is a log reconstruction, not a timed browser replay. Validations 02 and 03 used filesystem content; validation 04 used Blob SDK-backed test hosts and signed-in fixture cookies. None measured deployed multi-node delivery, distributed-cache bytes, long-term capacity, production CPU, or real identity-provider behavior.

## 💡 Conclusion

**Caching reuses unchanged article and policy data; Blob requests additionally verify the publication marker.** The measured article path reuses its representation correctly. The long-running screenshot activity mostly reflected first discovery of a large corpus under verbose diagnostics, not a broken retention policy or repeated rendering. The burst after a page switch came from short read tolerances and from evaluating every space for a DevTools probe.

Both causes are removed. A non-page request no longer evaluates global visibility, the stylesheet stays attached within a space, and read tolerances match the 31-day retention because a change now evicts what it touched. In the local validation, warm switches made zero reads, an edit reread one file, and a full flush cost about 12 reads. None of this increased memory retention, weakened HTTP cache controls for restricted content, or merged article bytes with per-reader permissions.

The durable Blob marker removes correctness dependence on every instance receiving a push. Local tests prove edit visibility and revocation on the unnotified host, with one marker check and no unchanged article/policy reads. Before rollout, initialize each container's marker and upgrade every serving replica. Still open: deployed publish/broker/Redis validation, real identity-provider/session checks, performance measurements, the per-ticket access snapshot, raw-asset reads, bootstrap buffering, live sidebar structure, and cold discovery.

Previous: [Performance improvements and validation][improvements]. This report adds the November 30 evidence and implementation; it doesn't replace that plan's outstanding deployment gates.

## 📚 References

- **[Original navigation analysis][original-analysis] and [optimization plan][original-plan]** 📘 [Repository]. Establish the article-record, scoped-authorization, conditional-response, and measurement contracts.
- **[November 29 performance analysis][previous-analysis] and [later improvements plan][improvements]** 📘 [Repository]. Describe earlier double walks and the subsequent queue, fingerprint, projection, and freshness changes. Their earlier observations shouldn't be attributed unchanged to today's implementation.
- **[November 30 browser validation sequence][validation]** 📘 [Repository]. Preserves the 18 measured selections, exact headings, network observations, and sanitized screenshots.
- **[Page-guard and stylesheet validation][validation-02] and [change-driven invalidation validation][validation-03]** 📘 [Repository]. Record the visible-browser runs, physical-read counts, and screenshots for the implemented changes.
- **[Caching and invalidation architecture][architecture]** 📘 [Repository]. Describes the resulting cache layers, tolerances, and invalidation sources.
- **[Change notifier][notifier], [file watcher][watcher], and [publish change set][change-set]** 📘 [Repository]. Implement the three sources that evict a changed article and its dependent navigation.
- **[Durable revision coordinator][revisions], [publisher helper][publication-script], and [Blob validation][validation-04]** 📘 [Repository]. Define and verify recovery when a replica misses notifications, without another article-body cache.
- **[Cache configuration][settings], [registration][registration], and [freshness options][freshness]** 📘 [Repository]. Distinguish per-read tolerance from inherited retention and capacity.
- **[Request pipeline][pipeline], [route guard][guard], and [space visibility evaluator][visibility]** 📘 [Repository]. Explain why a request for a missing browser resource consulted every configured space.
- **[Sign-in ticket][ticket], [role-provider hook][signin-roles], and [publish invalidation][publish-workflow]** 📘 [Repository]. Define what is already session-scoped and which update notifications the cache can rely on.
- **[HTTP conditional requests](https://www.rfc-editor.org/rfc/rfc9110.html#section-13.1.2)** 📘 [Standard]. Defines conditional validation semantics; a browser's cached Fetch response isn't the raw wire status.
- **Internal provenance companion:** `src/docs/90.00-issues/202611/20261126.02-performance-analysis/03-standard-navigation-performance.analysis.internal.md`, in the configured internal peer. Preserves the concrete local environment, routes, overlay provenance, and trace mapping. No raw logs or original terminal screenshots were published.

[original-analysis]: 01-standard-navigation-optimization.analysis.md
[original-plan]: 01-standard-navigation-optimization.plan.md
[previous-analysis]: 01-standard-navigation-performance.analysis.md
[improvements]: 02-performance-improvements.plan.md
[validation]: _validation/20261130.01-validation-sequence.md
[validation-02]: _validation/20261130.02-validation-sequence.md
[validation-03]: _validation/20261130.03-validation-sequence.md
[validation-04]: _validation/20261130.04-validation-sequence.md
[revisions]: ../../../../Diginsight.SmartDocs.Web/Caching/BlobRevisionCoordinator.cs
[publication-script]: ../../../../../eng/Publish-ContentRevision.ps1
[architecture]: ../../../03.00-architecture/05-caching-and-invalidation.md
[startup]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs#L96
[metrics]: ../../../../Diginsight.SmartDocs.Web/Navigation/FolderMetricsIndex.cs#L271
[article]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L52
[route]: ../../../../Diginsight.SmartDocs.Web/Rendering/RenderedPageProvider.cs#L19
[metadata]: ../../../../Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs#L116
[levels]: ../../../../Diginsight.SmartDocs.Web/Navigation/CachedDynamicNavBuilder.cs#L84
[folders]: ../../../../Diginsight.SmartDocs.Web/Navigation/FolderRecordProvider.cs#L18
[client-nav]: ../../../../Diginsight.SmartDocs.Web.Client/HttpNavProvider.cs#L69
[fingerprint]: ../../../../Diginsight.SmartDocs.Web/Navigation/VisibleMetadataFingerprint.cs#L53
[endpoint]: ../../../../Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs#L91
[authorization]: ../../../../Diginsight.SmartDocs.Web/Authorization/AuthorizingRenderedPageResolver.cs#L22
[publisher]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L321
[settings]: ../../../../Diginsight.SmartDocs.Web/appsettings.json#L123
[registration]: ../../../../Diginsight.SmartDocs.Web/Program.cs#L165
[freshness]: ../../../../Diginsight.SmartDocs.Web/Caching/ContentFreshnessOptions.cs#L24
[pipeline]: ../../../../Diginsight.SmartDocs.Web/Program.cs#L366
[guard]: ../../../../Diginsight.SmartDocs.Web/Endpoints/PageRouteGuard.cs#L69
[visibility]: ../../../../Diginsight.SmartDocs.Web/Authorization/SpaceVisibilityEvaluator.cs#L41
[ticket]: ../../../../Diginsight.SmartDocs.Web/Endpoints/AuthEndpoints.cs#L65
[signin-roles]: ../../../../Diginsight.SmartDocs.Web/Authorization/RoleProviderSignInHook.cs#L34
[raw-assets]: ../../../../Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs#L68
[space-css]: ../../../../Diginsight.SmartDocs.Web.Client/Layout/SpaceStylesheet.razor#L3
[notifier]: ../../../../Diginsight.SmartDocs.Web/Navigation/ContentChangeNotifier.cs#L26
[watcher]: ../../../../Diginsight.SmartDocs.Web/Navigation/FileSystemContentWatcher.cs#L27
[bootstrap]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationBootstrapMiddleware.cs#L15
[change-set]: ../../../../../.github/workflows/03.PublishDocsContent.yml#L230
[publish-workflow]: ../../../../../.github/workflows/03.PublishDocsContent.yml#L369

<!--
article_metadata:
  filename: "03-standard-navigation-performance.analysis.md"
  type: "explanation"
  created: "2026-11-30"
  last_updated: "2026-11-30"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
