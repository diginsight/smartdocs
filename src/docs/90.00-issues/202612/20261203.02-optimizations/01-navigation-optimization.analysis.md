---
title: "Navigation optimization: metadata and article pipelines"
author: "Dario Airoldi"
date: "2026-12-03"
categories: [analysis, performance, navigation]
description: "Separates legacy metadata compatibility from the current article cache, reads a warm navigation trace correctly, and proposes a lean metadata and article pipeline."
---

# Navigation optimization: metadata and article pipelines

Date: 2026-12-03  
Status: original investigation retained below; metadata retirement implemented on 2026-12-03.  
Companion: [implementation plan](01-navigation-optimization.plan.md).

## Metadata retirement update

The compatibility findings below describe the **pre-migration baseline**, not
the current supported runtime. The host now accepts only versioned
`metadata.yml` (`smartdocs-metadata/v1`), retains the schema identifier for future
versioning, and caches strict snapshots under `metadata-v3`. Legacy flat parsing,
separate access-file parsing/merging and the compatibility option have been removed.
The `article-v2` pipeline is unchanged.

The 344 flat files in the seven content roots of the multi-space overlay and 11 in this documentation
tree have been converted with equivalent navigation projections. The seven root
policies were preserved byte-for-byte. Historical metadata examples are inert
text, not live carriers. Current-source parser/provider/publication checks are in
`eng\metadata-checks`; the publisher rejects retired carriers and invalid metadata.

Use the [current contract](../../../06.00-reference/08-unified-metadata-contract.md)
and [conversion appendix](../../../11.00-appendix/02-legacy-metadata-conversion.md).
These local changes do not publish content to Azure or establish hosted rollout
acceptance. The original measurements and inventory below remain useful evidence,
but their old supported-format and missing-validator statements are superseded.

## 1. Answers and recommendation

| Question | Finding |
|---|---|
| What is `metadata-v2-legacy`? | The shared metadata snapshot cache namespace selected whenever `Site:LegacyMetadataCompatibility` is true. It does **not** mean that this request loaded a legacy file. |
| Why is it used? | The default configuration enables transitional reads of root `access.metadata.yml`. All metadata scopes receive the compatibility namespace, even folders that never read an access carrier. |
| Can it be dismissed? | The legacy **access-carrier** mode can be disabled after policy validation and rollout checks. The seven inspected content roots already have canonical root policies and no legacy access carriers. That is not proof about production Blob contents or other deployments. |
| Is all metadata modern already? | No. Unversioned flat `metadata.yml` parsing is a separate compatibility path, unaffected by that switch. It is still used by 344 folder files in the seven content roots of the multi-space overlay, plus 11 files in this checkout's documentation. |
| What is `article-v2`? | The current consolidated article cache: source, parsed head, rendered HTML/TOC/title, serialized page response and validators in one per-file record. It is not a legacy renderer. Keep it. |
| Can articles use one lean implementation? | They already use one server-side render/cache pipeline in normal server and WASM navigation. Obsolete raw-render/probing fallback APIs can be retired after checking consumers; do not replace the current consolidated cache. |
| Does compatibility explain the supplied warm latency? | Not demonstrated. Both displayed entries are cache hits. The trace shows no metadata source read/parser call or article render. Profile instrumentation and cache-hit work separately from cold compatibility overhead. |

There are three independent version concepts: metadata schema `smartdocs-metadata/v1`, metadata cache namespace `metadata-v2`, and article cache namespace `article-v2`. Their numbers do not select older versus newer application execution modes.

## 2. Scope and evidence

The investigation follows this checkout's runtime sources and publication script, the supplied trace, and a read-only filename/schema-marker inventory of the configured local content roots of the multi-space overlay. It does not change application code, configuration, content repositories, plugin code, or Azure resources.

Primary evidence:

- [Metadata acquisition and caching][metadata-provider], [parser][metadata-parser], [carrier recognition][metadata-files].
- [Access projection][access-provider], [effective requirements][requirements], [request-scoped reader state][reader].
- [Article cache][articles], [route candidate resolution][rendered], [authorized page resolver][authorized].
- [Shared loader][loader], [client HTTP source][http-source], [client registration][client-program], [component hydration][content-view].
- [Folder navigation][nav-builder], [folder projections][folder-records], [navigation cache][nav-cache].
- [Content endpoints][endpoints], [route guard][route-guard], [bootstrap middleware][bootstrap].
- [Current freshness defaults][freshness], [revision-aware cache wrapper][coordinated-cache], [durable Blob revisions][blob-revisions].
- [Unified metadata contract][contract], [base configuration][settings], and the content publish script.

No latency benchmark or application test run was performed for this documentation-only task. Inventory results below are lexical classifications, not a substitute for parser/policy validation.

## 3. Reading the supplied trace correctly

Trace: the supplied warm-navigation trace (identifier kept in the internal companion), beginning at `2026-12-03T11:10:00.858`.

| Span | Approximate inclusive duration | What it establishes |
|---|---:|---|
| `ReaderAccess.InitializeAsync` | 62 ms reported | Captures principal roles; does not load every space policy. The preceding `62.3s` START-column value is not this method's duration. |
| `NavigationBootstrapMiddleware.InvokeAsync` | 929 ms reported | A surrounding middleware span, not 929 ms spent solely on bootstrap serialization. |
| `ContentEndpoints.ResolvePageAsync` | 894 ms | Rendered-page API handling, including resolution and authorization. |
| `AuthorizingRenderedPageResolver.ResolveRenderedAsync` | 855 ms | Candidate selection plus access check. |
| `RenderedPageProvider.ResolveRenderedAsync` | 413 ms | Uses `article-v2`; the shown candidate is a cache hit created at 11:08:19. |
| `SpaceVisibilityEvaluator.EvaluateSpaceAsync` | 344 ms | Evaluates the selected space for this reader. |
| `ContentMetadataProvider.GetAsync` | 196 ms | Uses the cached root `metadata.yml` of the desktop-client space, created at 11:08:09. |

Reported durations and wall-clock timestamp differences are approximate; do not add inclusive nested spans.

The request contains `ContentEndpoints.ResolvePageAsync`, so this excerpt is the rendered-page API path, not evidence that every full-document request follows exactly this stack. The current bootstrap middleware skips its buffering work for `/_page` and `/_nav`, but its activity still surrounds downstream execution. Full-document entry additionally uses the route guard and shell initialization.

The month-old minimum creation date is consistent with the **current 31-day read tolerance**, not evidence that the cached entry itself is a month old. Both entries were created roughly two minutes earlier.

There are substantial intervals between DEBUG records. Logging, activity formatting, sink cost, debugger effects, scheduling and other process load are candidates for measurement, not established causes. The inspected local multi-space overlay enables Diginsight DEBUG and SmartDocs TRACE, with Log4Net on and console/debug sinks off. In particular, do not claim that `DebugEnabled` is currently true or that disabling it alone fixes this trace.

Removing cold-path legacy reads cannot directly eliminate hundreds of milliseconds of warm work that did not execute those reads. First measure cache-hit CPU/wall time with controlled observability settings.

## 4. Metadata hierarchy: what applies where

### 4.1 Storage root, space root, folder and article

```text
Site configuration
  +-- space A: route /space-a -> physical content root
  |     +-- metadata.yml                  root navigation + repository + access
  |     +-- 03-architecture/
  |           +-- metadata.yml            this folder's navigation only
  |           +-- 01-system-architecture.md  article YAML frontmatter + Markdown
  |           +-- subsystem/
  |                 +-- metadata.yml      this folder's navigation only
  +-- space B: another mount and physical root
```

The content root is the configured `FileSystem:RootPath` or Blob container root, not necessarily the Git repository root. Mounted paths disambiguate spaces in cache keys. Site root identity comes from site settings; configured mount title/order remain authoritative for mount identity.

| Data | Resolution and inheritance |
|---|---|
| Folder navigation | Read that folder's `metadata.yml`. No recursive parent-field merge. Missing metadata uses normal defaults/name/title inference. Hiding an ancestor removes its branch from navigation, but is not an inherited ACL. |
| Article title/author/date/publish/draft | Read the article's own frontmatter/head. Not inherited from directory YAML. Draft/unpublished suppresses navigation; it is not an authorization boundary. |
| Access | Whole-space policy from the content-root snapshot. Site default + configured space floor + root `access.requires` are additive. Folder/file checks map to their owning space. |
| Nested access/repository mappings | Invalid in versioned folder metadata; they do not establish folder-specific permissions. A misplaced legacy access file likewise restricts nothing and is never public content. |
| Repository classification | Root-only metadata for authoring/classification; not a runtime role grant. |
| Counts/latest date | Metadata may seed values; computed folder metrics supply actual coverage/counts where available. |

### 4.2 Modern acquisition

`ContentMetadataProvider` owns acquisition through the physical per-space source, parsing and the shared `MetadataSnapshotEnvelope`. Navigation and access are projections of that snapshot:

```text
physical metadata.yml -> MetadataParser -> shared snapshot cache
                                      +-> FolderMeta -> navigation/folder records
                                      +-> AccessFileProvider adapter -> access requirements
```

Despite its historical name, `AccessFileProvider` does **not** maintain a second independent policy cache or reread a policy file on each access check. `AccessRequirementResolver` composes requirements; `ReaderAccess` already memoizes per-space reader verdicts for the request. Do not propose either consolidation or request-local memoization as missing features.

Cache fills are coalesced. Root snapshots use the Access tolerance; other folders use Structure. Invalid/unreadable states are explicit, logged, and fail closed for access; optional absence is distinct from invalid policy.

### 4.3 Two different legacy paths

**A. Legacy root access carrier**

With compatibility enabled, a cold root snapshot reads canonical `metadata.yml`, then probes `access.metadata.yml`. If the legacy file is absent, the provider also lists children to detect noncanonical carrier names. Thus even a fully migrated root currently pays an unnecessary legacy probe and listing on cold fill.

- Legacy-only valid policy is projected into the unified snapshot with a migration warning.
- Equivalent canonical/legacy policies coexist with a warning.
- Conflicting or invalid legacy policies make the snapshot invalid; canonical policy does not silently override them.
- `LegacyMetadataCompatibility=false` selects `metadata-v2`, stops the legacy access read, and avoids that legacy-absence listing when the canonical file exists.
- Missing canonical metadata still requires applicable naming/missing validation.

The namespace separation prevents a canonical-only host from accidentally accepting a snapshot assembled using legacy policy. Renaming `metadata-v2-legacy` without changing behavior would be cosmetic, not migration.

**B. Unversioned flat navigation YAML**

`MetadataParser` still accepts the old flat shape, including aliases, optional document fences and old duplicate-key ordering/value behavior. It normalizes the document for YAML parsing, then uses `FolderMeta.Parse` for compatible literal navigation projection.

That is materially different from strict versioned YAML:

- `label: Example # note` historically preserves the suffix as literal text.
- `short: null` can mean literal text rather than YAML null.
- Duplicate keys/aliases and invalid numeric/date values have historical projection behavior.
- Custom scalar fields may exist; versioned metadata rejects unknown keys.
- Reserved access/repository fields are excluded from browser navigation.

The modern schema validates types, lowercase keys, supported fields, aliases and placement. Simply inserting a schema line into every old file is **not** a semantics-preserving converter. Turning the access compatibility flag off leaves this flat parser fully active.

Article frontmatter is a separate supported format. Its scalar parser is not the obsolete folder-metadata parser and must not be deleted as part of this migration.

## 5. Inventory and retirement readiness

The multi-space overlay stack resolves to these accessible local roots, one local clone per space. Counts include nested historical/sample assets under each content root.

| Space | `metadata.yml` | Versioned schema markers | Flat/other | Legacy access carriers |
|---|---:|---:|---:|---:|
| The desktop-client space | 79 | 1 | 78 | 0 |
| The model-editor space | 116 | 1 | 115 | 0 |
| The plugin-delivery space | 152 | 1 | 151 | 0 |
| The device-API space | 1 | 1 | 0 | 0 |
| The event-adapter space | 1 | 1 | 0 | 0 |
| The telemetry-gateway space | 1 | 1 | 0 | 0 |
| The dispatcher space | 1 | 1 | 0 | 0 |
| This checkout's documentation, not one of these seven mounts | 11 | 0 | 11 | 0 |

All seven active roots contain a versioned root metadata file and a top-level access section. The 344 remaining files in those roots have no recognized modern schema marker. Actual parsing and effective-policy comparison remain rollout gates.

One `repository.metadata.yml` exists under a historical asset folder of the plugin-delivery space, not at its active content root. Do not blindly rewrite documentary fixtures. The runtime protects that name but does not acquire it as a repository-policy fallback. The contract describes transitional authoring-tool support; the inspected local publisher does not implement a general repository-metadata migration.

The desktop-client, model-editor and plugin-delivery spaces require root policy. The other four roots do not. If an optional-policy deployment still depended on a legacy policy, switching compatibility off could silently reduce its requirement to the site/space floors rather than merely hide the space. Inventory **all** spaces, not only required-policy spaces.

The content publish script still accepts either a root canonical access section or legacy access carrier, and detects the canonical section with a text regex. It is not equivalent to strict metadata validation. Host-only cleanup would leave publishers capable of producing unsupported content.

### Validation tooling availability

The contract mentions `eng\metadata-checks\MetadataChecks.csproj`; that harness is **absent from the checkout this analysis targeted**. A copy exists in the sibling SmartDocs product checkout under `eng\metadata-checks`, with parser, provider, article consolidation, candidate invalidation, delivery-boundary and Blob-recovery checks. Its project reference targets that sibling checkout, not this source tree.

It is useful prior art, not proof this checkout passes. Before implementation, bring the relevant focused coverage into a test target referencing this checkout, or explicitly retarget the harness. Do not report a sibling test run as validation of the current application.

## 6. Article rendering and caching

### 6.1 Current normal pipeline

```text
route -> ordered candidate file keys -> CachedContentSource article-v2 record
                                         | cold/full promotion:
                                         | source -> head -> Markdig -> page JSON + ETags
                                         v
                  selected actual ContentKey + cached RenderedPage/response
                                         |
                              reader authorization
                                         |
                    SSR/bootstrap or /_page JSON response
                                         |
                           WASM hydration/navigation
```

The record can initially be head-only, populated by navigation. The first page/raw-content request promotes it to a full record. Later head revalidation can mark a full record as needing validation; it must not return an old body as a validated new page. This is intentional consolidation, not two competing caches.

The direct-memory peek in `GetArticleRecordAsync` obtains a previous version for conditional revalidation. It deliberately does not bypass SmartCache's freshness, coordination and invalidation checks.

On cold full fill, Markdig builds HTML, rewritten links, TOC and word count; the page's JSON and response ETag are stored with the source/head. On warm full hit, no render or page JSON serialization is needed. If origin validation finds the same source ETag, a complete previous render can be reused. Blob supports conditional reads; the filesystem source currently reads/hashes bytes to establish equality.

Binary assets bypass article caching. Missing candidates are cached under their own file keys. `RenderedPageProvider` has no separate route cache: it reapplies candidate precedence so addition/deletion of a preferred file takes effect through file invalidation.

Candidate order is part of current behavior: root `index.md`, `readme.md`, `README.md`; otherwise explicit `.md`, or `<route>.md`, `<route>/index.md`, `overview.md`, `readme.md`, `README.md`. Navigation/cache recognition also includes `.qmd`, whereas this candidate generator is `.md`-centric. Preserve behavior during cleanup and add characterization; extension support changes need a separately explicit decision.

### 6.2 What really remains from older article implementations

| Path | Current reachability | Recommendation |
|---|---|---|
| `PageLoader` optional rendered resolver, raw renderer and candidate probing | Both application DI graphs provide a rendered resolver which handles found/missing/hidden cases. Raw fallback is not the normal app route. | Make rendered resolution mandatory for the supported application; check direct/test/library users first. |
| `HttpContentSource.IContentPathResolver.ResolveAsync` | Historical raw-page protocol with `X-Content-Key`; current `/_page` returns JSON and does not emit that header. Current rendered resolver handles navigation first. | Retire this obsolete protocol adapter, not reinterpret JSON as Markdown. |
| Endpoint serialization fallback when response bytes/ETag are absent | Current successful server resolver supplies cached bytes. Shared resolver contract still allows alternatives. | Tighten the server delivery contract/tests before removing fallback; this is not warm-path double serialization today. |
| Raw `/_content` endpoint | Still required for linked images/assets; Markdown may have external consumers. | Keep asset delivery. Audit consumers before changing raw Markdown support. |
| `BackgroundRevalidationCache` | Definition exists, no consumers/registration found in the three application projects. | Candidate for independent dead-code deletion after solution-wide consumer/build checks; not the cache in this trace. |
| `article-v2`, source/head promotion, server Markdig | Current consolidated implementation. | Keep. No new cache version or second renderer is justified merely by their names. |

The browser registers no Markdown renderer. Initial prerendered content is restored through persisted/bootstrap state; subsequent navigation calls `/_page`. Client Mermaid-to-SVG processing is not a duplicate Markdown rendering pipeline.

## 7. Freshness, invalidation and authorization constraints

The current [freshness options][freshness] and [base settings][settings] use 31 days for Content, Missing, Structure, NavLevel and Access. These are **read tolerances**, not a 31-day permission cache TTL. Cache retention is separately configured. The older 30-second/5-minute descriptions in the [metadata contract][contract] are stale relative to current code and must be corrected during implementation.

Correctness therefore relies heavily on invalidation:

- File changes and publication notifications invalidate articles, listings, metadata and affected navigation branches.
- Metadata carrier changes broaden to their containing folder; a root policy change invalidates that space's descendants and ancestor projections.
- Generation/origin checks reject stale in-flight or foreign snapshots after invalidation.
- Blob cache access additionally verifies the durable publication manifest through `CoordinatedSmartCache`; this can perform network work even when an article record is a hit. Checks are coalesced per request/space. The inspected local roots use FileSystem, so Blob verification is not an explanation for those local roots.
- `ReaderAccess` keeps reader-specific decisions request-local. Shared article records contain content, not a shared user's access verdict.
- Authorization remains before delivery and conditional 304 decisions. A hidden selected candidate must never fall through to a different file.
- Root policy changes must reach navigation fingerprints/hub refresh and connected readers, not only page bodies.

Do not replace authoritative cache checks with unconditional direct-memory returns, remove legacy-carrier raw/alias/branding denial guards, or add a shared principal-verdict cache to make logs shorter.

## 8. Proposed lean end state

1. One canonical, strictly versioned folder metadata format, with root-only access/repository mappings.
2. One shared metadata acquisition/cache, with navigation and policy projections.
3. One server article record and renderer; one rendered-page navigation protocol.
4. Existing branch invalidation, durable revision verification, policy isolation and request-local authorization retained.
5. Compatibility code removed only after content/publisher migration and behavior-parity gates.
6. Performance changes selected using controlled warm/cold measurements, not inferred from `legacy` or `v2` in a log label.

Disabling old access-carrier reads is the smallest near-term change for the inspected local setup. Strict folder-metadata retirement is a larger content migration. Removing dormant article fallback code reduces maintenance complexity but should not be sold as a proven fix for the supplied warm latency.

## 📚 References

- `src/docs/90.00-issues/202612/20261203.02-optimizations/01-navigation-optimization.analysis.internal.md` — the original text with the real space names, local paths and environment identifiers.
[metadata-provider]: ../../../../Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs
[metadata-parser]: ../../../../Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs
[metadata-files]: ../../../../Diginsight.SmartDocs.Web/Metadata/MetadataFiles.cs
[access-provider]: ../../../../Diginsight.SmartDocs.Web/Authorization/AccessFileProvider.cs
[requirements]: ../../../../Diginsight.SmartDocs.Web/Authorization/AccessRequirementResolver.cs
[reader]: ../../../../Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs
[articles]: ../../../../Diginsight.SmartDocs.Web/ContentSources/CachedContentSource.cs
[rendered]: ../../../../Diginsight.SmartDocs.Web/Rendering/RenderedPageProvider.cs
[authorized]: ../../../../Diginsight.SmartDocs.Web/Authorization/AuthorizingRenderedPageResolver.cs
[loader]: ../../../../Diginsight.SmartDocs.Web.Shared/Services/PageLoader.cs
[http-source]: ../../../../Diginsight.SmartDocs.Web.Client/HttpContentSource.cs
[client-program]: ../../../../Diginsight.SmartDocs.Web.Client/Program.cs
[content-view]: ../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs
[nav-builder]: ../../../../Diginsight.SmartDocs.Web/Navigation/DynamicNavBuilder.cs
[folder-records]: ../../../../Diginsight.SmartDocs.Web/Navigation/FolderRecordProvider.cs
[nav-cache]: ../../../../Diginsight.SmartDocs.Web/Navigation/CachedDynamicNavBuilder.cs
[endpoints]: ../../../../Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs
[route-guard]: ../../../../Diginsight.SmartDocs.Web/Endpoints/PageRouteGuard.cs
[bootstrap]: ../../../../Diginsight.SmartDocs.Web/Navigation/NavigationBootstrapMiddleware.cs
[freshness]: ../../../../Diginsight.SmartDocs.Web/Caching/ContentFreshnessOptions.cs
[coordinated-cache]: ../../../../Diginsight.SmartDocs.Web/Caching/CoordinatedSmartCache.cs
[blob-revisions]: ../../../../Diginsight.SmartDocs.Web/Caching/BlobRevisionCoordinator.cs
[contract]: ../../../06.00-reference/08-unified-metadata-contract.md
[settings]: ../../../../Diginsight.SmartDocs.Web/appsettings.json
