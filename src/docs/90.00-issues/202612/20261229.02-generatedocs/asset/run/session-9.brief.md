---
title: "Session 9 brief: write the Reference chapter"
description: "Frozen brief for updating nine Reference pages and adding three."
publish: false
---

# Session 9 brief: write the Reference chapter

Revision 1, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | Someone who needs an exact value finds it in one look-up, with an example they can copy. Unit `write-reference`: the 12 pages the page map assigns to Session 9. Done when every setting, route, message and key matches its record, each has an example beside it, and both checks pass. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `./asset/run/writer-guide.md`; `./asset/run/shot-list.md`; `.copilot/context/10.20-app-documentation/10.40-documentation-authoring-criteria.md`; `.copilot/context/10.21-app-documentation-chapters/40.06-reference-chapter-contract.md`; `.github/prompts/10.21-app-documentation-chapters/40.06-create-or-update-reference-chapter.prompt.md`; `.github/instructions/article-writing.instructions.md`; `.github/instructions/documentation.instructions.md`; `src/docs/_evidence/smartdocs-web/code.md`; `src/docs/_evidence/smartdocs-web/configuration.md`; `src/docs/_evidence/smartdocs-web/data.md`; `src/docs/_evidence/smartdocs-web-client/code.md`; `src/docs/_evidence/smartdocs-web-shared/code.md`; `src/docs/_evidence/smartdocs-web-shared/configuration.md`; `src/docs/_evidence/smartdocs-content/data.md`; `src/docs/_evidence/smartdocs-content/configuration.md`; `src/docs/_evidence/smartdocs-content/security.md`; `src/docs/_evidence/smartdocs-authorization/code.md`; `src/docs/_evidence/smartdocs-authorization/configuration.md`; `src/docs/_evidence/smartdocs-authorization/security.md`. Also read the existing Reference pages, the templates the page map names, and the captured images. Dossiers are your only source of facts; for a copied example you may open the file a record names, to copy it exactly. |
| Write set | `src/docs/06.00-reference/`; `./asset/run/session-9.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30: read-only az and gh reads, portal and Actions reads, local runs of this repository's host and tools over copied sample content, and the metadata checker. Captures may use local runs, public hosts, testmcdocs and devlearn, with identifiers redacted. The repository is public, so every file you write must be public-safe: name resources by role, never by identifier. Restricted notes go to the run's state folder, never to the repository or the private peer. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. |
| Method | See the Method section below. Delegate only to the manager's allow-listed specialists, at most 12 runs, on disjoint files. Leave model and effort unset when you delegate, because the host resolves them. If a specialist returns records instead of writing them, persist them yourself without changing their meaning. |
| Decided defaults | Missing evidence is a dated gap, never a guess. Keep existing record ids and file names. Customer-specific and private environments are never evidence sources, and their names are never written, even where source names them. Decide within authority and log a decision event. Session 14 owns every metadata.yml, Home and the glossary. Copy only images that exist. Where the shot list's caption links a documentation page, follow the writer guide instead. |
| Checks | The table under Checks. One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set, a protected operation or an owner stop. A missed target is not a stop. Scratch files belong in the system temp folder; if one lands in the repository, remove it, log an open-item and continue. Recovery v1: {"session": 9, "minimum": "reference-pages", "failure": "a documented key, route or message has no current record", "evidence": "the entry and the dossier read", "producer": "write-reference", "outputs": ["12 Reference pages"], "authority": "granted: DEC-3-update-not-recreate", "reviewer": "Session 15", "alternate": "keep the entry, mark it not established", "recheck": ["figure-trace"], "release": "the entry matches a record", "fallback": "a dated gap on the entry and an open-item"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 9 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-9.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` at once, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 60 minutes, 1100 AI units, 12 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

Follow the writer guide's order of work. Suggested author runs: (1) configuration settings, spaces and site, observability; (2) HTTP and hub endpoints, navigation hub, role provider contract; (3) folder metadata, front matter, navigation rules, access files, unified metadata; (4) the overview, last.

**Every setting row** gives purpose, type, default, what it depends on, whether a restart is needed, and a safe example. Group settings by what the reader wants to do, not by file. Never copy a whole settings file.

| Setting | Purpose | Type and default | Example |
|---|---|---|---|
| `Site:Search:Enabled` | Turns search on for the whole site. | true or false; `true` | `"Search": { "Enabled": true }` |

**Every route row** gives the verb, purpose, who may call it, success and failure codes. **Every schema** has a complete, valid example directly below it. The role provider page shows the smallest working provider, taken from the repository's sample.

Open each page with two sentences on when a reader needs it, and link the Architecture page that explains the idea. The overview indexes pages by what they answer and links the tool pages in Other components. The existing pages are the strongest in the set: keep their structure and correct what drifted.

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `figure-trace` | After each author run and at the end: `python <tools>/checks.py pages src/docs/06.00-reference` | The command exits 0, apart from links to pages other sessions are still writing, logged as one open-item | Repair the named lines; rerun once |
| `disclosure-scan` | End of the unit: `python <tools>/checks.py disclosure src/docs/06.00-reference` | The command exits 0; examples use invented values | Replace the value; rerun |
