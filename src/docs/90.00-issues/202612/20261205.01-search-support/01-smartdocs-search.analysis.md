---
title: "Full-text search for SmartDocs: analysis"
author: "Dario Airoldi"
date: "2026-12-05"
categories: [analysis, search]
description: "Measured index sizes, search scope, request costs, and links to article sections."
---

# Full-text search for SmartDocs: analysis

**Recommendation: build one full-text index per mounted SmartDocs space, not one download for the site.** Build it from published content, independently of whether an article was ever opened or prerendered. Use the top-bar box to search the current space by default, with an explicit **All visible spaces** option. The latter is a global *user experience*, not a global file: the host queries the indexes the reader may see and returns one ranked response.

For a small public space, download its index on the first real search and answer subsequent keystrokes in the browser. For a restricted or large space, query the same prebuilt index on the host and send only matching passages. This separates two decisions that need not have the same answer: **when to index** (before the reader asks) and **where to query** (where the bytes and permissions make sense). No search work belongs on the first-page, login, menu-preload, or article-render path.

The [implementation plan and verification record](./01-smartdocs-search.plan.md#verification-record) tracks the measured deployment gates. **Server search is the configured default**: the existing SmartDocs host queries the static indexes and met the local scoped and federated latency targets. Browser delivery removed warm query traffic, but missed the latency targets on the constrained-client simulation even though the index fit the byte budget. Enable it selectively, not by default. The findings below describe the baseline that motivated the design; the original sizing probe is not a benchmark of the implemented engine.

## Baseline before full-text search

| Surface | Finding and consequence |
|---|---|
| Top bar vs. sidebar | [MainLayout](../../../../Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor) opens [SearchOverlay](../../../../Diginsight.SmartDocs.Web.Client/Layout/SearchOverlay.razor); it displays the query but returns no results. The [sidebar](../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor.cs) already fetches `/_nav/index` on first nonblank input, debounces repaint by 120 ms, matches **label or breadcrumb** within the current scope, and takes 200 leaves. Keep that quick menu filter; it is not article search. |
| Navigation index | [DynamicNavBuilder](../../../../Diginsight.SmartDocs.Web/Navigation/DynamicNavBuilder.cs) walks cached levels from the site root; [NavEndpoints](../../../../Diginsight.SmartDocs.Web/Endpoints/NavEndpoints.cs) filters the resulting leaves for the reader. Leaves contain neither body text nor heading IDs; the walk also skips section nodes as results. A source comment [records 14-16 s for 1,133 articles](../../../../Diginsight.SmartDocs.Web/Caching/ContentFreshnessOptions.cs) for a navigation-index rebuild, **not** a full-text benchmark. Do not grow this response or crawl it and fetch every `/_page`. |
| Rendering, preload, and publication | [RenderedPageProvider](../../../../Diginsight.SmartDocs.Web/Rendering/RenderedPageProvider.cs) reuses cached article records; [navigation warmup/prefetch](../../../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs) warms levels/metrics, and [renderer warmup](../../../../Diginsight.SmartDocs.Web/Rendering/RenderingWarmupService.cs) renders a sample. None guarantees coverage of article bodies. The content publish script already has a validated staging inventory, optional [prerender generator](../../../../../eng/prerender/Program.cs), and a verified ready revision. Reuse that build opportunity, **not** just `.render` files: prerender can be off, selective by size, or populated on demand. |
| Identity and access | A [space](../../../../Diginsight.SmartDocs.Web.Shared/Sites/SpaceRegistry.cs) has an ID, source and mount (root or prefix). A Git repository URL is not a routing, revision, or access boundary. [ReaderAccess](../../../../Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs) and the [access resolver](../../../../Diginsight.SmartDocs.Web/Authorization/AccessRequirementResolver.cs) apply the site default, space floor, and root metadata policy. The [page resolver](../../../../Diginsight.SmartDocs.Web/Authorization/AuthorizingRenderedPageResolver.cs) authorizes the **actual winning content key**, not a guessed route prefix. Search terms, snippets and even existence/counts need the same boundary. |
| Navigation catalog proposal | The [startup catalog plan](../20261203.05-startup-optimization/01-startup-firstaccess-optimization.v2.plan.md) proposes a separate, optional navigation projection. Share its ready-revision and route conventions if built; neither project needs to wait for the other. An ordered list of leaves still is not an inverted index (term to matching sections). |

## How big is a static index?

I measured the working-tree [local documentation space](../../../../Diginsight.SmartDocs.Web/appsettings.devdocs.json) **before adding these two notes**. Each source was rendered with SmartDocs' `p1-markdig-0.45.0.0` pipeline. An in-memory sizing probe split the rendered HTML at H2/H3 IDs and kept one title/intro row per file. Visible text, including ordinary code and tables, was retained; comments, scripts, styles, Mermaid source and the repeated H1 were not. The section ID sequence matched the renderer's TOC on all 68 files.

| Local measurement | Result |
|---|---:|
| Source inventory (including 6 empty files; not a count of discoverable articles) | 68 `.md`, 615,073 bytes |
| Search rows | 68 article/intro + 593 heading sections = **661** |
| Compact UTF-8 JSON `[route, anchor, title, heading, body]` | 590,550 bytes; **172,227** with gzip |
| Searchable SQLite FTS5 database, including stored text for snippets | 1,126,400 bytes; **393,451** with gzip (384 KiB) |
| Distinct terms in that index | 4,704 |

To reproduce the sizing method: sort by space-relative path; use the [renderer](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/MarkdigMarkdownRenderer.cs); strip markup and collapse whitespace within each section. Insert the same rows in `fts5(route UNINDEXED, anchor UNINDEXED, title, heading, body)` with default tokenization, then `optimize`, `VACUUM`, and gzip the serialized file at level 6. The JSON is a **document list**, not a prebuilt word index: its smaller download moves indexing work to the browser. This probe measures neither browser memory/latency nor production visibility, and does not include the client engine or final route/ranking metadata.

There is better scale evidence than this one small checkout. The [prerender investigation](../20261203.02-optimizations/02-prerendering-optimization.analysis.md) reports **3,165 articles / 33.3 MB of source** across eight local roots; one root had 1,429 articles. The multi-space deployment overlay configures seven Blob spaces, while the [scale overlay](../../../../Diginsight.SmartDocs.Web/appsettings.scale.json) targets **100,000 articles in a single space** (a test target, not production inventory). For intuition only, applying this sample's compressed FTS/source ratio to 33.3 MB gives about **21 MB** for one global download, or about 17 seconds of transfer at 10 Mbit/s before parsing. Vocabulary, code density and compression differ by space; that is not a hosted measurement. **Partitioning by space is necessary for this design, but not a guarantee that each partition fits a browser.**

## Options and choice

| Approach | Where it wins | Why use or reject it here |
|---|---|---|
| One MkDocs-style site index | Simple for a small, uniformly public, atomically released site. [MkDocs search](https://www.mkdocs.org/user-guide/configuration/#search) uses Lunr and supports full, section-heading, or title indexing and optional prebuilding. Bootstrap provides the search UI, not the index. | Feasible, but a bad site-wide default: one changed space invalidates everyone's download, and client-side filtering cannot undo disclosure of a restricted word or title. A one-space installation already gets the small-site behavior. |
| Per-space JSON + browser-built Lunr, or serialized Lunr | Few moving parts for small public collections; [prebuilding](https://lunrjs.com/guides/index_prebuilding.html) trades bytes for avoiding index construction on the device. | Useful pilot comparator. A worker keeps work off the UI thread but does not reduce download or heap. A client-only design still needs an answer for restricted, oversized, or multi-space searches. |
| Per-space, term-chunked static search (Pagefind) | [Pagefind](https://pagefind.app/) fetches only index chunks needed by a query and supports [heading sub-results](https://pagefind.app/docs/sub-results/). Attractive for large *public*, read-mostly, statically hosted spaces. | Strong alternative if measurements favor client delivery. SmartDocs publishes Markdown and optional render envelopes, not a complete static HTML site. It would need an indexing adapter and authorization/revision checks on **every** chunk and result fragment. Cold queries can request several chunks; a filter in its UI is not access control. |
| **Per-space prebuilt SQLite FTS5, queried locally or on the host** | One portable file and search semantics for both paths. [FTS5](https://www.sqlite.org/fts5.html) provides term postings, prefix/phrase matches, weighted BM25 and snippets. The [standard .NET bundle](https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/custom-versions) includes FTS5; the [upstream browser build](https://github.com/sqlite/sqlite/blob/master/ext/wasm/GNUmakefile) has an FTS5 build flag. | **Recommended pilot.** Server reads a verified local file, not a Blob per hit. Small public files can run with a lazily loaded SQLite WASM module in a dedicated worker. Costs: an extra browser runtime, whole-file download for local mode, disk per active server generation. Measure all three; server mode remains useful if the worker misses budget. |
| Request-time crawl or separate search service | A managed/server index can support high write rates, many replicas, language analyzers, and sophisticated global ranking. | Never scan Markdown or render on every query. Start with the existing host querying prebuilt files, not a new service. Reconsider a service if measured federation, freshness, replica disk, or ranking requirements exceed the host budget. Do not introduce a second indexer now. |

## What a result points to

The unit of **delivery** is a space; the unit of **matching** is a section; the unit of **display** is an article with its best matching sections. Index words with their section IDs and positions. Do not generate a file per word, a search result per occurrence, or a second copy of the entire body under the article title.

- **Article:** title (front matter, then H1, then navigation label) and text before the first linkable heading point to the canonical article route without a fragment. A page without headings still works. Include real Markdown landing pages, not synthetic Home/space/folder listings.
- **Section:** split on H2/H3 for v1, using `HeadingBlock.GetAttributes().Id` from the **same Markdig pipeline** as the TOC. Group deeper headings, paragraphs, list items, tables, and code with their containing section; preserve inline identifiers, link labels and useful image alt text. Exclude metadata, comments, script/style/diagram source and repeated navigation. Index each visible passage once.
- **Individual point:** show a short, query-centered, plain-text excerpt; navigate to its enclosing heading. Do not invent paragraph numbers, line offsets, or text-fragment URLs. Later, an explicitly authored, unique ID on a rendered point can be a finer target without making all paragraphs part of the URL contract.
- **Real example:** a body-only phrase query for `flattened article index` in the sizing probe found the [HTTP endpoints article](../../../06.00-reference/02-http-endpoints.md), H3 `Navigation`, with the emitted ID `navigation`. In the root-mounted local docs that result opens **`/06.00-reference/02-http-endpoints#navigation`**, not `/_page/...`, a Blob URL, or just `#navigation`. For a prefixed mount, use its actual route base. The [anchor handler](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js) handles fragment-only clicks and initial deep links; test cross-article interactive navigation after rendering, not just reload.

**A route is not a filename with its extension removed.** Generate candidates from the served inventory with the [navigation rules](../../../../Diginsight.SmartDocs.Web/Navigation/DynamicNavBuilder.cs), [front matter](../../../../Diginsight.SmartDocs.Web.Shared/Navigation/FrontMatter.cs), and [page precedence](../../../../Diginsight.SmartDocs.Web.Shared/Services/PageLoader.cs). Omit drafts, `publish: false`, hidden folder subtrees, sidecars, asset/infrastructure trees and generated output. Respect folder collapse, `index`/`overview`/`readme` precedence and root vs. prefixed mounts. Emit one link per winning source; if a short route could render another space's file, use an unambiguous supported article route or omit it with a diagnostic. Do not fall through a hidden winner. Navigation recognizes `.qmd`, but `PageLoader.Candidates` does not probe `.qmd` as a source. Report those files as unsupported rather than advertising broken hits; adding route support is a separate, testable decision.

## How results are ranked

Search ranks **articles**, each represented by its best passage. The order is set by [SearchSql](../../../../Diginsight.SmartDocs.Web.Shared/Search/SearchSql.cs), shared by the host, the browser worker and the precomputed answers for frequent queries.

1. **Tier.** Each tier always precedes the next, whatever the scores:
   - 0: the article title equals the query.
   - 1: a heading equals the query.
   - 2: the article title contains every query term.
   - 3: any other match.
2. **Relevance within a tier.** FTS5 BM25 with weights 12 for the title, 6 for headings and 1 for the body.
3. **Menu position.** That score is multiplied by `1 + 15 / (10 + navOrder)`. `navOrder` is the article's 0-based position in the space's depth-first menu, so the space home is 0. The multiplier is ×2.5 for the first page, ×1.75 at position 10, ×1.375 at 30, ×1.14 at 100, approaching ×1. An earlier page therefore wins between comparable matches, but a later page whose match is more than about 2.5 times stronger still comes first.
4. **Tie-break.** Route, then passage order.

The menu position mirrors [DynamicNavBuilder](../../../../Diginsight.SmartDocs.Web/Navigation/DynamicNavBuilder.cs):
- A folder's `order` (or `nav-order`) metadata comes first, then numeric prefixes, date prefixes (newest first) and alphabetical names.
- A folder's `index`/`readme` comes before its children.
- The navigation ignores a page's front-matter `order`, so search ignores it too.

The position is computed when the index is built, so changing the order requires republishing the space.

**Why both the title tier and the boost?** Measured on a private 322-article product documentation snapshot (2,370 passages), using the placeholder product name `Product Name`:
- **Without either**, `Product Name` ranks Getting Started → Overview **51st of 66**. About 30 security articles have the heading "How Product Name implements it", whose heading weight beats Overview's body mention.
- **A linear menu weight** (positions 40–42) did not help: those security articles sit mid-menu and receive almost the same weight.
- **A decaying boost alone** lifts Overview to **3rd**, but it lets early overview pages outrank articles that are actually about a specific query: System architecture came before Firmware update for `firmware`, and first for `settings`.
- **The title tier** keeps those articles first: `firmware`, `settings`, `security`, `device`, `plugin`, `Host Shell` and `build` each list their title-matching articles first.
- **With the title tier and the boost**, Overview is 3rd for `Product Name`.

The calibration compared shapes and strengths (α 1–3, k = 10). α = 1.5, k = 10 was chosen because α = 1 put Overview only 6th.

## Loading, request frequency, and freshness

Proposed defaults below count **browser-to-host search calls**, not normal page navigation, authentication, or download of the worker's static JS/WASM assets:

| Reader action | Search traffic |
|---|---|
| Login, first page, hydration, article hover, open an empty box, or type fewer than two characters | **0** requests, **0** search bytes. No background index poll. |
| First settled query in one space | After **250 ms** without input: one small authorized manifest GET. For a small public space, one versioned index GET on a cold cache; start the worker only then. For server mode, one query POST instead of downloading an index. |
| Continue typing | Local mode: **0** query requests while the verified generation is current. Server mode: at most **one POST per distinct settled query**, not one per character; cancel superseded work and ignore late responses. Emptying the box cancels immediately. |
| Show more | Return 20 article groups per page with one internal lookahead article, not a hard cap on all matches. Warm local paging makes **0** query requests; server/global paging makes **one POST per click**, reauthorizing the selected spaces. A changed query, reader or generation restarts the search instead of appending incompatible pages. Display a shown count until exhausted, not a misleading total of twenty. |
| All visible spaces (also the default on the generated site home) | **One POST per settled query**. The host determines visible spaces, queries them with bounded parallelism, and merges article groups. No browser fan-out or download of all spaces. In a root-mounted article space, default to that space, not all spaces. |
| Reopen, resume, change reader/space, receive a relevant change, or lose the hub connection | Revalidate on the **next eligible search**, once per scope/open; coalesce concurrent requests. Same verified representation can return `304`. While a dialog stays active, expire local verification after **60 s** and check on next use, not on a timer. Drop stale hits immediately on identity/policy change. No idle polling. |

Start with these **pilot limits**, not article-count cutoffs: local mode only for a currently public space, at most **1 MiB compressed cold transfer including the engine**, **8 MiB decoded index**, and **32 MiB incremental worker memory** on the reference device. Otherwise use the host. Restricted spaces use server search even if small: sending someone every article in one reusable file is a different disclosure than returning twenty hits. Never use a public immutable URL for a space whose policy can change; bytes already delivered cannot be recalled.

For managed Blob, generate from the verified publication, serve only the **exact ready revision**, and let publication/invalidation retire it. All service files of a space live under one reserved root folder, `.smartdocs/` (`revision.json`, `search/v1/`, `render/`), defined in [StorageLayout](../../../../Diginsight.SmartDocs.Web/ContentSources/StorageLayout.cs). The [plan](01-smartdocs-search.plan.md) covers the migration from the earlier `_smartdocs/` and `.render/` folders. A warm server query may still need a conditional **marker/policy** check per participating space; `304` saves bytes, not a round trip. Cache the verified read-only database per space/generation locally at each replica with a disk budget, not per reader or per query. No article-list, body, or snippet fetch from storage per match. For FileSystem, use the same generator with a local snapshot and rebuild on coalesced changes, not on startup or each keypress. The plan covers incomplete publications, missed notifications and watcher-disabled sources.

**Review decision:** approve the per-space boundary, section links, public-only client delivery, and server-side federation first. Treat the engine choice and client cutoff as measurable: ship the server path first, enable local querying when the browser pilot passes, and keep chunked static search as the alternative for a demonstrably large public workload.

## 📚 References

- `src/docs/90.00-issues/202612/20261205.01-search-support/01-smartdocs-search.analysis.internal.md` — the original text with the real space names, local paths and environment identifiers.
