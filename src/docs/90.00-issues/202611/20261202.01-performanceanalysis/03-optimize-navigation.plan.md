---
title: "Shorten full refreshes and keep warm article switches correct"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [performance, navigation, caching]
description: "A measured plan for request-scoped authorization reuse, narrower bootstrap buffering, and stable page state when article selections overlap."
goal: "Improve full-refresh and page-switch performance and scalability without weakening route authorization, conditional responses, or client navigation correctness."
status: actionable
publish: false
---

# Shorten full refreshes and keep warm article switches correct

## 🎯 Goal

Reduce the [4.164 s home and 7.334 s deep document work][analysis] without making every article switch a full refresh. Preserve private responses and the existing server-side cache. The [sidebar plan][sidebar] owns folder projections; measure its benefit separately rather than crediting it to the changes below. **Ready for review, not started.**

## 📚 Table of contents

- [🎯 Goal](#goal)
- [⚙️ Navigation trials](#navigation-trials-todo)
- [🧪 Acceptance and rollback](#acceptance-and-rollback-todo)
- [🔎 Discovery](#discovery-todo)
- [❓ Open decisions](#open-decisions)
- [🅿️ Park lot](#park-lot)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## ⚙️ Navigation trials (🟡 todo)

1. **Measure three request shapes.** Use the [shared protocol][protocol] and [browser replay][replay] with home/deep document reload, first full article after a head-only fill, and settled A → B → A. Include cross-space navigation, a branch edge, Back/Forward, and a delayed response. Record click-to-correct-heading, usable menu, time to first byte, bytes on wire, status/validator, allocations, renders, physical reads, and logical policy evaluations. For documents separately count final HTML and embedded bootstrap bytes (page, levels, records); never log their contents. (🟡 todo)
2. **Share the request's per-space outcome.** In [ReaderAccess][reader] have point reads and shell composition share a single in-flight per-space outcome for the same reader and policy generation. Compose the global view, outside-space verdict, and [unmapped-role diagnostics][evaluator] from those outcomes; retain the policy and grants from the same read. A rejected route must not trigger global enumeration. On superseded policy/publication or failed verification, discard the result and recheck or fail closed. No process-wide reader cache. (🟡 todo)
3. **Bypass buffering where bootstrap can't be injected.** Use the routed component metadata already used by the [guard][guard] at the entry to the [middleware][bootstrap], after verifying actual endpoint coverage. Stream noncomponent GETs unchanged; retain current non-GET and navigation API behavior. Compare status, caching, compression, range/content length, and response bytes for static assets, raw content, status pages, and API responses. Signed-in component HTML must still have one correctly escaped bootstrap and working sign-out. (🟡 todo)
4. **Trial fewer HTML copies separately.** If the document-only profile identifies full-buffer decoding and re-encoding as a material cost, emit the same JSON bootstrap once from the document render path instead of rewriting the full UTF-8 response. Ensure page and level state are complete before emission. Test with a large article and a wide menu. If order, escaping, antiforgery, hydration, or the performance gate fails, retain current injection for HTML. No shared personalized HTML, HTML compression change, or removal of hydrated state in this trial. (🟡 todo)
5. **Make the latest selection win.** Add a delayed-first/fast-second regression case. Give [ContentView][view] a per-navigation generation and cancel the previous page waiter. Stage page, trail, section fallback, article, TOC, and neighbors locally; commit only if the route/generation is still current. Prevent a superseded [resolver][client] status response from forcing a reload of the new route. A canceled consumer must not cancel an in-flight level another component needs; genuine failures for the *current* route remain visible. (🟡 todo)

## 🧪 Acceptance and rollback (🟡 todo)

- With seven stable spaces, accept at most **seven distinct policy resolutions, one per space**, on an accepted document rather than 14. A settled one-space page GET must still evaluate just its owner. In a restricted reader's bootstrap, no hidden record or total; on a failed check, no successful article or matching `304`. (🟡 todo)
- Require zero bytes buffered **by the bootstrap middleware** for noncomponent GETs. Compare document time-to-first-byte, allocation per document, and ready heading/menu against the matched control. For a warm ordinary switch require one page GET, no full document, no flat index, no repeated stylesheet or filesystem article read; allow an explicitly identified neighbor-level GET at a branch edge. On Blob retain the required publication check. (🟡 todo)
- Exercise current `200`, matching bodyless `304`, section `204`, and branded `401`/`403`/`404`/`503`. Run the [provider and Blob fixture entry points][checks], including an old tag after revocation and an unnotified replica. Delay success **and** denial for A, select B, then release A: URL, H1, trail, TOC, neighbors, footer title, and word count must all still belong to B. Repeat on Back and a space switch. (🟡 todo)
- Keep policy sharing, bootstrap bypass, HTML injection, and client ordering independently reversible. A parity failure blocks promotion regardless of latency. Revert the affected stage, rerun the failing scenario and warm replay, and keep the last safe path. (🟡 todo)

## 🔎 Discovery (🟡 todo)

- If authorized document timings fall inside control variation after sidebar work, report the logical savings separately; don't claim a latency win. If raw/static requests already bypass the middleware in a tested hosting mode, record zero exposure there. If HTML copying isn't material, skip the render-path change. (🟡 todo)

## ❓ Open decisions

None block the controlled comparisons. Production latency targets aren't inferred from single Development requests.

## 🅿️ Park lot

- Publish-time rendering → defer to the [November cold-page trial][prior] only if cold render CPU dominates.
- Larger cache lifetimes or a shared shell cache → closed: neither removes repeated request work while preserving current reader-specific responses.

## 💡 Conclusion

Use the document trials to remove real overhead and the switch trials to prevent regressions. Previous: [navigation evidence][analysis]. Next: [status-information plan](04-optimize-statusinformation.plan.md).

## 📚 References

- **[Reader access][reader], [visibility evaluator][evaluator], and [route guard][guard]** 📘 [Repository]. These are the boundaries for point and all-space checks.
- **[Bootstrap middleware][bootstrap], [content component][view], and [browser resolver][client]** 📘 [Repository]. These own response buffering and the state committed after a navigation.
- **[Browser replay][replay] and [fixture entry points][checks]** 📘 [Repository]. Use these to verify wire semantics and recovery on independent replicas.

[analysis]: 03-optimize-navigation.analysis.md
[sidebar]: 02-optimize-navbar.plan.md
[protocol]: 01-optimize-startup.plan.md#shared-measurement-protocol
[reader]: ../../../../Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs#L156
[evaluator]: ../../../../Diginsight.SmartDocs.Web/Authorization/SpaceVisibilityEvaluator.cs#L43
[guard]: ../../../../Diginsight.SmartDocs.Web/Endpoints/PageRouteGuard.cs#L45
[bootstrap]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationBootstrapMiddleware.cs#L23
[view]: ../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L26
[client]: ../../../../Diginsight.SmartDocs.Web.Client/HttpContentSource.cs#L17
[replay]: ../../../../../scripts/performance/replay-warm-articles.js
[checks]: ../../../../../eng/metadata-checks/Program.cs#L25
[prior]: ../20261126.02-performance-analysis/05.02-advanced-optimization-startup-&-cold-nav.plan.md

<!--
article_metadata:
  filename: "03-optimize-navigation.plan.md"
  type: "plan"
  created: "2026-12-02"
  last_updated: "2026-12-02"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
