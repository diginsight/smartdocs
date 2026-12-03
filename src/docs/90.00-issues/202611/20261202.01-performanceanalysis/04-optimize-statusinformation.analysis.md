---
title: "Status information: local footer values and server notifications"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [performance, navigation, notifications]
description: "Identifies what feeds each footer field, why the first SignalR connection was expensive, and which work grows with role sets or retained menu nodes."
publish: false
---

# Status information: local footer values and server notifications

**The footer doesn't poll for word counts or site totals.** The article supplies its title and word count; the menu supplies the selected or hovered section; the server supplies reader-filtered aggregates. The costly operation was establishing the first live update baseline **after** the page opened: 66.638 seconds cold versus about 1.60 and 1.24 seconds on two later connects. The notification bell is a separate, local panel.

## 📚 Table of contents

- [📊 Where each field comes from](#where-each-field-comes-from)
- [📡 Cold and warm connections](#cold-and-warm-connections)
- [🔄 Change delivery and client work](#change-delivery-and-client-work)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 📊 Where each field comes from

| UI element | Source and update rule | Evidence from the existing browser |
|---|---|---|
| Section, bottom left | A section reports itself; an article reports its containing section. Hover or keyboard focus overrides the selected article's baseline; leaving restores it. [NavStats][stats] holds both locally. | The supplied image's **321** is a section count, not a second total. The live two-article branch showed **2 articles** on both siblings. An image alone doesn't measure a hover request. |
| Total, bottom left | The empty-prefix folder record carries the reader's site total, including the visible root-mounted space's own articles. The [browser provider][client] normally already has that record from bootstrap. Without it, known root sections supply only a lower bound. | **1,798** persisted across page switches and deep refresh. No separate total endpoint was observed on the tested switches. |
| Article and words, bottom right | The [page component][view] copies the rendered payload's title and word count to article state. The [layout][layout] displays them; it doesn't parse the DOM or count text on hover. | The first article showed **453**, its sibling **2,732**, and the return and subsequent deep refresh showed **453** again. |
| Notification bell | [NotificationPanel][panel] owns a local list. The header opens or closes it. It has no server feed and isn't the SignalR subscriber. | Opened on the first article: empty-state text, disabled **Dismiss all**. Closed without dismissing or subscribing; URL and article were unchanged. |

`None` isn't zero. The site total renders `…` while unknown, `≥ N` while partial, and an exact count only when complete. The [server composer][composer] uses visible space cells, not the number of open tree nodes. Folder records also carry the latest article timestamp, but the current article line displays **words**, not an author or last-change lookup. A disconnected reader can still have last-known values; last-known coverage and **connection freshness** are different facts.

## 📡 Cold and warm connections

After browser idle, [DynNav][tree] starts a receive-only [SignalR client][hub-client]. The [hub][hub] joins the reader's role-set group and requests current visible spaces and root counts. This lets a browser connecting after startup recover without polling. Durations below isolate `NavHub.OnConnectedAsync` start/end; the surrounding transport stayed open for minutes, which is **not** connection setup time.

| December 2 UTC | Connect duration | Global visibility evaluations / per-space resolutions | New digest computations | Physical filesystem listings / gets |
|---|---:|---:|---:|---:|
| 18:37:12.777–18:38:19.415, first reader on this host | 66.638 s | 8 / 56 | 7 | 178 / 58 |
| 18:47:42.965–18:47:44.562, after home refresh | 1.597 s | 1 / 7 | 0 | 0 / 0 |
| 18:55:46.357–18:55:47.592, after deep refresh | ~1.24 s | 1 / 7 | 0 | 0 / 0 |

On cold connect the [publisher][publisher] builds root records, evaluates all spaces, finds **one** visible space without a verified digest, releases its delivery semaphore, and awaits the [fingerprint computation][fingerprint]. It then retries the entire visibility evaluation. Seven missing baselines meant **seven walks and an eighth evaluation**. The fingerprint visited folder structure and metadata, not article bodies for the footer. Its cold connection trace had **671 logical listing calls**; only 178 reached the filesystem. The first page had already returned. Don't report these 66 seconds as page latency or promise to save them all by removing six evaluations.

Already-verified digests are reused. An aged or changed-generation comparison point can request coalesced reconciliation; no per-tab timer walks the corpus. Even the warm connects made **eight standalone folder calls** for the site root and seven mounts. The publisher starts with the root children in hand, then looks up those mounts again. November moved the descendant walk **outside** the delivery semaphore, but the current-baseline path still holds that semaphore across visibility evaluation, filtered composition, and sends. Gate contention, slow sends, and concurrent cold connections were **not** measured in December.

## 🔄 Change delivery and client work

The [publisher][publisher] sends absolute `MetadataChanged` or `CountsReady` records, not increments. [Role-set grouping][groups] avoids recomputing a broadcast for every connection. Work still grows with the number of **distinct active role sets**, visible spaces, and affected records. A new process must establish its own verified digests. A changed visible-space set, `RefreshRequired`, or a reconnect makes the browser force-load once: it might have missed access or metadata changes even if the space names still match.

There are two client costs worth measuring. First, `PublishRootStats` calls `SetRoot` for each displayed root; `SetRoot` rescans *every retained root* each time. Re-rooting can leave entries from earlier scopes. Debouncing the change event doesn't remove those scans, and once the authoritative site record arrives they aren't needed to calculate its total. Second, [MainLayout][layout] subscribes to immediate hover/leave and article changes. A footer-only interaction thus requests a layout render; the [sidebar analysis][sidebar] describes the separate broad tree refresh after a push. Neither render amplification nor its CPU cost was timed live.

Finally, [NavHubClient.StartAsync][hub-client] catches an initial start failure and leaves a non-null connection, so another `StartAsync` returns immediately. Automatic reconnect applies to an established connection that drops, not an unsuccessful initial start. Also, a server baseline failure can be logged without delivering an initial snapshot. The page can look healthy while live updates haven't synchronized. These are implementation findings; no fault was induced on the shared browser.

## 💡 Conclusion

Keep the footer local and the aggregate stream private. Reduce repeated cold authorization work without omitting the **final current visibility check**. Treat “transport connected” and “current visible baseline received” as distinct states. Previous: [navigation analysis](03-optimize-navigation.analysis.md). Next: [status-information plan][plan].

## 📚 References

- **[NavStats][stats], [footer layout][layout], [article state source][view], and [notification panel][panel]** 📘 [Repository]. These distinguish presentation and user notifications from the live aggregate stream.
- **[Hub][hub], [publisher][publisher], [fingerprint][fingerprint], and [role sets][groups]** 📘 [Repository]. These explain the cold/warm difference and its scaling dimensions.
- **[Release replay][release]** 📘 [Repository]. Its blocked-listing, revocation, missed-change, and failed-send controls complement the single-reader observations.

[stats]: ../../../../Diginsight.SmartDocs.Web.Shared/Navigation/NavStats.cs#L116
[client]: ../../../../Diginsight.SmartDocs.Web.Client/HttpNavProvider.cs#L127
[layout]: ../../../../Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor.cs#L30
[view]: ../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L26
[panel]: ../../../../Diginsight.SmartDocs.Web.Client/Layout/NotificationPanel.razor.cs#L5
[composer]: ../../../../Diginsight.SmartDocs.Web/Navigation/ReaderCountComposer.cs#L23
[tree]: ../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor.cs#L90
[hub-client]: ../../../../Diginsight.SmartDocs.Web.Client/NavHubClient.cs#L35
[hub]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavHub.cs#L23
[publisher]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L320
[fingerprint]: ../../../../Diginsight.SmartDocs.Web/Navigation/VisibleMetadataFingerprint.cs#L115
[groups]: ../../../../Diginsight.SmartDocs.Web/Navigation/ActiveRoleSets.cs#L9
[release]: ../20261126.02-performance-analysis/_validation/20261129.02-validation-sequence.md
[sidebar]: 02-optimize-navbar.analysis.md
[plan]: 04-optimize-statusinformation.plan.md

<!--
article_metadata:
  filename: "04-optimize-statusinformation.analysis.md"
  type: "explanation"
  created: "2026-12-02"
  last_updated: "2026-12-02"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
