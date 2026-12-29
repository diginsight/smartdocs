---
title: "Keep public-repository work public-safe across both checkouts"
description: "Bind the root rules, add destination-based portable rules, mirror them to both trees, verify synthetic routes, and write the public siblings."
status: "done"
documentation_status: "updated"
last_verified_at: "2026-12-29"
goal: "Establish visibility before choosing content and storage so public files and host text stay shareable, private details stay in an authorized private peer, and established private work is unaffected."
scope:
  covers:
    - "Root bindings in both repositories: checkout scope, ignore comment, peer visibility, and the public-counterpart pointer."
    - "Destination-based portable rules and their planning consumers, identical in both trees, plus the authoring explanation of the visibility field."
    - "Synthetic route verification, then the public siblings of the internal pair."
  excludes:
    - "Changing host visibility, committing anything except the confirmed peer declaration locally, pushing, publishing, building a scanner, or changing plan tooling."
boundaries:
  - "Don't infer authority from paths, an unavailable peer, a failed lookup, or an ignored filename."
  - "Preserve required pairs, prior history, audience splits, fail-closed handling, and the public-safe default."
  - "Keep portable guidance repository-agnostic and identical in both trees; repository facts stay in root files, which reach the other repository through metadata declarations (DEC-11)."
  - "Add no routine checks or split for an established, uncontested private destination."
success_criteria:
  - "explain-pair: Authors can identify each copy, its destination, and the required order."
  - "locate-stop: An unauthorized operation stops before peer access with a precise reason."
  - "trace-change: Reviewers can identify the baseline rules to preserve or replace."
  - "safe-route: Required pairs can be created and updated in the verified peer. Unrelated work and unavailable peers trigger no peer writes."
  - "review-pair: The requested work-item pair has an approved destination and passes the document checks."
  - "detect-visibility: Distinguish identity, evidence, declaration, effective handling, and permission before placement. Default to public-safe on uncertainty."
  - "cover-outputs: Files of every type and host text in a public destination have a loaded public-safe rule."
  - "private-noop: Route cases for a private destination show no split, alias, peer, or scan step."
decisions:
  - {id: "DEC-1-single-writer", decision: "Estimate one 32-minute session for the shared decision, consumer alignment, and checks.", reason: "A single writer avoids concurrent edits.", impact: [], by: agent, state: "replaced by DEC-3-root-only-edit", date: "2026-12-29"}
  - {id: "DEC-2-allow-declared-peer", decision: "Preserve the public and internal split and allow needed work in the existing internal repository.", reason: "The checkout limitation blocks the intended companion workflow.", impact: [goal, scope.covers, scope.excludes, boundaries, success_criteria], by: user, state: active, date: "2026-12-29", evidence: "./02-analysis-guidance-fix.analysis.md#-request"}
  - {id: "DEC-3-root-only-edit", decision: "Target one 25-minute session for the root rule, peer checks, and paired work-item verification.", reason: "Keeping the portable rules intact removed the shared rewrite from the estimate.", impact: [], by: agent, state: "replaced by DEC-10-expanded-session-budget", date: "2026-12-29"}
  - {id: "DEC-4-internal-pair-first", decision: "Write the internal pair in the peer first; write these public siblings only after owner review.", reason: "The owner wanted to review and execute from the internal pair, and the companion order requires internal first.", impact: [], by: user, state: active, date: "2026-12-29", evidence: "./02-analysis-guidance-fix.analysis.md#-request"}
  - {id: "DEC-5-public-safe-everywhere", decision: "Handle the requirement for every output a public repository receives, not only the checkout stop.", reason: "The owner asked for the requirement at that level without affecting private-repository work.", impact: [goal, scope.covers, boundaries, success_criteria], by: user, state: active, date: "2026-12-29", evidence: "./02-analysis-guidance-fix.analysis.md#-request"}
  - {id: "DEC-6-layered-remedy", decision: "Apply root bindings and portable rules; defer deterministic tooling to the park lot.", reason: "Each layer closes an observed gap, and every new rule is conditional on the destination's visibility.", impact: [scope.covers, scope.excludes], by: agent, state: "replaced by DEC-9-portable-rule-set", date: "2026-12-29", evidence: "./02-analysis-guidance-fix.analysis.md#implemented-remedy"}
  - {id: "DEC-7-root-scope-wording", decision: "Adopt P1 and P2 as written, and I2 worded to reach its counterpart through metadata declarations instead of a repository name.", reason: "The owner approved the root wording and asked that no repository name be hardcoded where a declaration can stand in.", impact: [scope.covers], by: user, state: active, date: "2026-12-29", evidence: "./02-analysis-guidance-fix.analysis.md#-request"}
  - {id: "DEC-8-confirm-internal-private", decision: "Record authenticated PRIVATE visibility for the declared peer before activation and a local metadata-only commit.", reason: "The owner approved verification. Expected visibility, local configuration, and anonymous lookup failures aren't authenticated evidence.", impact: [boundaries, success_criteria], by: user, state: "replaced by DEC-12-visibility-before-placement", date: "2026-12-29", evidence: "./02-analysis-guidance-fix.analysis.md#-request"}
  - {id: "DEC-9-portable-rule-set", decision: "Adopt portable rules R1 to R7 with the bootstrap carrier, on top of the root bindings; deterministic tooling stays in the park lot.", reason: "The owner approved all seven as recommended.", impact: [scope.covers, scope.excludes, boundaries], by: user, state: active, date: "2026-12-29", evidence: "./02-analysis-guidance-fix.analysis.md#-request"}
  - {id: "DEC-10-expanded-session-budget", decision: "Run one standalone session of 110 minutes and 960 AIU, reloading guidance before route verification.", reason: "The rule set roughly triples the edit and verification work, and one writer keeps both trees consistent.", impact: [], by: agent, state: active, date: "2026-12-29"}
  - {id: "DEC-11-repo-agnostic-guidance", decision: "Portable files name no repository and hold no repository-specific value; root files state only their own repository's facts and reach the other repository through metadata declarations.", reason: "The owner asked that guidance stay repository-agnostic.", impact: [boundaries], by: user, state: active, date: "2026-12-29", evidence: "./02-analysis-guidance-fix.analysis.md#-request"}
  - {id: "DEC-12-visibility-before-placement", decision: "Establish each destination's visibility from reliable evidence before selecting content or storage. Retain the single local declaration commit.", reason: "The owner clarified that the command sequence was an example, not the only source of evidence.", impact: [goal, scope.covers, scope.excludes, boundaries, success_criteria], by: user, state: active, date: "2026-12-29", evidence: "./02-analysis-guidance-fix.analysis.md#-request"}
domain: "prompt-engineering"
categories: [plan, prompt-engineering]
request: "./02-analysis-guidance-fix.analysis.md#-request"
source_analysis: "./02-analysis-guidance-fix.analysis.md"
work_item_id: "20261229.01-desktop-fixes"
author: "SmartDocs contributors"
date: "2026-12-29"
preconditions:
  - {id: "root-wording", kind: owner-decision, decision: "DEC-7-root-scope-wording", gates: [bind-roots]}
  - {id: "peer-private", kind: owner-decision, decision: "DEC-12-visibility-before-placement", gates: [bind-roots, visibility-rules, verify-routes]}
  - {id: "rule-set", kind: owner-decision, decision: "DEC-9-portable-rule-set", gates: [portable-rules, mirror-guidance]}
  - {id: "public-baseline", kind: git-commit, repo: "../../../../..", commit: "53035989f3bad52c2e882d3e1a3ac8f0dc330828", gates: [bind-roots]}
executor:
  agent: "default"
  host: "VS Code"
  runs_as: "Public status and handoff only; the standalone executor runs from the authorized internal checkout."
  entry: "How to run this plan"
  delegates: []
  model_tiers: "Session default model, high effort, default context tier"
  state: "The internal plan owns the only session, frozen brief, and execution record. Don't launch a second writer."
budget:
  sessions: 1
  minutes_per_session: 110
  delegate_runs_per_session: 0
  ai_units_per_session: 960
  minutes_hard_cap_per_session: null
  ai_units_hard_cap_per_session: null
  reason: "DEC-10-expanded-session-budget includes a 20% reserve. Owner review waits are separate."
publish: false
---
# Keep public-repository work public-safe across both checkouts

**Determine the receiving repository's visibility before choosing content or storage.** This page reports one authorized execution, not a second plan to launch. The [analysis](./02-analysis-guidance-fix.analysis.md) explains the evidence and private-work safeguards.

## 📚 Table of contents

- [🚦 Readiness](#-readiness) · [🚀 How to run this plan](#-how-to-run-this-plan) · [🎯 Target picture](#-target-picture) · [🧱 Steps](#-steps)
- [🧪 Checks](#-checks) · [❓ Open decisions and 🔎 Discovery](#-open-decisions-and--discovery) · [🚧 Risk and rollback](#-risk-and-rollback) · [📦 Park lot](#-park-lot)
- [📚 Documentation closure](#-documentation-closure--done) · [🎯 Exit criteria](#-exit-criteria--done) · [📚 References](#-references)

## 🚦 Readiness

Actionable: yes

| Criterion | Result | Evidence or blocker |
|---|---|---|
| Goal fit | ✅ done | The request trace covers provider choice, timing, and verification. |
| Clear | ✅ done | Each rule has approved wording and a route case that tests it. |
| Unambiguous | ✅ done | `DEC-9-portable-rule-set` adopted R1 to R7; `DEC-11-repo-agnostic-guidance` fixes where repository facts may appear. |
| Consistent | ✅ done | Root files hold repository facts; portable rules stay role-only, as [instruction ownership](../../../../../.github/instructions/pe-copilot-instructions-file.instructions.md) requires. |
| Executable | ✅ done | Every target existed. Lint can't bind outputs in another checkout, so `mirror-check` and `document-check` verified them. |
| Efficient | ✅ done | Edit one tree and mirror locally. Scanner and tooling deferred. |
| Safe | ✅ done | Owner confirmation, the exact identities, and repository records agree. A failed lookup isn't evidence of privacy. |

### Readiness blockers

| Decision | Status | Blocker | Criterion · check | Why it blocks | Best resolution | Resolver and cost | Gates |
|---|---|---|---|---|---|---|---|
| Confirm peer visibility | ✅ done | `confirm-private` | Safe · `binding-check` | One tool was mistaken for a requirement. | [Visibility before placement](#-open-decisions-and--discovery): exact peer confirmed. | Owner, already supplied | `bind-roots`, `visibility-rules`, `verify-routes` |

## 🚀 How to run this plan

This page reports one standalone session. Its only executor works from the authorized internal checkout. The root approval allows the necessary local work for this request, not publication, pushes, or a second run.

| Session | Purpose | Agent | Model · effort · tier | Starts after | Minutes target | AI units | Delegate runs | State |
|---|---|---|---|---|---:|---:|---:|---|
| 1 | Bind roots, mirror rules, verify routes, and reconcile both pairs | default | Session default · high · default | — | 110 | 960 | 0 | ✅ done |

### Session 1 handoff (✅ done)

- **Executor:** default
- **Model:** Session default
- **Reasoning effort:** high
- **Context tier:** default

```text
Do not execute 02-analysis-guidance-fix.plan.md independently. Session 1 belongs to the
authorized internal executor. Use this public projection to review decisions and results.
```

## 🎯 Target picture

**Layer 1, root bindings.** Each repository states only its own facts.

| ID | File | Change |
|---|---|---|
| P1 | [AGENTS.md](../../../../../AGENTS.md), line 3 | Work in this checkout by default; when requested work needs the internal peer declared in root `metadata.yml`, allow the necessary local reads and edits in that existing checkout after verifying its identity. No other repository; no staging, commit, or push without approval. |
| P2 | [.gitignore](../../../../../.gitignore), guard comment | Refer to the declared peer and the public sibling's relative path. Patterns unchanged. |
| I1 | Peer root metadata | Confirm the exact peer independently before relying on a new private declaration. Commit only that declaration locally. |
| I2 | Peer root instructions | A public repository that declares this one as its `repository.internal_peer` is its public counterpart; write its siblings from its own checkout under its rules. No repository name. |

**Layer 2, portable rules.** Role-only wording, identical in both trees.

| ID | Rule |
|---|---|
| R1 | Before choosing facts or storage, establish the receiving repository's identity and visibility. Repeat for copies. Stop on a mismatched or ambiguous destination. |
| R2 | The bootstrap covers all files, including drafts and assets, and all host text. Use public-safe content unless effectively private. |
| R3 | Portable guidance always uses roles and synthetic examples. No sensitivity companion. |
| R4 | Confirm new, changed, stale, or disputed private claims for that identity using the owner, host, or an authoritative record. Credible public exposure takes precedence. Evidence can't relax missing or public policy. Verify peer authority and privacy independently. |
| R5 | The investigation, plan, and refresh prompts invoke the procedure before drafting. Fetch existing companions first. Keep sensitive requests and attachments in authorized private storage. |
| R6 | For non-private outputs, cover resource names, address ranges, workstation and private-repository paths, and machine and account names. Preserve the underlying evidence classes. |
| R7 | Reuse an established, uncontested private binding without a live query. No sensitivity split, alias, peer step, or scan. Separate audience requirements still apply. |

**Route matrix.** The 39 synthetic cases cover public files and host text, new and existing pairs, cross-checkout plans, portable guidance, and private work offline. They include missing authority, mistaken identity, conflicting evidence, unreliable lookups, invalid policy, and inaccessible or divergent companions. A failed peer check holds dependent writes.

| Deliverable | Session | Producer steps | Outputs | Acceptance checks | External evidence |
|---|---|---|---|---|---|
| Portable rules in both trees | 1 | `portable-rules`, `visibility-rules`, `mirror-guidance` | `.github/instructions/content-classification.instructions.md` | `rule-text`, `mirror-check`, `guidance-checks` | `./02-analysis-guidance-fix.analysis.md` |
| Verified pair and public siblings | 1 | `verify-routes`, `public-siblings`, `close-pair` | `./02-analysis-guidance-fix.analysis.md` | `route-matrix`, `private-noop`, `document-check` | `.github/instructions/content-classification.instructions.md` |

## 🧱 Steps

One writer preserves the baseline for rollback and checks each target's last-write time before editing.

| Step | What it does | Mechanism | Needs | Session | Priority | Estimate | Done when | State |
|---|---|---|---|---:|---|---|---|---|
| `baseline` | Record HEAD, status, and last-write times in both checkouts; resolve both roots; write the alignment inventory. | `script` | none | 1 | high · low risk | 6 min · 40 AIU | Snapshots and inventory exist; unrelated changes listed. Outcome: 858 identical shared paths. | ✅ done |
| `bind-roots` | Retain P1, P2, and I2. Verify peer identity and evidence before I1. | `edit` | `baseline` | 1 | high · high risk | 10 min · 80 AIU | `authority-check` and `binding-check` passed. Only the confirmed declaration was committed locally. | ✅ done |
| `portable-rules` | Apply the original seven rules to eight files and reconcile five histories. | `edit` | `baseline` | 1 | high · medium risk | 25 min · 260 AIU | Initial `rule-text` and `size-check` passed. | ✅ done |
| `visibility-rules` | Reconcile all nine portable files, now including the investigation prompt, and six histories with the evidence decision. | `edit` | `portable-rules`, `bind-roots` | 1 | high · medium risk | 18 min · 150 AIU | `rule-text` and `size-check` passed. Investigation: 3594 ≤ 3869 tokens. | ✅ done |
| `mirror-guidance` | Archive and mirror 15 paths locally, including `.github/instructions/content-classification.instructions.md`. | `script` | `visibility-rules` | 1 | high · medium risk | 9 min · 90 AIU | `mirror-check` and `guidance-checks` passed in both roots. | ✅ done |
| `verify-routes` | Extend the earlier 11-case synthetic replay. | `script` | `mirror-guidance` | 1 | high · medium risk | 15 min · 130 AIU | `route-matrix` and `private-noop`: 39/39 passed. | ✅ done |
| `public-siblings` | Update `../../../06.00-reference/08-unified-metadata-contract.md`, `./02-analysis-guidance-fix.analysis.md`, and `./02-analysis-guidance-fix.plan.md` after the internal originals. | `edit` | `verify-routes` | 1 | high · medium risk | 12 min · 100 AIU | `pair-order` and `document-check` passed. Only the two authoring entries changed in the reference. | ✅ done |
| `close-pair` | Record results in the internal pair first, then in these siblings; lint all four. | `edit` | `public-siblings` | 1 | high · low risk | 7 min · 60 AIU | `document-check` passed. Closure and signal sweep recorded. | ✅ done |

**Critical path:** `baseline` → `bind-roots` and `portable-rules` → `visibility-rules` → `mirror-guidance` → `verify-routes` → `public-siblings` → `close-pair`.

## 🧪 Checks

The binding check uses actual repository evidence. Route cases simulate evidence, permissions, and placement decisions against the local metadata reader. They don't test live access or guarantee model compliance.

| Check | When | Pass | On failure | Result |
|---|---|---|---|---|
| `binding-check` | `baseline`, `bind-roots` | Exact identities, declarations, peer relationship, and reliable evidence agree. | Hold dependent private work. | ✅ done: confirmed |
| `authority-check` | `bind-roots`, `verify-routes` | The exception permits only necessary local work in the verified peer. | Hold unauthorized operations. | ✅ done |
| `rule-text` | `portable-rules`, `visibility-rules` | All seven rules agree across prompts, skill, and shared guidance. | Repair the rule. | ✅ done |
| `size-check` | `portable-rules`, `visibility-rules` | Model, signal capture, refresh, and investigation ≤2915, 2314, 2498, and 3869 tokens respectively. Snippet ≤500 words. | Trim before transfer. | ✅ done: 2247, 2291, 2484, 3594 tokens; 468 words |
| `mirror-check` | `mirror-guidance` | Every transferred file matches. | Recover from archive. | ✅ done: 858 identical shared paths, zero failures |
| `guidance-checks` | `mirror-guidance` | Both roots pass category, repository-agnostic, and alignment checks. | Repair and verify. | ✅ done: zero violations, six tests per root |
| `route-matrix` | `verify-routes` | Every synthetic route yields its expected outcome. | Narrow the rule and replay. | ✅ done: 39/39 |
| `private-noop` | `verify-routes` | Established private work adds no split, alias, peer step, or scan. | Make the rule conditional. | ✅ done |
| `pair-order` | `public-siblings`, `close-pair` | Both internal files carry `classification: internal` and `publish: false` and precede either public write. | Withhold the public writes. | ✅ done |
| `document-check` | `public-siblings`, `close-pair` | Lint passes on all four files, links resolve, and these siblings contain no workstation path, peer subpath, account name, or private identifier. | Repair and recheck. | ✅ done |

## ❓ Open decisions and 🔎 Discovery

The owner approved the root wording and all seven portable rules with the bootstrap on December 29, 2026. DEC-11 keeps repository-specific facts out of portable guidance.

**Correction, December 29, 2026.** The first execution closed prematurely under the original authenticated-only interpretation. That acceptance was reopened. No authenticated private host reading was obtained.

**Resolved by `DEC-12-visibility-before-placement`.** The owner clarified that the command sequence was an example. Current explicit owner confirmation matched both origins, the declared peer, and corroborating repository records. That establishes the authoring decision. Neither a failed lookup nor a provider's name establishes privacy.

- **Peer access.** The owner authorized writes in the peer for this request; its origin and branch were verified first.
- **Prior work.** The resumed execution checked existing output fingerprints before relying on them.

## 🚧 Risk and rollback

- **Concurrent writer:** snapshot before each write and stop on drift.
- **Unrelated changes:** items listed by `baseline` stayed untouched in both checkouts.
- **Rollback:** run the alignment tool's `rollback` with the archive for portable files, and restore root files from the baseline copies. Then reload guidance and rerun `binding-check`.

## 📦 Park lot

| Item | Reason deferred |
|---|---|
| Public-safety scan fed by the peer's alias registry, as a Stop hook | Needs settled rules and fixtures. |
| `.internal.md` family support in plan tooling and board discovery | Tooling change; its warnings didn't block this plan. |
| Deliverable binding for outputs in a declared peer | Needs a cross-repository write model. |
| A `public_counterpart` key in peer metadata | I2 states it in prose first. |
| Owner commit of the peer's untracked root guidance | Commits need explicit approval. |
| Sibling report `01-bootstrap-icons-not-rendered` pair | Separate issue, not part of this guidance change. |

## 📚 Documentation closure (✅ done)

| Evidence | Outcome |
|---|---|
| Change set and execution | [Implementation](./02-analysis-guidance-fix.analysis.md#-solution-implemented), `20261229T154004Z-visibility-before-placement`. |
| Acceptance | Both pairs passed lint and link checks. No private identifiers found in the controlled public outputs. |
| Impact and propagation | [Nine dimensions](./02-analysis-guidance-fix.analysis.md#-documentation-closure--done). Updated the [unified metadata contract](../../../06.00-reference/08-unified-metadata-contract.md) for authoring only. No generated pages or dependent plans. |
| Signal sweep | All eight questions reviewed after closure. No new out-of-scope work. |

## 🎯 Exit criteria (✅ done)

- `explain-pair` and `trace-change`: The pair's examples and baseline comparison survived review. (✅ done)
- `locate-stop` and `safe-route`: Unauthorized access and unverified peers held. (✅ done)
- `detect-visibility` and `cover-outputs`: Verified evidence routes, files, and host text. (✅ done)
- `private-noop`: Established private work stayed local and unchanged. (✅ done)
- `review-pair`: Verified both pairs, the reference, and closure. (✅ done)

## 📚 References

- **[Issue analysis](./02-analysis-guidance-fix.analysis.md)** 📘 [Work-item evidence]. Requests, findings, and the private-repository invariant.
- **[Classification instruction](../../../../../.github/instructions/content-classification.instructions.md)** 📘 [Repository source]. Rule 0 with R1, R2, R4, and R7.
- **[Repository instruction ownership](../../../../../.github/instructions/pe-copilot-instructions-file.instructions.md)** 📘 [Repository source]. Keeps root facts out of portable rules.
- **Internal companion** 📘 [Work-item evidence]. `src/docs/90.00-issues/202612/20261229.01-desktop-fixes/02-analysis-guidance-fix.plan.internal.md` in the internal peer, for authorized readers; it holds the execution evidence.

<!--
work_item_metadata:
  version: "1.1.0"
  last_updated: "2026-12-29"
  verified_commit: "53035989f3bad52c2e882d3e1a3ac8f0dc330828"
  derivation_context:
    - {ref: "Internal companion at the same relative path in the internal peer", role: "Holds the private execution evidence and the steps' asset files.", kind: snapshot}
    - {ref: "Owner clarification and execution request, December 29, 2026", role: "Provider-neutral evidence before placement and completion of the approved work.", kind: snapshot}
  execution_history:
    - execution_id: "20261229T134500Z-public-safe-guidance"
      session: 1
      conversation_id: null
      unavailable_reason: "Session identifiers remain in the internal execution record."
      executor_agent: "default"
      host: "VS Code"
      model_tiers: "Session default model, high effort, default context tier"
      intake: "Correction: local fingerprints don't establish host visibility or acceptance."
      started_at: "2026-12-29T14:45:00+01:00"
      ended_at: "2026-12-29T15:45:00+01:00"
      outcome: "blocked"
      cost: "unavailable — no host cost report"
      variance: "planned 110 min · 960 AIU; actual 60 min, AIU unavailable; largest miss public-siblings +8 min — word-target trimming"
      stop: "See Open decisions: authenticated confirmation must precede root acceptance and dependent checks."
      judgement: ["bind-roots: I2 resolves roles through metadata", "portable-rules: R6 preserves private behavior", "bind-roots: owner confirmation didn't meet the authenticated verification requirement"]
      evidence: ["#-checks", "#-open-decisions-and--discovery"]
    - execution_id: "20261229T154004Z-visibility-before-placement"
      session: 1
      conversation_id: null
      unavailable_reason: "Session identifiers remain in the internal execution record."
      executor_agent: "default"
      host: "VS Code"
      model_tiers: "Session default; runtime model, effort, and tier not exposed. No delegates."
      intake: "Rechecked the retained outputs and amended scope. No overlap or drift."
      started_at: "2026-12-29T15:40:04+00:00"
      ended_at: "2026-12-29T16:48:10+00:00"
      outcome: "completed"
      cost: "68 min wall, 67 min active, 0 delegates; AIU unavailable (insufficient usage checkpoints)."
      variance: "Planned 110 min / 960 AIU. Prior 60 min and resumed 68 min: 128 min total (+18); AIU unavailable. Largest resumed variance: visibility-rules +7 min for evidence and prompt alignment."
      judgement: []
      evidence: ["#-checks", "#-open-decisions-and--discovery"]
-->
