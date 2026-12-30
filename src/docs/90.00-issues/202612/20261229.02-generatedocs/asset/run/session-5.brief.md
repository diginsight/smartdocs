---
title: "Session 5 brief: delivery evidence and public workflow captures"
description: "Frozen brief for refreshing the delivery and guidance dossiers and capturing public GitHub pages."
publish: false
---

# Session 5 brief: delivery evidence and public workflow captures

Revision 1, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | Show readers how SmartDocs is built, released, published and kept current. In order: (1) `investigate-delivery`: done when `smartdocs-web/devops`, `desktop-installer/devops` and `pe-artifacts/code` are current and every question under Method has a record or a dated gap. (2) `capture-delivery-pages`: done when each of the nine Session 5 slots in the shot list has a derivative with provenance or a dated gap. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `./asset/run/shot-list.md`; `.copilot/context/10.20-app-documentation/10.80-evidence-dossier-schema.md`; `.copilot/context/10.21-app-documentation-chapters/40.10-devops-chapter-contract.md`; `.github/templates/10.20-app-documentation/10.80-doc-evidence-dossier.template.md`; `.github/skills/evidence-capture/SKILL.md`; `.github/workflows/00.BuildSmartDocsWeb.yml`; `.github/workflows/01.DeployLearnHub.yml`; `.github/workflows/02.DeployDocsSite.yml`; `.github/workflows/03.PublishDocsContent.yml`; `.github/workflows/04.BuildSmartDocsDesktop.yml`; `eng/Publish-ContentRevision.ps1`; `eng/Publish-Packages.ps1`; `eng/Download-PackageRelease.ps1`; `eng/upstream-releases.json`; `eng/sync/Sync-Downstream.ps1`. Also read any script under eng, scripts and devops/client, the guidance folders at the depth the registry describes, and the dossiers you own. |
| Write set | `src/docs/_evidence/smartdocs-web/devops.md`; `src/docs/_evidence/desktop-installer/devops.md`; `src/docs/_evidence/pe-artifacts/`; `src/docs/_evidence/captures/session-5/`; `./asset/run/session-5.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30: read-only az and gh reads, portal and Actions reads, local runs of this repository's host and tools over copied sample content, and the metadata checker. Captures may use local runs, public hosts, testmcdocs and devlearn, with identifiers redacted. The repository is public, so every file you write must be public-safe: name resources by role, never by identifier. Restricted notes go to the run's state folder, never to the repository or the private peer. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. |
| Method | See the Method section below. Delegate only to the manager's allow-listed specialists, at most 10 runs, on disjoint files. Leave model and effort unset when you delegate, because the host resolves them. If a specialist returns records instead of writing them, persist them yourself without changing their meaning. |
| Decided defaults | Missing evidence is a dated gap, never a guess. Keep existing record ids and file names. Customer-specific and private environments are never evidence sources, and their names are never written, even where source names them. Decide within authority and log a decision event. |
| Checks | The table under Checks. One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set, a protected operation or an owner stop. A missed target is not a stop. Scratch files belong in the system temp folder; if one lands in the repository, remove it, log an open-item and continue. Recovery v1: {"session": 5, "minimum": "delivery-evidence", "failure": "a run, log or release page isn't publicly readable", "evidence": "the page or command and what it returned", "producer": "investigate-delivery", "outputs": ["delivery dossiers"], "authority": "granted: DEC-7-envelope-and-notes", "reviewer": "Session 0", "alternate": "read-only gh output as text", "recheck": ["dossier-anchors", "disclosure-scan"], "release": "every record resolves", "fallback": "workflow files only, with dated gaps"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 5 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-5.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` at once, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 55 minutes, 900 AI units, 10 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

**Which workflow 00 to document.** The checkout is two commits behind `origin/main`, and the only difference is in workflow 00: the step that checks Blob publications before the App Service changes. Read the newer file with `git show origin/main:.github/workflows/00.BuildSmartDocsWeb.yml` and record its behaviour, because that is what runs. Don't pull, fetch or switch the checkout.

**Questions that must each end as a record or a dated gap**

| Dossier | Questions |
|---|---|
| `smartdocs-web/devops` | For each workflow: trigger, inputs, runner, jobs, ordered gates, outputs, environment, and what a failure stops. Which secrets it needs, by role; name one only if root metadata.yml lists it as public. How application deployment, content publication and site publication differ. How a content revision becomes current and how it is rolled back. Packages: what is published, how versions are chosen, how upstream releases are pinned and verified. Downstream sync: what it copies and what it never touches. Diagnostics an operator can use. Measurement scripts |
| `desktop-installer/devops` | From tag to signed installer: jobs, dependencies fetched and how they are verified, signing, release assets |
| `pe-artifacts/code` | The artifact families, how they fit together, and how the documentation is regenerated and checked (`scripts/docs`, `scripts/pe`). Record structure and declared purpose only; never claim an effect nobody observed. 793 files changed, so refresh the family records and don't list files |

Use `gh` only to read: `gh run list`, `gh run view`, `gh release view`, `gh workflow list`. Never run, rerun, cancel or edit anything. An observed run is evidence for that run only: record its workflow, date and conclusion, and never write that something always passes.

**Captures.** Use a clean, signed-out browser: `python <state>/tools/capture.py shot --local --url <address> --name <slot>`, where the state folder is `smartdocs-docgen` under the local application-data folder. For steps such as opening a job, write a short script in the state folder that uses `from capture import own_page`. Signed-out visitors can't open step logs; if a slot needs one, capture the job page instead or record the gap. Prefer the most recent successful run. Look at every raw image yourself, then create the published version with `python <state>/tools/figure.py derive --slot <slot> --session 5 --surface ci-portal --environment github --source "<page>"`, adding `--crop`, `--box`, `--callout` or `--cover` as the shot list asks. Crop out people's names and avatars, commit authors included; cover them if a crop would lose the subject.

**Example of a finished derive command**

`python <state>/tools/figure.py derive --slot sl-build-run --session 5 --surface ci-portal --environment github --source "Actions run page, workflow 02" --crop 280,120,980,560 --box 300,260,420,150 --callout 1,300,260`

Don't publish images to a chapter folder; the chapter's writer does that.

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `dossier-anchors` | End of unit 1: `python <state folder>/tools/checks.py dossiers src/docs/_evidence/smartdocs-web/devops.md src/docs/_evidence/desktop-installer/devops.md src/docs/_evidence/pe-artifacts` | The command exits 0 and every question under Method has a record or a dated gap | Repair the named records; rerun once |
| `figure-trace` | End of unit 2: look at each derivative at full size | Every slot has a derivative and a provenance file, or a dated gap in the dossier | Recapture once, then record the gap |
| `disclosure-scan` | End of both units: `python <state folder>/tools/checks.py disclosure src/docs/_evidence/smartdocs-web/devops.md src/docs/_evidence/desktop-installer/devops.md src/docs/_evidence/captures/session-5` | The command exits 0 and no image shows a person, an avatar or an identifier | Redact, recapture or remove; log an open-item |
