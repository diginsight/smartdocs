---
title: "SmartDocs navigation: plan for instant article previews"
author: "GitHub Copilot"
date: "2026-12-16"
categories: [plan, performance, navigation, caching]
description: "Show a recently confirmed article immediately on revisit, check it with the server only after the reader stays for one second, and keep a site switch for rollback."
goal: "Show a saved, confirmed article immediately when the reader returns to it, send its update check only after one second on that article, and leave the server's access and update answers authoritative."
status: done
publish: false
---

# SmartDocs navigation: plan for instant article previews

**Ship a one-second delayed check behind a site switch.** The [request experiment](02-smartdocs-navigation-optimize.analysis.md#what-the-delay-saved) saved four of five requests during rapid revisits and none during deliberate reading. This plan implements that behavior, proves it with focused checks and a visible browser run, and measures it against the current blocking navigation.

## 📚 Table of contents

- [🎯 Goal and limits](#goal-and-limits)
- [🧭 Decisions](#decisions)
- [🔎 Discovery](#discovery-done)
- [🛠️ Implementation order](#implementation-order-done)
- [🧪 Reliability checks](#reliability-checks-done)
- [📏 Performance and decision rule](#performance-and-decision-rule-done)
- [🚦 Exit and rollback](#exit-and-rollback-done)
- [💬 Open decisions](#open-decisions)
- [🅿️ Park lot](#park-lot)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🎯 Goal and limits

The change applies only to the interactive WebAssembly (WASM) client. Server prerendering, authorization, search, tree expansion, publication checks, and HTTP cache directives stay unchanged. The first visit to an article still waits for the server. A revisit shows the saved copy at once, labeled **Checking for updates…**, and the server's answer to the delayed check replaces, confirms, or withdraws it.

## 🧭 Decisions

The amendment on 2026-12-16 records the user's two answers and their consequences. The actionability gate was re-run after the amendment and passed.

| Decision | Source | Consequence |
|---|---|---|
| The delay is fixed at 1,000 ms | User input: "ok for one second delay" | The 250, 500, and 2,000 ms comparison is closed. Only blocking navigation and the one-second preview are measured. |
| Access revocation is out of scope | User input: "we'll manage access revocation with signalr (for the moment we can ignore the case)" | No preview-permission header or per-space trial option. A confirmed `200` with a strong entity tag (ETag) can be saved. A `401` or `403` sends the tab to the host entry page, but the copy can appear before that decision. |
| No age limit or timed withdrawal | Avoid switching back to **Loading…** during a slow check | A failed check leaves the labeled copy visible until retry or navigation. Turn previews off where each revisit requires prior authorization. |
| Rollback is a site switch | Replaces the per-space trial option | `Site:ArticlePreviewEnabled` defaults to `true`. Setting it to `false` restores blocking navigation without a code change. |

## 🔎 Discovery (✅ done)

1. Choose the fixture from the local `src/docs` content: five reachable sibling articles in one folder, a sixth start route, and a section folder without a page. If no folder has five reachable siblings, generate one with the [tree generator](../../../../../scripts/Smartdocs.ContentTree.Generate.ps1) using `-Areas 1 -GroupsPerArea 1 -SectionsPerGroup 2 -ArticlesPerSection 5` and remove `publish: false` from the generated articles only. Record the routes in `_validation/`. (✅ done) The fixture is `01`–`05` under `/06.00-reference/`, with `06-navigation-rules` as the start route and `/90.00-issues` as the section without a page. No generated tree was needed. The routes are recorded in the [validation sequence](_validation/20261216.01-validation-sequence.md#fixture).
2. With the switch off, prime one article and revisit it. Confirm that the heading appears and that the revisit's wire response is a conditional `304`. If either is missing, stop and record the failed precondition. (✅ done) Both revisits sent a browser-revalidated `GET` at 4 ms that was answered `304` on the wire, and their headings appeared at 272 and 313 ms.

## 🛠️ Implementation order (✅ done)

1. **Add the site switch.** Add `ArticlePreviewEnabled`, default `true`, to [SiteOptions](../../../../Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs#L11). Carry it to the shell as `articlePreviewDisabled`, written only when the switch is off, so the default `/_site` body doesn't change. Expose it on `SiteShellState` and document it in the [configuration reference](../../../06.00-reference/01-configuration-settings.md). (✅ done)
2. **Separate the HTTP outcome from navigation.** Add a shared `IArticleFetcher` with one cancellable GET that returns status, ETag, and page. Implement it in [HttpContentSource](../../../../Diginsight.SmartDocs.Web.Client/HttpContentSource.cs#L55). Send the saved strong ETag explicitly and bypass the browser cache on checks. Reuse the saved object on `304` or a matching strong tag without deserializing. Reject a bare `304` without a saved copy. The fetcher never redirects. `ResolveRenderedAsync` keeps its current contract by wrapping the fetcher and redirecting for `401`, `403`, `404`, and `503`. (✅ done)
3. **Bound the saved copies.** Add a shared `ArticlePreviewCache` registered only in [client startup](../../../../Diginsight.SmartDocs.Web.Client/Program.cs#L19), so server rendering has none. Key entries by the normalized route path, which includes the mount segment and excludes the fragment. Evict the least recently used entries above 32 articles or 8 MiB, estimated at two bytes per character of HTML, title, and heading text and IDs. Skip oversize pages. Admit only confirmed `200` responses with a strong ETag. Don't persist entries or seed them from the untagged bootstrap page. (✅ done)
4. **Give each selection one owner.** Add an `ArticlePreviewController` per [ContentView](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L25). Each selection cancels the previous delay and request. Guard every completion and state write with the view's load generation. Keep the prerender and bootstrap handoff unchanged. (✅ done)
5. **Display before waiting.** On a saved hit, show the article and the polite status before awaiting the breadcrumb or HTTP. Don't write the preview into the persisted or bootstrap page. Start a cancellable 1,000 ms delay at selection, then send one GET if the selection is still current. A miss loads immediately, without delay. Child expansion and search are untouched. (✅ done) The browser run found that a saved copy kept the previous article's scroll position. `appUi.articleShownFromCache` now returns the new article to the top, or follows the URL fragment when there is one.
6. **Settle the check.** An equal ETag clears the status. A changed ETag replaces title, HTML, contents, word count, breadcrumb, and neighboring links. A `204` evicts the entry and shows the section landing. A `401`, `403`, `404`, or `503` evicts the entry and loads the current route's host entry page once. Any other failure keeps the labeled preview and its entry, shows **Couldn't check for updates**, and offers **Retry**. (✅ done)
7. **Invalidate on change.** On a [hub metadata change](../../../../Diginsight.SmartDocs.Web.Client/NavHubClient.cs#L47), remove entries under the deepest changed folders and wake an affected pending check immediately. Don't duplicate [the sidebar's full reload](../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor.cs#L123) for refresh, visibility, and reconnect events, which already discards the tab's saved copies. (✅ done)

## 🧪 Reliability checks (✅ done)

1. In [NavigationChecks](../../../../../eng/metadata-checks/NavigationChecks.cs), use a manual clock and a counting fetcher. Cover: no GET just before one second and one GET just after, A → B → A sending one GET, equal, changed, and missing ETags, `204`, `401`, `403`, `404`, and `503`, a superseded selection with no admission or outcome, a failure keeping the entry, an invalidation waking the check, least recently used eviction, oversize and weak-tag rejection, and folder removal. (✅ done)
2. Run `dotnet run --project eng\metadata-checks -- test-navigation`, then `test-authorization` and `test-login`. Stop on any failure. Build with `dotnet build src\Diginsight.SmartDocs.slnx -c Debug`. (✅ done)
3. Run the host with `dotnet run --launch-profile http` from the web project in a visible console. In a visible browser, cover a cold load, an instant A → B → A, a rapid traversal sending only the last GET, an edit made while away, an unchanged check clearing the status, a fragment link, and back and forward. Record headings, status, screenshots, and coverage gaps in `_validation/` using the [validation rules](../../../../../.github/instructions/testing-validation.instructions.md). The [validation sequence](_validation/20261216.01-validation-sequence.md) records 14 original steps and three follow-up checks. Another SmartDocs host was using port 5280, so the rebuilt web project ran on port 5290 in a visible console. (✅ done)

## 📏 Performance and decision rule (✅ done)

1. Add a timed mode beside [the existing replay](../../../../../scripts/performance/replay-warm-articles.js) without changing its original assertions. Compare blocking navigation (switch off) with the one-second preview (switch on). Prime five articles, start on the sixth route, and schedule selections independently of responses. Use the [analysis schedules](02-smartdocs-navigation-optimize.analysis.md#what-the-delay-saved): rapid 200 ms gaps, mixed 200/650/1,300/350 ms gaps, and deliberate 2,200 ms gaps. Run five sequences per schedule and mode. Count article GETs sent and measure selection to visible matching heading. Report median and 95th percentile (p95). The corrected [timed replay](../../../../../scripts/performance/replay-timed-articles.js) matched exact heading text and route to the selection active at each change. Control: 75 GETs, 319/480 ms median/p95 (49 headings shown). Preview: 40 GETs, 21/33 ms (75 shown). (✅ done)
2. Apply the gates: at most one article GET per rapid sequence and two per mixed sequence, no more GETs than control for deliberate reads, and warm first-heading p95 under 100 ms and at least 30% below control. If any gate fails, set the switch default to `false` and record the failed gate. Don't relax the thresholds after seeing results. The [rerun passed](_validation/20261216.01-validation-sequence.md#gates): one, two, and five GETs respectively, with p95 of 33 ms, 93% below control. The default stays `true`. (✅ done)

## 🚦 Exit and rollback (✅ done)

- Record the totals, gate outcome, and fixture limits in `_validation/`. Reject the change if any run shows incorrect content or an outcome applied to a superseded selection. The corrected observer rejected a deliberately late A between selecting B and rendering B, and rejected wrong headings even when corrected later. Neither application mode had any incorrect or superseded outcomes in the [30-sequence rerun](_validation/20261216.01-validation-sequence.md#performance-comparison). (✅ done)
- Start the host with `Site__ArticlePreviewEnabled=false`, reload, and repeat A → B → A. Require no preview status and the original immediate conditional GETs. (✅ done) Step 14 shows revisits sent at 4 ms and answered `304` on the wire, with no status text.

## 💬 Open decisions

None. The two decisions above closed the delay and the access question.

## 🅿️ Park lot

- Hiding a revoked article during the preview window → defer: SignalR push, per the user's decision.
- A per-space option or response header permitting previews → closed: superseded by the decision to handle revocation through SignalR.
- Comparing 250, 500, and 2,000 ms delays → closed: the delay is fixed at one second.
- A preview age limit and a three-second withdrawal → closed: local check latency would make the withdrawal flash **Loading…**.
- Seeding the saved copies from the bootstrap or prerendered page → defer: that page carries no ETag, so the first article opened in a tab is fetched on its first revisit.
- Sending article bodies over SignalR → closed: the authorized HTTP path already delivers changes.

## 💡 Conclusion

The [validation sequence](_validation/20261216.01-validation-sequence.md) confirms the [analysis](02-smartdocs-navigation-optimize.analysis.md) for this warm fixture. The one-second delay avoided 35 of 75 article GETs. Every preview showed the matching heading before the next selection. Deliberate reading saved no requests.

## 📚 References

- **[Navigation analysis and experiment](02-smartdocs-navigation-optimize.analysis.md)** 📘 [Repository]. Defines the selection schedules and expected trade-off. The recorded measurements aren't release targets.
- **[MetadataChecks entry points](../../../../../eng/metadata-checks/Program.cs#L41)** 📘 [Repository]. Maps each focused command to its checks. Browser verification complements these tests.

<!--
article_metadata:
  filename: "02-smartdocs-navigation-optimize.plan.md"
  type: "how-to"
  created: "2026-12-16"
  last_updated: "2026-12-17"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
