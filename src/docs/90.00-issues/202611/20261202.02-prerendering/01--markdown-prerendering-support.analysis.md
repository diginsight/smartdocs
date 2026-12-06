---
title: "Markdown prerendering: what a cache miss really costs"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [performance, caching, rendering, publishing]
description: "How SmartDocs loads, renders, and caches articles, what a cache miss costs when measured, and whether deploy-time _render renditions, runtime write-back, and search are worth building."
publish: false
---

# Markdown prerendering: what a cache miss really costs

**Does it make sense?** Keeping a rendered copy outside the process is sound in principle: it would survive restarts and could be shared by replicas. The form proposed doesn't fit as written. The server never serves bare HTML. A page is a JSON representation (HTML fragment, title, table of contents, word count) with an entity tag over its exact bytes, and every relative link inside it is rewritten for the **mount point** of its space. Writing renditions back from the host would also give reader hosts write access to published content and collide with the publisher's prune and alignment checks.

**Is it a valuable optimization for cache misses?** Not on the evidence. The production renderer turned 6,449 real articles (79 MB from 11 corpora) into pages in a median **0.14 ms**, p99 **3.05 ms**, and at most **22.3 ms** per article; rendering all of them once took **2.2 s** of CPU. A stored rendition must still be read from storage and checked against its source, so a miss keeps its storage round trip and adds a second read of an artifact about 1.7 times the size of the Markdown. The only sizeable render cost, about **0.2 s for the first render in a fresh process**, is paid once per process, not once per article.

**Can it be built into retrieval and `01-Deploy-Docs.ps1`?** Yes, with constraints. The generator must be the host's own .NET renderer, not PowerShell. Renditions must be JSON bound to the source hash, the renderer version, and the mount. The publisher must manage them as ordinary manifest entries. The [plan][plan] builds this **behind a measurement gate**: it first proves on a deployed host that rendering is a material share of a miss.

**Would it enable search?** Rendered HTML isn't what search needs; an index is. The top-bar search is a placeholder today, and any index has to respect space access and articles hidden with `publish: false`.

## 📚 Table of contents

- [🔀 How an article is loaded, rendered, and cached](#how-an-article-is-loaded-rendered-and-cached)
- [📏 What a miss costs, measured](#what-a-miss-costs-measured)
- [🧩 Why bare HTML siblings don't fit](#why-bare-html-siblings-dont-fit)
- [✍️ Writing renditions back at runtime](#writing-renditions-back-at-runtime)
- [🚚 Generating renditions at deploy time](#generating-renditions-at-deploy-time)
- [🔎 What search actually needs](#what-search-actually-needs)
- [⚖️ Options compared](#options-compared)
- [❓ Is the request actionable as stated](#is-the-request-actionable-as-stated)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🔀 How an article is loaded, rendered, and cached

Two request paths reach the same code. A full page load (a deep link or a refresh) prerenders [`ContentView`][view] on the server through `PageLoader`. Navigation inside the WebAssembly client asks the server for `/_page/{route}` and receives JSON; [the client][client] doesn't fetch or render Markdown on that path. Both paths resolve the page through the same server types:

1. **Route to candidates.** [`PageLoader.Candidates`][loader] maps `/a/b` to `a/b.md`, `a/b/index.md`, `a/b/overview.md`, `a/b/readme.md`, and `a/b/README.md`. The [rendered-page provider][provider] tries them in that order, one cached record per file.
2. **One record per article.** [`CachedContentSource`][article-record] keeps one SmartCache entry per Markdown key (`article-v2`). The [record][record] holds the source bytes and their ETag, the parsed head, the `RenderedPage`, the serialized response bytes, and a SHA-256 response ETag. Menus may fill a head-only record; a page promotes it to a full one.
3. **A miss.** For a Blob space the [coordinated cache][coordinated] first [verifies the publication marker][verify]: a conditional read of `_smartdocs/revision.json`, shared per space within a request, whose revision becomes part of the cache key. [The build][build] then downloads the Markdown, parses its head, [renders it][render-call], serializes the page, and hashes the bytes.
4. **Revalidation.** When a full record is already resident, the build sends a conditional request with the stored ETag. If the source is unchanged, the existing render is [reused as is][reuse]; only a changed source is rendered again.
5. **Authorization.** Only once a record exists does the [authorizing resolver][authorize] check whether the reader may see the space that owns the winning file; a hidden page answers exactly like a missing one. The [`/_page` endpoint][page-endpoint] then returns the stored bytes, or a bodyless `304`, as `private, no-cache`.
6. **Freshness.** Entries stay until a change notification drops their branch: the publisher's `POST /_nav/invalidate`, the durable revision marker, or the filesystem watcher. The [31-day tolerance][tolerance] is a fallback for a lost notification, not a refresh timer.

[The renderer][renderer] builds one Markdig pipeline (advanced extensions, automatic heading identifiers, YAML front matter, Mermaid) and [rewrites relative URLs][rewrite] against the file's directory **as mounted in the site**. A relative Markdown link becomes the absolute route `/<mount>/<path>`, and an image or other asset becomes `/_content/<mount>/<path>`. The same Markdown therefore renders differently when its space is mounted under another [route base][route-base].

The cache is in-process SmartCache. An optional [Redis passive store][redis] and optional Service Bus invalidations exist, and neither is configured by default. Menus, folder counts, and the [startup walk][warmup] read listings and heads; none of them renders an article.

| Work on a `/_page` request | Cache hit | Cache miss |
|---|---|---|
| Publication marker check (Blob spaces) | Conditional read, shared per request | Same |
| Source read | None | One download, or a conditional one when a record is resident |
| Render, serialize, and hash | None | Once, unless revalidation proves the source unchanged |
| Access check on the winning file | Yes | Yes |
| Response | Stored bytes or `304` | Stored bytes |

## 📏 What a miss costs, measured

**Method.** On December 2 a scratch harness drove the production `MarkdigMarkdownRenderer` exactly as the article build does: render, serialize to response bytes, SHA-256. It also timed the step a stored rendition would add instead: deserializing those bytes. The inputs were the 11 local content roots that the development configuration overlays declare as `FileSystem:RootPath` with at least 100 Markdown files: this repository's documentation, the public and internal learning hubs, six product documentation spaces, and one project space. Dot-prefixed and build-output folders were skipped. Each article was rendered once to warm up and then three times; the figures use each article's median. It was a Release build on .NET 10.0.15 with workstation GC, on a 16-core laptop (Intel Core Ultra 7 165H). No storage, network, or host was involved.

| Per article, 6,449 articles (79.3 MB) | p50 | p90 | p99 | Max |
|---|---:|---:|---:|---:|
| Render | 0.14 ms | 0.83 ms | 3.05 ms | 22.31 ms |
| Serialize and hash the response | 0.03 ms | — | 0.48 ms | — |
| Deserialize stored response bytes | 0.03 ms | — | 0.64 ms | — |

| Source size | Articles | Render p50 | Render p99 | Render max |
|---|---:|---:|---:|---:|
| Under 4 KB | 2,321 | 0.04 ms | 0.50 ms | 1.40 ms |
| 4–16 KB | 2,816 | 0.16 ms | 1.89 ms | 4.13 ms |
| 16–64 KB | 1,143 | 0.65 ms | 4.27 ms | 8.76 ms |
| 64–256 KB | 163 | 1.92 ms | 14.56 ms | 22.31 ms |
| 256 KB and over | 6 | 4.99 ms | 7.38 ms | 7.38 ms |

- Rendering every article once took **2.21 s** of single-threaded CPU. A render allocated a median 111 KB.
- The serialized response was **1.69 times** the Markdown size overall (1.54–2.15 per corpus). That's the storage and transfer a stored rendition adds.
- The median render per corpus ranged from 0.02 to 1.41 ms. This repository's long issue analyses were the slowest corpus; its largest file (181 KB) took 22.3 ms in this run and 18.7 ms in a repeat.
- **Cold:** in five fresh processes each, the first render took 194–236 ms for a 10 KB article and 213–244 ms for the 181 KB one. The first serialization and hash took 30–40 ms; the first deserialization took 7–11 ms. That's one-time initialization, independent of article size.

**What this means for a miss.**

- **The render is a small part of what surrounds it.** Every Blob read is a network request, and for small objects its latency is dominated by request handling rather than size ([Azure guidance][blob-latency]). A miss already performs a marker check and a source read. On a local Development host, a `/_page` request that read and rendered a 2,732-word article took **213 ms** on the server, and one that served a cached 453-word article took **183 ms** ([navigation analysis][nav-analysis]). A render of that size is under a millisecond on the laptop.
- **The deployed CPU is slower and shared.** A shared App Service core was [recorded][cpucost] spending 45–51 CPU-seconds per minute on the startup walk. Even assuming a 5× slowdown—an assumption, not a measurement—the p99 render stays near 15 ms. The plan's gate measures exactly this on a deployed host instead of assuming it.
- **A rendition doesn't remove the round trip.** The cache record needs the source bytes and their ETag, so a correct read path still reads the source and validates the rendition against it. What it removes is CPU: render plus serialization minus deserialization, about 0.1 ms at the median and 2–3 ms at p99. What it adds is a second read and about 1.7 times the Markdown in storage.
- **Where rendering does show.** The 2.6% of articles above 64 KB reach 15 ms at p99, and the first render in each process costs about 0.2 s. Rendering one small page in the background at startup absorbs the second far more cheaply than a store of artifacts.

The [earlier cold-navigation analysis][prior-analysis] reached the same rule from the other side—"prerender only for measured render cost"—and its plan gated a page-representation trial on profiling. This measurement is that profile, taken offline.

## 🧩 Why bare HTML siblings don't fit

- **HTML alone isn't the response.** `/_page` sends the serialized `RenderedPage`—HTML, title, table of contents, word count—with an ETag over those exact bytes, and a full page load needs the same object to prerender and hydrate. A `.html` file would force the title and contents to be parsed again, or a second file. Store the page representation as JSON, with provenance.
- **The output depends on the mount.** Links carry the route base of the space. A rendition produced for one route base is wrong under another, so it must record the base it was rendered for and be ignored on any mismatch.
- **The renderer has a version.** Markdig is referenced as [`0.*`][markdig-ref], pinned only by the lock file, and the pipeline and URL rules change with the code. A rendition must carry a renderer identity, and a host with a different identity must render again.
- **It must never be served raw.** `/_content/{**key}` [returns any key the reader may see][raw-endpoint] with its stored content type. A `.html` blob there would become a same-origin document outside the application shell. Today only `_smartdocs` segments are [refused][guard]. Rendition keys need the treatment that metadata carriers already get: [the mounted source][carrier] reads them internally and never returns them as content.
- **Menus are already safe.** `_`-prefixed names are [excluded at every depth][exclude], and discovery and counts walk menu levels, so a `_render` folder never becomes a menu entry or an article count. A Blob listing returns one extra `_render/` prefix per folder, which is negligible.
- **Publishers must own the files.** The internal publisher mirrors its source: anything remote outside its manifest is pruned as stale, except the `_smartdocs/` namespace, and after the prune it fails the publication if unexpected files remain. The public workflow [sweeps the same way][public-workflow]. A `_render` file no publisher produced is deleted at the next publish. If one appears between the prune and the verification, that publication stays blocked until it's rerun, and Blob readers answer `503` while the marker [isn't ready][not-ready].
- **Filesystem spaces would loop.** The [watcher][watcher] ignores only dot-prefixed segments. A host writing `_render` files into a watched content root would invalidate the folder's ancestors, the site root, and the flat index on every write, and would leave `_render` folders in authors' working trees.

## ✍️ Writing renditions back at runtime

- **It changes the trust model.** Deployed hosts are recorded as holding only a read-only blob data role ([Storage Blob Data Reader][storage-roles]), and the publication marker is ["written by publishers, never by reader hosts"][marker]. Writing back into the content container would let any host alter published content. If write-back is ever needed, it belongs in a separate render store with a write role scoped to that store alone.
- **Correctness needs conditions.** Two replicas can render the same miss, and a render of the old source can land after a newer publication. Every write must be conditional and carry the source hash, and every read must verify it. The protection is the same as for deploy-time renditions; only the writer is less trusted.
- **The payoff is the smallest of all.** Write-back helps only the *next* miss of the same article, on another replica or after a restart. It saves about 0.1 ms of CPU there, while costing a write per first render and a read per later miss. SmartDocs already supports a shared store that keeps the **whole** article record—source, render, and response bytes—across replicas: the optional Redis passive store. It removes the render and the source read on a cross-replica miss, with no new storage format and no write access to content.

For these reasons the [plan][plan] parks write-back and states when to reconsider it.

## 🚚 Generating renditions at deploy time

`01-Deploy-Docs.ps1`, in the internal peer repository, reads the environment's official configuration overlay for its Blob destinations, resolves each space's local source, and runs `Publish-SpaceContent.ps1` once per space. The publisher walks the source tree and compares it with the container by length and MD5. It then takes a lease and marks the revision as publishing, uploads (access policy first), prunes, re-verifies both the source and the container, commits the marker as ready, and posts the invalidation.

- **Where generation fits.** Between the source walk and the comparison. A .NET command built from this repository runs the shared renderer over the publisher's Markdown, using the space's `RouteBase` from the same overlay, and writes `<folder>/_render/<file>.json` to a temporary folder. The publisher adds those files to its manifest, so they're uploaded, verified, and pruned like any other file and become visible atomically with their sources when the marker turns ready. When the switch is off, the next publish prunes them and the host renders as it does today, which is always correct.
- **Two publisher adjustments.** The verification step counts the source tree against the manifest, so generated entries must be tracked apart from source entries. And a source tree must never contribute a `_render` folder of its own: today `_`-prefixed folders are excluded only at the source root.
- **Version alignment.** The generator must come from the same public commit the host runs. Otherwise the host rejects every rendition by renderer identity and renders as today—safe, but useless. The publisher should log the identity it used, and the host should count accepted and rejected renditions.
- **One publisher per container.** Content repositories can carry their own publish workflows; this repository's docs space and the Learning Hub's public space do. Their sweeps would delete renditions that another publisher generated for the same container.
- **Cost.** Rendering a 1,568-article space took 0.37 s of laptop CPU. A full deploy uploads about 1.7 times its Markdown again as renditions; an incremental one uploads renditions only for changed articles.

## 🔎 What search actually needs

- **Today.** The top-bar overlay is a [placeholder][search] ("Search is being wired to the server"). The sidebar filter matches menu titles, and the flat navigation index (`nav-index`) serves that filter and previous/next links.
- **The MkDocs model.** The build writes one search index for the whole site, and the browser searches it with lunr ([Material for MkDocs][mkdocs-search]). SmartDocs decides visibility per space at request time, so one site-wide browser index would hand restricted spaces' text to every reader. It must also leave out articles hidden with `publish: false` or `draft: true`, which menus [hide][hidden] but URLs still reach.
- **Renditions aren't the prerequisite.** Extracting text from Markdown costs about what rendering does, under a millisecond per article. A per-space index can be built at publish time or on the server from change notifications, without renditions.
- **Recommendation.** Search is a separate feature: index format, ranking, per-space filtering, hidden-article exclusion, and incremental updates each need their own design.

## ⚖️ Options compared

| Option | Removes render on a miss | Removes the storage read on a miss | Needs write access to content | Publisher changes | Disposition |
|---|---|---|---|---|---|
| `O1-dynamic` — keep rendering on demand | No (0.14 ms median) | No | No | No | Default unless the gate shows rendering matters |
| `O2-startup-render` — render one small page in the background at startup | The ~0.2 s first-render initialization, once per process | No | No | No | Parked in the plan; cheapest fix for the only sizeable render cost |
| `O3-redis-store` — enable the existing Redis passive store | Yes, for records any replica built | Yes | No | No | Parked in the plan; an environment decision |
| `O4-deploy-renditions` — publisher-generated JSON renditions, flag-gated read | Yes, for published spaces | No; adds one parallel read | No | Yes, internal publisher | The plan's gated trial |
| `O5-write-back` — O4 plus host write-back | Yes, eventually everywhere | No; adds reads and writes | Yes | Yes | Parked |
| `O6-html-siblings` — bare `_render/*.html` as proposed | Partly; title and contents need another parse | No | Depends on the writer | Yes | Closed: doesn't carry the page contract |

## ❓ Is the request actionable as stated

The intent is clear: make misses cheaper, generate renditions optionally at deploy time, fall back to host-written renditions, and open the way to search. It wasn't actionable as written, because the points below were undecided. The owner wasn't available to choose, so the [plan][plan] records pragmatic choices as decisions to confirm in review.

| Question | What the evidence says | Decision in the plan |
|---|---|---|
| Is the gain worth building? | Rendering is a small share of a miss on this corpus | `D1-gated-trial`: measure on a deployed host first |
| What is stored? | `/_page` returns a JSON page with an ETag | JSON page representation plus provenance, not HTML |
| What makes a rendition valid? | Output depends on source, renderer, and mount | Source MD5 and length, renderer identity, route base, schema |
| Where do renditions live? | The publisher manifest gives upload, verification, pruning, and atomic visibility | `D3-per-folder-json`: `<folder>/_render/<file>.json` |
| Do hosts write back? | Trust model, publisher conflicts, smallest payoff | `D2-no-write-back` (parked) |
| Which publishers? | The request names `01-Deploy-Docs.ps1` | `D4-internal-publisher-only` |
| Is search in scope? | Search needs an index with access filtering | `D5-search-separate` |

## 💡 Conclusion

Persisting renders isn't wrong, but on this corpus the render is the cheapest part of a miss. Build renditions only if a deployed measurement says otherwise, keep hosts read-only, and treat search as a feature of its own. Previous: [cold-navigation analysis][prior-analysis]. Next: [prerendering plan][plan]. Out-of-scope findings from this investigation are recorded on the [signals page][signals].

## 📚 References

- **[Article record][record], [miss build][build], [renderer][renderer], and [URL rewriting][rewrite]** 📘 [Repository]. These define what a miss does and why its output depends on the mount.
- **[Publication marker][marker], [key guard][guard], [metadata carrier refusal][carrier], and [watcher][watcher]** 📘 [Repository]. These set the constraints any stored rendition must respect.
- **[Cold-navigation analysis][prior-analysis], [its plan][prior-plan], and [navigation analysis][nav-analysis]** 📘 [Repository]. The earlier page-representation proposal and the local request timings this page compares against.

**[Latency in Blob storage](https://learn.microsoft.com/azure/storage/blobs/storage-blobs-latency)** 📘 [Official]  
Explains end-to-end versus server latency for Blob operations and why small reads are dominated by request handling. Use it to reason about the cost of an extra read on a miss.

**[Azure built-in roles for Storage](https://learn.microsoft.com/azure/role-based-access-control/built-in-roles/storage)** 📘 [Official]  
Lists the data actions of Storage Blob Data Reader and Storage Blob Data Contributor. Use it to see exactly what a host would gain if it were allowed to write back.

**[Search: better, faster, smaller](https://squidfunk.github.io/mkdocs-material/blog/2021/09/13/search-better-faster-smaller/)** 📗 [Verified Community]  
The Material for MkDocs team describes how the built-in search plugin builds one index at build time and how the browser searches it with lunr. Use it as the reference model the request mentions, and as the contrast with per-space access.

### Internal sources

Not resolvable from this repository; listed for provenance.

- **`src/docs/90.00-issues/202611/20261202.02-prerendering/01--markdown-prerendering-support.analysis.internal.md`** — which local roots the eleven measured corpora are, per-corpus results as printed, the commands as executed, the harness source, the recorded role-assignment evidence with real scopes, and line anchors in the internal publisher.

[view]: ../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L53
[client]: ../../../../Diginsight.SmartDocs.Web.Client/HttpContentSource.cs#L21
[loader]: ../../../../Diginsight.SmartDocs.Web.Shared/Services/PageLoader.cs#L64
[provider]: ../../../../Diginsight.SmartDocs.Web/Rendering/RenderedPageProvider.cs#L19
[article-record]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L52
[record]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L274
[build]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L67
[render-call]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L100
[reuse]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L90
[coordinated]: ../../../../Diginsight.SmartDocs.Web/Caching/CoordinatedSmartCache.cs#L34
[verify]: ../../../../Diginsight.SmartDocs.Web/Caching/BlobRevisionCoordinator.cs#L24
[not-ready]: ../../../../Diginsight.SmartDocs.Web/Caching/BlobRevisionCoordinator.cs#L97
[marker]: ../../../../Diginsight.SmartDocs.Web/Caching/BlobPublication.cs#L9
[authorize]: ../../../../Diginsight.SmartDocs.Web/Authorization/AuthorizingRenderedPageResolver.cs#L42
[page-endpoint]: ../../../../Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs#L92
[raw-endpoint]: ../../../../Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs#L39
[tolerance]: ../../../../Diginsight.SmartDocs.Web/Caching/ContentFreshnessOptions.cs#L24
[renderer]: ../../../../Diginsight.SmartDocs.Web.Shared/Rendering/MarkdigMarkdownRenderer.cs#L20
[rewrite]: ../../../../Diginsight.SmartDocs.Web.Shared/Rendering/MarkdigMarkdownRenderer.cs#L142
[markdig-ref]: ../../../../Diginsight.SmartDocs.Web.Shared/Diginsight.SmartDocs.Web.Shared.csproj#L21
[route-base]: ../../../../Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs#L306
[guard]: ../../../../Diginsight.SmartDocs.Web/ContentSources/ContentKeyGuard.cs#L34
[carrier]: ../../../../Diginsight.SmartDocs.Web/ContentSources/SpaceMountedContentSource.cs#L42
[exclude]: ../../../../Diginsight.SmartDocs.Web.Shared/Navigation/NavRules.cs#L98
[watcher]: ../../../../Diginsight.SmartDocs.Web/Navigation/FileSystemContentWatcher.cs#L174
[redis]: ../../../../Diginsight.SmartDocs.Web/Program.cs#L204
[warmup]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs#L14
[hidden]: ../../../../Diginsight.SmartDocs.Web.Shared/Navigation/FrontMatter.cs#L13
[search]: ../../../../Diginsight.SmartDocs.Web.Client/Layout/SearchOverlay.razor#L23
[public-workflow]: ../../../../../.github/workflows/03.PublishDocsContent.yml#L337
[cpucost]: ../../../../../scripts/Smartdocs.Local.CpuCost.ps1
[nav-analysis]: ../20261202.01-performanceanalysis/03-optimize-navigation.analysis.md#signed-in-browser-replay
[prior-analysis]: ../20261126.02-performance-analysis/05.02-advanced-optimization-startup-&-cold-nav.analysis.md#when-to-render-articles-at-upload
[prior-plan]: ../20261126.02-performance-analysis/05.02-advanced-optimization-startup-&-cold-nav.plan.md
[plan]: 01--markdown-prerendering-support.plan.md
[signals]: 02-signals.md
[blob-latency]: https://learn.microsoft.com/azure/storage/blobs/storage-blobs-latency
[storage-roles]: https://learn.microsoft.com/azure/role-based-access-control/built-in-roles/storage
[mkdocs-search]: https://squidfunk.github.io/mkdocs-material/blog/2021/09/13/search-better-faster-smaller/

<!--
article_metadata:
  filename: "01--markdown-prerendering-support.analysis.md"
  type: "explanation"
  created: "2026-12-02"
  last_updated: "2026-12-02"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
