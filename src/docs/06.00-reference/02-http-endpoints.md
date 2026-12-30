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
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.10-doc-api-unit@2.0.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/data.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# HTTP and hub endpoints

Come here when you call the SmartDocs host from a script or a client and need the exact route, verb and status codes. For how the host fits these together, read [Host application](../03.00-architecture/02-host-application.md).

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [📋 Operations](#operations)
- [🧾 Request and response examples](#request-and-response-examples)
- [🔐 Authorisation](#authorisation)
- [⚠️ Failure modes](#failure-modes)
- [📏 Limits](#limits)
- [🔗 Related](#related)

## 🎯 Purpose

- **Kind**: Hypertext Transfer Protocol (HTTP) endpoints and one SignalR hub
- **Component**: `smartdocs-web`
- **Declared in**: `Endpoints/ContentEndpoints.cs`, `Endpoints/NavEndpoints.cs`, `Endpoints/SearchEndpoints.cs`, `Endpoints/SiteEndpoints.cs`, `Endpoints/AuthEndpoints.cs`, `Endpoints/TestContentEndpoints.cs`, `Navigation/NavHub.cs` <!-- ^[smartdocs-web/code-61,smartdocs-web/code-route-site,smartdocs-web/code-54,smartdocs-web/code-search-route-query,smartdocs-web/code-route-hub] -->

## 📋 Operations

The routes fall into groups by what they serve. A browser reads through them; a publishing script uses the navigation group to report changed files. <!-- ^[smartdocs-web/code-nav-change-publication,smartdocs-web/security-05] -->

```mermaid
flowchart TB
    Browser["<i class='bi bi-browser-edge'></i> Browser"] -->|"reads pages and files"| Content["<i class='bi bi-file-code'></i> Content<br/>/_content, /_page"]
    Browser -->|"reads menus, hears changes"| Nav["<i class='bi bi-broadcast'></i> Navigation and hub<br/>/_nav"]
    Browser -->|"searches"| Search["<i class='bi bi-search'></i> Search<br/>/_search"]
    Browser -->|"signs in, reads the shell"| Shell["<i class='bi bi-key'></i> Identity and shell<br/>/_auth, /_site"]
    Script["<i class='bi bi-terminal'></i> Publishing script"] -->|"reports changed paths"| Nav
```

*Which endpoint group serves what.* <!-- ^[smartdocs-web/code-nav-change-publication,smartdocs-web/code-route-hub] -->

In the tables, "a reader" means any caller, signed in or not; what each one gets depends on the spaces they may see. <!-- ^[smartdocs-web/security-03] -->

### Content and pages

| Method and route | Purpose | Who may call | Success | Failure |
|---|---|---|---|---|
| `GET /_content/{**key}` | Raw bytes of one file, with its content type <!-- ^[smartdocs-web/code-10] --> | A reader who may see the key <!-- ^[smartdocs-web/code-10] --> | 200, or 304 for a matching entity tag <!-- ^[smartdocs-web/code-route-content-status] --> | 404 hidden or absent <!-- ^[smartdocs-web/code-route-content-status] --> |
| `GET /_page`, `GET /_page/{**path}` | Rendered page as JSON (JavaScript Object Notation) <!-- ^[smartdocs-web/code-61] --> | A reader <!-- ^[smartdocs-web/code-61] --> | 200, 304; 204 when the route is allowed but has no page <!-- ^[smartdocs-web/code-61] --> | 401, 403, 404, 503 <!-- ^[smartdocs-web/code-61] --> |
| `GET /`, `GET /{*path}` | The page itself, in HyperText Markup Language (HTML) <!-- ^[smartdocs-web/code-route-components,smartdocs-web/code-route-error] --> | A reader who may see the route <!-- ^[smartdocs-web/security-26] --> | 200 <!-- ^[smartdocs-web/code-route-page-guard] --> | 401, 403, 404, 503 <!-- ^[smartdocs-web/code-route-page-guard] --> |

The `path` in `/_page/{**path}` is part of the route, not a query parameter. When document telemetry is on, article retrievals also emit a trace span; see [Logging and telemetry settings](09-observability.md). <!-- ^[smartdocs-web/code-61,smartdocs-web/code-obs-document-telemetry] -->

### Navigation

| Method and route | Purpose | Who may call | Success | Failure |
|---|---|---|---|---|
| `GET /_nav/children?prefix=` | One menu level <!-- ^[smartdocs-web/code-11] --> | A reader; the list is filtered <!-- ^[smartdocs-web/code-11] --> | 200, 304 <!-- ^[smartdocs-web/code-11] --> | 499 client gone <!-- ^[smartdocs-web/code-route-nav-read-status] --> |
| `GET /_nav/folder?prefix=` | One folder record <!-- ^[smartdocs-web/code-61] --> | A reader; a hidden folder looks unknown <!-- ^[smartdocs-web/code-61] --> | 200, 304 <!-- ^[smartdocs-web/code-61] --> | 499 <!-- ^[smartdocs-web/code-route-nav-read-status] --> |
| `GET /_nav/version` | A number to detect stale menus; it restarts with the host, so treat any difference as a change <!-- ^[smartdocs-web/code-12] --> | A reader <!-- ^[smartdocs-web/security-04] --> | 200 <!-- ^[smartdocs-web/code-route-nav-read-status] --> | 499 <!-- ^[smartdocs-web/code-route-nav-read-status] --> |
| `GET /_nav/total` | Article totals for the whole site <!-- ^[smartdocs-web/code-13] --> | A reader; counts cover visible spaces <!-- ^[smartdocs-web/code-13] --> | 200, or 204 while unknown <!-- ^[smartdocs-web/code-13] --> | 499 <!-- ^[smartdocs-web/code-route-nav-read-status] --> |
| `GET /_nav/index` | Flat list of articles <!-- ^[smartdocs-web/code-14] --> | A reader; the list is filtered <!-- ^[smartdocs-web/code-14] --> | 200 <!-- ^[smartdocs-web/code-route-nav-read-status] --> | 499 <!-- ^[smartdocs-web/code-route-nav-read-status] --> |
| `POST /_nav/invalidate?path=` | Drop cached navigation for changed paths <!-- ^[smartdocs-web/code-15] --> | A caller presenting the configured notification key; any caller when none is configured <!-- ^[smartdocs-web/code-15,smartdocs-web/security-06] --> | 200 <!-- ^[smartdocs-web/code-15] --> | 400 malformed body, 401 wrong key <!-- ^[smartdocs-web/code-15] --> |

### Full-text search

These routes exist only when at least one mounted space enables search. <!-- ^[smartdocs-web/code-search-enablement] -->

| Route and purpose | Who may call | Success and failure |
|---|---|---|
| `GET /_search/manifest?space=`<br>Current index revision and whether to search on the server or in the browser <!-- ^[smartdocs-web/code-search-route-manifest] --> | A reader who may see the space <!-- ^[smartdocs-web/code-search-route-manifest] --> | Success: 200, 304 <!-- ^[smartdocs-web/code-search-route-manifest] --><br>Failure: 404, 429, 503 with `Retry-After` <!-- ^[smartdocs-web/code-search-route-manifest,smartdocs-web/code-search-manifest-unavailable] --> |
| `GET /_search/index/{spaceId}/{revision}/{digest}`<br>Compressed SQLite index for searching in the browser <!-- ^[smartdocs-web/code-search-route-index] --> | A reader, for an unrestricted space with browser delivery on <!-- ^[smartdocs-web/security-search-access] --> | Success: 200, 304 <!-- ^[smartdocs-web/code-search-route-index] --><br>Failure: 404 not offered or outdated, 429, 503 <!-- ^[smartdocs-web/code-search-route-index,smartdocs-web/code-search-request-limits] --> |
| `POST /_search/query`<br>Search one space or all visible spaces <!-- ^[smartdocs-web/code-search-route-query] --> | A reader; only visible spaces are searched <!-- ^[smartdocs-web/security-search-access] --> | Success: 200; 204 when no space is visible <!-- ^[smartdocs-web/code-search-route-query] --><br>Failure: 400, 404, 409, 429, 503 <!-- ^[smartdocs-web/code-search-route-query,smartdocs-web/code-search-request-limits] --> |
| `GET /_search/openapi/search.json`<br>OpenAPI description of the search routes <!-- ^[smartdocs-web/code-search-route-openapi] --> | Any caller, in Development only <!-- ^[smartdocs-web/code-search-route-openapi] --> | Success: 200 <!-- ^[smartdocs-web/code-search-route-openapi] --><br>Failure: Not served elsewhere <!-- ^[smartdocs-web/code-search-route-openapi] --> |

For what these routes search and how results are ranked, see [Search](../03.00-architecture/07-search.md).

### Identity and shell

| Method and route | Purpose | Who may call | Success | Failure |
|---|---|---|---|---|
| `GET /_auth/signin?returnUrl=` | Start sign-in with the identity provider <!-- ^[smartdocs-web/code-54] --> | Any caller, when sign-in is on <!-- ^[smartdocs-web/code-54] --> | Sign-in challenge; only a local return address is used <!-- ^[smartdocs-web/code-54] --> | Route absent when sign-in is off <!-- ^[smartdocs-web/security-sign-in-off] --> |
| `POST /_auth/signout` | End the session <!-- ^[smartdocs-web/code-54] --> | A form carrying a valid antiforgery token <!-- ^[smartdocs-web/code-54] --> | Redirect to `/` <!-- ^[smartdocs-web/code-54] --> | 400 without a valid token <!-- ^[smartdocs-web/code-54] --> |
| `GET /_site` | Site shell: title and visible spaces <!-- ^[smartdocs-web/code-route-site] --> | A reader <!-- ^[smartdocs-web/code-route-site] --> | 200 <!-- ^[smartdocs-web/security-40] --> | — |
| `GET /robots.txt` | Crawler policy, built for an anonymous reader <!-- ^[smartdocs-web/code-route-robots] --> | Any caller <!-- ^[smartdocs-web/code-route-robots] --> | 200 <!-- ^[smartdocs-web/code-route-robots] --> | — |
| `GET /_branding/logo` | The configured brand mark <!-- ^[smartdocs-web/code-route-branding-logo] --> | Any caller <!-- ^[smartdocs-web/code-route-branding-logo] --> | 200 <!-- ^[smartdocs-web/code-route-branding-logo] --> | 404 none found or refused <!-- ^[smartdocs-web/code-route-branding-logo] --> |

### Hub

| Method and route | Purpose | Who may call | Success | Failure |
|---|---|---|---|---|
| SignalR `/_nav/hub` | Push live changes to the browser; see the [hub contract](03-navigation-hub-contract.md) <!-- ^[smartdocs-web/code-nav-hub-messages] --> | A reader; pushes are filtered by role set <!-- ^[smartdocs-web/security-30] --> | Connection receives messages <!-- ^[smartdocs-web/code-nav-hub-messages] --> | Closed when the sign-in session expires <!-- ^[smartdocs-web/code-route-hub] --> |

### Desktop viewer only

The Desktop viewer adds two routes of its own, and accepts requests only from the window it opened. <!-- ^[smartdocs-web/code-desktop-loopback-guard] -->

| Method and route | Purpose | Who may call | Success | Failure |
|---|---|---|---|---|
| `GET /_desktop/open/{secret}` | Admit the viewer's own window, once per run <!-- ^[smartdocs-web/code-desktop-loopback-guard] --> | The window the viewer launches <!-- ^[smartdocs-web/security-desktop-loopback] --> | Redirect <!-- ^[smartdocs-web/code-desktop-loopback-guard] --> | 403 <!-- ^[smartdocs-web/code-desktop-loopback-guard] --> |
| `POST /_desktop/signin` | Sign in through the system browser <!-- ^[smartdocs-web/code-desktop-sign-in] --> | The viewer's window <!-- ^[smartdocs-web/code-desktop-sign-in] --> | 204 <!-- ^[smartdocs-web/code-desktop-sign-in] --> | 403, 405, 503 <!-- ^[smartdocs-web/code-desktop-sign-in] --> |

### Test only

These are mapped **only** when `Testing:ContentMutationEnabled` is true, which is off by default. When it is false the routes do not exist. They don't check the reader, so never enable them on a shared site. <!-- ^[smartdocs-web/code-17,smartdocs-web/security-07,smartdocs-web/code-route-test-mutation] -->

| Method and route | Purpose | Who may call | Success | Failure |
|---|---|---|---|---|
| `POST /_test/article?folder=&name=`, `DELETE /_test/article?folder=&name=` | Write or remove a probe article <!-- ^[smartdocs-web/code-route-test-mutation] --> | Any caller, when mapped <!-- ^[smartdocs-web/code-route-test-mutation] --> | 200 <!-- ^[smartdocs-web/code-route-test-mutation] --> | 400 invalid path <!-- ^[smartdocs-web/code-route-test-mutation] --> |
| `GET /_nav/metrics?prefix=` | Navigation count details <!-- ^[smartdocs-web/code-route-test-mutation] --> | Any caller, when mapped <!-- ^[smartdocs-web/code-route-test-mutation] --> | 200 <!-- ^[smartdocs-web/code-route-test-mutation] --> | — |

## 🧾 Request and response examples

The values below are examples; the folder record follows this documentation's Reference folder, with an invented count and date. JSON names follow the shared contract types. <!-- ^[smartdocs-web-shared/data-search-contracts,smartdocs-web-shared/data-folder-record] -->

### Menu level

`GET /_nav/children?prefix=` answers with child references and the folder records they point to; the [hub contract](03-navigation-hub-contract.md#folder-record-payload) explains the record's fields. An article child carries its node in `leaf` instead of a `folderPrefix`. <!-- ^[smartdocs-web/code-11,smartdocs-web-shared/data-folder-record] -->

```json
{
  "children": [{ "folderPrefix": "06.00-reference", "leaf": null }],
  "folders": [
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
}
```

### Version and totals

`GET /_nav/version` returns this shape. <!-- ^[smartdocs-web/code-12] -->

```json
{ "version": 42 }
```

`GET /_nav/total` returns the count, latest date and coverage, with a null author; coverage `2` means complete. <!-- ^[smartdocs-web/code-13,smartdocs-web-shared/data-coverage-counts] -->

```json
{
  "count": 12,
  "latestUtc": "2026-12-30T00:00:00+00:00",
  "latestAuthor": null,
  "coverage": 2
}
```

### Invalidation

Set a notification key for every hosted site; requests to refresh its content must then present it. The key is `Site:InvalidateApiKey`, sent in the `X-Invalidate-Key` header; without a configured key the endpoint is open. With no body, or no path at all, everything is dropped. <!-- ^[smartdocs-web/code-15,smartdocs-web/code-nav-change-publication] -->

```json
{ "paths": ["guides/getting-started.md"] }
```

The answer says whether the drop covered all content or the listed paths. <!-- ^[smartdocs-web/code-15] -->

```json
{ "version": 43, "scope": "paths", "count": 1 }
```

### Search

The manifest names the delivery mode. In `local` mode it also carries the index address, digest, sizes and schema. <!-- ^[smartdocs-web/code-search-route-manifest] -->

```json
{ "spaceId": "docs", "revision": "r1", "mode": "server" }
```

A query names a scope, `space` with a `spaceId` or `all-visible`, and the text. <!-- ^[smartdocs-web/code-search-route-query] -->

```json
{ "scope": "space", "spaceId": "docs", "text": "install", "continuation": null }
```

The answer groups passages by article, up to two per article. <!-- ^[smartdocs-web-shared/code-search-types] -->

```json
{
  "complete": true,
  "articles": [
    {
      "spaceId": "docs",
      "title": "Install",
      "href": "/guides/install",
      "breadcrumb": "Guides",
      "matches": [
        {
          "heading": "Run the host",
          "href": "/guides/install#run-the-host",
          "excerpt": "Start the host, then open the site."
        }
      ]
    }
  ]
}
```

An empty `articles` array with `complete: true` means nothing matched. `complete: false` means a visible space couldn't be searched, and then no continuation is offered. <!-- ^[smartdocs-web/code-search-query-order] -->

For **Show more**, repeat the same query with the returned `continuation` object (`tier`, `rank`, `spaceId`, `version`) unchanged. It isn't an access grant. A 409 means it no longer matches, so search again without it. <!-- ^[smartdocs-web-shared/data-search-contracts,smartdocs-web/code-search-route-query] -->

## 🔐 Authorisation

| Surface | Guard |
|---|---|
| `/_nav/invalidate` | Notification key guard. Set a notification key for every hosted site; requests to refresh its content must then present it. Without a configured key the endpoint is open. Reader permissions aren't management grants <!-- ^[smartdocs-web/security-05,smartdocs-web/security-06] --> |
| `/_test/*`, `/_nav/metrics` | Not mapped at all unless `Testing:ContentMutationEnabled` is true <!-- ^[smartdocs-web/code-17,smartdocs-web/security-07] --> |
| Content, pages, navigation, shell and bootstrap | Explicit server-side reader visibility; denied raw files and folders look like missing ones <!-- ^[smartdocs-web/security-03,smartdocs-web/security-04,smartdocs-web/security-26] --> |
| Search | Visibility is checked before a space's index is opened; a hidden space answers like an unknown one <!-- ^[smartdocs-web/security-search-access] --> |
| `/_branding/logo` | None, by design: the configured mark is served even when it lives in a protected space, while that file's own address stays protected <!-- ^[smartdocs-web/security-44] --> |
| Hub | Server-derived role-set group and per-push visibility evaluation; the connection closes when its sign-in session expires <!-- ^[smartdocs-web/security-30,smartdocs-web/security-38] --> |

A non-blank `AzureAd:ClientId` turns sign-in on. There is no blanket fallback authorization policy: public spaces stay readable anonymously. <!-- ^[smartdocs-web/security-02,smartdocs-web/security-default-visibility] --> A site that requires sign-in by default answers 401 to anonymous page requests without looking the route up. <!-- ^[smartdocs-web/security-26] -->

Reader-dependent JSON uses `private, no-cache`; injected HTML and restricted raw files use `private, no-store`. Public Markdown revalidates and public assets stay cacheable. <!-- ^[smartdocs-web/security-27] -->

A manual run on a local host on 2 November 2026 observed that a protected file answered 404 both with and without `If-None-Match: *`, so an entity tag doesn't reveal it. <!-- ^[smartdocs-web/security-40] -->

## ⚠️ Failure modes

| Situation | Result |
|---|---|
| The client disconnects during a `/_nav` request | 499, rather than a server error <!-- ^[smartdocs-web/code-19,smartdocs-web/code-route-nav-read-status] --> |
| Published content is temporarily unavailable | 503 with `Retry-After: 5`, if the response hasn't started <!-- ^[smartdocs-web/code-pipeline-publication-unavailable] --> |
| A page needs sign-in and the web host has none configured | 503 <!-- ^[smartdocs-web/code-route-page-guard] --> |
| A refused page request | A status page, or an immediate sign-in challenge when `Site:Authorization:AutoRedirectToSignIn` is on <!-- ^[smartdocs-web/code-route-status-page] --> |
| An unhandled exception outside `Development` | The exception handler re-executes `/error`, which has no dedicated endpoint <!-- ^[smartdocs-web/code-route-error] --> |

## 📏 Limits

| Limit | Value |
|---|---|
| Search request body | 4096 bytes <!-- ^[smartdocs-web/code-search-request-limits] --> |
| Search request rate | Per remote address, a bucket of 40 tokens refilled by 20 every 5 seconds; 429 with `Retry-After: 5` <!-- ^[smartdocs-web/code-search-request-limits] --> |
| Search text | 2 to 128 characters and at most eight words <!-- ^[smartdocs-web-shared/data-search-expression] --> |
| Results per answer | 20 articles <!-- ^[smartdocs-web-shared/code-search-types] --> |
| Time to authorize a query | Three seconds, then 503 <!-- ^[smartdocs-web/code-search-route-query] --> |

Front-matter parsing is capped at 64 KB per document, which bounds the cost of reading a document but is not a request limit. <!-- ^[smartdocs-web/code-22,smartdocs-web/security-13] --> The filesystem source rejects a key that resolves outside its configured root. <!-- ^[smartdocs-web/security-11] -->

## 🔗 Related

- [Navigation hub contract](03-navigation-hub-contract.md) — the message shapes carried over `/_nav/hub`
- [Configuration settings](01-configuration-settings.md) — the keys that gate these routes
- [Security posture](../09.00-security/01-security-posture.md) — the posture that follows from the table above
