---
title: "Full refresh versus a hydrated article switch"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [performance, navigation, caching]
description: "Traces the same deep article through a full refresh and a warm browser selection, separating authorization, prerender, origin reads, and client work."
publish: false
---

# Full refresh versus a hydrated article switch

**The same article produced 7,334 ms of server trace activity on Refresh and 215 ms on a warm link selection. Neither request touched the filesystem.** Refresh rebuilt the personalized document and menus. The link selection resolved one current, authorized article representation. Making the article cache bigger wouldn't remove the measured refresh work.

## 📚 Table of contents

- [🧭 Signed-in browser replay](#signed-in-browser-replay)
- [📄 What a full refresh pays for](#what-a-full-refresh-pays-for)
- [🔗 What an article switch pays for](#what-an-article-switch-pays-for)
- [🔬 What the evidence supports](#what-the-evidence-supports)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🧭 Signed-in browser replay

December 2, existing Edge tab and running Development host, ordinary Refresh button, normal cache, no restart. Times are UTC. A **trace envelope** is the interval from first to last tagged server record on that request. It excludes browser work and isn't necessarily the complete HTTP exchange. Each row is one observation, not a percentile.

| Action and trace start | Visible result | Server trace envelope | Work attributable to the request |
|---|---|---:|---|
| Refresh site home, 18:47:37.043 | Same home and 1,798-article total | 4,164 ms | 15 standalone folder calls, 14 space resolutions, 46 cache hits, zero filesystem calls. |
| Site home → first article, 18:50:28.468 | Space sidebar, correct title, 453 words | 508 ms | One page endpoint (481 ms); one filesystem get when promoting an article head to a full record. |
| First → sibling, 18:50:56.422 | Sibling title, 2,732 words | 241 ms | One page endpoint (213 ms), one filesystem get. A **separate** neighboring-level trace started at 18:50:56.707 and lasted 171 ms; don't add it to the article duration. |
| Sibling → first article, 18:52:04.969 | Original title and 453 words restored | 215 ms | One page endpoint (183 ms), one owning-space evaluation, two cache hits, **zero** filesystem calls. |
| Refresh that deep article, 18:55:35.884 | Same title, expanded containing section, 453 words, total 1,798 | 7,334 ms | 44 standalone folder calls, 50 cached level reads, 14 space resolutions, 75 cache hits, **zero** filesystem calls. |

These December observations didn't capture wire status, transferred bytes, click-to-paint, or a switch between two distinct mounted spaces. Zero reads do **not** prove a `304`. The [November Release replay][release] verified bodyless wire `304` responses for authorized readers; after access was revoked the old validator got **`403`, no body, and no ETag**. Across profiles it measured 1,500 selections. Quiet median batch p95 moved **683.4 → 337.2 ms**, within the 351.6 ms control spread; with a connecting reader, **606.4 → 301.5 ms** exceeded the 157.3 ms control spread. The second result supports the previous change; neither number is a December or production p95.

## 📄 What a full refresh pays for

The [route guard][guard] checks the actual route before constructing a component page. A successful entry needs all visible spaces for its shell; a rejected entry doesn't. On the home refresh the guard's status calculation took **871 ms**. The [bootstrap middleware][bootstrap] then wrapped **3,262 ms**, including the **2,014 ms** server nav-provider call. On the deep refresh it wrapped **6,375 ms**. These spans are nested; they do **not** attribute six seconds to serialization.

Two repeated operations are identifiable. First, the server retrieves menu levels and folder projections repeatedly ([sidebar evidence][sidebar]). Second, [ReaderAccess][reader] holds separate tasks for point checks and for all-space visibility. Both document traces resolved the same seven space policies **twice**: one global pass and seven point evaluations. The physical files were hot; composing the verdicts, searching lists, and emitting diagnostics still took work.

There is a separate **allocation and time-to-first-byte hypothesis**. For GETs that reach it, the middleware bypasses `/_page` and `/_nav`, but otherwise swaps in a memory stream *before* it knows whether the response needs a bootstrap. For successful HTML it decodes the document, serializes [page, levels, records, site, and reader state][boot-state], inserts JSON, and encodes the whole document again. A rendered article appears in the markup and in the serialized page used for hydration. Other responses are copied through the buffer. This grows with document and bootstrap size; the trace didn't measure bytes, allocation volume, or the savings from eliminating a copy. The personalized document is deliberately `private, no-store`.

## 🔗 What an article switch pays for

Hydration adopts the initial page and nav state. On a normal subsequent selection the [client resolver][client] requests `/_page/{route}`. The [server resolver][resolver] tries candidate files in precedence order through **one article record per source**, not a second route cache. A [full article record][record] contains source, parsed head, rendered page, exact response bytes, and ETag. A head-only hit may still need a full get; a resident complete record doesn't require another Markdown render.

The [authorization wrapper][authorized] checks the winning file, not just the requested URL. Only then may the [endpoint][endpoint] return a private revalidated response (`200` or bodyless `304`). A visible section without a page returns `204`; `401`, `403`, `404`, or `503` can send the browser to the host's branded document. Blob-backed content additionally [verifies publication revision][revision]. A filesystem hit isn't evidence for zero Blob transactions.

November also moved freshness toward **change-driven invalidation**. The [31-day default][freshness] is a tolerance when an entry is read, not a timer that re-reads the site. The [filesystem validation][fs-test] saw one article read on the first switch after an edit and none on the four following switches. The Release fixture's cache budget was in estimated units, not process megabytes; neither this replay nor a cache-hit count justifies raising it.

The [content component][view] builds breadcrumbs from ancestor levels and resolves neighbors in the background, bounded to the space. Ordinary selections don't require a flat index or a new connection. [Same-space stylesheet reuse][styles] is already implemented. One remaining correctness risk is rapid switching: neighbors check the requested route after awaiting, but the main page, persisted route, trail, and footer don't share a latest-request check. A slower earlier completion could overwrite a later selection. The sequential live replay **didn't** reproduce that race.

## 🔬 What the evidence supports

A supporting static scan covered 11 hot-path files: the startup service, metrics index, level builder, server nav provider, bootstrap middleware, change publisher, metadata fingerprint, browser nav provider, hub client, content component, and nav stats. Counts below are matching **non-comment source lines**, not samples or allocations.

| Scan check | Result |
|---|---|
| Blocking and scheduling | 4 `.Result` matches: three tuple-member lines and one task already guarded by `IsCompletedSuccessfully`; 0 `.Wait`/`.GetResult` lines. One `Task.Run`, three `Task.WhenAll`, one `WhenAllAsync`. No demonstrated blocked request thread. |
| Strings and I/O | 12 `.Replace` lines; 0 `.Substring`, default literal `IndexOf`/`StartsWith`/`EndsWith`/`Contains`, culture-sensitive case conversions, `params`, or string-growth `+=`. One whole-response `MemoryStream`, one `ReadToEndAsync`, and one non-HTML `CopyToAsync` in the middleware. |
| Collections and structure | 17 `Select`/`Where`/`OrderBy`/`GroupBy` lines, one `All`/`Any`, seven `ToList`, and 15 explicit `new List`/`new Dictionary` lines. Of 13 matched nonstatic class declarations, 12 were sealed, one was a partial component. No static readonly mutable dictionary, `IEquatable` declaration, regex declaration, `stackalloc`, per-call `new HttpClient`, or `new JsonSerializerOptions` match. |

| Severity in this path | Findings | Basis |
|---|---:|---|
| Moderate | 2 | Repeated folder projections and duplicate space evaluation have measured work counts. |
| Investigate | 2 | Document buffering has no allocation profile yet; stale route completion has no failing timing test yet. |
| Critical | 0 established | In particular, the four `.Result` matches aren't evidence of sync-over-async blocking. |

Blanket LINQ replacements or sealing a UI component wouldn't address these findings. This AI-assisted scan can miss costs or suggest false positives; compare real profiles and review correctness before changing production.

## 💡 Conclusion

First remove the repeated work on a **document**. For a **switch**, preserve the existing one-request contract and make late responses harmless. Previous: [sidebar analysis][sidebar]. Next: [navigation plan][plan] and [status analysis](04-optimize-statusinformation.analysis.md).

## 📚 References

- **[Route guard][guard], [reader visibility][reader], and [bootstrap middleware][bootstrap]** 📘 [Repository]. These explain what runs for a document but not an ordinary accepted article GET.
- **[Article record][record], [authorization wrapper][authorized], [page endpoint][endpoint], and [content component][view]** 📘 [Repository]. These establish the winning source, validator, and ownership of the displayed article.
- **[Release replay][release], [stylesheet validation][styles], and [two-replica Blob recovery][replicas]** 📘 [Repository]. These supply controls that the December session didn't exercise.

[guard]: ../../../../Diginsight.SmartDocs.Web/Endpoints/PageRouteGuard.cs#L45
[bootstrap]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationBootstrapMiddleware.cs#L23
[boot-state]: ../../../../Diginsight.SmartDocs.Web.Shared/Navigation/NavigationBootstrapState.cs#L7
[reader]: ../../../../Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs#L156
[client]: ../../../../Diginsight.SmartDocs.Web.Client/HttpContentSource.cs#L17
[resolver]: ../../../../Diginsight.SmartDocs.Web/Rendering/RenderedPageProvider.cs#L19
[record]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L53
[authorized]: ../../../../Diginsight.SmartDocs.Web/Authorization/AuthorizingRenderedPageResolver.cs#L24
[endpoint]: ../../../../Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs#L92
[revision]: ../../../../Diginsight.SmartDocs.Web/Caching/BlobRevisionCoordinator.cs#L24
[freshness]: ../../../../Diginsight.SmartDocs.Web/Caching/ContentFreshnessOptions.cs#L13
[fs-test]: ../20261126.02-performance-analysis/_validation/20261130.03-validation-sequence.md
[view]: ../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L26
[styles]: ../20261126.02-performance-analysis/_validation/20261130.02-validation-sequence.md
[release]: ../20261126.02-performance-analysis/_validation/20261129.02-validation-sequence.md
[replicas]: ../20261126.02-performance-analysis/_validation/20261130.04-validation-sequence.md
[sidebar]: 02-optimize-navbar.analysis.md
[plan]: 03-optimize-navigation.plan.md

<!--
article_metadata:
  filename: "03-optimize-navigation.analysis.md"
  type: "explanation"
  created: "2026-12-02"
  last_updated: "2026-12-02"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
