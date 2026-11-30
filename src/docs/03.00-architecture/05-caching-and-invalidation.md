---
title: "Caching and invalidation"
author: "Dario Airoldi"
date: "2026-08-18"
description: "How a site with no build step avoids doing the same work twice, and how it learns that content changed."
source_sets:
  - composition-root
  - settings-sources
  - options-model
  - entry-points
  - domain-model
  - authn-authz-surface
  - pipeline-definition
---

<!--
verification_stamp:
  generated: "2026-11-02"
  verified: "2026-11-02"
  gate_outcome: "pass-with-gaps"
  body_amended: "2026-11-30"
  amendment_scope: "Change-driven caching and durable Blob publication recovery; dossiers await regeneration."
  evidence:
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-11-02"
    - dossier: "_evidence/smartdocs-web/configuration.md"
      observed: "2026-10-28"
    - dossier: "_evidence/smartdocs-web/data.md"
      observed: "2026-08-18"
    - dossier: "_evidence/smartdocs-web/devops.md"
      observed: "2026-08-18"
    - dossier: "_evidence/smartdocs-web/environment.md"
      observed: "2026-08-18"
    - dossier: "_evidence/smartdocs-web/security.md"
      observed: "2026-11-02"
  open_gaps: 4
-->

# Caching and invalidation

## 📚 Table of contents

- [🎯 Purpose and context](#-purpose-and-context)
- [🧱 Structure](#-structure)
- [🔀 Key flows](#-key-flows)
- [🔗 Dependencies](#-dependencies)
- [🧭 Design decisions](#-design-decisions)
- [🕳️ Open questions](#-open-questions)
- [🔗 Related](#-related)
## 🎯 Purpose and context

Rendering at request time is the design commitment. Caching is what makes that commitment affordable, and invalidation is what keeps it honest. This page describes both, and the several independent layers they are spread across.

## 🧱 Structure

| Layer | What it holds | Established by |
|---|---|---|
| `CachedContentSource` | Document bytes, per space and path | ^[code-09,data-11] |
| `CachedDynamicNavBuilder` | Built navigation levels, in an in-process memory cache | ^[code-34,data-14] |
| Folder metrics | Article counts and latest dates per folder, seeded at startup from a JSON snapshot | ^[code-36,data-09,data-10] |
| Access-file facts | Parsed root access files, cached by mount; effective requirements aren't cached | ^[code-48] |
| Redis (optional) | A passive store behind SmartCache | ^[configuration-10,configuration-20] |
| Service Bus (optional) | Cross-instance invalidation messages | ^[configuration-11,configuration-19] |

```mermaid
flowchart TB
    subgraph Instance["Application instance"]
        Req[Request] --> Nav[CachedDynamicNavBuilder]
        Req --> Src[CachedContentSource]
        Nav --> Metrics[Folder metrics]
        Src --> SC[SmartCache]
        Nav --> SC
    end
    SC -.optional.-> Redis[(Redis)]
    SC -.optional.-> SB[[Service Bus topic]]
    Pipeline[Publish workflow] -->|POST /_nav/invalidate| Nav
```

## 🔀 Key flows

### The cache key

`ContentPathCacheKey` is a value type over the space and the path. ^[data-12] Because the key carries the space, two spaces holding a file at the same path cannot collide — the failure a plain path string would have permitted.

The access-file cache stores missing, valid, or invalid outcomes; unreadable outcomes aren't cached. Requirements and visible totals are recomputed from those facts for the reader, not stored as principal-specific shared entries. ^[code-48,code-50,configuration-38] Reader-dependent JSON revalidates privately, injected HTML and restricted asset bytes aren't stored, and public assets retain their public freshness policy. ^[code-53]

### The two optional companions

Neither is required, and both are wired only when their configuration is present.

**Service Bus** is added when *both* a connection string and a topic name resolve. ^[configuration-19] The public settings file declares the topic name but no connection string, with a comment stating the connection string comes from a key vault. ^[configuration-11] The subscription name is a fresh `Guid` per process, so every running instance receives every message — the correct semantic for invalidation, since each instance holds its own in-memory copy. ^[configuration-19]

**Redis** is added when a configuration string resolves. ^[configuration-20] The public settings file declares an empty configuration and a key prefix of `smartdocs-content:`. ^[configuration-10] With the configuration empty, Redis is not wired.

### Learning that content changed

**When deployed**, content arrives in a blob container. The publish workflow tells the site explicitly: after uploading content and removing the blobs that no longer have a local counterpart ^[devops-25], it issues `POST /_nav/invalidate`, carrying `X-Invalidate-Key` when a key is configured ^[devops-26]. It retries that call, and reads the navigation version back out of the response to confirm the site acted on it rather than something on the way answering `200`; when every attempt fails the step fails, because a green run that published nothing anyone can see is the outcome worth preventing.

> **Not established**: the change-detection model introduced on 2026-11-30. The source now applies every change through one notifier, watches filesystem spaces that set `WatchForChanges`, accepts a JSON list of changed paths on the invalidation endpoint, has the publish workflow send the paths whose content hash changed, and defaults every `ContentFreshness` tolerance to 31 days so reuse ends on a change notification rather than on a timer. The code, configuration and devops dossiers this page was built from predate that change; regenerate them before restating this section. The change and its browser validation are recorded in the November 30 standard-navigation performance analysis under `90.00-issues`. ^[gap]

> **Not established by these dossiers:** the subsequent durable Blob publication protocol. The implementation now writes a reserved revision marker before/after managed publication and verifies it before reusing Blob-backed cache entries. Missed notifications recover through that marker, and an incomplete or unavailable publication fails closed. The local two-host edit/revocation validation and rollout contract are in the [performance follow-up](../90.00-issues/202611/20261126.02-performance-analysis/03-standard-navigation-performance.analysis.md#durable-blob-publication-and-missed-notification-recovery); Azure deployment and broker tests remain open. This extends the change-detection gap above rather than certifying the older source dossiers. ^[gap]

The guard is opt-in by configuration: when `Site:InvalidateApiKey` is set, the endpoint compares the supplied key against it with `CryptographicOperations.FixedTimeEquals` and returns `401` on mismatch; when no key is configured, the endpoint is open. ^[code-15,security-05,security-06]

### Propagating counts

`NavChangePublisher` is wired after the application is built and before the host begins serving. ^[code-35] It sends absolute `FolderRecord` arrays to role-set groups, filters their non-root records, and composes the root for each recipient set. Hidden-only mutations don't generate `MetadataChanged` for readers who see no changed content. ^[code-33,code-52] Snapshot format 2 preserves cells and `rootOwn`, not reader-specific totals. ^[code-51]

A manual run on a local host on 2026-11-02 saw a push update a signed-in reader's counts without a reload while an anonymous connection received nothing. It also saw the hub close a connection when its sign-in session expired; the client then reconnected anonymously and received the anonymous counts. ^[code-63,code-64,security-38]

## 🔗 Dependencies

Diginsight.SmartCache provides the caching primitives; `AddSmartCache(...).AddHttp()` is the base registration ^[configuration-18], and the Service Bus and Redis registrations are conditional additions on top ^[configuration-19,configuration-20].

## 🧭 Design decisions

**Cache content facts, then filter at the boundary.** SmartCache registration is unconditional; its configured expirations are outer limits, while the access-file freshness setting bounds reuse of parsed access facts. ^[configuration-09,configuration-38] Reader visibility and totals are composed after those shared facts are retrieved. ^[code-47,code-48,code-50] The same 2026-11-02 run observed private cache policies on reader-filtered responses, and anonymous navigation and site responses byte-identical to the pre-change baseline apart from `Cache-Control`. ^[code-65,code-66]

**Persist the metrics snapshot outside the application folder.** The snapshot path comes from `Site:MetricsSnapshotPath` when that is non-empty, and otherwise sits beside the application binaries. ^[code-37] The pipeline sets that value as an App Service application setting on both deployments. ^[devops-18]

**Warm ahead of the reader.** Requesting a navigation level also starts a fire-and-forget warm of two levels deeper. ^[code-11]

## 🕳️ Open questions

> **Not established**: whether hub expiry, the response headers and anonymous response equivalence hold in a deployed environment. They were observed only on a local host with a fixture tree; no deployed-environment run was recorded. ^[gap]

> **Not established**: how long after a publish a reader sees new content. The three mechanisms above — the invalidation call, the metrics drain and the hub push — are each established separately, but no record joins them into one latency figure. The navigation-metrics drain is debounced by 400 ms (`FolderMetricsIndex.cs`, line 30); that is a lower bound on scheduling delay, not a user-visible latency. No rationale for the value is recorded, no test pins it, and no end-to-end latency was measured. ^[gap]

> **Not established**: no retention or lifecycle policy for the content container was found. The publish workflow removes blobs no longer present in the source, but that is a mirror operation rather than a retention policy. ^[gap]

## 🔗 Related

- [System architecture](01-system-architecture.md) — where caching sits in the request path
- [The host](02-host-application.md) — the composition that wires these layers
- [Reference](../06.00-reference/index.md) — the SmartCache settings and the invalidation endpoint
- [DevOps](../10.00-devops/index.md) — the publish workflow that triggers invalidation
