---
title: "Session 6 brief: security posture evidence"
description: "Frozen brief for refreshing the host security dossier across eleven categories, as posture and without scoring."
publish: false
---

# Session 6 brief: security posture evidence

Revision 1, frozen 2026-12-30 by Session 0 at commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`. This brief and its named inputs are the complete task.

| Field | Content |
|---|---|
| Goal and units | Give the Security writer enough anchored evidence to explain how SmartDocs protects content, without publishing anything an attacker could use. Unit `investigate-security`: refresh `smartdocs-web/security`. Done when each of the eleven categories under Method has at least one record or a dated gap, every existing record still holds, is restated or is retired, and the check passes. |
| Frozen inputs | Root files AGENTS.md, metadata.yml and authoring-config.yml; `.github/agents/10.20-app-documentation/10.90-manager.agent.md`; `tests/validation/bindings/10.00-documentation-config.md`; `src/docs/_evidence/_discovery.md`; `./asset/run/page-map.md`; `.github/instructions/repository-docs.instructions.md`; `.github/instructions/content-classification.instructions.md`; `.copilot/context/10.20-app-documentation/10.80-evidence-dossier-schema.md`; `.copilot/context/10.20-app-documentation/10.70-evidence-access-policy.md`; `.copilot/context/10.22-app-documentation-security/20.80-security-assessment-model.md`; `.copilot/context/10.22-app-documentation-security/20.90-security-documentation-structure.md`; `.copilot/context/10.22-app-documentation-security/20.91-security-audience-contract.md`; `.github/prompts/10.21-app-documentation-chapters/40.09-create-or-update-security-chapter.prompt.md`; `src/Diginsight.SmartDocs.Web/Program.cs`; `src/Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs`; `.github/workflows/00.BuildSmartDocsWeb.yml`; `.github/workflows/03.PublishDocsContent.yml`; `.github/workflows/04.BuildSmartDocsDesktop.yml`. Also read any source under the host's Authorization, Endpoints, ContentSources, Metadata and Desktop folders, the publication scripts under eng, and the dossier you own. |
| Write set | `src/docs/_evidence/smartdocs-web/security.md`; `./asset/run/session-6.beacon.jsonl` |
| Authority | The repository owner approved this run on 2026-12-30: read-only az and gh reads, portal and Actions reads, local runs of this repository's host and tools over copied sample content, and the metadata checker. Captures may use local runs, public hosts, testmcdocs and devlearn, with identifiers redacted. The repository is public, so every file you write must be public-safe: name resources by role, never by identifier. Restricted notes go to the run's state folder, never to the repository or the private peer. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. The state folder's `restricted-notes/` is yours to write; use it for any weakness you find. |
| Method | See the Method section below. Delegate only to the manager's allow-listed specialists, at most 8 runs, on disjoint files. Leave model and effort unset when you delegate, because the host resolves them. If a specialist returns records instead of writing them, persist them yourself without changing their meaning. |
| Decided defaults | Missing evidence is a dated gap, never a guess. Keep existing record ids and file names. Customer-specific and private environments are never evidence sources, and their names are never written, even where source names them. Decide within authority and log a decision event. |
| Checks | The table under Checks. One repair per failed check, then log `open-item`. |
| Stop conditions | Stop only on a write outside the write set, a protected operation or an owner stop. A missed target is not a stop. Scratch files belong in the system temp folder; if one lands in the repository, remove it, log an open-item and continue. Recovery v1: {"session": 6, "minimum": "security-evidence", "failure": "a control cannot be anchored, or its detail would help an attacker", "evidence": "the source read and the reason for withholding", "producer": "investigate-security", "outputs": ["host security dossier"], "authority": "granted: DEC-5-scope-defaults", "reviewer": "Session 0", "alternate": "a neutral record in the dossier and the detail in restricted notes", "recheck": ["dossier-anchors", "disclosure-scan"], "release": "every category has a record or a dated gap", "fallback": "a dated gap in neutral words"} |
| Telemetry | Append events with `python scripts/pe/plan_run.py beacon add --session 6 --unit <unit> --state <state> --note "<text>" src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-6.beacon.jsonl`. States: started, done, blocked, open-item, decision, ack, end. Log `started` at once, `done` per unit with its outputs, and `blocked`, `ack` and `end` immediately. No restricted value in any event. |
| Commands | Accept `[S0 <command> <command-id>]` with continue, answer, amend, reprioritize, pause-after-unit or stop-now. Append an `ack` naming the command id before acting. |
| Exemptions | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |
| Budget | Targets: 50 minutes, 900 AI units, 8 delegate runs, one pass. No hard cap on minutes or AI units (DEC-6). Keep each blocking call under 10 minutes. Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]} |

## Method

Refresh in place, keeping every id. The registry's drift table names what changed since the recorded revision `0be62f2`: role provider loading and the sign-in hook, delegated tokens, search endpoints and workflow 04.

Record controls, not opinions: what the mechanism is, its default, what it does when it is on, off or misconfigured, and what it doesn't cover. Cover the host, its workflows and its deployment. Other sessions record the client, shared library, content, authorization contracts and installer, so name those as "covered by" that component and don't repeat them.

| Category | What the writer needs to know |
|---|---|
| Authentication | How sign-in works, when it is off, session lifetime, sign-out |
| Authorization | Where a request is decided, default when nothing is declared, how roles combine |
| Identity | Where roles come from, how a role provider changes them, how the host identifies itself to storage |
| Content access | How restricted content is kept out of pages, navigation, counts, search, live messages and assets |
| Configuration and secrets | Which settings are secrets, by role, where they come from, what is never stored in the repository |
| Data protection | What is encrypted by the platform or framework, what the host stores, retention that is evidenced |
| Network | What the host exposes and enforces, and what is left to the hosting platform |
| Dependencies | Lock files, pinned downloads, verified hashes, upstream releases |
| Logging and auditing | What is logged, what is masked or left out, and what isn't audited |
| Deployment | How the pipeline authenticates, its permissions, its gates |
| Public disclosure | How private values are kept out of the public repository, logs, packages and published content |

**Example of a safe record**

```markdown
### `security-default-visibility`

- **assertion**: A space that declares no access requirement uses the site-wide default requirement; with an empty default, everyone can read it.
- **where**: `src/Diginsight.SmartDocs.Web/Authorization/SpaceVisibilityEvaluator.cs`
- **kind**: source
- **observed**: 2026-12-30
- **confidence**: established
```

**What never goes in the dossier:** a precise unpatched weakness, a bypass, a missing check described so that it can be used, or a host, account or resource name. Put those in `restricted-notes/security-findings.md` in the state folder, one entry each with description, evidence, impact and proposed fix, and leave a neutral record or gap behind. Don't score, rate or claim compliance with any standard.

## Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `dossier-anchors` | End of the unit: `python <state folder>/tools/checks.py dossiers src/docs/_evidence/smartdocs-web/security.md`, where the state folder is `smartdocs-docgen` under the local application-data folder | The command exits 0 and each of the eleven categories has a record or a dated gap | Repair the named records; rerun once |
| `disclosure-scan` | End of the unit: `python <state folder>/tools/checks.py disclosure src/docs/_evidence/smartdocs-web/security.md`, then reread every record as an attacker would | The command exits 0 and no record explains how to defeat a control | Move the detail to restricted notes; keep a neutral record |
