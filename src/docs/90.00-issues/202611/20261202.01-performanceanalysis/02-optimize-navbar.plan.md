---
title: "Build each visible menu level once and refresh only affected branches"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [performance, navigation, sidebar]
description: "A plan to eliminate redundant prerender projections, distinguish membership edits from counts, and bound the work of large interactive trees."
goal: "Improve left navigation loading and refresh at scale without changing reader visibility, menu order, or the behavior of the active branch."
status: actionable
publish: false
---

# Build each visible menu level once and refresh only affected branches

## 🎯 Goal

Reduce the [44 standalone folder calls for 17 prefixes][analysis] on a deep document and fix the case where a live count is correct but the open menu is not. Keep chevron-only expansion, keyboard navigation, the selected row, and scoped home entries. **Ready for review, not implemented.** The [navigation plan][navigation] owns request-level policy sharing; this plan owns level and folder projections.

## 📚 Table of contents

- [🎯 Goal](#goal)
- [⚙️ Menu changes](#menu-changes-todo)
- [🧪 Acceptance and rollback](#acceptance-and-rollback-todo)
- [🔎 Discovery](#discovery-todo)
- [❓ Open decisions](#open-decisions)
- [🅿️ Park lot](#park-lot)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## ⚙️ Menu changes (🟡 todo)

1. **Replay a home and a deep document.** Apply the [shared measurement protocol][protocol]; vary sibling width independently of depth. Count requested versus distinct prefixes, physical folder builds, projections, allocations, bytes, and time to the active tree. In the browser record children GETs and level materializations separately for first expand, reopen, one changed push, and an identical repeated push. (🟡 todo)
2. **Reuse the known authorized children in SSR.** In [ServerNavProvider][server] use the same [reader projection as the HTTP endpoint][endpoint], not a parent search per child. Coalesce each normalized level and its folder records in the *request-scoped* provider; let the sidebar, top menus, and trail reuse the result. Keep the site root's reader-composed total distinct. Keep raw level membership separate from the synthetic scoped Home row, and never let failed or obsolete results populate the next generation. (🟡 todo)
3. **Target count-only updates.** In the [browser provider][client] determine actual changed prefixes by displayed fields and metadata values, not dictionary reference identity. Reuse an already materialized level until its membership or a referenced record changes. Notify affected loaded parents only; don't wake every [node][node]. Apply the absolute footer record independently, including when its section isn't rendered. Give the [status plan][status] one changed batch; don't add another timer or hub connection. (🟡 todo)
4. **Invalidate membership even when the count doesn't move.** Use the named change path from the [notifier][notifier] to mark affected parent memberships dirty independently of aggregate deltas. Account for both old and new parents and ancestors whose singleton-collapse classification can change. Send only reader-authorized scope hints; send no hidden path or hidden-only activity to another reader. Refetch displayed dirty levels once; keep collapsed levels and the search index dirty until next use. If the changed scope can't be bounded safely, use the existing authorized full refresh instead. (🟡 todo)
5. **Bound explicit expand-all without changing its result.** If the wide/deep trial demonstrates a request burst, queue missing levels per tab with at most four concurrent requests in the first variant. An explicit click takes priority; collapse or space change stops scheduling descendants. Don't cancel a fill another visible consumer needs. Keep single-section expansion demand-driven. (🟡 todo)

## 🧪 Acceptance and rollback (🟡 todo)

- For stable inputs, require at most one SSR level build/projection per distinct normalized prefix, **zero duplicate standalone parent lookups for known children**, and one root composition per reader request. Compare ordered rows, hidden/empty sections, metadata, coverage, deep-link open state, scoped Home, and exact HTTP representations against the current provider for both readers. No post-hydration fetch for a fully seeded branch. (🟡 todo)
- Require one children fetch on first unseen expansion and zero on reopen without invalidation. An identical push must cause zero tree materializations; a single visible change none on unrelated levels. In a disposable filesystem fixture add, delete, rename with equal count, and move across folders. An open affected branch must converge **without a page reload** for a bounded content-only change; an unopened branch must not fetch until opened. A policy change must still force safe recovery. (🟡 todo)
- At both sizes compare expansion-to-visible-children p95, SSR cost, request concurrency, and retained client memory against the control. Under expand-all then rapid collapse, demand must progress and the final UI must follow the last gesture. If parity, privacy, or the matched performance gate fails, revert the failing stage only. For ambiguous structural changes keep the authorized reload; never “fix” stale membership by serving an unfiltered tree. (🟡 todo)

## 🔎 Discovery (🟡 todo)

- Record whether existing invalidation identifies both parents for moves on each provider. If that distinction is absent, widen the dirty scope to the nearest safely identifiable visible ancestor; if none is safe, reload. If expand-all doesn't cause a material burst, skip its queue. Record index bytes and first-filter latency, but don't add a search service on this evidence. (🟡 todo)

## ❓ Open decisions

None block execution. The only optional stage has a measured trigger and a no-change outcome.

## 🅿️ Park lot

- Server-side paged search or full-tree virtualization → defer pending measured first-filter transfer or render cost.
- Footer aggregation and handshake fan-out → [04-optimize-statusinformation.plan.md](04-optimize-statusinformation.plan.md).

## 💡 Conclusion

The first releasable change removes redundant server work without changing the protocol. Land targeted membership refresh separately: it addresses an observed correctness gap, not just latency. Previous: [sidebar evidence][analysis]. Next: [navigation plan][navigation].

## 📚 References

- **[Server provider][server], [children endpoint][endpoint], and [browser provider][client]** 📘 [Repository]. Use these for shared projection and wire parity.
- **[Tree nodes][node], [change notifier][notifier], and [November filesystem sequence][fixture]** 📘 [Repository]. These identify the refresh recipients and the add/delete reproduction.

[analysis]: 02-optimize-navbar.analysis.md
[protocol]: 01-optimize-startup.plan.md#shared-measurement-protocol
[navigation]: 03-optimize-navigation.plan.md
[status]: 04-optimize-statusinformation.plan.md
[server]: ../../../../Diginsight.SmartDocs.Web/Navigation/ServerNavProvider.cs#L20
[endpoint]: ../../../../Diginsight.SmartDocs.Web/Endpoints/NavEndpoints.cs#L60
[client]: ../../../../Diginsight.SmartDocs.Web.Client/HttpNavProvider.cs#L70
[node]: ../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNavNode.razor.cs#L147
[notifier]: ../../../../Diginsight.SmartDocs.Web/Navigation/ContentChangeNotifier.cs
[fixture]: ../20261126.02-performance-analysis/_validation/20261130.03-validation-sequence.md

<!--
article_metadata:
  filename: "02-optimize-navbar.plan.md"
  type: "plan"
  created: "2026-12-02"
  last_updated: "2026-12-02"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
