---
title: "Article navigation: update checks and reading position"
author: "GitHub Copilot"
date: "2026-12-28"
categories: [issue, analysis, navigation]
description: "Measured behavior of cached and uncached SmartDocs navigation, request cancellation, changed articles, browser history, and viewport resizing."
documentation_status: blocked
publish: false
---

# Article navigation: update checks and reading position

**The reader now checks a saved article after a one-second pause and shows feedback only if that request is still running 200 ms later.** Five rapid saved selections started one request. Five first visits started five. The browser aborted four of those, but aborting a request isn't the same as preventing it.

**A connected reader now picks up edits to the open file without another click.** In the [December 28 validation](./_validation/20261228.01-validation-sequence.md#physical-file-changes), real saves appeared in 731–1,122 ms on the default local host and 398–740 ms in the desktop rerun. The passage stayed in view. The caret and backwards selection survived when their text remained identifiable. The [plan](./03-pages-navigation-refresh-improvement.plan.md#documentation-closure-todo) records the remaining generated-documentation work.

## 📚 Table of contents

- [🔎 What the message means](#what-the-message-means)
- [💾 What happens when you save](#what-happens-when-you-save)
- [🗃️ How many articles fit](#how-many-articles-fit)
- [⏱️ Request baseline](#request-baseline)
- [🔄 What a response changes](#what-a-response-changes)
- [🛑 Where cancellation stops](#where-cancellation-stops)
- [📖 Reading position today](#reading-position-today)
- [🔬 Position baseline](#position-baseline)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🔎 What the message means

The original screenshot showed the [breadcrumb's polite status region](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor#L79) before any request started. Now **Checking for updates…** means the reader is still checking a displayed copy with a validator. A quick response doesn't show it. In a slow check, the GET started at 1,017 ms, feedback appeared at 1,243 ms and cleared at 1,868 ms. The heading didn't move.

![The breadcrumb shows Checking for updates, then the failure with Retry, then an empty status above the same heading](./_validation/images/87-check-states.png)

[Slow check, failure and successful Retry](./_validation/images/87-check-states.png) — the article stays in place.

The [interactive router](../../../../Diginsight.SmartDocs.Web.Client/Routes.razor#L4) passes the [route](../../../../Diginsight.SmartDocs.Web.Client/Pages/ContentPage.razor#L4) to [ContentView.OnParametersSetAsync](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L53). Each parameter load advances `_load`, cancels the previous selection, resets the status, and clears the old navigation controls. After the generated space-index case, the first matching path wins:

| Path | Before the response | Request |
|---|---|---|
| Matching persisted or bootstrap route | Reuse the current confirmed result. The initial server-rendered document takes this path during startup. | No additional `/_page` GET. This isn't an admission to the preview cache. |
| Saved preview | Show the article without feedback. Clear the confirmed slots while it's provisional. | Schedule one conditional check after a second. Leaving before the timer expires normally prevents it. |
| No preview | Show **Loading…** while waiting. There's no saved body to check and no **Checking for updates…**. | Load immediately. A successful eligible response can make the next visit a hit. |
| Previews disabled, no matching startup slot | Wait for the [cancellable load](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewController.cs#L62) without reading or populating previews. | Immediate blocking load, including revisits. The browser can still revalidate its own HTTP copy. Server prerender still uses [PageLoader](../../../../Diginsight.SmartDocs.Web.Shared/Services/PageLoader.cs#L16). |

[Confirm](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L178) writes the same route and result to the two handoff slots. They're not a history of visited pages. For example, opening **Navigation rules** directly issued no article GET. After visiting another article, the first interactive return to **Navigation rules** issued a `200` GET after 8 ms.

**Which clients use this?** [Server startup](../../../../Diginsight.SmartDocs.Web/Program.cs#L151) binds `Site:ArticlePreviewEnabled`, [default `true`](../../../../Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs#L66). The [shell](../../../../Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs#L257) sends `ArticlePreviewDisabled = !site.ArticlePreviewEnabled`, omitting `false`. [MainLayout](../../../../Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor.cs#L110) takes the bootstrap shell or `/_site`, and [Apply](../../../../Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs#L380) inverts the flag again. Only the [WebAssembly client](../../../../Diginsight.SmartDocs.Web.Client/Program.cs#L19) registers the preview cache and fetcher. Hosted and desktop readers share that code. This switch isn't the [desktop access setting](./02-authrbac-handling.analysis.md). Desktop [loads its own configuration](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L236), not the hosted environment overlay.

## 💾 What happens when you save

An edit can change the text without changing any folder count. Waiting for a count notification missed that case. The [filesystem watcher](../../../../Diginsight.SmartDocs.Web/Navigation/FileSystemContentWatcher.cs#L23) groups changes over a 250 ms quiet interval. The [notifier](../../../../Diginsight.SmartDocs.Web/Navigation/ContentChangeNotifier.cs) invalidates server caches first. The [publisher](../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L111) then sends `ArticleChanged` with a mounted Markdown key, for example `guide/a.md`, only to role sets that can see the owning space. It doesn't send the document. Temporary `.tmp` events don't request a full reload, even with navigation warmup off.

The [hub client](../../../../Diginsight.SmartDocs.Web.Client/NavHubClient.cs#L49) removes [matching previews](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewCache.cs#L43) and notifies the view even if no preview exists. The [current view](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L199) checks the same [source candidates](../../../../Diginsight.SmartDocs.Web.Shared/Services/PageLoader.cs#L64) as the loader. For example, `guide/a/index.md` can supply `/guide/a`, but `guide/c.md` can't.

A match bypasses the one-second wait and replaces any pending check. An open startup article can update without ever entering the preview cache. If the first load is still pending, it restarts. Otherwise the displayed body stays until the server answers. A later save cancels the earlier request. In the [race test](./_validation/20261228.01-validation-sequence.md#sequence-and-results), `Pending` went straight to `Latest`. The delayed `Stale` response never appeared.

This requires watching and a connected hub. It isn't polling or a guarantee for offline edits. Refresh manually if the reader missed a change. Metadata, visibility changes and reconnects can still require a full reload.

## 🗃️ How many articles fit

**At most 32 previews per running tab, and at most 8 MiB of estimated text across them.** Both limits apply. There's no time-based expiry in [ArticlePreviewCache](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewCache.cs#L11). A full reload starts a new cache. Mounts share the budget, not the keys.

| Rule | Example |
|---|---|
| [Key](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewCache.cs#L69): remove query and fragment, normalize separators, trim outer slashes, and lowercase the mounted path. | `/Team/Guide?view=1#install` and `/team/guide/` share `team/guide`. `/other/guide` doesn't. |
| [Estimated bytes](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewCache.cs#L86) = `2 × (Html.Length + Title.Length + Σ(Text.Length + Id.Length))` over table-of-contents entries. | 524,288 UTF-16 code units count as 1 MiB. Eight such articles fit, not 32. This isn't a heap limit: it excludes object overhead, decoded images, and the live document. |
| [Lookup and admission](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewCache.cs#L97) promote the entry. Evict the least recently used entries until both limits hold. | After saving pages 1–32, reading page 1, and adding page 33, page 2 left the cache. |
| A replacement removes the previous entry first. A missing or weak entity tag (ETag), or a page larger than the entire budget, prevents admission. | A response with `W/"v2"` can display now, but the next selection must load it again. The old `"v1"` can't reappear from this cache. |

The rebuilt shared assembly gave these results with the **default constructor**, synthetic HTML, empty titles and contents lists, and quoted tags. These are cache boundary tests, not estimates from the five-page replay.

```text
33 x 1 KiB with p1 touched: count=32 bytes=32768 p1=True p2=False
9 x 1 MiB: count=8 bytes=8388608
8 MiB: admitted=True count=1; 8 MiB + 2 bytes: admitted=False remaining=0
```

There are three other places a page can come from. The [initial HTML and bootstrap](../../../../Diginsight.SmartDocs.Web/Navigation/NavigationBootstrapMiddleware.cs#L60) use `private, no-store`. The browser's **HTTP cache** can retain `private, no-cache` article responses but must revalidate them. It has no SmartDocs 32-page limit. The **server's SmartCache** stores [rendered records per candidate path](../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L58), not per tab. A preview miss therefore doesn't imply a network body download, a storage read, or a Markdown render.

## ⏱️ Request baseline

These observations **predate the changes**. The [new replay](./_validation/20261228.01-validation-sequence.md#sequence-and-results) kept the same 1 / 2 / 5 request pattern and delayed the message. It measured 40 starts versus 75 with previews off over five runs of each schedule.

**December 28, 2026, local Development host.** Rebuilt Debug working tree based on `952bc8e`, [HTTP profile](../../../../Diginsight.SmartDocs.Web/Properties/launchSettings.json#L7), [filesystem documentation](../../../../Diginsight.SmartDocs.Web/appsettings.Development.json#L16), and a fresh visible Edge 159.0.4402.78 window per mode. The test waited for the interactive sidebar. It recorded browser request starts, validators, wire responses, failures, displayed article route, heading, and status. It didn't use a signed-in deployment or measure production server CPU.

The [timed replay](../../../../../scripts/performance/replay-timed-articles.js#L8) starts at **Navigation rules**. Its five destinations, in order, are **Configuration settings**, **HTTP and hub endpoints**, **Navigation hub contract**, **Folder metadata schema**, and **Article front matter**. Counts below are `/_page` requests only. Priming, navigation levels, hub messages, search, and assets aren't part of those counts.

### Default behavior

| Selection sequence | Article GETs started | Result |
|---|---:|---|
| Five first visits, 200 ms target gaps, before priming | 5 | Starts at 37, 10, 7, 5, and 8 ms after the respective clicks. No validators. First four reported `net::ERR_ABORTED`. Last returned `200`. |
| Five saved articles, 200 ms gaps | 1 | Only **Article front matter**, conditional `304`. All five headings appeared. |
| Five saved articles, gaps of 200, 650, 1,300, and 350 ms | 2 | **Navigation hub contract** crossed the delay, then **Article front matter**. Both were conditional. Only the last had a recorded wire status (`304`). |
| Five saved articles, 2,200 ms gaps | 5 | Every selection lasted long enough. Five conditional `304` responses. |
| Sidebar: saved settings → uncached hub contract → saved endpoints, about 150 ms apart | 2 | No settings GET. The middle page showed **Loading…**, started at 9 ms, and was aborted. Endpoints showed its preview and checked at 1,014 ms (`304`). No `/_nav` request in this burst. |

In a separate rapid saved traversal, the final GET started **1,010 ms after the last selection**. On a single revisit, the article and message were already present at 120 ms with **zero** GETs started. This explained why the message appeared on every stop even though the browser skipped the intermediate checks.

### Disabled and delayed-network controls

In a separate run with `Site__ArticlePreviewEnabled=false`, all five cold GETs completed with `200`. The same three primed schedules started **5, 5, and 5** GETs. All 15 were conditional wire `304`s. The browser supplied the validators, not the preview controller.

One primed sequence per schedule per mode gave **8 versus 15 starts**, with no wrong final selection or observed superseded heading. With previews, 15 of 15 matching headings appeared at a median of 25 ms and a 95th percentile of 46 ms. Without previews, only 9 of 15 appeared before the next selection, at 454 and 570 ms respectively. These timings cover displayed headings only. The [December 17 comparison](../20261205.01-search-support/_validation/20261216.01-validation-sequence.md#performance-comparison) independently recorded 40 versus 75 starts over five repetitions per schedule.

With previews on and **800 ms of emulated network latency**, the first saved check started at 1,020 ms. At 1,200 ms it was still pending. Selecting the next article produced `net::ERR_ABORTED` for the first request. The next check began 1,019 ms after its own selection and returned `304`. This proves browser cancellation in that run, not that the server performed no work.

## 🔄 What a response changes

[CheckAsync](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewController.cs#L84) requires a displayed page. Ordinary checks wait for the [one-second delay](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewController.cs#L11) or a matching invalidation. Retry and live saves start immediately. The optional `onSlow` callback runs only after 200 ms of an unfinished fetch. [FetchAsync](../../../../Diginsight.SmartDocs.Web.Client/HttpContentSource.cs#L55) sends a known strong tag as `If-None-Match` with browser cache mode `NoStore`. A plain load leaves both to the browser. A bare `304` without a saved validator isn't a usable page.

| Current response | Effect on the article and cache |
|---|---|
| `304` on a saved check, or `200` with the same strong tag | Reuse the same page without reading another body. Re-admit it, confirm the handoff slots, and clear the status. |
| `200` with a different, weak, or missing tag | Read the new page **from this response**, not a second GET. [ApplyCheckAsync](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L248) updates the HTML, title, contents and word count, then rebuilds breadcrumbs and neighbors. Only eligible copies remain cached when previews are on. |
| `204` | Remove the saved page and clear article state. A nonempty folder route can show its visible children instead. |
| `401`, `403`, `404`, or `503` | Remove the preview and force a full load of the current route for the host's sign-in, forbidden, missing, or unavailable page. This isn't a retryable preview error. |
| Network failure, timeout, `500`, or unreadable JSON during a check | Retain the displayed article, show **Couldn't check for updates**, and offer [Retry](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L324) without another one-second wait. A cold load has no copy to retain and propagates the error. |

[MetadataChanged](../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor.cs#L107) removes previews under the [deepest reported nonempty folders](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewCache.cs#L193). For example, `""`, `team`, and `team/docs` evict under `team/docs`, not all of `team`. A [matching pending check wakes early](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewController.cs#L161). Unlike `ArticleChanged`, this doesn't start a new check on a settled article. `CountsReady` alone doesn't evict.

A required refresh, changed visible-space set, or reconnect [forces a reload](../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor.cs#L125). [Hosted sign-in](../../../../Diginsight.SmartDocs.Web.Client/Layout/SignInMenu.razor.cs#L40), [sign-out](../../../../Diginsight.SmartDocs.Web.Client/Layout/SignInMenu.razor#L42), and [successful desktop sign-in](../../../../Diginsight.SmartDocs.Web/wwwroot/js/desktop-signin.js#L21) also leave the current runtime.

**A preview isn't a fresh permission decision.** The cache key doesn't contain reader roles. A previously readable copy can appear before the server denies a revisit. A missed notification or failed check can extend staleness beyond one second. For deployments that require a new access decision before redisplay, disable previews. Don't persist article bodies or extend their lifetime to remember a position.

## 🛑 Where cancellation stops

| Layer | What a newer selection actually does |
|---|---|
| Pending check | [Select and Cancel](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewController.cs#L32) replace the selection and cancel its token. A canceled timer doesn't send the GET. This is the strongest load saving. |
| Started page load or check | The same token reaches `SendAsync` and `ReadFromJsonAsync`. The controller checks it again before mutating the cache. The view checks the load number and pending selection before applying a check, even on a return to the same URL. [Disposal](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L567) invalidates ownership too. There's no wait for the old transport to drain. |
| Other client work | [Breadcrumbs](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L508) and [neighbors](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L376) guard publication by load number, but don't pass the article token into [shared level tasks](../../../../Diginsight.SmartDocs.Web.Client/HttpNavProvider.cs#L69). Both preview modes now use the same [browser controller](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L43). Only the current load can navigate to the host's status page. |
| Server | [ResolvePageAsync](../../../../Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs#L94) passes request cancellation through the [authorizing resolver](../../../../Diginsight.SmartDocs.Web/Authorization/AuthorizingRenderedPageResolver.cs#L22). The [provider](../../../../Diginsight.SmartDocs.Web/Rendering/RenderedPageProvider.cs#L19) resolves the backing file, then the resolver checks access to that exact key **before** [ETag comparison](../../../../Diginsight.SmartDocs.Web/Endpoints/HttpValidators.cs#L37). A `304` saves the body, not the request or permission check. |

[SmartCache](../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs#L324) receives the caller token and coalesces racing misses for the same key. Its factory gets a cache-supplied token. [File reads](../../../../Diginsight.SmartDocs.Web/ContentSources/FileSystemContentSource.cs#L53) accept cancellation, but [Markdown rendering and serialization](../../../../Diginsight.SmartDocs.Web/ContentSources/RenderedArtifacts.cs#L167) run synchronously. [ForegroundRequestGate](../../../../Diginsight.SmartDocs.Web/Navigation/ForegroundRequestGate.cs#L19) counts requests to pace background work. It doesn't serialize them. **One current selection isn't a one-request concurrency limit.** The measurements establish starts avoided and aborts observed, not server tasks stopped.

## 📖 Reading position today

Fresh links, Previous and Next start at the top unless a fragment specifies a destination. [Back and Forward](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L886) match the browser history entry and mounted route. Up to 32 visits stay in tab memory, independently of the preview cache. A return can restore a passage even after fetching the article again. Without a matching entry or browser support for entry keys, the reader uses the fragment or top. Reloading clears these records.

Before replacing changed HTML, the reader [captures the current passage](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L671) near 15% of the pane height. It [restores](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L695) a unique block ID or a unique block of the same type and text prefix in the same section. Otherwise it uses the nearest surviving preceding heading, then scroll progress. An offset of 90 px in a 600 px pane becomes 120 px in an 800 px pane. The reader adjusts by the remaining difference, not by the total height added.

[Caret and selection restoration](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L773) matches the text around each endpoint and preserves direction. A unique selected phrase can survive an adjacent edit. Deleted or ambiguous text doesn't justify choosing an unrelated passage. Focus outside the article wins. Layout correction lasts up to two seconds after replacement, history restoration or a pane resize. Reader input ends correction.

In the [history run](./_validation/20261228.01-validation-sequence.md#history-and-layout), two visits to the same route returned to +102.4 and +54.4 px. Narrowing the window to 760 × 700 put the heading at +79.2 px against a scaled target of +78.85 px.

## 🔬 Position baseline

The following measurements show **why the reader changed**. They predate passage restoration and automatic refresh.

The scroll container is [main.content](../../../../Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor#L64), with [overflow set to auto](../../../../Diginsight.SmartDocs.Web/wwwroot/app.css#L324). Measuring `window.scrollY` would miss the movement. The probe placed the **Observability** heading in **Configuration settings** 90 CSS pixels below the pane's top. Its offset was `heading.getBoundingClientRect().top − pane.getBoundingClientRect().top`.

| Action | Before → during → after |
|---|---|
| Read during the delay, then receive `304` | Preview at the top → scroll to 10,648, heading at +90 → check starts at 1,015 ms, status clears, same heading node at +90. |
| Follow a Markdown link | Endpoints at 5,492 → saved settings at 0 with status → `304`. The old article's offset didn't leak into the destination. |
| Next, Back, Forward, Previous | Settings at 10,648 → Next at 0. Endpoints at 900 → Back to settings at 0. Forward returned to endpoints at 0. Previous also opened settings at 0. |
| Resize while reading | 1,366 × 850 → 930 × 850. The pane's scroll height grew from 14,074 to 17,403. Edge changed `scrollTop` from 10,648 to 13,478. The same heading moved from +90 to +102. |
| Resize while away | Settings at +90 → leave, narrow the window, then Back → `scrollTop` 0, heading at +13,580. No passage was restored. |
| Follow `#members` | The heading reached offset 0 without an article GET. Back from another article also reached the fragment. In a separate run, a 440-pixel wheel movement put the heading at −440 and it stayed there 1.5 seconds later. |

At baseline, a cold [loading placeholder](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor#L14) collapsed the old content. A saved preview skipped that placeholder and explicitly reset the pane unless the URL had a fragment. The reader didn't distinguish a fresh link from Back or Forward. The modest live-resize drift came from the browser.

[Fragment handling](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L520) checks the rendered route, scrolls and focuses the target, and [retries](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L580) every 120 ms for up to eight seconds to accommodate layout changes. Wheel, keydown, touchstart, pointerdown or a different destination stops the watch. Fragment-only clicks [replace the current history URL](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L938). They don't create another article visit. In Edge, settings → endpoints → settings produced three distinct `navigation.currentEntry.key` values. The fragment retained the third key. Back and Forward recovered each original key.

### Changed content and flicker

To isolate replacement from file-watcher events, the browser intercepted only the settings article GET **after priming**. Each trial used its original JSON with a different test ETag and modified HTML. No source document changed. An animation-frame probe tracked the article, loading marker, heading node, and pane geometry.

| Controlled response | Before | After |
|---|---|---|
| Insert a 600-pixel block above the passage | `scrollTop` 10,648, heading +90 | `scrollTop` 10,648, new heading node **+690** |
| Append the same block below | 10,648, +90 | 10,648, new node +90 |
| Remove the heading | 10,648, +90 | 10,648, no matching heading or explicit fallback |
| Return `500`, then retry successfully | 10,648, +90 | Warning and Retry at 10,650, +90, then clear at 10,648, +90 |

No sampled replacement frame showed a missing article or **Loading…**. The [markup](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor#L114) updates in place, but the inner nodes can change. **The visible jump was real even without a blank frame.** Keeping the pixel offset works only when layout above the passage stays the same. Late images, [diagram rendering](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L476), and other browser engines weren't covered by that result.

## 💡 Conclusion

The reader still loads a first visit immediately. It now waits to show feedback, cancels obsolete loads in both modes and follows real saves without polling. A changing `scrollTop` is expected when text above the passage changes. In the desktop rename test it rose from 3,840 to 4,861 px while the heading moved only 0.4 px and the caret stayed at offset 14.

## 📚 References

- 📘 [Original design](../20261205.01-search-support/02-smartdocs-navigation-optimize.analysis.md) and [implemented plan](../20261205.01-search-support/02-smartdocs-navigation-optimize.plan.md#L56) [Repository]. Explain the one-second choice and why previews originally reset the pane on selection.
- 📘 [Replay](../../../../../scripts/performance/replay-timed-articles.js) and [historical validation](../20261205.01-search-support/_validation/20261216.01-validation-sequence.md) [Repository]. Define the fixtures, time windows, and prior comparison. The December 28 measurements above are separate.
- 📘 [Navigation suite](../../../../../eng/metadata-checks/NavigationChecks.cs#L58) and [article preview checks](../../../../../eng/metadata-checks/ArticlePreviewChecks.cs#L16) [Repository]. The baseline passed 52 assertions plus regressions. The [new run](./_validation/20261228.01-validation-sequence.md) passed 60 plus regressions and 359 authorization/provider assertions.

<!--
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
article_metadata:
  filename: "03-pages-navigation-refresh-improvement.analysis.md"
  created: "2026-12-28"
  last_updated: "2026-12-28"
-->
