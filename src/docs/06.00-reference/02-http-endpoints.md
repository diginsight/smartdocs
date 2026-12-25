---
title: "HTTP and hub endpoints"
author: "Dario Airoldi"
date: "2026-08-18"
description: "Every route this application maps, what it returns, and what guards it."
source_sets:
  - entry-points
  - composition-root
  - authn-authz-surface
---

<!--
verification_stamp:
  generated: "2026-11-02"
  verified: "2026-11-02"
  gate_outcome: "pass-with-gaps"
  evidence:
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-11-02"
    - dossier: "_evidence/smartdocs-web/security.md"
      observed: "2026-11-02"
    - dossier: "_evidence/smartdocs-web/configuration.md"
      observed: "2026-10-28"
  open_gaps: 5
-->

# HTTP and hub endpoints

## 📚 Table of contents

- [🎯 Purpose](#-purpose)
- [📋 Operations](#-operations)
- [🔐 Authorisation](#-authorisation)
- [⚠️ Failure modes](#-failure-modes)
- [📏 Limits](#-limits)
- [🕳️ Open questions](#-open-questions)
- [🔗 Related](#-related)
## 🎯 Purpose

- **Kind**: HTTP minimal-API endpoints and one SignalR hub
- **Component**: `smartdocs-web`
- **Declared in**: `Endpoints/ContentEndpoints.cs`, `Endpoints/NavEndpoints.cs`, `Endpoints/SearchEndpoints.cs`, `Endpoints/TestContentEndpoints.cs`, `Navigation/NavHub.cs`

## 📋 Operations

### Content

| Route | Method | Returns |
|---|---|---|
| `/_content/{**key}` | GET | The raw bytes and content type for a key; 404 when absent ^[code-10] |
| `/_page`, `/_page/{**path}` | GET | Root or route-path rendered page; 204 for hidden/missing, 304 for matching successful-response ETag. `path` isn't a query selector ^[code-61] |

When `Observability:DocumentRetrievalEnabled` is enabled (it is not declared in the base settings, so it is off by default),
[DocumentTelemetry](../../Diginsight.SmartDocs.Web/DocumentTelemetry.cs) emits one
`Smartdocs.Document.Retrieve` activity around each full article-record lookup during
a reader GET. It records the actual mounted key, space ID, accepted full-record
cache hit/miss/unknown outcome, and safe bounded server failure details. This
measures retrieval/render preparation, not HTTP result execution, browser rendering,
or successful authorization/delivery. Missing candidate probes and caller cancellation
are not rendering errors; head-only, navigation, and background reads are excluded.
No endpoint status, validator, cache policy, or response shape changes.

The switch requires `OpenTelemetry:EnableTraces`; host startup fails when traces are off. Set it to `false` to
disable this narrow instrumentation. With it enabled, the existing telemetry
pipeline can use `APPLICATIONINSIGHTS_CONNECTION_STRING` when its explicit
`OpenTelemetry:AzureMonitorConnectionString` is absent; host startup logs a
warning when neither is set.

### Navigation

| Route | Method | Returns |
|---|---|---|
| `/_nav/children?prefix=` | GET | Reader-filtered `NavLevelResponse` with article/folder references and folder records; queues warming at depth 3 ^[code-11] |
| `/_nav/version` | GET | `{ version: long }` — a monotonically increasing value callers can use to detect staleness ^[code-12] |
| `/_nav/total` | GET | Reader-composed root `FolderArticleStats`, or 204 while unknown ^[code-13] |
| `/_nav/index` | GET | Reader-filtered flattened article index ^[code-14] |
| `/_nav/folder?prefix=` | GET | Visible folder record, or the unknown-folder representation when hidden ^[security-26] |
| `/_nav/invalidate?path=` | POST | Discards cached navigation for a path ^[code-15] |

### Full-text search

These same-origin routes are mapped when search is enabled for at least one mounted space.

> **Not established**: this section was written from `Endpoints/SearchEndpoints.cs` after the last evidence capture, so it has no dossier records yet. Re-run the repository-documentation update to anchor it. ^[gap]

| Route | Method | Returns |
|---|---|---|
| `/_search/manifest?space=<id>` | GET | Current verified revision and `mode` (`server` or `local`). Only `local` includes the index URL, schema, digest and lengths. |
| `/_search/index/{spaceId}/{revision}/{digest}` | GET | Gzip-encoded SQLite file for the **current**, public, budget-eligible generation. The digest covers its **decoded** bytes. Both GETs authorize before handling ETags and return `private, no-cache` on success. |
| `/_search/query` | POST | JSON `{scope:"space",spaceId,text}` or `{scope:"all-visible",text}`, optionally with the previous response's `continuation`. Returns `{complete,articles}` and an optional `continuation` when another page exists. Each article has its space, breadcrumb, title, page link and up to two plain-text passages linking directly to the rendered heading. `private, no-store`. |

An empty `articles` array is a verified no-match result. A federation can instead be partial (`complete:false`), or return `204` when there are no visible searchable spaces. An unknown or inaccessible point scope returns `404` without validators; a visible scope with no verified index returns `503` with `Retry-After`. Settled queries are limited to 128 characters, eight tokens and **20 article groups per page**, not twenty matches overall. The endpoints apply a per-address token bucket (`429` when exhausted).

For **Show more**, repeat the same query and scope with the returned `continuation` object unchanged (`{tier,rank,spaceId,version}`). It identifies a position in the deterministic ranking and binds it to the query, reader roles and visible index generations; it is **not** an authorization token. Every page rechecks access before opening or querying indexes. A changed query, authorized scope or generation returns `409`; discard the old results and restart without a continuation. A malformed position returns `400`. Partial responses have no continuation: Retry restarts the search rather than skipping unavailable spaces. `complete` describes space availability, not whether all result pages have been fetched. No exact global total is calculated; the UI says "Showing N matching articles" while more are available.

Search authorizes the reader **before opening or querying a space's SQLite database**, not only before returning its results. For `all-visible`, the server selects the allowed spaces using the same effective permissions as article access; inaccessible indexes are never searched and cannot affect ranking or completeness. Supplying a forbidden `spaceId` does not bypass this check, even for a cached index. Manifest and index downloads also authorize before validators or bytes are returned; restricted spaces never offer a browser-downloadable index. This contract uses SmartDocs' space-wide access policies, not independent per-article ACLs.
### Test-only

These are mapped **only** when `Testing:ContentMutationEnabled` is true. When it is false the routes do not exist, rather than existing and refusing. ^[code-17] ^[configuration-21]

| Route | Method | Returns |
|---|---|---|
| `/_test/article` | POST, DELETE | Creates or removes a content article ^[code-17] |
| `/_nav/metrics?prefix=` | GET | Navigation metrics for a prefix ^[code-17] |

### Hub

| Route | Transport | Messages |
|---|---|---|
| `/_nav/hub` | SignalR | `MetadataChanged`, `CountsReady`. The current root counts are sent on `OnConnectedAsync` ^[code-18] |

### Identity and shell

| Route | Method | Contract |
|---|---|---|
| `/_auth/signin?returnUrl=` | GET | Enabled only with sign-in; OIDC challenge, local return target or `/` ^[configuration-33] |
| `/_auth/signout` | POST | Enabled only with sign-in; validates antiforgery, signs out cookie/OIDC, returns to `/`; invalid form returns 400 ^[configuration-33] |
| `/_site` | GET | Shell state with only visible spaces ^[code-49] |
| `/robots.txt` | GET | Policy derived from anonymous visibility, not requesting identity ^[code-49] |
| `/_branding/logo` | GET | The brand mark configured by `Site:Branding:LogoPath`, with public caching; 404 when none is configured or the configured path was refused ^[security-44] |

## 🔐 Authorisation

| Surface | Guard |
|---|---|
| `/_nav/invalidate` | Opt-in management guard: with `Site:InvalidateApiKey` set, a matching `X-Invalidate-Key` header is required; with no key configured, the endpoint is open. Reader permissions aren't management grants ^[security-05,security-06] |
| `/_test/*`, `/_nav/metrics` | Not mapped at all unless `Testing:ContentMutationEnabled` is true ^[code-17] ^[security-07] |
| Content, pages, navigation, shell and bootstrap | Explicit server-side reader visibility; denied results use missing-content representations ^[security-03,security-04,security-26] |
| `/_branding/logo` | None, by design: the configured mark is served to every caller even when it lives in a protected space, while that file's own URL still answers 404 to readers who can't see it; a path naming an access file is refused at startup ^[security-44] |
| Hub | Server-derived role-set group and per-push visibility evaluation; the connection closes when its sign-in session expires ^[security-30,security-38] |

Nonblank `AzureAd:ClientId` enables optional authentication before reader access. There is no blanket fallback authorization policy: public spaces remain readable anonymously. ^[security-02,security-03] Site-default `authenticated` challenges unsigned page requests before existence lookup. ^[security-26]

Reader-dependent JSON uses `private, no-cache`; injected HTML and restricted successful raw bytes use `private, no-store`. Public Markdown revalidates and public assets retain freshness. Raw authorization precedes content reads and ETag handling; filtered response ETags describe only the reader's response. ^[code-10,code-11,security-27]

A manual run on a local host on 2026-11-02 observed these policies. A protected asset answered 404 with and without `If-None-Match: *`, exactly as a nonexistent key did, and a hidden prefix and a nonexistent one returned byte-identical empty listings. ^[code-65,security-40] The anonymous `/_nav/children?prefix=`, `/_nav/folder?prefix=`, `/_nav/total`, `/_nav/index` and `/_site` responses were byte-identical to the pre-change baseline, with only `Cache-Control` gaining `private`. ^[code-66]

## ⚠️ Failure modes

| Situation | Result |
|---|---|
| A content key does not resolve | 404 ^[code-10] |
| Nothing is known about the root aggregate yet | 204 ^[code-13] |
| A key is configured and the invalidation key does not match | 401 ^[code-15,security-06] |
| The client disconnects mid-request | 499, via an endpoint filter that maps `OperationCanceledException` raised on the request's own `RequestAborted` token ^[code-19] ^[security-20] |
| An unhandled exception outside `Development` | Handled at `/error` in a fresh scope ^[code-38] ^[security-17] |

## 📏 Limits

Front-matter parsing is capped at 64 KB per document, which bounds the cost of scoring a document but is not a request limit. ^[code-22] ^[security-13] The filesystem source rejects a resolved key that falls outside its configured root, so a key containing traversal segments cannot reach a file above the root. ^[security-11]

## 🕳️ Open questions

> **Not established**: whether the response headers, concealment and anonymous response equivalence hold in a deployed environment. They were observed only on a local host with a fixture tree; no deployed-environment run was recorded. ^[gap]

> **Not established**: whether either deployed environment supplies `Site:InvalidateApiKey`. The pipeline writes the setting only when the corresponding optional secret exists, and secret presence is a repository-settings fact this repository does not carry. ^[gap]

> The full-text search endpoints are rate limited. This does not establish equivalent limits on the other anonymous read surfaces. ^[gap]

> **Not established**: no security headers beyond HSTS were found. A content security policy, frame options, referrer policy and MIME-sniffing header were sought in the composition root and `wwwroot`, and in a `web.config`; only HSTS and HTTPS redirection appear, both applied outside `Development` only. ^[gap]

## 🔗 Related

- [Navigation hub contract](03-navigation-hub-contract.md) — the message shapes carried over `/_nav/hub`
- [Configuration settings](01-configuration-settings.md) — the two keys that gate this surface
- [Security posture](../09.00-security/01-security-posture.md) — the posture that follows from the table above
