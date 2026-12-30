---
title: "Session 2 brief: host and authorization evidence"
description: "Frozen brief for refreshing the host's code, configuration and data dossiers and creating the authorization dossiers."
publish: false
---

# Session 2 brief: host and authorization evidence

Revision 1, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | Give the Architecture, Reference and Use cases writers current, anchored facts about the host, so they never read source. Unit `investigate-host`, in this order: (1) `smartdocs-web/code`; (2) `smartdocs-web/configuration`; (3) `smartdocs-web/data`; (4) `smartdocs-authorization` code, configuration and security. Done when every existing record still holds, is restated, or is retired with a reason, every question under Method has a record or a dated gap, and the check passes. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `.copilot/context/10.20-app-documentation/10.80-evidence-dossier-schema.md`; `.copilot/context/10.20-app-documentation/30.10-source-sets-and-propagation.md`; `.github/templates/10.20-app-documentation/10.80-doc-evidence-dossier.template.md`; `src/Diginsight.SmartDocs.Web/Program.cs`; `src/Diginsight.SmartDocs.Web/appsettings.json`; `src/Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs`; `src/Diginsight.SmartDocs.Authorization.Abstractions/IRoleProvider.cs`. Also read any source under src/Diginsight.SmartDocs.Web and src/Diginsight.SmartDocs.Authorization.Abstractions, and the four dossiers you own. |
| Write set | `src/docs/_evidence/smartdocs-web/code.md`; `src/docs/_evidence/smartdocs-web/configuration.md`; `src/docs/_evidence/smartdocs-web/data.md`; `src/docs/_evidence/smartdocs-authorization/`; `./asset/run/session-2.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30: read-only az and gh reads, portal and Actions reads, local runs of this repository's host and tools over copied sample content, and the metadata checker. Captures may use local runs, public hosts, testmcdocs and devlearn, with identifiers redacted. The repository is public, so every file you write must be public-safe: name resources by role, never by identifier. Restricted notes go to the run's state folder, never to the repository or the private peer. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. |
| Method | See the Method section below. Delegate only to the manager's allow-listed specialists, at most 10 runs, on disjoint files. Leave model and effort unset when you delegate, because the host resolves them. If a specialist returns records instead of writing them, persist them yourself without changing their meaning. |
| Decided defaults | Missing evidence is a dated gap, never a guess. Keep existing record ids and file names. Customer-specific and private environments are never evidence sources, and their names are never written, even where source names them. Decide within authority and log a decision event. |
| Checks | The table under Checks. One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set, a protected operation or an owner stop. A missed target is not a stop. Scratch files belong in the system temp folder; if one lands in the repository, remove it, log an open-item and continue. Recovery v1: {"session": 2, "minimum": "host-evidence", "failure": "a claim cannot be anchored to current source", "evidence": "the source searched and what it returned", "producer": "investigate-host", "outputs": ["host dossiers", "authorization dossiers"], "authority": "granted: DEC-3-update-not-recreate", "reviewer": "Session 0", "alternate": "a second specialist reads the named source once", "recheck": ["dossier-anchors"], "release": "every record resolves", "fallback": "a dated gap that names what was searched"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 2 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-2.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` at once, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 55 minutes, 900 AI units, 10 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

The registry's drift table says what moved since each dossier's recorded revision. Diff first, then read: `git diff --stat <revision> HEAD -- <paths>` narrows the reading to what changed. Follow the schema's in-place refresh: keep every id, restate changed facts under the same id, retire what no longer holds, append new ids with meaningful slugs, set `verified_commit`, and leave the change manifest `complete`. Never rewrite a whole dossier.

The page map's column *Owns these facts* is your demand list. These questions must each end as a record or a dated gap:

| Dossier | Questions the pages need answered |
|---|---|
| `smartdocs-web/code` | Start-up and request pipeline in order. Every route with verb, purpose and status codes. **Search**: how the index is built, stored, ranked and served, and when the manifest is unavailable. **Rendering**: when Markdown becomes HTML, stored renderings, warm-up, previews. **Navigation**: bootstrap, hub messages, change publication, file watching, counts. **Caching**: what is cached, keys, and what invalidates each. **Access**: how a reader's roles, the route guard and visibility combine; sign-in and sign-out; how a role provider is loaded and called. **Desktop viewer**: launch switches, folders and `.spaces` collections, reader-access preview, file watching, sign-in. **Spaces**: how settings and metadata compose |
| `smartdocs-web/configuration` | Each key: purpose, type, default, relationship to other keys, whether a restart is needed, and a safe example value. The precedence order, including the external overlay. Launch profiles by role; don't name profiles that belong to private environments |
| `smartdocs-web/data` | The reserved storage folder and its parts, the publication revision record, stored renderings, the search index, the metadata contract and the metrics snapshot |
| `smartdocs-authorization` | The role provider interface, module registration and loading, its settings, and what a provider can and cannot decide |

**Example of a finished record**

```markdown
### `code-search-manifest-unavailable`

- **assertion**: While the search index is being rebuilt, the manifest route answers 503 so that clients keep their previous index.
- **where**: `src/Diginsight.SmartDocs.Web/Endpoints/SearchEndpoints.cs`
- **kind**: source
- **observed**: 2026-12-30
- **confidence**: established
```

Record what the code does, not what a comment promises. Before you finish, run the checker below on your four folders or files; it reports missing fields, duplicate ids and locations that no longer exist.

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `dossier-anchors` | End of the unit: `python <state folder>/tools/checks.py dossiers src/docs/_evidence/smartdocs-web/code.md src/docs/_evidence/smartdocs-web/configuration.md src/docs/_evidence/smartdocs-web/data.md src/docs/_evidence/smartdocs-authorization`, where the state folder is `smartdocs-docgen` under the local application-data folder | The command exits 0 and every question under Method has a record or a dated gap | Repair the named records; rerun once |
