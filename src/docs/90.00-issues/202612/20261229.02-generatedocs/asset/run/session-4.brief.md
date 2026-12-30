---
title: "Session 4 brief: environment evidence and deployed captures"
description: "Frozen brief for refreshing the environment dossier with declared and observed views, and capturing the deployed sites."
publish: false
---

# Session 4 brief: environment evidence and deployed captures

Revision 1, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | Show readers how the two reference environments are really hosted, without exposing an identifier. In order: (1) `investigate-environments`: done when `smartdocs-web/environment` holds, for `testmc` and for `testmcdocs`, a declared view from workflows and settings and an observed view from approved reads, kept apart, dated, and with each difference stated. (2) `capture-deployed-environments`: done when each of the four Session 4 slots in the shot list has a derivative with provenance or a dated gap. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `./asset/run/shot-list.md`; `.copilot/context/10.20-app-documentation/10.80-evidence-dossier-schema.md`; `.copilot/context/10.20-app-documentation/10.70-evidence-access-policy.md`; `.copilot/context/10.20-app-documentation/20.40-physical-architecture-record-model.md`; `.copilot/context/10.21-app-documentation-chapters/40.05-infrastructure-chapter-contract.md`; `.github/skills/evidence-capture/SKILL.md`; `.github/workflows/00.BuildSmartDocsWeb.yml`; `.github/workflows/01.DeployLearnHub.yml`; `.github/workflows/02.DeployDocsSite.yml`; `.github/workflows/03.PublishDocsContent.yml` |
| Write set | `src/docs/_evidence/smartdocs-web/environment.md`; `src/docs/_evidence/captures/session-4/`; `./asset/run/session-4.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30: read-only az and gh reads, portal and Actions reads, local runs of this repository's host and tools over copied sample content, and the metadata checker. Captures may use local runs, public hosts, testmcdocs and devlearn, with identifiers redacted. The repository is public, so every file you write must be public-safe: name resources by role, never by identifier. Restricted notes go to the run's state folder, never to the repository or the private peer. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. Live reads are limited to the resources of `testmc` and `testmcdocs`. The state folder's `restricted-notes/` is yours to write. |
| Method | See the Method section below. Delegate only to the manager's allow-listed specialists, at most 10 runs, on disjoint files. Leave model and effort unset when you delegate, because the host resolves them. If a specialist returns records instead of writing them, persist them yourself without changing their meaning. |
| Decided defaults | Missing evidence is a dated gap, never a guess. Keep existing record ids and file names. Customer-specific and private environments are never evidence sources, and their names are never written, even where source names them. Decide within authority and log a decision event. |
| Checks | The table under Checks. One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set, a protected operation or an owner stop. A missed target is not a stop. Scratch files belong in the system temp folder; if one lands in the repository, remove it, log an open-item and continue. Recovery v1: {"session": 4, "minimum": "environment-evidence", "failure": "sign-in declined or expired, or a read is refused", "evidence": "signin-state record and the refused operation", "producer": "investigate-environments", "outputs": ["environment dossier"], "authority": "granted: DEC-2-signin-gate-first", "reviewer": "Session 0", "alternate": "read-only az in place of the portal", "recheck": ["signin-state", "disclosure-scan"], "release": "owner signs in again", "fallback": "declared view only, with dated gaps"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 4 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-4.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` at once, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 60 minutes, 900 AI units, 10 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

**Tools.** The state folder is `smartdocs-docgen` under the local application-data folder. Run `python <state>/tools/env_targets.py` once: it writes the two environments' resource names to `restricted-notes/targets.json`. Load names from that file into variables; don't type or print them.

**Reads.** Prefer `az` over the portal, because text beats pictures. Use only read operations on the two environments, for example `az webapp show`, `az webapp config show`, `az appservice plan show`, `az webapp identity show`, `az storage account show`, `az storage container show --auth-mode login` and `az monitor app-insights component show`. Pass `--query` so that only the fields you need are returned. Forbidden: any `appsettings`, `connection-string`, `keys`, `publishing` or `credential` command, `az account get-access-token`, `az rest` against a list-secrets action, and listing a whole subscription or resource group. If a resource group also holds other environments, don't record that they exist.

**What to record**, for each environment and each view: hosting kind, operating system, plan tier, instance count and region; platform settings that readers need (HTTPS only, minimum TLS version, HTTP/2, always-on, health check); identity type and what it is used for; storage kind, redundancy and protection such as versioning or soft delete; monitoring; how content and code arrive; and how the two environments differ. Name each resource by role, for example "docs app service". A setting that would tell an attacker where a weakness is goes to restricted notes, and the public record says only that the detail is held privately.

**Example of a declared and observed pair**

| Record | Assertion |
|---|---|
| `environment-docs-https-declared` | The deployment workflow doesn't set an HTTPS-only policy for the docs app service. |
| `environment-docs-https-observed` | On 2026-12-30 the docs app service redirected plain HTTP requests to HTTPS. |

**Overlay mapping, already settled by Session 0:** `devlearn` targets the `testmc` app and `devdocs` targets the `testmcdocs` app.

**Captures.** Use a clean, signed-out browser for all four slots: `python <state>/tools/capture.py shot --local --url <address> --name <slot> [--wait-text ...]`. The addresses are in `<state>/tabs.json`. For steps such as opening a menu, write a short script in the state folder that uses `from capture import own_page`. Look at every raw image yourself, then create the published version with `python <state>/tools/figure.py derive --slot <slot> --session 4 --surface web-ui --environment <testmc|testmcdocs> --source "<what was read>"`, adding `--crop`, `--box`, `--callout` or `--cover` as the shot list asks. If a page asks for a sign-in, log `blocked` for that slot and never type a credential. A page that shows a person's name, a customer name or a private topic is cropped or retaken, never published.

Don't publish images to a chapter folder; the chapter's writer does that.

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `signin-state` | Before any portal read: `python <state folder>/tools/gate_state.py` | The portal shows signed-in, or the read is done with az | Continue with az; record a dated gap for what only the portal shows |
| `dossier-anchors` | End of unit 1: `python <state folder>/tools/checks.py dossiers src/docs/_evidence/smartdocs-web/environment.md` | The command exits 0; declared and observed facts are separate records | Repair the named records; rerun once |
| `figure-trace` | End of unit 2: look at each derivative at full size | Every slot has a derivative and a provenance file, or a dated gap in the dossier | Recapture once, then record the gap |
| `disclosure-scan` | End of both units: `python <state folder>/tools/checks.py disclosure src/docs/_evidence/smartdocs-web/environment.md src/docs/_evidence/captures/session-4` | The command exits 0 and no image shows an identifier, address bar or person | Redact, recapture or remove; log an open-item |
