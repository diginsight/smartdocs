---
title: "Left navigation: first load, branch expansion, and refresh"
author: "GitHub Copilot"
date: "2026-12-02"
categories: [performance, navigation, sidebar]
description: "Compares what the signed-in browser loaded on expansion with the repeated server projections and client refresh work hidden behind cache hits."
publish: false
---

# Left navigation: first load, branch expansion, and refresh

**Optimize the server-rendered tree before changing lazy expansion.** On a deep refresh the server requested three distinct menu levels 50 times through its level cache. In the same browser, opening a previously unseen branch took one children request; closing and reopening a hydrated branch produced none. The larger client concern is *what happens after a change*: counts can be current while an open branch still lists yesterday's children.

## 📚 Table of contents

- [🌳 How a level reaches the reader](#how-a-level-reaches-the-reader)
- [🧭 What the existing browser did](#what-the-existing-browser-did)
- [🔄 Where refresh work multiplies](#where-refresh-work-multiplies)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🌳 How a level reaches the reader

The [scope selector][scope] shows the space's own tree when inside a prefixed space. At the generated site home it shows the visible mounts. On a direct link, the current branch opens; a same-space article switch needn't reload the root. A **chevron** only expands or collapses. Activating a **section label** can also navigate to an article or section landing, so the two gestures aren't interchangeable in a benchmark.

During server-side rendering (SSR), [ServerNavProvider][server] reads and filters a level, stores its children in the bootstrap, then calls the standalone folder lookup for each visible section. Each non-root [standalone lookup][record] opens the cached parent level and searches it for the child the caller already has. [DynNav initialization][tree] asks for the root sections' folder records again, plus the empty-prefix site record. Other components also consume levels. Scope filtering, mount labels, metadata, and the reader-specific site total are real work; finding the same descriptor repeatedly isn't necessary.

The [HTTP children endpoint][endpoint] already uses `ProjectFolderAsync` on known children. Its response contains ordered references and the accompanying folder records in **one** payload. It computes a validator over the filtered bytes, so a `304` still costs projection and hashing. In the browser, [HttpNavProvider][client] seeds from the prerender, shares one in-flight request per prefix, and retains the returned membership. Even a cache hit, however, builds a fresh list and new section descriptors from the records.

## 🧭 What the existing browser did

December 2, one signed-in Edge tab, seven filesystem-backed roots, no restart or cache clearing. The two expansion times are first-to-last **server trace records**, not click-to-paint or network percentiles. The first expansion briefly showed `Loading…` before the children appeared.

| Gesture | Visible result | Server-side evidence |
|---|---|---|
| Refresh site home, 18:47:37 UTC | Mounts and total **1,798** restored | 15 standalone folder calls for **8 distinct prefixes**: each of seven mounts twice, site root once. All **15 cached level calls** asked for the same parent. No filesystem calls. |
| Expand a mount, then a nested section | Ten child rows, then two articles; URL unchanged | One `/_nav/children` request per expansion. Trace envelopes **189 / 192 ms**; endpoint spans **152 / 155 ms**. Each had one cached level, one owning-space evaluation, two cache hits, and zero filesystem calls. Browser-cold, **server-warm**. |
| Select two siblings, then the first again | Site tree re-rooted on entering the space; sibling switches retained scope | One extra children trace after the second article, for a neighboring section. That's consistent with next-article discovery at a branch edge, not a full sidebar refresh. |
| Refresh the deep article, 18:55:35 UTC | Same article and expanded two-article branch returned | Seven SSR level-provider calls for **3 distinct prefixes**; **50** cached level calls for those three; **44** standalone folder calls for **17 distinct prefixes**. No filesystem calls. |
| Collapse and reopen that active section | The two links returned without navigating | No new children or page endpoint trace in this interval. The test ended back at the original site home. |

## 🔄 Where refresh work multiplies

**Counts and membership have different lifetimes.** [The push handler][tree] applies absolute records, reloads the scoped root locally, republishes root stats, and broadcasts a refresh to [every subscribed node][node]. Nodes with retained children rematerialize their level, even for an unrelated change; collapsed nodes can retain children too. The handler ignores the provider's changed flag. A further trap: folder records contain a metadata dictionary, so equality of deserialized record instances isn't a reliable test of equivalent displayed values. Cost grows with retained levels and siblings, not just the changed row. The December session didn't generate a push or measure render counts.

A record can change an existing row; it can't add a leaf absent from the cached list. In the [November filesystem test][watcher-test], adding an article updated the total immediately, but the open sidebar acquired the new link **only after reload**. A rename can preserve the count entirely. This is stronger evidence for a targeted **membership** signal than for more frequent count broadcasts.

Two opt-in gestures have different scaling limits. Expand-all cascades to newly rendered descendants, so the single-level fetch guarantee doesn't bound a whole gesture. On the first nonempty sidebar filter, the client requests the reader's visible flat index; the 120 ms debounce and 200 displayed results limit rendering, **not** the initial transfer. Neither path ran in the live test. Ordinary clicks shouldn't pay to prebuild them.

## 💡 Conclusion

Reuse authorized projections **within the document request**. Then distinguish changed counts from invalid memberships and leave unrelated branches alone. Keep the existing demand-loaded levels and special handling of the reader-specific root. Previous: [startup analysis](01-optimize-startup.analysis.md). Next: [sidebar implementation plan][plan] and [page-switch analysis](03-optimize-navigation.analysis.md).

## 📚 References

- **[Server provider][server], [standalone record builder][record], and [children endpoint][endpoint]** 📘 [Repository]. Compare how each obtains a folder that already has a known parent row.
- **[Scope selection][scope], [tree][tree], [node][node], and [browser provider][client]** 📘 [Repository]. These separate network fetches from local allocation and refresh.
- **[November filesystem test][watcher-test] and [Release replay][release]** 📘 [Repository]. The first demonstrates the membership gap; the second verified parity of ten projected and standalone sibling records.

[scope]: ../../../../Diginsight.SmartDocs.Web.Client/Layout/SpaceScope.cs#L20
[server]: ../../../../Diginsight.SmartDocs.Web/Navigation/ServerNavProvider.cs#L20
[record]: ../../../../Diginsight.SmartDocs.Web/Navigation/FolderRecordProvider.cs#L48
[tree]: ../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor.cs#L41
[node]: ../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNavNode.razor.cs#L76
[client]: ../../../../Diginsight.SmartDocs.Web.Client/HttpNavProvider.cs#L70
[endpoint]: ../../../../Diginsight.SmartDocs.Web/Endpoints/NavEndpoints.cs#L60
[watcher-test]: ../20261126.02-performance-analysis/_validation/20261130.03-validation-sequence.md
[release]: ../20261126.02-performance-analysis/_validation/20261129.02-validation-sequence.md
[plan]: 02-optimize-navbar.plan.md

<!--
article_metadata:
  filename: "02-optimize-navbar.analysis.md"
  type: "explanation"
  created: "2026-12-02"
  last_updated: "2026-12-02"
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
-->
