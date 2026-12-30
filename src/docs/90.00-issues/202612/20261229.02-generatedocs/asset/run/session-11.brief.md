---
title: "Session 11 brief: write Infrastructure and DevOps"
description: "Frozen brief for five Infrastructure pages and ten DevOps pages."
publish: false
---

# Session 11 brief: write Infrastructure and DevOps

Revision 1, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | An operator understands what SmartDocs needs to run, how the two reference environments are built, and how a change reaches readers. Unit `write-infrastructure-devops`: the 15 pages the page map assigns to Session 11. Done when declared and observed facts are labelled everywhere, the four kinds of delivery are never mixed up, and both checks pass. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `./asset/run/writer-guide.md`; `./asset/run/shot-list.md`; `.copilot/context/10.20-app-documentation/10.40-documentation-authoring-criteria.md`; `.copilot/context/10.20-app-documentation/20.40-physical-architecture-record-model.md`; `.copilot/context/10.21-app-documentation-chapters/40.05-infrastructure-chapter-contract.md`; `.copilot/context/10.21-app-documentation-chapters/40.10-devops-chapter-contract.md`; `.github/prompts/10.21-app-documentation-chapters/40.05-create-or-update-infrastructure-chapter.prompt.md`; `.github/prompts/10.21-app-documentation-chapters/40.10-create-or-update-devops-chapter.prompt.md`; `.github/instructions/article-writing.instructions.md`; `.github/instructions/documentation.instructions.md`; `src/docs/_evidence/smartdocs-web/environment.md`; `src/docs/_evidence/smartdocs-web/devops.md`; `src/docs/_evidence/smartdocs-web/configuration.md`; `src/docs/_evidence/smartdocs-content/devops.md`; `src/docs/_evidence/prerender-tool/devops.md`; `src/docs/_evidence/desktop-installer/code.md`; `src/docs/_evidence/desktop-installer/configuration.md`; `src/docs/_evidence/desktop-installer/devops.md`; `src/docs/_evidence/pe-artifacts/code.md`. Also read the existing pages of both chapters, the templates the page map names, and the captured images. Dossiers are your only source of facts. |
| Write set | `src/docs/05.00-infrastructure/`; `src/docs/10.00-devops/`; `./asset/run/session-11.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30: read-only az and gh reads, portal and Actions reads, local runs of this repository's host and tools over copied sample content, and the metadata checker. Captures may use local runs, public hosts, testmcdocs and devlearn, with identifiers redacted. The repository is public, so every file you write must be public-safe: name resources by role, never by identifier. Restricted notes go to the run's state folder, never to the repository or the private peer. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. |
| Method | See the Method section below. Delegate only to the manager's allow-listed specialists, at most 12 runs, on disjoint files. Leave model and effort unset when you delegate, because the host resolves them. If a specialist returns records instead of writing them, persist them yourself without changing their meaning. |
| Decided defaults | Missing evidence is a dated gap, never a guess. Keep existing record ids and file names. Customer-specific and private environments are never evidence sources, and their names are never written, even where source names them. Decide within authority and log a decision event. Session 14 owns every metadata.yml, Home and the glossary. Copy only images that exist. Where the shot list's caption links a documentation page, follow the writer guide instead. The records `devops-12` and `devops-26` changed in this run: rewrite every existing sentence that cites them from the current record. The workflow on the newest upstream commit differs from the one described, so name the commit a statement belongs to where it matters. |
| Checks | The table under Checks. One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set, a protected operation or an owner stop. A missed target is not a stop. Scratch files belong in the system temp folder; if one lands in the repository, remove it, log an open-item and continue. Recovery v1: {"session": 11, "minimum": "infrastructure-and-devops-pages", "failure": "an environment fact has no declared or observed record", "evidence": "the fact and the dossier read", "producer": "write-infrastructure-devops", "outputs": ["15 pages"], "authority": "granted: DEC-3-update-not-recreate", "reviewer": "Session 16", "alternate": "state the declared view alone", "recheck": ["figure-trace", "disclosure-scan"], "release": "each fact is labelled declared or observed", "fallback": "a dated gap on the page and an open-item"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 11 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-11.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` at once, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 60 minutes, 1100 AI units, 12 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

Follow the writer guide's order of work. Suggested author runs: (1) both environment pages, physical architecture, Desktop installation; (2) DevOps pages 01 to 05; (3) DevOps pages 06 to 09; (4) both overviews, last.

**Infrastructure.** The overview first gives general hosting guidance: what any SmartDocs site needs, in plain words. A clearly separate section then introduces `testmc` and `testmcdocs` as examples, not as the recommended design. Each environment page covers purpose, a physical diagram, a categorized inventory, each resource's role, connectivity, storage, configuration and security dependencies, operations, and how it differs from the other one. Name resources by role, never by identifier. Show the two views side by side:

| Setting | Declared in the workflow | Observed on 30/12/2026 |
|---|---|---|
| Operating system | Windows | Windows |

The repository holds no infrastructure definition. Say so once, in the overview, and explain what that means for someone who wants to build a new environment.

**DevOps.** Four things are easy to confuse, so the overview separates them in one table and every page keeps to its own: writing the documentation, publishing content, deploying the application, and releasing the Desktop viewer or packages. Each pipeline page gives trigger, inputs, gates in order, outputs, and what a failure stops. *Operate, diagnose and recover* starts from symptoms:

| What you see | Check first | Then |
|---|---|---|
| Search returns nothing right after a publish | Whether the index is still being rebuilt | Wait for the rebuild, then reload |

Workflow 00 is documented as it is on `main`; the delivery dossier says which version it read.

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `figure-trace` | After each author run and at the end: `python <tools>/checks.py pages src/docs/05.00-infrastructure src/docs/10.00-devops` | The command exits 0, apart from links to pages other sessions are still writing, logged as one open-item | Repair the named lines; rerun once |
| `disclosure-scan` | End of the unit: `python <tools>/checks.py disclosure src/docs/05.00-infrastructure src/docs/10.00-devops` | The command exits 0 and no resource is named by identifier | Rename by role; rerun |
