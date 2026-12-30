---
title: "Session 15 brief: review rendered pages, group one"
description: "Frozen brief for independently reviewing Home, Getting started, Architecture, Use cases and Reference as a reader sees them."
publish: false
---

# Session 15 brief: review rendered pages, group one

Revision 2, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | Find what would stop or mislead a reader before a reader does. You didn't write these pages, and you don't repair them. Done when every page in your group has been opened in the running product, looked at, and either accepted or given defects that name the page, what a reader sees, why it matters and which session owns it. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `./asset/run/writer-guide.md`; `./asset/run/writers.amendment-M1.md`; `./asset/run/shot-list.md`; `.copilot/context/10.20-app-documentation/20.20-page-set-verification.md`; `.copilot/context/10.20-app-documentation/30.40-verification-gates.md`; `.copilot/context/10.20-app-documentation/10.40-documentation-authoring-criteria.md`; `.github/agents/10.20-app-documentation/90.80-internal-verifier.agent.md`; `src/docs/index.md`; `src/docs/02.00-getting-started/index.md`; `src/docs/03.00-architecture/index.md`; `src/docs/04.00-use-cases/index.md`; `src/docs/06.00-reference/index.md`. The writers' amendment M1 holds words and decisions that are already settled: check that pages follow them, and don't report the decisions themselves. Also read every page in the group, the dossiers they cite, and product source to re-derive a sampled claim. |
| Write set | `./asset/run/rendered-review-1.md`; `./asset/run/session-15.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30: read-only az and gh reads, portal and Actions reads, local runs of this repository's host and tools over copied sample content, and the metadata checker. Captures may use local runs, public hosts, testmcdocs and devlearn, with identifiers redacted. The repository is public, so every file you write must be public-safe: name resources by role, never by identifier. Restricted notes go to the run's state folder, never to the repository or the private peer. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. |
| Method | See the Method section below. Delegate only to the manager's allow-listed specialists, at most 12 runs, on disjoint files. Leave model and effort unset when you delegate, because the host resolves them. If a specialist returns records instead of writing them, persist them yourself without changing their meaning. |
| Decided defaults | Missing evidence is a dated gap, never a guess. Keep existing record ids and file names. Customer-specific and private environments are never evidence sources, and their names are never written, even where source names them. Decide within authority and log a decision event. |
| Checks | The table under Checks. One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set, a protected operation or an owner stop. A missed target is not a stop. Scratch files belong in the system temp folder; if one lands in the repository, remove it, log an open-item and continue. Recovery v1: {"session": 15, "minimum": "independent-review", "failure": "a page can't be opened or a claim can't be confirmed", "evidence": "the address, the screenshot and the checker line", "producer": "verify-rendered-group-one", "outputs": ["review report"], "authority": "granted: DEC-4-evidence-stays-local", "reviewer": "Session 0", "alternate": "a second look at the same page in a fresh browser", "recheck": ["rendered-review-one"], "release": "the page is accepted or has an owned defect", "fallback": "the page is reported as not reviewed"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 15 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-15.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` at once, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 55 minutes, 900 AI units, 12 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

Your group: Home, 02 Getting started, 03 Architecture, 04 Use cases and 06 Reference: 41 pages.

1. **Serve a copy.** `python <tools>/copy_docs.py review-1`, then `python <tools>/run_host.py --content <state>/sample/review-1 --port 5398 --title "SmartDocs documentation" --stop-file <state>/locks/stop-5398` as a background command. The state folder is `smartdocs-docgen` under the local application-data folder; `<tools>` is its `tools` folder.
2. **Let the tool open every page.** `python <tools>/render_check.py --base http://127.0.0.1:5398/ --content <state>/sample/review-1 --shots --full <chapter folders>`, then `python <tools>/sheets.py <chapter folders>`. The second command prints one or more sheets per page, in `capture-raw/review/sheets`; each shows up to three screens of that page side by side.
3. **Look at every sheet yourself**, so you see each whole page with its tables, diagrams and screenshots. A clean tool result is not a review.
4. **Read as the page's reader.** Can this person do what the page promises? Does it start with what they need? Is any step missing, any picture unexplained, any word unexplained?
5. **Check the facts.** On at least one page in four, and on every new page, confirm five claims from product source, not only from the dossier. Try the steps of two Getting started paths on the local host.
6. **Look across pages.** The same fact told two ways, two names for one thing, a diagram repeated, a page nothing links to. For every note that says *Not established*, check whether another page or dossier already answers it, and whether this reader needs it.
7. Create the stop file when you finish.

Delegate the semantic reading to the allow-listed verifier in sets of at most six pages; keep the looking for yourself.

**Report shape**

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `src/docs/03.00-architecture/07-search.md` | blocker | The second diagram shows only its source text. | The search flow can't be understood. | 8 | Quote the label that contains a bracket |

Severity is `blocker` (wrong, unsafe, broken or unusable), `major` (a reader would struggle) or `minor`. Start the report with counts: pages reviewed, accepted, and defects by severity. List accepted pages too.

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `rendered-review-one` | At the end: every page in the group appears in the report | Each page is accepted or has a defect with severity, owner and suggested fix; the tool result and the looked-at images are both cited | Review the missing pages; list any that couldn't be opened |
