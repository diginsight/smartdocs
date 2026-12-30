---
title: "Generate the complete SmartDocs documentation with coordinated sessions"
description: "A coordinator and 16 processing sessions refresh evidence, capture real images after an owner sign-in gate, write 85 pages, integrate, and verify rendered pages."
status: "done"
documentation_status: "updated"
last_verified_at: "2026-12-30"
goal: "Produce complete, evidence-backed, public-safe SmartDocs documentation (Home and ten chapters) with traceable figures, using access the owner establishes in a browser that Session 0 opens first."
scope:
  covers:
    - "Sign-in gate, evidence refresh, image capture, chapter writing, integration, independent rendered verification and closure."
    - "Updating the 45 existing pages and adding about 33, with figures where they clarify."
  excludes:
    - "Product, infrastructure, shared-guidance and AGENTS.md changes, application tests, deployment, publication, and staging, committing or pushing."
boundaries:
  - "Public files hold only public-safe facts; raw captures, the browser profile and restricted notes stay outside the repository (DEC-4-evidence-stays-local)."
  - "Credentials are typed only by the owner; no session reads, stores or writes a cookie, token or secret."
  - "Frame captures safely first; where an identifier cannot be framed out, apply an opaque overlay to the derivative only, keep the raw outside the repository, disclose the redaction in the caption and run the disclosure scan. Portal blades stay evidence-only."
  - "Write sets are disjoint; only Session 0 writes run and plan state."
success_criteria:
  - "coverage-complete: Home and all ten chapters map to the approved page map, and each gap is a dated, captioned gap."
  - "evidence-backed: Material claims carry anchors that resolve to refreshed dossiers; unverified claims are labelled."
  - "disclosure-clean: Text, images, image metadata and file names hold no restricted value."
  - "independently-verified: Two sessions that did not write the pages inspect rendered pages and report no open blocker."
rationales: []
decisions:
  - {id: "DEC-1-coordinated-topology", decision: "Run Session 0 and 16 processing sessions in dependency waves.", reason: "Evidence areas and chapters are independent once the foundation exists.", impact: [], by: agent, state: active, date: "2026-12-30", evidence: "./01-generate-smartdocs-documentation.analysis.md#recommendations-for-organizing-the-execution"}
  - {id: "DEC-2-signin-gate-first", decision: "Session 0 opens a visible Edge window on a dedicated profile after intake and asks the owner to sign in before authenticated evidence starts.", reason: "The owner asked for credentials to be provided at the start.", impact: [goal, scope.covers, boundaries], by: user, state: active, date: "2026-12-30", evidence: "./01-generate-smartdocs-documentation.analysis.md#-request"}
  - {id: "DEC-3-update-not-recreate", decision: "Update the 45 existing pages and add about 33 pages.", reason: "All chapters exist; Architecture and Reference are strong.", impact: [scope.covers], by: agent, state: active, date: "2026-12-30", evidence: "./01-generate-smartdocs-documentation.analysis.md#existing-documentation"}
  - {id: "DEC-4-evidence-stays-local", decision: "Keep dossiers in the ignored evidence folder; keep the profile, raw captures and restricted notes outside the repository; delete the profile at closure; redact identifiers on derivatives only as the boundaries describe.", reason: "Restricted material must never sit in the public tree.", impact: [boundaries], by: agent, state: active, date: "2026-12-30", evidence: "./01-generate-smartdocs-documentation.analysis.md#public-versus-restricted-evidence"}
  - {id: "DEC-5-scope-defaults", decision: "Document existing validation assets and record the missing catalogue as a gap; write Security as posture only, without scoring; seed the documentation configuration but leave the AGENTS.md role rows unchanged.", reason: "No validation or requirements catalogue is bound, and seeding one or editing root roles is outside documentation work.", impact: [scope.covers, scope.excludes], by: agent, state: active, date: "2026-12-30", evidence: "./01-generate-smartdocs-documentation.analysis.md#guidance-assessment"}
  - {id: "DEC-6-session-budget-and-lanes", decision: "Target 60 minutes, 1100 AI units and up to 12 delegate runs per processing session, with 2 concurrent lanes; four lanes are recommended and need owner approval.", reason: "A chapter group needs investigation, authoring and checking in one run, and fewer, larger sessions cut briefing overhead. The owner started Session 0 on 2026-12-30 after being told that promotion fails only on the 2,000-word plan target, so the run keeps 17 sessions and that warning stands.", impact: [], by: agent, state: active, date: "2026-12-30", evidence: "./01-generate-smartdocs-documentation.analysis.md#recommendations-for-organizing-the-execution"}
  - {id: "DEC-7-envelope-and-notes", decision: "The owner approved a read-only envelope: az and gh reads, portal and Actions reads, a local host run over sample content and the metadata checker run, with no tests, writes, publication or secret access; restricted notes go to the state folder, never the private peer.", reason: "Live reads and local runs need an approved envelope, and the peer needs its own approval.", impact: [scope.covers, boundaries], by: user, state: active, date: "2026-12-30", evidence: "./01-generate-smartdocs-documentation.analysis.md#recorded-decisions"}
  - {id: "DEC-8-screenshot-environments", decision: "Eligible capture surfaces are local runs, public hosts and the named environments testmcdocs and devlearn, with identifiers redacted.", reason: "A screenshot can expose restricted identifiers, so the owner named the surfaces and the redaction condition.", impact: [boundaries], by: user, state: active, date: "2026-12-30", evidence: "./01-generate-smartdocs-documentation.analysis.md#recorded-decisions"}
domain: "documentation"
categories: [plan, prompt-engineering]
request: "./01-generate-smartdocs-documentation.analysis.md#-request"
source_analysis: "./01-generate-smartdocs-documentation.analysis.md"
work_item_id: "20261229.02-generatedocs"
author: "SmartDocs contributors"
date: "2026-12-30"
preconditions:
  - {id: "public-baseline", kind: git-commit, repo: "../../../../..", commit: "5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b", gates: [discover-registry]}
executor:
  agent: "10.20-app-documentation manager"
  host: "VS Code Copilot sessions; Session 0 records the host version at intake"
  runs_as: "Processing sessions run as the manager, which dispatches its own investigators, author and verifier under each session's delegate-run cap; Session 0 coordinates as the default host agent with session tools."
  entry: "How to run this plan"
  delegates: []
  model_tiers: "Standard family, medium effort, default tier; high effort for Sessions 1, 14, 15 and 16; no model is named"
  state: "Session 0 alone writes the run-state ledger in the ignored evidence folder; each session writes its own beacon beside its frozen brief under this folder's run directory."
topology: "coordinated"
topology_reason: "Evidence areas and chapter groups are independent after one shared foundation, so waves shorten elapsed time."
budget:
  sessions: 17
  minutes_per_session: 60
  delegate_runs_per_session: 12
  ai_units_per_session: 1100
  minutes_hard_cap_per_session: null
  ai_units_hard_cap_per_session: null
  reason: "DEC-6-session-budget-and-lanes. Targets are above the defaults of 15 minutes, 200 AI units and 5 runs; the cheaper alternative, many small sessions, repeats briefing."
publish: false
---
# Generate the complete SmartDocs documentation with coordinated sessions

Session 0 opens a browser so the owner can sign in once. Sixteen sessions then turn the [analysis](./01-generate-smartdocs-documentation.analysis.md) into 85 verified pages by dependency.

## 📚 Table of contents

[🚦 Readiness](#-readiness) · [🚀 How to run](#-how-to-run-this-plan) · [🎯 Target](#-target-picture) · [🧱 Steps](#-steps) · [🧪 Checks](#-checks) · [❓ Decisions](#-recorded-decisions-and--discovery) · [🚧 Risk](#-risk-and-rollback) · [📦 Park lot](#-park-lot) · [📚 Closure](#-documentation-closure--done) · [🎯 Exit](#-exit-criteria--done) · [📚 References](#-references)

## 🚦 Readiness

Actionable: yes

| Criterion | Result | Evidence or blocker |
|---|---|---|
| Goal fit | ✅ done | Request items map to steps. |
| Clear | ✅ done | Steps name paths and done-when. |
| Unambiguous | ✅ done | DEC-7 and DEC-8 record the answers. |
| Consistent | ✅ done | Strategy settles policy tensions. |
| Executable | ✅ done | Session 1 seeds the configuration. |
| Efficient | ✅ done | Dossiers are reused. |
| Safe | ✅ done | No write, test, publication or secret access. |

## 🚀 How to run this plan

Session 0 launches processing chats through the host session tool, freezing each brief first. The [session prompts](./01-generate-smartdocs-documentation.session-prompts.md#session-0-coordinator) hold the drafts and procedure.

| Session | Purpose | Agent | Model · effort · tier | Starts after | Minutes target | AI units | Delegate runs | State |
|---|---|---|---|---|---:|---:|---:|---|
| 0 | Coordinator and sign-in gate | default (host agent with session tools) | Standard · medium · default | Intake | 60 active, waiting excluded | 500 | 0 | ✅ done |
| 1 | Foundation | 10.20-app-documentation manager | Standard · high · default | — | 50 | 900 | 8 | ✅ done |
| 2 | Evidence: host | 10.20-app-documentation manager | Standard · medium · default | 1 | 55 | 900 | 10 | ✅ done |
| 3 | Evidence: components | 10.20-app-documentation manager | Standard · medium · default | 1 | 55 | 900 | 10 | ✅ done |
| 4 | Evidence: environments | 10.20-app-documentation manager | Standard · medium · default | 1 | 60 | 900 | 10 | ✅ done |
| 5 | Evidence: delivery | 10.20-app-documentation manager | Standard · medium · default | 1 | 55 | 900 | 10 | ✅ done |
| 6 | Evidence: security | 10.20-app-documentation manager | Standard · medium · default | 1 | 50 | 900 | 8 | ✅ done |
| 7 | Capture: local UI | 10.20-app-documentation manager | Standard · medium · default | 1 | 55 | 800 | 6 | ✅ done |
| 8 | Write: Architecture | 10.20-app-documentation manager | Standard · medium · default | 2, 3, 7 | 60 | 1100 | 12 | ✅ done |
| 9 | Write: Reference | 10.20-app-documentation manager | Standard · medium · default | 2, 3, 7 | 60 | 1100 | 12 | ✅ done |
| 10 | Write: Start, Use cases | 10.20-app-documentation manager | Standard · medium · default | 2, 3, 7 | 60 | 1100 | 12 | ✅ done |
| 11 | Write: Infrastructure, DevOps | 10.20-app-documentation manager | Standard · medium · default | 4, 5 | 60 | 1100 | 12 | ✅ done |
| 12 | Write: Components, Appendix | 10.20-app-documentation manager | Standard · medium · default | 2, 3, 5, 7 | 60 | 1100 | 12 | ✅ done |
| 13 | Write: Validation, Security | 10.20-app-documentation manager | Standard · medium · default | 2, 4, 5, 6, 7 | 55 | 1100 | 12 | ✅ done |
| 14 | Integration | 10.20-app-documentation manager | Standard · high · default | 8, 9, 10, 11, 12, 13 | 55 | 900 | 6 | ✅ done |
| 15 | Verify rendered, group one | 10.20-app-documentation manager | Standard · high · default | 14 | 55 | 900 | 12 | ✅ done |
| 16 | Verify rendered, group two | 10.20-app-documentation manager | Standard · high · default | 14 | 55 | 900 | 12 | ✅ done |

```text
Owner decisions recorded (DEC-7, DEC-8)
   │
S0 intake ──► S0 opens visible browser ──► owner signs in (gate G0) ──┐ runs alongside S1
   │                                                                  │
   └─► S1 foundation ──┬─► S2 host evidence ────────────┐             │
                       ├─► S3 component evidence ───────┤             │
                       ├─► S4 environments ◄────────────┼── G0 (live parts only)
                       ├─► S5 delivery and validation ◄─┤── G0 (authenticated parts only)
                       ├─► S6 security evidence ────────┤
                       └─► S7 local UI capture ─────────┘
S2+S3+S7 ─► S8 Architecture, S9 Reference, S10 Start and Use cases
S4+S5 ─► S11 Infrastructure and DevOps     S2+S3+S5+S7 ─► S12 Components and Appendix
S2+S4+S5+S6+S7 ─► S13 Validation and Security
S8..S13 ─► S14 integration ─► S15 verify one ┐
                           └─► S16 verify two ┴─► S0 repair wave ─► S0 closure
```

**Processing briefs:** Session 0 freezes each `asset/run/session-N.brief.md` with the twelve standard fields, the goal forecast and a recovery record.

### Session 0 — Coordinator (✅ done)

- Executor: default (host agent with session tools)
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Wait read-only for 01-generate-smartdocs-documentation.plan.md author handoff, promotion and execution authority; recheck every five minutes. Don't launch a draft. Forecasts: about 705 session-minutes, 12,045 AI units and 17 passes remaining; waits are the owner sign-in at gate G0 and the repair wave; binding limits: per processing session 60 minutes, 1100 AI units and 12 delegate runs, no hard caps (source DEC-6), 2 lanes by default and 4 only with owner approval. Confirm the promoted settings before starting.
Coordinate src/docs/90.00-issues/202612/20261229.02-generatedocs/01-generate-smartdocs-documentation.plan.md as Session 0. Choose and record the topology and its reason before dispatch. Own plan-level intake, preflight, overlap, dispatch, steering, replanning, acceptance and plan state; freeze one complete brief per processing session before launch. Launch every ready processing session yourself as a nested chat through the host session tool, up to 2 at once, and record each chat link. Stay in the watch loop: read beacons and chat status, steer with [S0 <command> <command-id>] messages, amend briefs or relaunch stalled sessions, accept outputs and launch released dependents in the same pass. Recompute latest safe starts at each pass and release; launch or reprioritize a consuming session before its window closes and refill freed slots. Do not execute their processing units. Session 0 stays active until every processing session is accepted and closure passes. Before marking a producer plan done, reconcile its dependent plans through their writers.
Check recovery transfer before dispatch. Reprice variance and exhausted worker retries yourself within authority. Follow 10.45-coordinated-session-loop.md through verified completion, reporting changed and unchanged outcomes and gaps. Use 10.10-plan-blocker-report.template.md for unavoidable decisions only.
Run the sign-in gate, the capture rules and the brief drafts from the Session 0 section of 01-generate-smartdocs-documentation.session-prompts.md; stay inside the approved envelope and never read a credential, cookie or token.
```

### Session 1 — Foundation (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: high
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-1.brief.md for session 1. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 50 min / 900 AIU / up to 8 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-1.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 2 — Evidence: host (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-2.brief.md for session 2. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 55 min / 900 AIU / up to 10 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-2.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 3 — Evidence: components (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-3.brief.md for session 3. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 55 min / 900 AIU / up to 10 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-3.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 4 — Evidence: environments (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-4.brief.md for session 4. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 60 min / 900 AIU / up to 10 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Opportunity: live parts need the owner's sign-in from gate G0. Read the signed-in, not-signed-in or declined state from the brief; if a sign-in prompt appears, never type credentials, log blocked and continue the offline units; the safe substitute is public sources with dated gaps.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-4.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 5 — Evidence: delivery (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-5.brief.md for session 5. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 55 min / 900 AIU / up to 10 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Opportunity: authenticated parts need the owner's sign-in from gate G0. Read the signed-in, not-signed-in or declined state from the brief; if a sign-in prompt appears, never type credentials, log blocked and continue the offline units; the safe substitute is read-only gh output and workflow files with dated gaps.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-5.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 6 — Evidence: security (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-6.brief.md for session 6. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 50 min / 900 AIU / up to 8 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-6.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 7 — Capture: local UI (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-7.brief.md for session 7. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 55 min / 800 AIU / up to 6 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-7.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 8 — Write: Architecture (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-8.brief.md for session 8. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 60 min / 1100 AIU / up to 12 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-8.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 9 — Write: Reference (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-9.brief.md for session 9. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 60 min / 1100 AIU / up to 12 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-9.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 10 — Write: Getting started, Use cases (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-10.brief.md for session 10. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 60 min / 1100 AIU / up to 12 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-10.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 11 — Write: Infrastructure, DevOps (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-11.brief.md for session 11. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 60 min / 1100 AIU / up to 12 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-11.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 12 — Write: Components, Appendix (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-12.brief.md for session 12. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 60 min / 1100 AIU / up to 12 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-12.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 13 — Write: Validation, Security (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: medium
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-13.brief.md for session 13. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 55 min / 1100 AIU / up to 12 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-13.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 14 — Integration (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: high
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-14.brief.md for session 14. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 55 min / 900 AIU / up to 6 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-14.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 15 — Verify rendered, group one (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: high
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-15.brief.md for session 15. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 55 min / 900 AIU / up to 12 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-15.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

### Session 16 — Verify rendered, group two (✅ done)

- Executor: 10.20-app-documentation manager
- Model: Standard
- Reasoning effort: high
- Context tier: default

```text
Process only the frozen brief at src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-16.brief.md for session 16. 01-generate-smartdocs-documentation.plan.md is provenance only; do not open it. Targets: 55 min / 900 AIU / up to 12 delegate runs in one pass; binding limits: no hard cap on minutes or AI units (source DEC-6); no write outside the brief's write set; no application tests, staging, commit or push; no credential, cookie or token read, stored or written; restricted values stay out of public files; envelope and named environments per DEC-7 and DEC-8, ids redacted.
Executor contract: Load .github/agents/10.20-app-documentation/10.90-manager.agent.md and follow its boundaries and process as your executor contract; dispatch only its agents: allow-list at the brief's profiles.
Exemptions: no intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work; ask the owner nothing and message no session.
Read only the brief and its named inputs; write only its paths. Append JSON events to src/docs/90.00-issues/202612/20261229.02-generatedocs/asset/run/session-16.beacon.jsonl, using only started, done, blocked, open-item, decision, ack and end; append blocked, ack and end immediately and batch ordinary unit outcomes.
For `[S0 <command> <command-id>]` (continue, answer, amend, reprioritize, pause-after-unit or stop-now), append an `ack` event naming the command id before acting.
Decide within authority and log a decision event; missing evidence is a dated gap. Before costly work report variance, cause, progress, reusable proof and route options with remaining time and usage in beacon notes. Retry once after material change if allowed; on exhaustion log blocked for Session 0 and continue independent units. Stop only on an out-of-set write, protected operation or hard cap; a missed target alone is not a stop.
Leave results uncommitted. Finish with an end event naming your outputs.
```

## 🎯 Target picture

85 pages: Home plus ten chapters, per the frozen page map. Existing file names stay; new pages take the next number.

| Deliverable | Session | Producer steps | Outputs | Acceptance checks | External evidence |
|---|---|---|---|---|---|
| Run ledger | 0 | `seed-state-folder` | `src/docs/_evidence/_run-state.md` | `binding-approved` | `../../../../../AGENTS.md` |
| Binding, registry, page map | 1 | `seed-bindings`, `discover-registry`, `map-pages-and-slots` | `tests/validation/bindings/10.00-documentation-config.md`, `src/docs/_evidence/_discovery.md`, `./asset/run/page-map.md` | `binding-approved`, `ownership-disjoint` | `../../../../../metadata.yml` |
| Host dossiers | 2 | `investigate-host` | `src/docs/_evidence/smartdocs-web/code.md`, `src/docs/_evidence/smartdocs-authorization/` | `dossier-anchors` | `src/Diginsight.SmartDocs.Web/Program.cs` |
| Component dossiers | 3 | `investigate-components` | `src/docs/_evidence/smartdocs-content/` | `dossier-anchors` | `src/Diginsight.SmartDocs.Web.Client/HttpContentSource.cs` |
| Environment evidence, images | 4 | `investigate-environments`, `capture-deployed-environments` | `src/docs/_evidence/smartdocs-web/environment.md`, `src/docs/_evidence/captures/session-4/` | `signin-state`, `figure-trace`, `disclosure-scan` | `.github/workflows/02.DeployDocsSite.yml` |
| Delivery evidence, images | 5 | `investigate-delivery`, `capture-delivery-pages` | `src/docs/_evidence/smartdocs-web/devops.md`, `src/docs/_evidence/captures/session-5/` | `dossier-anchors`, `figure-trace` | `.github/workflows/00.BuildSmartDocsWeb.yml` |
| Security dossier | 6 | `investigate-security` | `src/docs/_evidence/smartdocs-web/security.md` | `dossier-anchors` | `src/Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs` |
| Local UI captures | 7 | `capture-local-ui` | `src/docs/_evidence/captures/session-7/` | `figure-trace`, `disclosure-scan` | `src/Diginsight.SmartDocs.Web/Program.cs` |
| Architecture | 8 | `write-architecture` | `src/docs/03.00-architecture/` | `figure-trace` | `src/Diginsight.SmartDocs.Web/Program.cs` |
| Reference | 9 | `write-reference` | `src/docs/06.00-reference/` | `figure-trace` | `src/Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs` |
| Start, Use cases | 10 | `write-start-and-use-cases` | `src/docs/02.00-getting-started/`, `src/docs/04.00-use-cases/` | `figure-trace` | `src/Diginsight.SmartDocs.Web.Client/HttpContentSource.cs` |
| Infrastructure, DevOps | 11 | `write-infrastructure-devops` | `src/docs/05.00-infrastructure/`, `src/docs/10.00-devops/` | `figure-trace` | `.github/workflows/02.DeployDocsSite.yml` |
| Components, Appendix | 12 | `write-components-appendix` | `src/docs/07.00-other-components/`, `src/docs/11.00-appendix/` | `figure-trace` | `.github/workflows/04.BuildSmartDocsDesktop.yml` |
| Validation, Security | 13 | `write-validation-security` | `src/docs/08.00-validation/`, `src/docs/09.00-security/` | `figure-trace` | `.github/workflows/00.BuildSmartDocsWeb.yml` |
| Home, menu labels, glossary | 14 | `integrate-and-check` | `src/docs/index.md`, `src/docs/11.00-appendix/01-glossary.md` | `structure-check`, `disclosure-scan` | `src/docs/index.md` |
| Rendered review one | 15 | `verify-rendered-group-one` | `./asset/run/rendered-review-1.md` | `rendered-review-one` | `src/docs/index.md` |
| Rendered review two | 16 | `verify-rendered-group-two` | `./asset/run/rendered-review-2.md` | `rendered-review-two`, `disclosure-scan` | `src/docs/index.md` |

**Request coverage:** sign-in and capture strategies: `open-signin-browser`, `attach-and-launch-smoke`, capture steps; dependencies: table and diagram.

**Strategy:** Evidence-first waves avoid repeated investigation. Capture uses Playwright on the shared Edge, Computer Use elsewhere, and a local host over copied sample content.

## 🧱 Steps

| Step | What it does | Mechanism | Needs | Session | Priority | Estimate | Done when | State |
|---|---|---|---|---:|---|---|---|---|
| `approve-binding-and-envelope` | Owner approves the envelope and notes location | `owner` | none | 0 | high · low risk | 10 min · 0 AIU | DEC-7 active | ✅ done |
| `seed-state-folder` | Create the external state folder and ledger `src/docs/_evidence/_run-state.md` | `script` | `approve-binding-and-envelope` | 0 | high · low risk | 2 min · 15 AIU | Folder exists | ✅ done |
| `open-signin-browser` | Open visible Edge on a dedicated profile with a loopback debug port; the owner signs in | `script` then `owner` | `seed-state-folder` | 0 | high · medium risk | 4 min · 30 AIU | Each surface's state recorded | ✅ done |
| `attach-and-launch-smoke` | Attach Playwright to a new window; launch a test chat | `script` | `open-signin-browser` | 0 | high · medium risk | 4 min · 30 AIU | Both work or fallback recorded | ✅ done |
| `freeze-briefs` | Freeze each brief before its launch, and `./asset/run/writer-guide.md`: `./asset/run/session-8.brief.md`, `./asset/run/session-9.brief.md`, `./asset/run/session-10.brief.md`, `./asset/run/session-11.brief.md`, `./asset/run/session-12.brief.md`, `./asset/run/session-13.brief.md`, `./asset/run/session-14.brief.md`, `./asset/run/session-15.brief.md`, `./asset/run/session-16.brief.md` | `edit` | `seed-state-folder` | 0 | high · medium risk | 6 min · 50 AIU | Sixteen briefs frozen | ✅ done |
| `seed-bindings` | Seed `tests/validation/bindings/10.00-documentation-config.md`; receipt `./asset/run/session-1.json` | `edit` | `approve-binding-and-envelope` | 1 | high · medium risk | 8 min · 150 AIU | Envelope fields, approver, date set | ✅ done |
| `discover-registry` | Reconcile ids in `src/docs/_evidence/_discovery.md` | `edit` | `seed-bindings` | 1 | high · low risk | 12 min · 250 AIU | Registry lists all ten components | ✅ done |
| `map-pages-and-slots` | Freeze `./asset/run/page-map.md`, `./asset/run/shot-list.md` and the check rules | `edit` | `discover-registry` | 1 | high · medium risk | 15 min · 300 AIU | Each page has a session; each figure a slot id | ✅ done |
| `investigate-host` | Refresh `src/docs/_evidence/smartdocs-web/code.md`, `src/docs/_evidence/smartdocs-web/configuration.md`, `src/docs/_evidence/smartdocs-web/data.md` and `src/docs/_evidence/smartdocs-authorization/`; receipt `./asset/run/session-2.json` | `edit` | `map-pages-and-slots` | 2 | high · low risk | 40 min · 700 AIU | Applicable areas anchored | ✅ done |
| `investigate-components` | Refresh `src/docs/_evidence/smartdocs-web-client/`, `src/docs/_evidence/smartdocs-web-shared/`, `src/docs/_evidence/smartdocs-content/`, `src/docs/_evidence/metadata-checks/`, `src/docs/_evidence/prerender-tool/`, `src/docs/_evidence/sample-role-provider/`, `src/docs/_evidence/desktop-installer/code.md`, `src/docs/_evidence/desktop-installer/configuration.md` and `src/docs/_evidence/desktop-installer/security.md`; receipt `./asset/run/session-3.json` | `edit` | `map-pages-and-slots` | 3 | high · low risk | 40 min · 700 AIU | Same | ✅ done |
| `investigate-environments` | Refresh `src/docs/_evidence/smartdocs-web/environment.md` from workflows and approved reads; receipt `./asset/run/session-4.json` | `edit` | `map-pages-and-slots` | 4 | high · medium risk | 26 min · 440 AIU | Declared and observed views split; gaps dated | ✅ done |
| `capture-deployed-environments` | Capture eligible pages into `src/docs/_evidence/captures/session-4/` | `edit` | `investigate-environments`, `open-signin-browser` | 4 | medium · medium risk | 18 min · 220 AIU | Each image passes `disclosure-scan`; refusals are gaps | ✅ done |
| `investigate-delivery` | Refresh `src/docs/_evidence/smartdocs-web/devops.md`, `src/docs/_evidence/desktop-installer/devops.md` and `src/docs/_evidence/pe-artifacts/`; receipt `./asset/run/session-5.json` | `edit` | `map-pages-and-slots` | 5 | high · low risk | 25 min · 450 AIU | Workflows, runners and checks anchored | ✅ done |
| `capture-delivery-pages` | Capture public workflow pages into `src/docs/_evidence/captures/session-5/` | `edit` | `investigate-delivery` | 5 | medium · low risk | 15 min · 250 AIU | Frames pass `disclosure-scan` | ✅ done |
| `investigate-security` | Refresh `src/docs/_evidence/smartdocs-web/security.md`: controls, access, secrets, supply chain; receipt `./asset/run/session-6.json` | `edit` | `map-pages-and-slots` | 6 | high · medium risk | 35 min · 700 AIU | Each control has an anchor or dated gap | ✅ done |
| `capture-local-ui` | Run the host over copied sample content outside the repository; capture into `src/docs/_evidence/captures/session-7/`; receipt `./asset/run/session-7.json` | `edit` | `map-pages-and-slots` | 7 | high · medium risk | 40 min · 600 AIU | Every Session 7 slot filled or a dated gap | ✅ done |
| `write-architecture` | Update and add 11 pages in `src/docs/03.00-architecture/`; receipt `./asset/run/session-8.json` | `edit` | `investigate-host`, `investigate-components`, `capture-local-ui` | 8 | high · medium risk | 45 min · 800 AIU | Pages carry anchors and figures | ✅ done |
| `write-reference` | Update and add 12 pages in `src/docs/06.00-reference/`; receipt `./asset/run/session-9.json` | `edit` | `investigate-host`, `investigate-components`, `capture-local-ui` | 9 | high · medium risk | 45 min · 800 AIU | Settings and endpoints match source | ✅ done |
| `write-start-and-use-cases` | Update and add 17 pages in `src/docs/02.00-getting-started/` and `src/docs/04.00-use-cases/`; receipt `./asset/run/session-10.json` | `edit` | `investigate-host`, `investigate-components`, `capture-local-ui` | 10 | high · medium risk | 45 min · 800 AIU | Eight journeys have a first page | ✅ done |
| `write-infrastructure-devops` | Update and add 15 pages in `src/docs/05.00-infrastructure/` and `src/docs/10.00-devops/`; receipt `./asset/run/session-11.json` | `edit` | `investigate-environments`, `investigate-delivery` | 11 | high · medium risk | 45 min · 800 AIU | Declared and observed views labelled | ✅ done |
| `write-components-appendix` | Update and add 13 pages in `src/docs/07.00-other-components/` and `src/docs/11.00-appendix/`, except the glossary; receipt `./asset/run/session-12.json` | `edit` | `investigate-components`, `investigate-delivery`, `capture-local-ui` | 12 | medium · medium risk | 45 min · 800 AIU | Every tool and the installer have a page | ✅ done |
| `write-validation-security` | Pilot one Security page, then write 14 pages in `src/docs/08.00-validation/` and `src/docs/09.00-security/`; receipt `./asset/run/session-13.json` | `edit` | `investigate-security`, `investigate-delivery`, `investigate-environments`, `capture-local-ui` | 13 | high · high risk | 40 min · 800 AIU | Pilot accepted; posture only; no scoring | ✅ done |
| `integrate-and-check` | Write `src/docs/index.md`, `src/docs/metadata.yml`, chapter metadata and glossary `src/docs/11.00-appendix/01-glossary.md`; run checks on a copy; receipt `./asset/run/session-14.json` | `edit` | `write-architecture`, `write-reference`, `write-start-and-use-cases`, `write-infrastructure-devops`, `write-components-appendix`, `write-validation-security` | 14 | high · medium risk | 40 min · 700 AIU | `structure-check` and `disclosure-scan` pass | ✅ done |
| `verify-rendered-group-one` | Review rendered Home, 02, 03, 04 and 06; report `./asset/run/rendered-review-1.md`; receipt `./asset/run/session-15.json` | `edit` | `integrate-and-check` | 15 | high · medium risk | 40 min · 700 AIU | Every page reviewed | ✅ done |
| `verify-rendered-group-two` | Review rendered 05 and 07 to 11; report `./asset/run/rendered-review-2.md`; receipt `./asset/run/session-16.json` | `edit` | `integrate-and-check` | 16 | high · high risk | 40 min · 700 AIU | Same | ✅ done |
| `repair-wave` | When both reviews report, route defects to writers; one retest each | `edit` | `seed-state-folder` | 0 | high · medium risk | 12 min · 120 AIU | Zero open blockers, or the owner accepts the rest | ✅ done |
| `close-run` | Record public-safe findings in `./asset/run/findings-register.md`; close the browser and port, delete the profile, run closure skills | `script` | `repair-wave` | 0 | high · medium risk | 18 min · 140 AIU | Findings recorded; no browser, port or profile remains | ✅ done |

**Critical path:** `approve-binding-and-envelope`, `seed-bindings`, `discover-registry`, `map-pages-and-slots`, `investigate-environments`, `write-infrastructure-devops`, `integrate-and-check`, `verify-rendered-group-two`, `repair-wave`, `close-run`. **Workers:** two sessions at once by default, four with owner approval; `repair-wave` starts when both reviews report. Writes are disjoint per chapter and dossier. **Actual:** 17 sessions in 6 hours 55 minutes at two lanes, including one consistency round and two repair rounds.

Goal forecast v1: {"origin":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"baseline":{"at":"2026-12-30T00:13:00+01:00","minutes":0,"ai_units":0,"tokens":null,"calls":null,"passes":0},"remaining":{"at":"2026-12-30T00:13:00+01:00","minutes":705,"ai_units":12045,"tokens":null,"calls":null,"passes":17},"waits":["owner sign-in","repair wave"],"caps":[{"resource":"minutes","limit":60,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"ai_units","limit":1100,"source":"DEC-6-session-budget-and-lanes","scope":"session"},{"resource":"delegate_runs","limit":12,"source":"DEC-6-session-budget-and-lanes","scope":"session"}]}

Recovery v1: {"session":4,"minimum":"environment-evidence","failure":"sign-in declined or expired","evidence":"signin-state record","producer":"investigate-environments","outputs":["environment dossier"],"authority":"granted: DEC-2-signin-gate-first","reviewer":"Session 0","alternate":"owner-driven navigation with agent capture","recheck":["signin-state","disclosure-scan"],"release":"owner signs in again","fallback":"public-only evidence and dated gaps"}

Recovery v1: {"session":13,"minimum":"security-pages","failure":"pilot rejected","evidence":"pilot review note","producer":"write-validation-security","outputs":["six Security pages"],"authority":"granted: DEC-5-scope-defaults","reviewer":"Session 16","alternate":"rewrite with posture-only wording","recheck":["rendered-review-two","disclosure-scan"],"release":"owner accepts shape","fallback":"Security index with dated gaps"}

Recovery v1: {"session":16,"minimum":"disclosure-review","failure":"a restricted value is found","evidence":"scan and visual review","producer":"verify-rendered-group-two","outputs":["verification report"],"authority":"granted: DEC-4-evidence-stays-local","reviewer":"Session 0","alternate":"recapture, redact or remove the item","recheck":["disclosure-scan"],"release":"scan clean","fallback":"withhold the page and record a finding"}

Other sessions reuse the nearest record with their own producer.

## 🧪 Checks

| Check | When | Pass | On failure |
|---|---|---|---|
| `binding-approved` | `approve-binding-and-envelope`, before Session 1 dispatch | The configuration names environments, resource kinds, read-only operations, exclusions, approver and date | Hold dispatch |
| `signin-state` | `open-signin-browser`, then each watch pass | Each surface is signed-in, not-signed-in or declined, from tab address, title and login booleans | Send `[S0 pause-after-unit]`; re-prompt the owner |
| `ownership-disjoint` | `map-pages-and-slots`, before each dispatch | Write sets share no path; only Session 0 writes run and plan state | Hold dispatch; correct the brief |
| `dossier-anchors` | `map-pages-and-slots`, end of Sessions 2 to 6 | Every dossier claim has an adjacent evidence anchor | One repair; list dated gaps |
| `figure-trace` | `map-pages-and-slots`, end of Sessions 4, 5, 7 to 14 | Every figure has alt text, one caption, a slot id, provenance and a safe frame | Recapture or use a captioned placeholder |
| `structure-check` | `integrate-and-check`, on a copy | The metadata checker validates the copy; links, anchors and images resolve | Fix in the owning session; rerun once |
| `disclosure-scan` | `map-pages-and-slots`, Sessions 4, 5, 7, 14 to 16 | Text, images, image metadata and file names hold no GUID, resource id, private host or secret | Recapture, redact or remove; record a finding |
| `rendered-review-one` | `verify-rendered-group-one` | Each page opens on the local host; diagrams are legible; links work | List the defect for the repair wave |
| `rendered-review-two` | `verify-rendered-group-two` | Same | Same |
| `work-item-checks` | `close-run` | The three guidance checks pass and no tracked file outside scope changed | Fix the file; never stage or commit |

## ❓ Recorded decisions and 🔎 Discovery

DEC-7 and DEC-8 record the owner's answers. Settled at intake: `devdocs` targets `testmcdocs`, `devlearn` targets `testmc`; browser attach and nested launch work. The deployed sites ask for sign-in only for restricted content.

## 🚧 Risk and rollback

- Loopback debug port: dedicated short-lived profile, deleted at closure. · Raw Playwright output may hold session data: it stays in the state folder. · Session expiry: pause, re-prompt or go public-only. · **Rollback:** restore tracked docs from Git; delete new pages, the evidence folder and the state folder.

## 📦 Park lot

| Item | Reason deferred |
|---|---|
| Promote capture helpers to `scripts/docs/` | The manager's scope excludes scripts |
| Seed a validation catalogue; bind the role rows | Not documentation work (DEC-5-scope-defaults) |
| Guidance fixes found by sessions | Out of scope; see the [signals](./02-signals.md) |

## 📚 Documentation closure (✅ done)

| Evidence | Outcome |
|---|---|
| Closure record | `updated`; [change set, nine dimensions and checks](./01-generate-smartdocs-documentation.analysis.md#-documentation-closure--done) |
| Dependent plans | None registered |

## 🎯 Exit criteria (✅ done)

- `waves-and-ownership-held`: sessions launched after their prerequisites with disjoint write sets. (✅ done)
- `signin-gate-clean`: sign-in states recorded without identifiers or credentials; browser, port and profile gone. (✅ done)
- `coverage-complete`: Home and ten chapters map to the page map; omissions are dated gaps. (✅ done)
- `figures-traceable`: every figure has alt text, caption, provenance and a passing frame. (✅ done)
- `disclosure-clean`: `disclosure-scan` finds no restricted value. (✅ done)
- `independently-verified`: after one retest and a last repair, neither review has an open blocker. (✅ done)
- `no-unauthorised-change`: nothing staged or committed; only documentation, evidence and work-item files written. (✅ done)

## 📚 References

- **[Analysis](./01-generate-smartdocs-documentation.analysis.md)** 📘 [Official] — Decisions, tree and evidence.
- **[Session prompts](./01-generate-smartdocs-documentation.session-prompts.md)** 📘 [Official] — Briefs and Session 0 procedure.
- **[Coordinated session loop](../../../../../.copilot/context/04.00-planning/10.45-coordinated-session-loop.md)** 📘 [Official] — Dispatch and steering.

<!--
template_metadata: {version: "1.0.1", last_updated: "2026-12-28", created: "2026-10-16", consumers: ["00.20-create-work-item-plan.prompt.md", "10.10-plan-session-start-message.template.md"], changes: ["v1.0.1: Expose the template identity to metadata reconciliation."],
  document_id: "fa546d9e-e832-4cb8-bfc4-d3e7de8d9064"
}
-->
<!--
work_item_metadata:
  verified_commit: "5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b"
  origin_conversation: {conversation_id: "d0e150f6-cbe0-4753-924c-32672818ab87", conversation_link: null}
  derivation_context: []
  execution_history:
    - execution_id: "20261230T092629Z-foundation"
      session: 1
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=829f2e37-119f-4794-a6cb-8cba0a01ca71"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=829f2e37-119f-4794-a6cb-8cba0a01ca71"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier can't be selected at launch and aren't exposed"
      intake: "pass — preflight gated 0 of 3 pending steps; brief lint clean"
      started_at: "2026-12-30T10:26:29+01:00"
      ended_at: "2026-12-30T10:42:12+01:00"
      outcome: "completed"
      cost: "16 min wall, 0 delegate runs; AI units unavailable — too few usage checkpoints"
      variance: "planned 50 min · 900 AIU; actual 16 min · AIU unavailable; planned minutes assumed delegated discovery"
      judgement: ["map-pages-and-slots: 85 pages instead of about 78 — the owner's original request names journeys, diagrams and security categories the earlier tree missed"]
      outputs: {manifest: "./asset/run/session-1.json", sha256: "872d031a159fb340ead20ff10e8f7c0da660a1697a7a7c18886f994a3a76a041"}
      evidence: ["./asset/run/page-map.md", "./asset/run/shot-list.md"]
    - execution_id: "20261230T095023Z-environment-evidence"
      session: 4
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=41f207c1-7d51-4d7a-99e1-0c318644a028"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=41f207c1-7d51-4d7a-99e1-0c318644a028"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T10:50:23+01:00"
      ended_at: "2026-12-30T11:07:32+01:00"
      outcome: "completed"
      cost: "17m wall, 3m active, AI units unavailable (insufficient usage checkpoints for requested interval), 2 delegate runs, 0 compactions (since 2026-12-30T10:50:23+01:00)"
      variance: "planned 60 min · 900 AIU; actual 17 min; all four captures taken signed out, so the portal sign-in was not needed"
      judgement: ["capture-deployed-environments: used a clean signed-out browser for every slot -- the signed-in profile could have shown a person"]
      outputs: {manifest: "./asset/run/session-4.json", sha256: "97407e1b7062db9d1472620f3dd3c6cb6ca9a541999221d2ef43197ba915b0af"}
      evidence: []
    - execution_id: "20261230T095020Z-host-evidence"
      session: 2
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=921bb13c-9ceb-42e8-ae34-61e0b29513fa"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=921bb13c-9ceb-42e8-ae34-61e0b29513fa"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T10:50:20+01:00"
      ended_at: "2026-12-30T11:28:11+01:00"
      outcome: "completed"
      cost: "38m wall, 10m active, AI units unavailable (insufficient usage checkpoints for requested interval), 6 delegate runs, 0 compactions (since 2026-12-30T10:50:20+01:00)"
      variance: "planned 55 min · 900 AIU; actual 38 min; about 12 min of it was a follow-up caused by source folders missing from the first brief"
      judgement: ["investigate-host: settled configuration precedence by a local observation in a throwaway profile -- two candidate orders could not be told apart from source", "investigate-host: retired check-harness records from the host dossier -- they describe the metadata checker"]
      outputs: {manifest: "./asset/run/session-2.json", sha256: "4e6d5ca0eab6bc27d4ba7e2be9a0511b8ef794a9ba9982c5bdec984b9eb8d9a7"}
      evidence: []
    - execution_id: "20261230T100917Z-local-captures"
      session: 7
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=2c955880-1630-439c-850d-50077d60c95b"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=2c955880-1630-439c-850d-50077d60c95b"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T11:09:17+01:00"
      ended_at: "2026-12-30T11:37:23+01:00"
      outcome: "completed"
      cost: "29m wall, 27m active, AI units unavailable (insufficient usage checkpoints for requested interval), 2 delegate runs, 0 compactions (since 2026-12-30T11:09:17+01:00)"
      variance: "planned 55 min · 800 AIU; actual 28 min; 17 images and 5 text outputs; terminal pictures were not possible, so those slots became text"
      judgement: ["capture-local-ui: four terminal slots hold real command output as text -- Computer Use refuses terminal apps and text can be copied"]
      outputs: {manifest: "./asset/run/session-7.json", sha256: "b7fd2d42a64d59bfd7b1e01e4ceacd0c9df7e721a0c89f604bb5df7c27455c54"}
      evidence: []
    - execution_id: "20261230T102933Z-components"
      session: 3
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=b8800808-89dd-47ed-b78e-880888b80127"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=b8800808-89dd-47ed-b78e-880888b80127"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T11:29:33+01:00"
      ended_at: "2026-12-30T11:50:21+01:00"
      outcome: "completed"
      cost: "21m wall, 7m active, AI units unavailable (insufficient usage checkpoints for requested interval), 6 delegate runs, 0 compactions (since 2026-12-30T11:29:33+01:00)"
      variance: "planned 55 min · 900 AIU; actual 21 min; six delegate runs in one pass; seven components recorded; found that no Ctrl+K search shortcut exists, corrected in the writer guide and shot list; two publication observations kept in restricted notes"
      judgement: ["investigate-components: six specialist runs grouped by area -- the seven dossiers sit on disjoint files, so grouping by area read each source once"]
      outputs: {manifest: "./asset/run/session-3.json", sha256: "e030524157b9e50b85625d4d42a5a0441517d6e40c199e779a3d42ca599d0051"}
      evidence: []
    - execution_id: "20261230T103900Z-delivery"
      session: 5
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=2773c351-1ded-455c-a1d7-b459644167d7"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=2773c351-1ded-455c-a1d7-b459644167d7"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T11:39:00+01:00"
      ended_at: "2026-12-30T11:52:05+01:00"
      outcome: "completed"
      cost: "13m wall, 8m active, AI units unavailable (insufficient usage checkpoints for requested interval), 3 delegate runs, 0 compactions (since 2026-12-30T11:39:00+01:00)"
      variance: "planned 55 min · 900 AIU; actual 13 min; three delegate runs in parallel with captures; nine redacted images; two changed delivery claims need their citing pages regenerated"
      judgement: ["capture-delivery-pages: images show upstream commit 0d73f75 -- the newest completed runs are the ones a reader can open, and pages state the revision they describe"]
      outputs: {manifest: "./asset/run/session-5.json", sha256: "21b75a03456f65446a42c4827c3e90c23fdc83d30b24e79e7c127259b5f61591"}
      evidence: []
    - execution_id: "20261230T105814Z-security-evidence"
      session: 6
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=355a6025-134d-4a9c-aa31-cf0d89a17fca"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=355a6025-134d-4a9c-aa31-cf0d89a17fca"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T11:58:14+01:00"
      ended_at: "2026-12-30T12:17:21+01:00"
      outcome: "completed"
      cost: "19m wall, 1m active, AI units unavailable (insufficient usage checkpoints for requested interval), 1 delegate runs, 0 compactions (since 2026-12-30T11:58:14+01:00)"
      variance: "planned 50 min · 900 AIU; actual 19 min; one investigator run, since one dossier; eleven categories recorded with dated gaps; weaknesses kept in restricted notes for the owner"
      outputs: {manifest: "./asset/run/session-6.json", sha256: "1f5230b17a1aa6becf603da6004554a057a8f3f9b864c1fa159f4f265d069030"}
      evidence: []
    - execution_id: "20261230T112351Z-reference"
      session: 9
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=f27ddee7-2fac-42a9-8a19-d86356a0a776"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=f27ddee7-2fac-42a9-8a19-d86356a0a776"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T12:23:51+01:00"
      ended_at: "2026-12-30T12:54:21+01:00"
      outcome: "completed"
      cost: "31m wall, 10m active, AI units unavailable (insufficient usage checkpoints for requested interval), 5 delegate runs, 0 compactions (since 2026-12-30T12:23:51+01:00)"
      variance: "planned 60 min · 1100 AIU; actual 30 min; 12 pages, five delegate runs; amended once on gap notes and collection files, and corrected once on the access policy source; 12 of 12 pages render clean"
      judgement: ["write-reference: wide setting tables reshaped to three columns -- six columns were unreadable at the site's normal text width"]
      outputs: {manifest: "./asset/run/session-9.json", sha256: "2e74525688934c15fdddc881ffcde11143fa6ac18ee7da46a9997d41c0aa2120"}
      evidence: []
    - execution_id: "20261230T111952Z-validation-security"
      session: 13
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=69dc97af-06b4-4ac2-aaee-85b886ea5005"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=69dc97af-06b4-4ac2-aaee-85b886ea5005"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T12:19:52+01:00"
      ended_at: "2026-12-30T12:58:32+01:00"
      outcome: "completed"
      cost: "39m wall, 23m active, AI units unavailable (insufficient usage checkpoints for requested interval), 5 delegate runs, 0 compactions (since 2026-12-30T12:19:52+01:00)"
      variance: "planned 55 min · 1100 AIU; actual 39 min; 15 pages; Security pilot reviewed and accepted at 12:31 with one wording change; amended once on gap notes; one gap note remains"
      judgement: ["write-validation-security: pilot reworded to state the control and the operator's action -- a public page never names a check that is missing"]
      outputs: {manifest: "./asset/run/session-13.json", sha256: "361f25c84e4a92a2f6af6f2478686f9456ab56242a34a71d450202d8287c2694"}
      evidence: []
    - execution_id: "20261230T115553Z-start-use-cases"
      session: 10
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=811af959-1b37-4cc1-bec6-15b9396f277a"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=811af959-1b37-4cc1-bec6-15b9396f277a"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T12:55:53+01:00"
      ended_at: "2026-12-30T13:24:45+01:00"
      outcome: "completed"
      cost: "29m wall, 14m active, AI units unavailable (insufficient usage checkpoints for requested interval), 5 delegate runs, 0 compactions (since 2026-12-30T12:55:53+01:00)"
      variance: "planned 60 min · 1100 AIU; actual 29 min; 17 pages; follow-up H1 corrected the space title step after Session 0 ran the page's commands; 17 of 17 pages render clean"
      judgement: ["write-start-and-use-cases: no separate build step on the first-run page -- the observed run command builds first, and no record states another"]
      outputs: {manifest: "./asset/run/session-10.json", sha256: "b50080163e64811fa4ed25e8c0f359ed42807f2bec9ff01d378c33a1b4844f10"}
      evidence: []
    - execution_id: "20261230T120053Z-infrastructure-devops"
      session: 11
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=276c9204-0f55-414e-8904-7be3ff6d70bc"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=276c9204-0f55-414e-8904-7be3ff6d70bc"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T13:00:53+01:00"
      ended_at: "2026-12-30T13:28:36+01:00"
      outcome: "completed"
      cost: "28m wall, 16m active, AI units unavailable (insufficient usage checkpoints for requested interval), 4 delegate runs, 0 compactions (since 2026-12-30T13:00:53+01:00)"
      variance: "planned 60 min · 1100 AIU; actual 28 min; 15 pages with nine images; amended once on wording and gap notes; two gap notes remain, both useful to an operator; 15 of 15 pages render clean"
      judgement: ["write-infrastructure-devops: rows without information dropped instead of kept as gaps -- a reader can't act on a setting that only 'differs'"]
      outputs: {manifest: "./asset/run/session-11.json", sha256: "d3f556437c5b937467a44a322a5a69e166fa9b03dacc9995d9f174b913ed1f4c"}
      evidence: []
    - execution_id: "20261230T105813Z-architecture"
      session: 8
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=4917c4e2-43a5-49bd-8136-820f06183d41"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=4917c4e2-43a5-49bd-8136-820f06183d41"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T11:58:13+01:00"
      ended_at: "2026-12-30T13:41:17+01:00"
      outcome: "completed"
      cost: "1h 43m wall, 24m active, AI units unavailable (insufficient usage checkpoints for requested interval), 4 delegate runs, 0 compactions (since 2026-12-30T11:58:13+01:00)"
      variance: "planned 60 min · 1100 AIU; actual 34 min; 22 min of writing and a 12 min follow-up C1 (openings, links, gap notes), with an idle wait between them; 25 gap notes became one"
      judgement: ["write-architecture: gaps answered by another session's evidence were removed -- a reader needs the fact or its page, not the history of who read what"]
      outputs: {manifest: "./asset/run/session-8.json", sha256: "3891f1dd27e98c064905cde685892f369bf3057f0d9a542257ab786edef60fac"}
      evidence: []
    - execution_id: "20261230T122547Z-components-appendix"
      session: 12
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=0e58f336-3ef1-4fc0-b08b-2cae1dfef7c9"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=0e58f336-3ef1-4fc0-b08b-2cae1dfef7c9"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T13:25:47+01:00"
      ended_at: "2026-12-30T13:53:59+01:00"
      outcome: "completed"
      cost: "28m wall, 22m active, AI units unavailable (insufficient usage checkpoints for requested interval), 3 delegate runs, 0 compactions (since 2026-12-30T13:25:47+01:00)"
      variance: "planned 60 min · 1100 AIU; actual 28 min; 13 pages, three author runs; amended once so that licences come from a new evidence record instead of 'not stated'"
      judgement: ["write-components-appendix: licences read from package manifests -- a dependency list without licences doesn't answer the question readers bring to it"]
      outputs: {manifest: "./asset/run/session-12.json", sha256: "78e0b6eea9953afca37e918f617d45612f4393a2db52e94307b691f9be13e3c5"}
      evidence: []
    - execution_id: "20261230T125544Z-integration"
      session: 14
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=31168f0d-dead-48d9-b319-561ed6c32816"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=31168f0d-dead-48d9-b319-561ed6c32816"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T13:55:44+01:00"
      ended_at: "2026-12-30T14:15:20+01:00"
      outcome: "completed"
      cost: "20m wall, 19m active, AI units unavailable (insufficient usage checkpoints for requested interval), 2 delegate runs, 0 compactions (since 2026-12-30T13:55:44+01:00)"
      variance: "planned 55 min · 900 AIU; actual 20 min; Home, three menu labels and the glossary; whole-set check clean; about 35 consistency findings logged for their owning sessions and repaired before the reviews"
      judgement: ["integrate-and-check: menu files first, then glossary and Home -- the image retakes could run in parallel", "integrate-and-check: root metadata.yml left unchanged and dropped from the deliverable -- it already held the right identity, and only three chapter labels needed sentence case"]
      outputs: {manifest: "./asset/run/session-14.json", sha256: "89a4318ec8bc940c7551fa9972dcb409bb24dbeee7568bf92c66a2f3100eba57"}
      evidence: []
    - execution_id: "20261230T135252Z-review-one"
      session: 15
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=7347fa5b-4f8a-4b9f-b9e2-266848af41be"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=7347fa5b-4f8a-4b9f-b9e2-266848af41be"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T14:52:52+01:00"
      ended_at: "2026-12-30T15:36:44+01:00"
      outcome: "completed"
      cost: "44m wall, 44m active, AI units unavailable (insufficient usage checkpoints for requested interval), 7 delegate runs, 0 compactions (since 2026-12-30T14:52:52+01:00)"
      variance: "planned 55 min · 900 AIU; actual 44 min; 41 of 41 pages; 8 accepted; 13 blockers, 22 major and 46 minor defects, each with an owner; two Getting started paths followed on a local host; seven verifier runs"
      judgement: ["verify-rendered-group-one: paths walked with the prebuilt host -- running from source would write build output into the repository"]
      outputs: {manifest: "./asset/run/session-15.json", sha256: "642ed35a2193aa9bfe623b22140d47f02aef1b55d4cc3507c420dff8910fb179"}
      evidence: []
    - execution_id: "20261230T135257Z-review-two"
      session: 16
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=b7a55d10-f03c-4769-90a8-e82e6e701eef"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e?chat=b7a55d10-f03c-4769-90a8-e82e6e701eef"
      executor_agent: "Host default agent, bound by its launch message to 10.20-app-documentation manager"
      host: "VS Code 1.151.1, nested Copilot SDK chat"
      model_tiers: "Requested claude-sonnet-5.6 for Standard; effort and context tier not selectable at launch"
      intake: "pass — preflight gated 0 steps; brief lint clean"
      started_at: "2026-12-30T14:52:57+01:00"
      ended_at: "2026-12-30T15:33:25+01:00"
      outcome: "completed"
      cost: "41m wall, 40m active, AI units unavailable (insufficient usage checkpoints for requested interval), 8 delegate runs, 0 compactions (since 2026-12-30T14:52:57+01:00)"
      variance: "planned 55 min · 900 AIU; actual 40 min; 44 of 44 pages; 2 accepted; 2 blockers, 57 major and 95 minor defects; disclosure review clean on every page and 31 images; eight verifier runs"
      outputs: {manifest: "./asset/run/session-16.json", sha256: "e46cb549f00a0351567caea64f23055494a80482d2dc7a0ef4366beb8c4f2ca7"}
      evidence: []
    - execution_id: "20261230T091500Z-coordination"
      session: 0
      conversation_id: "ahp-session:/43e1d02a-a9a8-462f-a66a-54ee6a35f51e"
      conversation_link: "agent-host-session://ahp-session/43e1d02a-a9a8-462f-a66a-54ee6a35f51e"
      executor_agent: "Host default agent with session tools"
      host: "VS Code 1.151.1, Copilot SDK chat"
      model_tiers: "Owner-selected claude-opus-5.6; the plan asked for Standard"
      intake: "pass — preflight gated steps by dependency only; plan lint clean apart from the size warning"
      started_at: "2026-12-30T10:15:00+01:00"
      ended_at: "2026-12-30T17:10:51+01:00"
      outcome: "completed"
      cost: "6h 55m wall, 6h 55m active, AI units unavailable (insufficient usage checkpoints for requested interval), 0 delegate runs, 2 compactions (since 2026-12-30T10:15:00+01:00)"
      variance: "planned 60 min active; actual 6 h 55 min, because the coordinator read and rendered drafts, followed the steps itself and ran one consistency round and two repair rounds; 94 of 94 blockers and majors closed after the retest"
      judgement: ["dispatch: two lanes kept -- the owner did not answer the question about four", "repair-wave: reviewers retested once and the coordinator checked the last eleven rows -- a second full review would have repeated 85 pages for eleven rows", "close-run: evidence records corrected after the pages -- later updates start from them"]
      evidence: ["./asset/run/findings-register.md", "./02-signals.md", "./asset/run/rendered-review-1.md", "./asset/run/rendered-review-2.md"]
-->
