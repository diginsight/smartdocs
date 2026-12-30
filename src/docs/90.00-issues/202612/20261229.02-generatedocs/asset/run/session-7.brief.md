---
title: "Session 7 brief: local SmartDocs captures"
description: "Frozen brief for running the host, the Desktop viewer and the tools locally and capturing every Session 7 slot."
publish: false
---

# Session 7 brief: local SmartDocs captures

Revision 1, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | Show readers the real product. Unit `capture-local-ui`: fill the 21 Session 7 slots in the shot list from this repository's own host, Desktop viewer and command-line tools. Done when each slot has a derivative with provenance or a dated gap, and nothing you started is still running. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `./asset/run/shot-list.md`; `.github/skills/evidence-capture/SKILL.md`; `.copilot/context/10.20-app-documentation/10.70-evidence-access-policy.md`; `src/Diginsight.SmartDocs.Web/Program.cs`; `src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs`; `src/Diginsight.SmartDocs.Web/Metadata/metadata.schema.json`; `eng/fixtures/access-tree/home/metadata.yml`; `eng/metadata-checks/Program.cs`; `eng/prerender/Program.cs`; `devops/client/README.md`. Also read src/docs as the source of the sample copy, and any source needed to reach a state in the shot list. |
| Write set | `src/docs/_evidence/captures/session-7/`; `./asset/run/session-7.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30: read-only az and gh reads, portal and Actions reads, local runs of this repository's host and tools over copied sample content, and the metadata checker. Captures may use local runs, public hosts, testmcdocs and devlearn, with identifiers redacted. The repository is public, so every file you write must be public-safe: name resources by role, never by identifier. Restricted notes go to the run's state folder, never to the repository or the private peer. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. You may build, start and stop this repository's own host and tools, and create sample content, only in the state folder. |
| Method | See the Method section below. Delegate only to the manager's allow-listed specialists, at most 6 runs, on disjoint files. Leave model and effort unset when you delegate, because the host resolves them. If a specialist returns records instead of writing them, persist them yourself without changing their meaning. |
| Decided defaults | Missing evidence is a dated gap, never a guess. Keep existing record ids and file names. Customer-specific and private environments are never evidence sources, and their names are never written, even where source names them. Decide within authority and log a decision event. |
| Checks | The table under Checks. One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set, a protected operation or an owner stop. A missed target is not a stop. Scratch files belong in the system temp folder; if one lands in the repository, remove it, log an open-item and continue. Recovery v1: {"session": 7, "minimum": "local-captures", "failure": "a surface doesn't start or a state can't be reached", "evidence": "the command, its output and the log in the state folder", "producer": "capture-local-ui", "outputs": ["21 image derivatives with provenance"], "authority": "granted: DEC-8-screenshot-environments", "reviewer": "Session 0", "alternate": "Computer Use on the same visible window", "recheck": ["figure-trace", "disclosure-scan"], "release": "the slot has a derivative", "fallback": "a captioned gap for that slot"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 7 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-7.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` at once, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 55 minutes, 800 AI units, 6 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

**Tools.** The state folder is `smartdocs-docgen` under the local application-data folder; its `tools/` hold what you need. The host, metadata checker and prerender tool are already built in `artifacts/s0`, so don't rebuild unless a start fails.

| Need | Command |
|---|---|
| Run the host | `python <state>/tools/run_host.py --content <copy> --port <free port> --title "<site name>" --stop-file <state>/locks/stop-<port>` as a background command; create the stop file to end it. `--set Site__Search__ClientEnabled=true` and similar options set any other key |
| Drive a page | A short script in the state folder: `from capture import own_page`, then `with own_page(local=True) as page:` |
| Make the published image | `python <state>/tools/figure.py derive --slot <slot> --session 7 --surface <web-ui, desktop-ui or terminal> --environment local --source "<what was shown>"` with `--crop`, `--box`, `--callout` |

**Sample content.** For reading, navigation and search, copy `src/docs` without `90.00-issues` and `_evidence` to the state folder, then run `python <state>/tools/hide_anchors.py <copy> --write` on it. A real documentation set looks better than invented text. For writing a first article, a new space, two spaces, access and live refresh, create small samples of your own with neutral names such as "Team handbook". Never serve `src/docs` itself: writing there would rebuild the index while the site is in use.

**Search never runs in an embedded or hidden browser**, so use the headed Edge that `own_page(local=True)` starts. Wait until the search manifest answers before you capture.

**Desktop viewer.** Start the built host with `--desktop <folder>` or `--desktop <file>.spaces`; it opens an Edge app window with its own temporary profile. Capture that window with Computer Use, following its tool description. Never sign in. For `sl-desktop-reader-access`, start with `--rbacenabled true` on the access sample and capture what a signed-out reader sees; the product has no reader picker, so describe the state truthfully in the source field and log the corrected alt text as a `decision` event. Close each viewer window you opened.

**Terminals.** Open one visible terminal window, start in the state folder, set `function prompt { 'PS> ' }`, use a clean screen of about 110 by 30 characters, and run the real command. Capture it with Computer Use. If output prints a workstation path, crop or cover it.

**Quality bar.** Look at every image at full size before you accept it: the subject is obvious in two seconds, text is readable at half width, nothing irrelevant is open, and callouts don't hide what they point at. Retake once if not. Prefer the light theme; one slot may show the dark theme if it helps.

**Example of a decision event:** `--state decision --note "sl-desktop-reader-access: shows the signed-out filtered view; alt text becomes 'Desktop viewer showing only public pages to a signed-out reader'"`.

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `figure-trace` | As you go: look at each derivative at full size | All 21 slots have a derivative and a provenance file, or a dated gap logged as open-item | Retake once, then record the gap |
| `disclosure-scan` | End of the unit: `python <state folder>/tools/checks.py disclosure src/docs/_evidence/captures/session-7` | The command exits 0 and no image shows an account, a person, a workstation path or a machine name | Redact, retake or remove; log an open-item |
