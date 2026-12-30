---
title: "Navigation hub contract"
author: "Dario Airoldi"
date: "2026-08-18"
description: "The SignalR contract carrying navigation updates to the browser."
source_sets:
  - domain-model
  - entry-points
  - authn-authz-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.70-doc-reference-entry@1.3.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Navigation hub contract

Read this page when you write or debug a client that listens for navigation updates and need each message and its payload. For what causes those updates, read [Caching and invalidation](../03.00-architecture/05-caching-and-invalidation.md).

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [🔀 Message flow](#message-flow)
- [📋 Messages](#messages)
- [🧱 Folder record payload](#folder-record-payload)
- [🔑 Keys and constraints](#keys-and-constraints)
- [⚠️ Usage constraints](#usage-constraints)
- [🔗 Used by](#used-by)
- [🔗 Related](#related)

## 🎯 Purpose

- **Kind**: data and message contract, carried over SignalR
- **Component**: `smartdocs-web-shared`
- **Declared in**: `Navigation/NavHubContracts.cs` <!-- ^[smartdocs-web-shared/code-08] -->

The hub is mapped at `/_nav/hub`. Client and server share one set of constants for the route and the message names. <!-- ^[smartdocs-web-shared/code-08,smartdocs-web/code-route-hub] -->

## 🔀 Message flow

Every message goes from the server to the browser. The hub has no method that a client can call. <!-- ^[smartdocs-web/code-nav-hub-messages] -->

```mermaid
sequenceDiagram
    participant Browser
    participant Host as SmartDocs host
    Browser->>Host: connect to /_nav/hub
    Host-->>Browser: VisibleSpaces
    Host-->>Browser: CountsReady (if counts are known)
    Note over Browser,Host: later, when something changes
    Host-->>Browser: MetadataChanged
    Host-->>Browser: CountsReady
    Host-->>Browser: ArticleChanged
    Host-->>Browser: RefreshRequired
```

*The browser only connects; all five messages travel from the host to the browser.* <!-- ^[smartdocs-web/code-nav-hub-messages] -->

## 📋 Messages

On connection the server sends the caller `VisibleSpaces`, then `CountsReady` only if counts are already known. Later messages go to groups of readers who hold the same roles. <!-- ^[smartdocs-web/code-nav-hub-messages] -->

| Message | Payload | Meaning |
|---|---|---|
| `VisibleSpaces` | List of strings | The space ids this connection can currently see <!-- ^[smartdocs-web-shared/code-08,smartdocs-web-shared/code-48] --> |
| `CountsReady` | `FolderRecord[]` | Current article counts <!-- ^[smartdocs-web/code-33,smartdocs-web/code-nav-hub-messages] --> |
| `MetadataChanged` | `FolderRecord[]` | New records after folders' values changed <!-- ^[smartdocs-web/code-33,smartdocs-web-shared/code-52] --> |
| `ArticleChanged` | String | The path of one Markdown file that changed <!-- ^[smartdocs-web/code-nav-article-changed] --> |
| `RefreshRequired` | None | Folder metadata the reader can or could see changed <!-- ^[smartdocs-web/code-nav-metadata-reconciliation,smartdocs-web-shared/code-48] --> |

The examples below show each message's argument. Their values are examples; the folder record follows this documentation's Reference folder, with an invented count and date.

### `VisibleSpaces`

The browser reloads the page when this list differs from the spaces its page was built with. <!-- ^[smartdocs-web/code-nav-client-updates] -->

```json
["docs", "guides"]
```

### `CountsReady`

The browser updates its menus, counts and footer with these records. This payload has one record; [Folder record payload](#folder-record-payload) explains its fields. <!-- ^[smartdocs-web-client/code-hub-events,smartdocs-web-shared/code-51] -->

```json
[
  {
    "prefix": "06.00-reference",
    "label": "Reference",
    "route": "06.00-reference",
    "short": "Ref",
    "icon": "book",
    "order": 6,
    "hidden": false,
    "topbarHidden": false,
    "topbarAlign": null,
    "classification": "section",
    "hasChildren": true,
    "articleCount": 12,
    "latestArticleUtc": "2026-12-30T00:00:00+00:00",
    "coverage": 2,
    "metadata": {
      "label": "Reference",
      "short": "Ref",
      "icon": "book",
      "order": "6"
    }
  }
]
```

### `MetadataChanged`

The server rebuilds the records for the changed folders and the site root. It sends them to a group only when that group can see a change. The payload has the same shape as [`CountsReady`](#countsready), with the new values. <!-- ^[smartdocs-web-shared/code-52,smartdocs-web/code-52] -->

### `ArticleChanged`

The message goes only to groups that see the article's space. If the open article is affected, the browser checks it again at once and tries to keep your reading position. <!-- ^[smartdocs-web/code-nav-article-changed,smartdocs-web-client/code-article-live-refresh] -->

```json
"guides/getting-started.md"
```

### `RefreshRequired`

The message carries no data; the browser reloads the page. <!-- ^[smartdocs-web/code-92,smartdocs-web-client/code-hub-events] -->

```text
(no arguments)
```

## 🧱 Folder record payload

`CountsReady` and `MetadataChanged` carry an array of `FolderRecord`, the same record the navigation routes return. <!-- ^[smartdocs-web-shared/code-48,smartdocs-web-shared/data-folder-record] -->

| Fields | Meaning |
|---|---|
| `prefix` | The folder the record describes <!-- ^[smartdocs-web-shared/data-folder-record] --> |
| `label`, `route`, `short`, `icon`, `order` | How the folder is shown and reached <!-- ^[smartdocs-web-shared/code-51] --> |
| `hidden`, `topbarHidden`, `topbarAlign` | Menu and top bar presentation <!-- ^[smartdocs-web-shared/code-51] --> |
| `classification`, `hasChildren` | Node kind: `site` (root), `hidden`, `asset` (media folder), `folder` (no menu section found) or `section`; whether it has children <!-- ^[smartdocs-web-shared/code-51] --> |
| `articleCount`, `latestArticleUtc`, `coverage` | Aggregate over the folder; `coverage` is 0 (none), 1 (partial) or 2 (complete) <!-- ^[smartdocs-web-shared/data-coverage-counts,smartdocs-web-shared/code-11] --> |
| `metadata` | String values from the folder's metadata, without reserved fields; empty on the root record <!-- ^[smartdocs-web/code-90] --> |
| `rootSpaceArticles` | Optional counts of the root-mounted space, on the root record for readers who see it <!-- ^[smartdocs-web/code-nav-root-space-counts] --> |

The [`CountsReady` example](#countsready) shows a complete record. <!-- ^[smartdocs-web-shared/code-51] -->

## 🔑 Keys and constraints

**Records replace, they don't add.** The counts are absolute values, and the browser replaces its whole cached record with the pushed one. <!-- ^[smartdocs-web/code-33,smartdocs-web-client/code-07] -->

**Recipients are role sets, not person identifiers.** The server groups connections by signed-in state and roles, and checks what each group can see before it sends. Root count, latest date and coverage are composed for that group. <!-- ^[smartdocs-web/code-52,smartdocs-web/code-33] --> A manual run on a local host on 2 November 2026 observed a push reach a signed-in reader's group while an anonymous connection received none. <!-- ^[smartdocs-web/security-30] -->

**A connection lives no longer than its sign-in session.** The hub closes a connection when the cookie session that authorized it expires. <!-- ^[smartdocs-web/code-route-hub] --> In the same run, with a five-minute session, the close arrived about five minutes after sign-in, the client reconnected anonymously, and a role removed mid-session kept working until then. <!-- ^[smartdocs-web/security-38] -->

**Coverage travels with the count.** `None` renders as `…`, `Partial` as `≥ N` and `Complete` as `N`; `Partial` supersedes `None` and `Complete` supersedes both. <!-- ^[smartdocs-web-shared/code-11] --> An unknown count is therefore never rendered as zero. <!-- ^[smartdocs-web-shared/code-12] -->

## ⚠️ Usage constraints

The browser starts the connection once the page is idle and reconnects automatically. After a reconnection it reloads the page, so it doesn't rely on messages sent while it was away. <!-- ^[smartdocs-web/code-nav-client-updates] -->

The connection is best-effort: if it fails, the page still renders, because navigation is also reachable over Hypertext Transfer Protocol (HTTP). <!-- ^[smartdocs-web-client/code-14] -->

## 🔗 Used by

| Consumer | How |
|---|---|
| `NavChangePublisher` on the server | Sends the messages; wired during startup, before the host begins serving <!-- ^[smartdocs-web/code-nav-hub-messages,smartdocs-web/code-startup-order] --> |
| `NavHubClient` in the browser | Receives all five messages <!-- ^[smartdocs-web-shared/code-48] --> |

## 🔗 Related

- [HTTP and hub endpoints](02-http-endpoints.md) — the routes that return the same records
- [Caching and invalidation](../03.00-architecture/05-caching-and-invalidation.md) — what triggers these messages
- [Browsing the navigation tree](../04.00-use-cases/02-browsing-the-navigation-tree.md) — these messages in the context of a session
