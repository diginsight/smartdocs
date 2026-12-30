---
title: "Session 8 brief: write the Architecture chapter"
description: "Frozen brief for updating six Architecture pages and adding five."
publish: false
---

# Session 8 brief: write the Architecture chapter

Revision 1, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | A newcomer understands how SmartDocs works after two pages, and a developer finds the design of any part after three. Unit `write-architecture`: the 11 pages the page map assigns to Session 8, with their 14 diagrams and one screenshot. Done when every page meets the writer guide, each diagram answers its question, and both checks pass. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `./asset/run/writer-guide.md`; `./asset/run/shot-list.md`; `.copilot/context/10.20-app-documentation/10.40-documentation-authoring-criteria.md`; `.copilot/context/10.21-app-documentation-chapters/40.03-architecture-chapter-contract.md`; `.github/prompts/10.21-app-documentation-chapters/40.03-create-or-update-architecture-chapter.prompt.md`; `.github/instructions/article-writing.instructions.md`; `.github/instructions/documentation.instructions.md`; `src/docs/_evidence/smartdocs-web/code.md`; `src/docs/_evidence/smartdocs-web/data.md`; `src/docs/_evidence/smartdocs-web/configuration.md`; `src/docs/_evidence/smartdocs-web-client/code.md`; `src/docs/_evidence/smartdocs-web-shared/code.md`; `src/docs/_evidence/smartdocs-content/data.md`; `src/docs/_evidence/smartdocs-authorization/code.md`; `src/docs/_evidence/prerender-tool/code.md`; `src/docs/_evidence/desktop-installer/code.md`. Also read the existing Architecture pages, the templates the page map names, and the captured images. Dossiers are your only source of facts; don't read product source. |
| Write set | `src/docs/03.00-architecture/`; `./asset/run/session-8.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30: read-only az and gh reads, portal and Actions reads, local runs of this repository's host and tools over copied sample content, and the metadata checker. Captures may use local runs, public hosts, testmcdocs and devlearn, with identifiers redacted. The repository is public, so every file you write must be public-safe: name resources by role, never by identifier. Restricted notes go to the run's state folder, never to the repository or the private peer. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. |
| Method | See the Method section below. Delegate only to the manager's allow-listed specialists, at most 12 runs, on disjoint files. Leave model and effort unset when you delegate, because the host resolves them. If a specialist returns records instead of writing them, persist them yourself without changing their meaning. |
| Decided defaults | Missing evidence is a dated gap, never a guess. Keep existing record ids and file names. Customer-specific and private environments are never evidence sources, and their names are never written, even where source names them. Decide within authority and log a decision event. Session 14 owns every metadata.yml, Home and the glossary. Copy only images that exist. Where the shot list's caption links a documentation page, follow the writer guide instead. |
| Checks | The table under Checks. One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set, a protected operation or an owner stop. A missed target is not a stop. Scratch files belong in the system temp folder; if one lands in the repository, remove it, log an open-item and continue. Recovery v1: {"session": 8, "minimum": "architecture-pages", "failure": "a page's core fact has no record", "evidence": "the missing question and the dossiers read", "producer": "write-architecture", "outputs": ["11 Architecture pages"], "authority": "granted: DEC-3-update-not-recreate", "reviewer": "Session 15", "alternate": "write the page around the facts that exist and mark the gap", "recheck": ["figure-trace"], "release": "the page passes the check", "fallback": "a dated gap on the page and an open-item"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 8 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-8.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` at once, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 60 minutes, 1100 AI units, 12 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

Follow the writer guide's order of work. Suggested author runs: (1) system, host, client, shared library; (2) rendering, search, sources and storage; (3) caching, authentication and access, Desktop viewer; (4) the overview, last.

| Page | What makes it good |
|---|---|
| Overview | One logical picture and a reading order. A reader can choose the right next page in ten seconds |
| System architecture | Context first (who and what SmartDocs talks to), then the parts. No class names in the first half |
| Host application | The start-up order and the path of one request, then how it is deployed |
| Browser client | What the browser does itself and what it always asks the host |
| Shared library | How a folder and its metadata become the navigation tree, with one worked example |
| Caching and invalidation | What a reader sees after an edit and why; then the layers, keys and triggers |
| Rendering | When Markdown becomes HTML, what is stored, what the browser draws, which syntax works |
| Search | From an article to an index to a result, including what happens while the index is rebuilt |
| Authentication and access | How one request is decided, step by step, including the default when nothing is declared. No bypass detail |
| Desktop viewer | How the same host becomes a private local viewer, and that filtering there is a preview, not protection |
| Sources and storage | How content reaches the host, what is stored where, and what is external |

Give each of the eleven architecture diagrams from the request coverage table its one home, and don't repeat a diagram on two pages.

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `figure-trace` | After each author run and at the end: `python <tools>/checks.py pages src/docs/03.00-architecture` | The command exits 0, apart from links to pages other sessions are still writing, logged as one open-item | Repair the named lines; rerun once |
| `disclosure-scan` | End of the unit: `python <tools>/checks.py disclosure src/docs/03.00-architecture` | The command exits 0 and no image shows an identifier or a person | Remove or replace; log an open-item |
