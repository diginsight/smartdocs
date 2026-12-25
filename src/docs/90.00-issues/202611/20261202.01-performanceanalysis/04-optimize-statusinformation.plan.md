---
title: "Reduce cold notification cost and update the footer locally"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [performance, notifications, navigation]
description: "A plan to reduce cold hub work, recover from an unsuccessful initial connection, and update reader-specific footer values without repainting the full layout."
goal: "Improve the speed, scalability, and reliability of client status information without polling, leaking hidden activity, or misrepresenting stale or partial values."
status: actionable
publish: false
---

# Reduce cold notification cost and update the footer locally

## 🎯 Goal

Shorten the time until a new reader receives a verified status baseline. Make a footer-only change cost a footer update, not a menu traversal. Keep registration by role set, current access checks, and safe recovery after missed changes. The [analysis][analysis] measured a 66.638-second cold connect; it didn't measure a production service level. **Ready for review, not implemented.**

## 📚 Table of contents

- [🎯 Goal](#goal)
- [📡 Server and client trials](#server-and-client-trials-todo)
- [🧪 Acceptance and rollback](#acceptance-and-rollback-todo)
- [🔎 Discovery](#discovery-todo)
- [❓ Open decisions](#open-decisions)
- [🅿️ Park lot](#park-lot)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 📡 Server and client trials (🟡 todo)

1. **Separate transport from synchronization.** On isolated hosts following the [shared protocol][protocol], time connect start, transport ready, first current `VisibleSpaces`/counts, delivery-gate wait/hold, and client application separately. Count verified-digest hits, walks per space/generation, physical transactions, visible record bytes, and dropped/failed deliveries. Compare cold, known, and aged baselines with 1, 10, and 50 connecting clients. Hold connections constant while varying distinct role sets; include an unnotified second replica. (🟡 todo)
2. **Verify missing spaces as one batch.** On cold connect collect the set of missing visible digests in one pass in [SendCurrentCountsAsync][publisher]. Obtain them **outside** the delivery gate via the existing [per-space shared computation][fingerprint]; start with one verification at a time per replica. On reacquisition evaluate **current** authorization and generations, retry changed scopes, compose fresh root counts, then send. For root construction, compare projecting the already-listed mount descriptors against standalone lookup; keep the per-reader composition at delivery. Preserve ordering, session expiry, failed-send recovery, and known-digest background reconciliation. Don't persist a grant in a digest or infer a digest from folder counts. (🟡 todo)
3. **Test contention separately from traversal.** If stable-input cold latency is still dominated by independent origin reads, compare a replica-wide verification limit of two against one, with demand and warm connects active. Reuse the background budget from the [startup plan][startup] for speculative reconciliation when available; don't enqueue a required access decision behind hints. Accept two only for a measurable gain with no additional walks, foreground regression, or origin-budget violation. If the remaining wait is a slow send under the gate, record it separately; don't move sends past authorization without an ordered delivery design. (🟡 todo)
4. **Recover from initial failure without a reconnect storm.** In [NavHubClient][hub-client] distinguish starting, synchronized, and disconnected. Share one startup task; clear failed state, detach/dispose once, and retry transient failures with bounded jittered delays (trial: 1, 2, 4, and 8 seconds). Cancel on disposal or sign-out. After exhaustion expose a nonblocking **updates unavailable** state with explicit retry; don't poll. Bound the wait for the initial authorized baseline and log failure even if the transport connected. Recover after a missed interval through the existing guarded full refresh, never by trusting the old visible-space list. (🟡 todo)
5. **Batch footer updates.** In [NavStats][stats] replace repeated `SetRoot` scans with one batch of the current, non-overlapping site roots. Don't sum a space and its descendants after a scope switch. Prefer the authoritative reader-specific root including root-own; fallback remains partial. Move stats/article subscriptions from [MainLayout][layout] to the footer so hover, focus, and article changes don't repaint the shell. Keep tree invalidation in the [sidebar plan][sidebar]. (🟡 todo)

## 🧪 Acceptance and rollback (🟡 todo)

- With seven stable visible spaces and no verified digest, require **at most two all-space evaluations**, one digest walk per missing space/generation across concurrent waiters, and no descendant traversal under the delivery gate. With known current digests require one evaluation, no new walk, and no extra physical filesystem calls in the matched fixture. Compare time to authorized baseline and warm article p95. The goal isn't seven walks disguised as one metric. (🟡 todo)
- Use [provider fixtures][checks] to change access during a held cold walk, suppress a hidden-only change, fail a send, and expire a session. No hidden name, count, event, or “updated” hint may reach the other reader. After a successful retry, deliver current authorized state. Test initial transport failure separately from established disconnect, delayed baseline, and repeated reconnect events; no duplicate handler, infinite retry, or full-reload loop. Run the existing two-replica Blob recovery case. (🟡 todo)
- In the visible browser exercise unknown `…`, partial `≥ N`, exact zero, root-own articles, duplicate absolute records, a decreasing count after deletion, and switching spaces before the root record arrives. Hover/focus overrides selection; leaving restores it. Article title and words follow the latest route. Require **zero HTTP calls on hover or bell open/close**, zero full-layout renders for a footer-only transition after isolation, and at most one aggregate scan per root batch. Record screenshots with synthetic data. (🟡 todo)
- Release server batching, retry, and footer changes independently. On privacy, ordering, freshness, memory, or latency failure revert the affected stage, restore the verified delivery path, and rerun the failing fixture. Don't disable recovery reloads to improve latency charts. (🟡 todo)

## 🔎 Discovery (🟡 todo)

- If grouping/reconciliation shows no contention under matched concurrency, keep the current gate and group model. If the origin, not visibility evaluation, still dominates cold connects, report the remaining cost, retain the passing simplification only if its work/CPU gate passes, and don't claim the scan was eliminated. (🟡 todo)

## ❓ Open decisions

None block local execution. The trials set a concurrency ceiling and a bounded retry control, not a deployment default.

## 🅿️ Park lot

- A revision-bound digest produced at publish time → defer until profiling proves remaining origin walks dominate on managed Blob and a trustworthy revision contract can be demonstrated.
- Polling for status → closed: bounded recovery and the existing authorized push path preserve the no-polling contract.

## 💡 Conclusion

First reduce repeated visibility work while keeping the final authorization check. Then make initial failure recoverable and limit routine updates to the footer. Previous: [status evidence][analysis]. For the other high-return foreground fix, see the [sidebar plan][sidebar].

## 📚 References

- **[Publisher][publisher], [fingerprint cache][fingerprint], and [hub client][hub-client]** 📘 [Repository]. These own current baseline delivery, shared verification, and subscription lifetime.
- **[Footer stats][stats], [layout][layout], and [fixture entry points][checks]** 📘 [Repository]. These provide the presentation and regression boundaries.

[analysis]: 04-optimize-statusinformation.analysis.md
[protocol]: 01-optimize-startup.plan.md#shared-measurement-protocol
[startup]: 01-optimize-startup.plan.md
[sidebar]: 02-optimize-navbar.plan.md
[publisher]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L320
[fingerprint]: ../../../../Diginsight.SmartDocs.Web/Navigation/VisibleMetadataFingerprint.cs#L50
[hub-client]: ../../../../Diginsight.SmartDocs.Web.Client/NavHubClient.cs#L35
[stats]: ../../../../Diginsight.SmartDocs.Web.Shared/Navigation/NavStats.cs#L116
[layout]: ../../../../Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor.cs#L79
[checks]: ../../../../../eng/metadata-checks/Program.cs#L25

<!--
article_metadata:
  filename: "04-optimize-statusinformation.plan.md"
  type: "plan"
  created: "2026-12-02"
  last_updated: "2026-12-02"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
