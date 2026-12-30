---
title: "Session 10 brief: write Getting started and Use cases"
description: "Frozen brief for seven Getting started pages and ten Use cases pages."
publish: false
---

# Session 10 brief: write Getting started and Use cases

Revision 1, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | Each reader reaches a first useful result without help, then finds the task they came for. Unit `write-start-and-use-cases`: the 17 pages the page map assigns to Session 10. Done when the eight journeys each have a first page that ends with a visible result, every use case states its nine parts, and both checks pass. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `./asset/run/writer-guide.md`; `./asset/run/shot-list.md`; `.copilot/context/10.20-app-documentation/10.40-documentation-authoring-criteria.md`; `.copilot/context/10.20-app-documentation/30.30-use-case-record-model.md`; `.copilot/context/10.21-app-documentation-chapters/40.02-getting-started-chapter-contract.md`; `.copilot/context/10.21-app-documentation-chapters/40.04-use-cases-chapter-contract.md`; `.github/prompts/10.21-app-documentation-chapters/40.02-create-or-update-getting-started-chapter.prompt.md`; `.github/prompts/10.21-app-documentation-chapters/40.04-create-or-update-use-cases-chapter.prompt.md`; `.github/instructions/article-writing.instructions.md`; `.github/instructions/documentation.instructions.md`; `src/docs/_evidence/smartdocs-web/code.md`; `src/docs/_evidence/smartdocs-web/configuration.md`; `src/docs/_evidence/smartdocs-web/devops.md`; `src/docs/_evidence/smartdocs-web-client/code.md`; `src/docs/_evidence/smartdocs-web-client/configuration.md`; `src/docs/_evidence/smartdocs-web-shared/code.md`; `src/docs/_evidence/smartdocs-content/data.md`; `src/docs/_evidence/smartdocs-content/configuration.md`; `src/docs/_evidence/smartdocs-content/devops.md`; `src/docs/_evidence/smartdocs-content/security.md`; `src/docs/_evidence/smartdocs-authorization/security.md`; `src/docs/_evidence/desktop-installer/code.md`. Also read the existing pages of both chapters, the templates the page map names, and the captured images. Dossiers are your only source of facts; you may open devops/client/README.md to copy a command exactly. |
| Write set | `src/docs/02.00-getting-started/`; `src/docs/04.00-use-cases/`; `./asset/run/session-10.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30: read-only az and gh reads, portal and Actions reads, local runs of this repository's host and tools over copied sample content, and the metadata checker. Captures may use local runs, public hosts, testmcdocs and devlearn, with identifiers redacted. The repository is public, so every file you write must be public-safe: name resources by role, never by identifier. Restricted notes go to the run's state folder, never to the repository or the private peer. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. |
| Method | See the Method section below. Delegate only to the manager's allow-listed specialists, at most 12 runs, on disjoint files. Leave model and effort unset when you delegate, because the host resolves them. If a specialist returns records instead of writing them, persist them yourself without changing their meaning. |
| Decided defaults | Missing evidence is a dated gap, never a guess. Keep existing record ids and file names. Customer-specific and private environments are never evidence sources, and their names are never written, even where source names them. Decide within authority and log a decision event. Session 14 owns every metadata.yml, Home and the glossary. Copy only images that exist. Where the shot list's caption links a documentation page, follow the writer guide instead. |
| Checks | The table under Checks. One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set, a protected operation or an owner stop. A missed target is not a stop. Scratch files belong in the system temp folder; if one lands in the repository, remove it, log an open-item and continue. Recovery v1: {"session": 10, "minimum": "start-and-use-case-pages", "failure": "a step's command or result has no record", "evidence": "the step and the dossier read", "producer": "write-start-and-use-cases", "outputs": ["17 pages"], "authority": "granted: DEC-3-update-not-recreate", "reviewer": "Session 15", "alternate": "stop the path one step earlier, at the last evidenced result", "recheck": ["figure-trace"], "release": "each path ends with an evidenced result", "fallback": "a dated gap on the step and an open-item"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 10 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-10.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` at once, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 60 minutes, 1100 AI units, 12 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

Follow the writer guide's order of work. Suggested author runs: (1) Getting started paths 1 to 3; (2) paths 4 to 6 and the chapter overview; (3) the five existing use cases; (4) the four new use cases and the overview.

**Getting started pages are paths.** Say who the path is for and what they will have at the end. List only the prerequisites this path needs. Give numbered steps with the exact command or click, and the expected result of each. End with *Check the result*, what to try first if it differs, and one next link.

| Step | Do this | You see |
|---|---|---|
| 1 | Select **Search** in the top bar and type `configuration`. | ![The search overlay with results](./images/sl-example.png) |

In a step table the image is always the last column. Use a normal figure instead when the image needs a caption, and keep images on one page about the same width.

**Use cases** each state: goal, actor, prerequisites, components involved, workflow, expected outcome, configuration notes, a visual walkthrough, and related reference. Write the workflow from the actor's side. Procedures that belong to DevOps are linked, not repeated.

Things to get right, because readers will rely on them: Desktop filtering is a preview, not protection; a page that needs access tells a signed-out reader to sign in; and running against an external overlay is optional, never a prerequisite for a local run.

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `figure-trace` | After each author run and at the end: `python <tools>/checks.py pages src/docs/02.00-getting-started src/docs/04.00-use-cases` | The command exits 0, apart from links to pages other sessions are still writing, logged as one open-item | Repair the named lines; rerun once |
| `disclosure-scan` | End of the unit: `python <tools>/checks.py disclosure src/docs/02.00-getting-started src/docs/04.00-use-cases` | The command exits 0 and no image shows a person, path or account | Remove or replace; log an open-item |
