---
title: "Session 1 brief: foundation"
description: "Frozen brief for the foundation session: documentation configuration, component registry, page map, shot list and check rules."
publish: false
---

# Session 1 brief: foundation

Revision 1, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | Give every later session one agreed set of ids, pages, figures and check rules, so none of them has to rediscover the repository. In order: (1) `seed-bindings`: done when the documentation configuration states every register input as a value or a named absence, and the envelope has its approver and date. (2) `discover-registry`: done when the registry lists all ten components, keeps every existing id, and names for each existing dossier what changed in source since its recorded revision. (3) `map-pages-and-slots`: done when every page has one writer session, every figure has one slot id and one capturing session, and each check rule can be run without judgement. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `./01-generate-smartdocs-documentation.analysis.md` (sections Component registry to Recorded decisions); `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `.copilot/context/10.20-app-documentation/10.50-documentation-bindings.md`; `.copilot/context/10.20-app-documentation/10.30-discovery-model.md`; `.copilot/context/10.20-app-documentation/10.31-discovery-component-registry.md`; `.copilot/context/10.20-app-documentation/10.60-documentation-structure.md`; `.copilot/context/10.20-app-documentation/20.30-page-shape-catalogue.md`; `.copilot/context/10.20-app-documentation/10.70-evidence-access-policy.md`; `.copilot/context/10.20-app-documentation/10.80-evidence-dossier-schema.md`; `.copilot/context/10.21-app-documentation-chapters/README.md`; `.copilot/context/10.22-app-documentation-security/README.md`; `.github/skills/evidence-capture/SKILL.md`; `.github/instructions/validation-artifacts.instructions.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `src/Diginsight.SmartDocs.slnx`. Open a chapter contract in `.copilot/context/10.21-app-documentation-chapters/README.md`'s folder only when a page's shape is unclear. |
| Write set | `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `./asset/run/shot-list.md`; `./asset/run/session-1.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30. Approved: creating `tests/validation/bindings/` for the documentation configuration; read-only repository and Git reads. No live read is needed in this session. Leave the AGENTS.md role rows unchanged. The repository is public, so every file you write must be public-safe: no resource id, subscription or tenant id, private host name, account name or workstation path. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. |
| Method | See [Method](#method) and [Output shapes](#output-shapes). Discovery of build, solution and pipeline declarations is yours; delegate deeper reading only to the manager's allow-listed specialists, at most 8 runs. Leave model and effort unset when you delegate, because the host resolves them. |
| Decided defaults | Keep all existing file names and evidence ids. A new page takes the next number in its chapter. Mermaid is the default diagram and belongs to the page's writer. Screenshots and console images belong to Sessions 4, 5 or 7. Frames are 1280×720 at scale 1. Alt text is at most 125 characters; each figure has one italic caption that links the item shown. A fact has one home page; other pages link to it. Missing evidence is a dated gap. `tests/validation/` has no catalogue: record that as a named absence and don't create one. |
| Checks | The table under [Checks](#checks). One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set or a protected operation. A missed target is not a stop. Recovery v1: {"session":1,"minimum":"binding-registry-map","failure":"a binding value or component id cannot be settled from the inputs","evidence":"the unresolved row and the sources read","producer":"map-pages-and-slots","outputs":["documentation configuration","registry","page map","shot list"],"authority":"granted: DEC-5-scope-defaults","reviewer":"Session 0","alternate":"keep the existing id or value and record a named absence","recheck":["binding-approved","ownership-disjoint"],"release":"every register row has a value or named absence and write sets are disjoint","fallback":"source-only evidence with dated gaps"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 1 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-1.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` for the first unit straight away, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 50 minutes, 900 AI units, 8 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

**`seed-bindings`.** Write the configuration in the order of the binding register. Use the owner's answers below exactly; don't widen them.

| Envelope field | Value to record |
|---|---|
| `environments` | `local` (this repository's host and command-line tools over copied sample content, outside the repository); `testmcdocs`, including the public documentation host; `devlearn`, an overlay whose deployment target is the App Service of the `testmc` environment (confirmed by Session 0 on 2026-12-30); the public GitHub pages of this repository |
| `resource_kinds` | App Service, storage account and blob container, resource group, Entra app registration, GitHub workflows, runs and environments |
| `data_classes` | `metadata`, `aggregates` |
| `operations` | `read-only` |
| `exclusions` | Values of secrets, keys, connection strings, tokens, cookies and application settings; blob content of restricted spaces; personal data; every write, trigger, restart or publication; application tests; every other subscription or resource |
| `approved_by`, `approved_on` | Repository owner; 2026-12-30 |

Also record: local capture preparation is authorized (build and start the host, the metadata checker and the other `eng/` tools with an artifacts path outside the repository, over copied sample content, using the dependencies the projects already declare); restricted notes go to the run's state folder, never to the private peer; the requested outcome is `render-ready` with this repository's own host as the renderer, and publication is not authorized; captures may use local runs, public hosts, `testmcdocs` and `devlearn` with identifiers redacted, and cloud-portal blades are evidence only.

**`discover-registry`.** Rebuild the registry over the existing `src/docs/_evidence/_discovery.md`, keeping its ids. The ten components are `smartdocs-web`, `smartdocs-web-client`, `smartdocs-web-shared`, `smartdocs-content`, `smartdocs-authorization`, `metadata-checks`, `prerender-tool`, `sample-role-provider`, `desktop-installer` and `pe-artifacts`. For each existing dossier run `git diff --stat <revision> HEAD -- <source paths>` and record what moved. Recorded revisions: `0be62f2` for the host's code and security and the shared library's code; `ebb6ee2` for the host's configuration and the client's code; `8eb2c65` for every other dossier. List the areas (code, data, configuration, environment, devops, security) that apply to each component, and give each one to a session: host and authorization to 2; client, shared, content, `eng/` tools and installer to 3; environments to 4; delivery and `pe-artifacts` to 5; security posture to 6.

**`map-pages-and-slots`.** Start from the tree in the analysis (Home plus ten chapters, 45 existing pages, about 33 new). Merge or drop a new page only when its evidence is too thin, and log a `decision` event with the reason; never drop a chapter. Read enough of each existing page to say whether its evidence drifted. Plan about 30 to 40 screenshots and console images in total: enough to show the product, and none that only decorates.

**Example of a finished decision event:** `python scripts/pe/plan_run.py beacon add --session 1 --unit map-pages-and-slots --state decision --note "Merged 'sample role provider' into 'authentication and access': one source file, no separate task for a reader" <beacon path>`.

## Output shapes

**Page map, `./asset/run/page-map.md`.** One table per chapter, one row per page. `State` is `new`, `update` (its evidence drifted) or `check` (no known drift).

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures |
|---|---|---|---:|---|---|---|---|---|
| `src/docs/03.00-architecture/07-search.md` | new | Search | 8 | `10.20-doc-architecture-page` | `smartdocs-web/code`, `smartdocs-web-client/code` | `src/Diginsight.SmartDocs.Web/Endpoints/SearchEndpoints.cs` | Index build, ranking, when the manifest is unavailable | `sl-search-flow`, `sl-search-overlay` |

**Shot list, `./asset/run/shot-list.md`.** One row per screenshot or console image; Mermaid diagrams need only their slot id in the page map.

| Slot | Page | Kind | Captured by | Surface | Route or steps | Frame | Alt text | Caption | Safety |
|---|---|---|---:|---|---|---|---|---|---|
| `sl-search-overlay` | `src/docs/03.00-architecture/07-search.md` | screenshot | 7 | local host | Open `/`, press Ctrl+K, type "configuration" | Overlay with three results | The search overlay listing three matching pages | *The search overlay, served by the search endpoint.* | Sample content only |

**Check rules**, as the last section of the page map. One row for each of `ownership-disjoint`, `dossier-anchors`, `figure-trace`, `disclosure-scan` and `structure-check`, with an exact pattern or command and its allow-list.

| Check | Rule | Allowed exceptions |
|---|---|---|
| `disclosure-scan` | No match for a GUID, `/subscriptions/`, a `C:\Users\` path, an email address or a private host name in text, file names or image metadata | Values under `repository.deliberately_public` in root metadata.yml; `document_id` values in metadata comments; the host the root README.md already publishes |

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `binding-approved` | After `seed-bindings` | The configuration names environments, resource kinds, read-only operations, exclusions, approver and date, and every other register input has a value or a named absence | Fill the missing row; rerun once |
| `ownership-disjoint` | After `map-pages-and-slots` | Every page has exactly one writer session, every slot exactly one capturing session, and no two writer sessions share a chapter folder | Correct the map; rerun once |
