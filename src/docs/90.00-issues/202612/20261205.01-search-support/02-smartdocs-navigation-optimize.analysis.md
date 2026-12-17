---
title: "SmartDocs navigation: show a saved article and delay its refresh"
author: "GitHub Copilot"
date: "2026-12-16"
categories: [analysis, performance, navigation, caching]
description: "Compare immediate and delayed article checks in SmartDocs, measure requests avoided during rapid browsing, and define when a preview is safe."
publish: false
---

# SmartDocs navigation: show a saved article and delay its refresh

**Yes, for recent copies of permanently public articles. No, for articles that require a fresh access decision.** In a controlled HTTP experiment, a one-second delay cut five rapid revisits to one request. It saved nothing when the reader paused for more than two seconds on each article. It also postponed discovery of an edit to the final article.

The idea separates two decisions. **Showing a saved page** removes the network wait from first display. **Delaying the check** avoids work if the reader leaves. The second decision doesn't make the first display any faster. This analysis covers interactive SmartDocs navigation after Blazor WebAssembly (WASM) has started, not the initial page load.

## 📚 Table of contents

- [🧭 Which selections start requests](#which-selections-start-requests)
- [⏱️ What the delay saved](#what-the-delay-saved)
- [🔄 How the article gets updated](#how-the-article-gets-updated)
- [🔒 When a preview is safe](#when-a-preview-is-safe)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🧭 Which selections start requests

Opening a folder and selecting an article aren't equivalent. The [tree node](../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNavNode.razor.cs#L91) loads missing children and, on opening the folder label, selects the first direct article or the folder route. The chevron expands without selecting an article. Hover changes footer information. [Child levels](../../../../Diginsight.SmartDocs.Web.Client/HttpNavProvider.cs#L69) already reuse pending or completed requests. Delaying article checks won't eliminate `/_nav/children`, images, search queries, or work to render each preview.

With previews off, the [article component](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L25) holds the current page, not a history of parsed pages. It awaits the [loader](../../../../Diginsight.SmartDocs.Web.Shared/Services/PageLoader.cs#L16) when neither the persisted nor the bootstrap route matches. Its load counter discards an obsolete result after the wait. It doesn't prevent that GET from starting.

The [page endpoint](../../../../Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs#L93) resolves the authorized page before comparing the <mark>entity tag (ETag)</mark>, a fingerprint of the serialized response. With [private, no-cache](../../../../Diginsight.SmartDocs.Web/Endpoints/HttpValidators.cs#L20), the browser may store the bytes but must validate them before reuse. A server cache hit or an entry in the browser's HTTP cache alone isn't an immediately usable preview.

The [earlier Release replay](../../202611/20261126.02-performance-analysis/_validation/20261129.02-validation-sequence.md#L47) recorded 300 conditional `304` responses in three quiet candidate batches. In the middle batch, the 95th percentile was 317.5 ms to first byte and 337.2 ms from selection to heading. That explains why removing a wait is worth testing. These are separate percentiles, not a measurement of client CPU or a prediction of savings. The [original replay](../../../../../scripts/performance/replay-warm-articles.js#L40) waits for each heading and requires a GET per selection, so it can't measure skipped requests.

## ⏱️ What the delay saved

A <mark>trailing debounce</mark> starts a timer on selection and cancels it on the next selection. For example, select five saved articles at 0, 200, 400, 600, and 800 ms. Each appears from memory. With a 1,000 ms delay, only the last GET starts, at about 1,800 ms. Stop on the third article for 1,300 ms and its request also starts. Canceling an in-flight GET can't undo work already received by the server.

### Controlled replay on December 16, 2026

The experiment used Node.js 26.13.0, real timers, and an isolated loopback HTTP server. It didn't change SmartDocs. Each row selected A through E once, with the four measured gaps shown below. Five clients shared each selection schedule. Warm clients held version 1 and sent its `If-None-Match` after the delay. Cold clients fetched immediately. The server waited 120 ms, returned `304` for matching tags, and served version 2 of E with `200`. The late-reply case held A through D for 700 ms. The harness compared client starts with requests received and asserted the final selection and version.

Each cell lists **the requests the server received**. The immediate column models a GET on each selection. It doesn't measure SmartDocs rendering.

| Selection pattern | Actual gaps (ms) | Immediate | 250 ms | 500 ms | 1 s | 2 s |
|---|---|---|---|---|---|---|
| Rapid revisits | 233, 214, 203, 245 | ABCDE | E | E | E | E |
| Mixed pauses | 232, 706, 1,310, 374 | ABCDE | BCDE | BCE | CE | E |
| Reading each article | 2,204, 2,216, 2,212, 2,227 | ABCDE | ABCDE | ABCDE | ABCDE | ABCDE |
| No saved articles | 229, 247, 213, 266 | ABCDE | ABCDE | ABCDE | ABCDE | ABCDE |
| Late replies | 99, 83, 81, 88 | ABCDE | E | E | E | E |

The rapid case saved **80%** of article requests at both one and two seconds. With mixed pauses, one second saved **60%**. Waiting two seconds saved one more request, but the changed E arrived **2,266 ms** after selection instead of **1,267 ms** at one second or **160 ms** with no delay. All 25 runs ended on E version 2. Four obsolete replies arrived in the immediate late-reply case and didn't overwrite E.

Timing matters. An initial run with independent timers sent B as well as E at 250 ms despite nominal 200 ms gaps. The synchronized replay records actual gaps instead. A timer isn't a guarantee of exactly one request or a maximum age.

For a representative trace, count eligible selections abandoned before the timer fires and divide by **all** baseline article GETs. For example, if 20 of 100 requests have an eligible saved copy and 12 leave early, the opportunity is 12%, not 80%. Include checks forced by invalidation in the actual count. The experiment doesn't establish real hit rates, rendering time, memory use, or production CPU savings. The running host required sign-in for the article probe; menu timings aren't a substitute.

## 🔄 How the article gets updated

**HTTP returns the article. SignalR can tell the client to check sooner.** The [hub contract](../../../../Diginsight.SmartDocs.Web.Shared/Navigation/NavHubContracts.cs#L13) carries folder aggregates, counts, refresh requests, and visible spaces, not article bodies. An edit needn't change a count. [The sidebar](../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor.cs#L115) already reloads the document on a required refresh or a changed set of spaces. A missing notification doesn't confirm freshness.

The client shows **Checking for updates…** and schedules one conditional GET for the current selection. With browser-managed caching, a network `304` can appear to the app as `200` with the old body. **Body presence isn't the update test.** For a saved copy, the [browser client](../../../../Diginsight.SmartDocs.Web.Client/HttpContentSource.cs#L55) sends its strong ETag in `If-None-Match` and bypasses the browser cache. The following outcomes apply only to the still-current selection.

| Result | What the reader sees |
|---|---|
| `304` for the saved validator, or `200` with the same strong ETag | The check indicator clears. The article, scroll position, and diagrams stay in place. |
| New tag or no comparable tag | The current response replaces the preview. Title, contents, word count, and links follow it. Without a strong tag, don't retain a preview. |
| `204` | The preview disappears. Normal section handling resumes. |
| `401`, `403`, `404`, or `503` | The preview and related state disappear. The host handles the current route as it does today. |
| Timeout, offline, or invalid response | The saved copy stays visible with **Couldn't check for updates** and **Retry**. |
| Selection changed, even A → B → A | The old completion can't update the page, write the cache, or redirect the reader. |

That last case needs more than cancellation. The [preview controller](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewController.cs) checks the selection token before saving a response. The fetcher returns an outcome without redirecting. The view checks the load generation and pending selection before acting on the outcome, including errors and redirects.

## 🔒 When a preview is safe

Suppose you read A, move to B, lose access to A, and return before a notification arrives. Even an immediate background check would show A before the denial. Hiding it afterward can't undo that display. [ReaderAccess](../../../../Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs#L62) reports whether access is public **now**. It doesn't promise that an old copy may remain visible after a policy change.

The initial proposal limited previews to permanently public content and proposed a 27-second admission limit and three-second withdrawal. The [amended plan](02-smartdocs-navigation-optimize.plan.md#decisions) defers revocation handling to SignalR and doesn't impose either time limit. The implementation saves confirmed pages with strong tags in tab memory, up to 32 articles or an estimated 8 MiB. It doesn't distinguish public and restricted articles.

**The one-second delay doesn't bound staleness.** The browser can suspend timers, a request can fail, and a reader can leave before the check starts. Set `Site__ArticlePreviewEnabled=false` on sites that must check access before redisplaying an article.

## 💡 Conclusion

**One second was the shortest tested delay that skipped at least three of four intermediate checks in the mixed case.** Two seconds made the final correction slower without helping rapid browsing. A saved preview trades immediate freshness for earlier display.

The [execution plan](02-smartdocs-navigation-optimize.plan.md) fixes the delay at one second. `Site:ArticlePreviewEnabled` defaults to `true`. The [corrected Edge replay](_validation/20261216.01-validation-sequence.md#performance-comparison) measured 15 sequences per mode on the local documentation:

- Article requests fell from 75 to 40.
- Matching headings appeared in 21 ms at the median and 33 ms at p95, against 319 and 480 ms. All 75 preview selections appeared, compared with 49 of 75 blocking selections.
- Neither mode displayed an incorrect heading or applied a superseded article outcome.

## 📚 References

- **[HTTP caching, sections 5.2.2.4 and 6](https://www.rfc-editor.org/rfc/rfc9111.html#section-5.2.2.4)** 📘 [Official]. Defines `no-cache` and distinguishes application reuse from HTTP caching. The preview needs an explicit application contract.
- **[Navigation validation](../../202611/20261126.02-performance-analysis/_validation/20261129.02-validation-sequence.md)** 📘 [Repository]. Records conditional article responses and access changes. It provides a baseline, not results for the proposed client.
- **[Search cancellation and invalidation](../../../../Diginsight.SmartDocs.Web.Client/Layout/SearchOverlay.razor.cs#L135)** 📘 [Repository]. Shows cancellable delay, request identity, and context reset in this client. Search freshness isn't permission to preview articles.

<!--
article_metadata:
  filename: "02-smartdocs-navigation-optimize.analysis.md"
  type: "explanation"
  created: "2026-12-16"
  last_updated: "2026-12-17"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
