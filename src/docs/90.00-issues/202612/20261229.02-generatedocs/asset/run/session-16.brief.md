---
title: "Session 16 brief: review rendered pages, group two, and disclosure"
description: "Frozen brief for independently reviewing Infrastructure, Other components, Validation, Security, DevOps and Appendix, and for the final disclosure review."
publish: false
---

# Session 16 brief: review rendered pages, group two, and disclosure

Revision 2, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | Find what would stop or mislead a reader before a reader does. You didn't write these pages, and you don't repair them. Done when every page in your group has been opened in the running product, looked at, and either accepted or given defects that name the page, what a reader sees, why it matters and which session owns it. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `./asset/run/writer-guide.md`; `./asset/run/writers.amendment-M1.md`; `./asset/run/shot-list.md`; `.copilot/context/10.20-app-documentation/20.20-page-set-verification.md`; `.copilot/context/10.20-app-documentation/30.40-verification-gates.md`; `.copilot/context/10.20-app-documentation/10.40-documentation-authoring-criteria.md`; `.copilot/context/10.22-app-documentation-security/20.91-security-audience-contract.md`; `.github/agents/10.20-app-documentation/90.80-internal-verifier.agent.md`; `src/docs/05.00-infrastructure/index.md`; `src/docs/07.00-other-components/index.md`; `src/docs/08.00-validation/index.md`; `src/docs/09.00-security/index.md`; `src/docs/10.00-devops/index.md`; `src/docs/11.00-appendix/index.md`. The writers' amendment M1 holds words and decisions that are already settled: check that pages follow them, and don't report the decisions themselves. Also read every page in the group, the dossiers they cite, and product source or workflow files to re-derive a sampled claim. For the disclosure review, read everything under src/docs outside the work-item folder. |
| Write set | `./asset/run/rendered-review-2.md`; `./asset/run/session-16.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30: read-only az and gh reads, portal and Actions reads, local runs of this repository's host and tools over copied sample content, and the metadata checker. Captures may use local runs, public hosts, testmcdocs and devlearn, with identifiers redacted. The repository is public, so every file you write must be public-safe: name resources by role, never by identifier. Restricted notes go to the run's state folder, never to the repository or the private peer. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. |
| Method | See the Method section below. Delegate only to the manager's allow-listed specialists, at most 12 runs, on disjoint files. Leave model and effort unset when you delegate, because the host resolves them. If a specialist returns records instead of writing them, persist them yourself without changing their meaning. |
| Decided defaults | Missing evidence is a dated gap, never a guess. Keep existing record ids and file names. Customer-specific and private environments are never evidence sources, and their names are never written, even where source names them. Decide within authority and log a decision event. |
| Checks | The table under Checks. One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set, a protected operation or an owner stop. A missed target is not a stop. Scratch files belong in the system temp folder; if one lands in the repository, remove it, log an open-item and continue. Recovery v1: {"session": 16, "minimum": "disclosure-review", "failure": "a restricted value is found", "evidence": "scan and visual review", "producer": "verify-rendered-group-two", "outputs": ["verification report"], "authority": "granted: DEC-4-evidence-stays-local", "reviewer": "Session 0", "alternate": "recapture, redact or remove the item", "recheck": ["disclosure-scan"], "release": "scan clean", "fallback": "withhold the page and record a finding"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 16 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-16.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` at once, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 55 minutes, 900 AI units, 12 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

Your group: 05 Infrastructure, 07 Other components, 08 Validation, 09 Security, 10 DevOps and 11 Appendix: 44 pages.

1. **Serve a copy.** `python <tools>/copy_docs.py review-2`, then `python <tools>/run_host.py --content <state>/sample/review-2 --port 5399 --title "SmartDocs documentation" --stop-file <state>/locks/stop-5399` as a background command. The state folder is `smartdocs-docgen` under the local application-data folder; `<tools>` is its `tools` folder.
2. **Let the tool open every page.** `python <tools>/render_check.py --base http://127.0.0.1:5399/ --content <state>/sample/review-2 --shots --full <chapter folders>`, then `python <tools>/sheets.py <chapter folders>`. The second command prints one or more sheets per page, in `capture-raw/review/sheets`; each shows up to three screens of that page side by side.
3. **Look at every sheet yourself**, so you see each whole page with its tables, diagrams and screenshots. A clean tool result is not a review.
4. **Read as the page's reader:** the operator, the contributor, the reviewer. Does each page answer what that person came for?
5. **Check the facts.** On at least one page in four, and on every new page, confirm five claims from source or workflow files. In particular: no page says a check passed without a dated record, and declared facts are never written as observed. For every note that says *Not established*, check whether another page or dossier already answers it, and whether this reader needs it.
6. **Disclosure review of the whole set, every chapter and Home.** Run `python <tools>/checks.py disclosure` on `src/docs/index.md`, `src/docs/images` and the ten chapter folders. Then open every published image at full size and look for names, avatars, addresses, tabs, paths and identifiers. Reread the Security chapter as an attacker would. If you find a restricted value, don't repeat it in the report: name the page and line, and describe the kind of value.
7. Create the stop file when you finish.

Delegate the semantic reading to the allow-listed verifier in sets of at most six pages; keep the looking and the disclosure review for yourself.

**Report shape**

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `src/docs/08.00-validation/07-coverage.md` | major | A row says "covered" with no run date. | A reader would believe the check passed. | 13 | Write "check exists, no run recorded" |

Severity is `blocker` (wrong, unsafe, broken or unusable), `major` (a reader would struggle) or `minor`. Start the report with counts: pages reviewed, accepted, defects by severity, and images inspected. List accepted pages too.

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `rendered-review-two` | At the end: every page in the group appears in the report | Each page is accepted or has a defect with severity, owner and suggested fix; the tool result and the looked-at images are both cited | Review the missing pages; list any that couldn't be opened |
| `disclosure-scan` | At the end, on Home, the root images folder and the ten chapter folders | The command exits 0 and every published image was inspected at full size | Report each hit by page and kind, as a blocker, without repeating the value |
