---
title: "Keep public-repository work public-safe without breaking private work"
description: "Trace why companion-first authoring stalled, how a destination's visibility is decided, and where public-safe rules missed outputs; record the layered fix that leaves private repositories unaffected."
analysis_status: "current"
remediation_status: "resolved"
documentation_status: "updated"
last_verified_at: "2026-12-29"
goal: "Establish visibility before choosing content and storage so public files and host text stay shareable, private details stay in an authorized private peer, and established private work is unaffected."
scope:
  covers:
    - "Meaning, destination, order, and authority for an internal companion, including the root rule that blocked it."
    - "How a destination's visibility is decided and when public-safe rules apply, per destination and per output channel."
    - "Gaps in root bindings, portable guidance, planning prompts, the visibility field explanation, and tooling, without new routine private checks."
  excludes:
    - "Changing host visibility, committing or pushing public changes, publishing, or deploying the desktop viewer."
boundaries:
  - "Don't disclose private facts in public outputs or infer permission from a configured path or a failed lookup."
  - "Preserve companion history, audience splits, fail-closed handling, and the public-safe default."
  - "Keep portable guidance repository-agnostic and identical in both trees; repository facts stay in root files."
success_criteria:
  - "explain-pair: A reader can distinguish the two copies, their paths, and their write order."
  - "locate-stop: Identify the first unsatisfied prerequisite separately from filesystem and runtime restrictions."
  - "trace-change: Show which rules predated the new bootstrap and which change made them collide."
  - "safe-route: Allow required paired writes only in the existing, verified, accessible peer; unrelated work stays local."
  - "review-pair: Deliver a linked analysis and plan with an explicit approval boundary."
  - "detect-visibility: Distinguish the receiving repository's identity, evidence, declaration, effective handling, and authorization before placement."
  - "cover-outputs: Every output kind a public repository or its host receives has a named rule or a named gap."
  - "private-noop: No routine lookup or split for established private work. Keep audience splits and portable-guidance hygiene."
decisions:
  - id: "DEC-2-allow-declared-peer"
    decision: "Keep the split and extend repository scope to the existing internal peer when the task requires it."
    reason: "The checkout restriction conflicts with the intended two-repository workflow."
    impact: [goal, scope.covers, boundaries, success_criteria]
    by: user
    state: active
    date: "2026-12-29"
    evidence: "#-request"
  - id: "DEC-4-internal-pair-first"
    decision: "Write the internal analysis and plan in the peer first; write these public siblings only after owner review and execution."
    reason: "The owner wanted to review and execute from the internal pair, and the companion order requires internal first."
    impact: []
    by: user
    state: active
    date: "2026-12-29"
    evidence: "#-request"
  - id: "DEC-5-public-safe-everywhere"
    decision: "Treat the checkout stop as one instance of a broader requirement: in a public repository, every analysis, plan, and artifact holds only shareable information, and private detail goes to the internal companion repository."
    reason: "The owner asked for the requirement to be handled at that level without affecting work in a private repository."
    impact: [goal, scope.covers, boundaries, success_criteria]
    by: user
    state: active
    date: "2026-12-29"
    evidence: "#-request"
  - id: "DEC-6-layered-remedy"
    decision: "Propose root bindings, portable rules, and prompt coverage; defer deterministic tooling to the park lot."
    reason: "Each layer closes a distinct observed gap, and every new rule is conditional on the destination's visibility."
    impact: [scope.covers, success_criteria]
    by: agent
    state: "replaced by DEC-9-portable-rule-set"
    date: "2026-12-29"
    evidence: "#implemented-remedy"
  - id: "DEC-7-root-scope-wording"
    decision: "Adopt P1 and P2 as written, and I2 worded to reach its counterpart through metadata declarations instead of a repository name."
    reason: "The owner approved the root wording and asked that no repository name be hardcoded where a declaration can stand in."
    impact: [scope.covers]
    by: user
    state: active
    date: "2026-12-29"
    evidence: "#-request"
  - id: "DEC-8-confirm-internal-private"
    decision: "Record authenticated PRIVATE visibility for the declared peer before activation and a local metadata-only commit."
    reason: "The owner approved verification. Expected visibility, local configuration, and anonymous lookup failures aren't authenticated evidence."
    impact: [boundaries, success_criteria]
    by: user
    state: "replaced by DEC-12-visibility-before-placement"
    date: "2026-12-29"
    evidence: "#-request"
  - id: "DEC-9-portable-rule-set"
    decision: "Adopt portable rules R1 to R7 with the bootstrap carrier, on top of the root bindings; deterministic tooling stays in the park lot."
    reason: "The owner approved all seven as recommended, confirming the layered remedy."
    impact: [scope.covers, boundaries]
    by: user
    state: active
    date: "2026-12-29"
    evidence: "#-request"
  - id: "DEC-11-repo-agnostic-guidance"
    decision: "Portable files name no repository and hold no repository-specific value; root files state only their own repository's facts and reach the other repository through metadata declarations."
    reason: "The owner asked that guidance stay repository-agnostic, with no repository names or specific values hardcoded."
    impact: [boundaries]
    by: user
    state: active
    date: "2026-12-29"
    evidence: "#-request"
  - id: "DEC-12-visibility-before-placement"
    decision: "Establish each destination's visibility from reliable evidence before selecting content or storage. Retain the single local declaration commit."
    reason: "The owner clarified that the command sequence was an example, not the only source of evidence."
    impact: [goal, scope.covers, boundaries, success_criteria]
    by: user
    state: active
    date: "2026-12-29"
    evidence: "#-request"
severity: "medium"
component: "Work-item authoring and content classification"
framework: "Repository guidance for GitHub Copilot"
domain: "prompt-engineering"
categories: [issue, analysis]
request: "#-request"
work_item_id: "20261229.01-desktop-fixes"
author: "SmartDocs contributors"
date: "2026-12-29"
publish: false
---
# Keep public-repository work public-safe without breaking private work

**Establish visibility before choosing what to write or where to put it.** A plan destined for a public repository must be shareable from its first draft, even if you start in a private working copy. Check the destination of its attachments and any host text separately.

The [plan](./02-analysis-guidance-fix.plan.md) records the approved rules and the results of 39 synthetic cases.

## 📚 Table of contents

- [🧭 Decision brief](#-decision-brief) · [💬 Request](#-request) · [📝 Description](#-description)
- [🔍 Context information](#-context-information) · [🔬 Analysis](#-analysis) · [🔄 Reproduction steps](#-reproduction-steps)
- [✅ Solution implemented](#-solution-implemented) · [📚 Additional information](#-additional-information) · [✔️ Resolution status](#️-resolution-status)
- [📚 Documentation closure](#-documentation-closure--done) · [🎓 Lessons learned](#-lessons-learned) · [📚 References](#-references)

## 🧭 Decision brief

**Problem:** Authors couldn't reach the required companion, and public drafts, assets, and host text could bypass classification.

**Cause:** The checkout restriction came after the companion requirement. Only Markdown loaded classification rules, which didn't identify the governing root.

**Target picture:** Verify each destination. Save required companions first. Leave established private workflows unchanged.

| Option | Consequence |
|---|---|
| Root-only amendment | Unblocks companions but leaves the output gaps. Kept as layer 1. |
| Root bindings, portable rules, and prompt coverage | Approved. Separates evidence of visibility from permission. |
| Apply public rules to all private work | Rejected. Only portable guidance must stay public-safe in every tree. |

**Outcome:** The [approved rules](./02-analysis-guidance-fix.plan.md#-open-decisions-and--discovery) require reliable evidence, not a particular tool.

## 💬 Request

December 29, 2026, first message:

> what does it mean
> require an internal companion first
> and
> `AGENTS.md` says to use this checkout only?
>
> what is an internal companion? why it is out of the current checkout?
>
> please investigate the case
> - understand what is blocking the goal
> - how such a limitation was introduced
> - how we could fix the guidance to avoid it
>
> write
> `src\docs\90.00-issues\202612\20261229.01-desktop-fixes\02-analysis-guidance-fix.analysis.md`
> `src\docs\90.00-issues\202612\20261229.01-desktop-fixes\02-analysis-guidance-fix.plan.md`

Clarification:

> - An **internal companion** is a full version of a document for authorized readers
> => ok correct we are in a public repo so we must pay attention to split public info with internal info
>
> so the point is `AGENTS.md` should not limit work to this working copy and it should also include changes to the internal repo (if needed, when existing)
>
> can you see the point?
> proceed with
> `src\docs\90.00-issues\202612\20261229.01-desktop-fixes\02-analysis-guidance-fix.analysis.md`
> `src\docs\90.00-issues\202612\20261229.01-desktop-fixes\02-analysis-guidance-fix.plan.md`
>
> that we can analyze and execute

Placement (the local checkout path that followed is omitted here):

> ok please write the requested analysis and plan files into the corresponding internal folder so that we can review and execute

Broader scope, with the internal pair attached:

> look at the current analysis and plan
> can you see what issue they are trying to solve?
>
> please investigate the guidance, context information and prompt engineering artifacts for the current repository
>
> investigate and understand the problem that need to be resolved at a broader level
> i.e. when working on a public repo
> all analysis, planning and artifacts creations need to involve only public shareable information
>
> any private information that may not be shared can be maintained into the internal companion repository
>
> please investigate the current guidance for handling this requirement
> including understanding when we are in a public repository and when such criteria need to be observed
>
> can you think how we could improve such requirement handling
> without affecting or breaking guidance, context information and prompt engineering artifacts used when working on a private, protected repository?
>
> please improve [the internal analysis and plan] accordingly that we can review and execute to achieve our goal

Owner decisions, answering the plan's readiness blockers. Each approval below answered one recommendation:

> Approve the root wording … => ok
>
> Confirm the peer is private … => smartdocs is public
> smartdocs.internal is private
> please note that guidance should be repository agnostic (no repo names or repo specific information should be hardcoded)
>
> Approve the portable rules … => ok

The owner also approved the root wording, authenticated verification before the metadata commit, and all seven rules.

December 29, 2026, clarification of the verification method (shareable excerpts):

> => this is an example sequence that can be used to identify if a repo is public or private.
> other context information from workiq or other providers can help understand if a repository is public or private

> so we should make sure that guidance estabilishes the repository visibility before taking decisions about what data can be hosted and where

December 29, 2026, execution request (shareable excerpt):

> in case yes please proceed, make the plan actionable and proceed with it
> until all items are done
> and the goal is achieved

## 📝 Description

A **checkout** is a local working copy of a Git repository; a sibling folder isn't part of it. An **internal companion** is a complete version for authorized readers: where a public report names a service by role, the companion keeps the permitted identifiers that make it reproducible.

Both copies share the folder path from their repository roots; only the root and the filename ending change. The peer's root comes from `internal_peer` in the [root metadata](../../../../../metadata.yml).

| Destination | Example under the same issue directory |
|---|---|
| Public checkout | `01-bootstrap-icons-not-rendered.analysis.md` |
| Internal peer | `01-bootstrap-icons-not-rendered.analysis.internal.md` |

The private copy comes first, so a failed private write can't leave the public report as the only record. `publish: false` doesn't make a Git file private, and the `*.internal.md` ignore rule is a backstop, not storage.

- The **destination repository** is the one whose checkout will hold a file, or whose host will show a commit message, branch, pull request, issue, or comment.
- **Effective visibility** is the handling decision, not a measurement of host access. Only a confirmed, uncontested `private` declaration permits private handling.
- **Public-safe** content passes the four-class fact test: credential, personal data, exploit-enabling detail, internal surface. Values under `repository.deliberately_public` are exempt.

## 🔍 Context information

The December 29, 2026, baseline was `53035989f3bad52c2e882d3e1a3ac8f0dc330828`. The implementation below describes the subsequent local changes.

### History

| Date and revision | What the revision establishes |
|---|---|
| [August 18, 2026](https://github.com/diginsight/smartdocs/commit/16b0ae4dc2bd921f7e5d52a608e6c16cbfd871ba) | The declaration already named a public repository and a path-parallel peer, the classification instruction required the companion first, and the original analysis prompt required one per public page. |
| [November 7, 2026](https://github.com/diginsight/smartdocs/commit/0be62f28e38e48501fbe9ca4a98dec167e2ee712) | The declaration moved into the `repository` mapping of `metadata.yml`, without changing the ordering rule. |
| [December 28, 2026](https://github.com/diginsight/smartdocs/commit/ca2388cea0b0bb605dafa169b03eac47aa912898) | The new bootstrap loads `AGENTS.md`, which added “Use this checkout only.” The reorganized investigation prompt kept the companion requirement. |

The history shows which rules met, not why.

### Workspace and peer state

The extra workspace folder initially exposed only a source project, not the peer's documentation. The peer resolved from `default_relative_path` and matched `internal_peer.id`. The target folder was absent, so the internal pair was new.

### Visibility bindings

The resolver `_repository_binding(root)` in [plan_run.py](../../../../../scripts/pe/plan_run.py) reads local policy only. Its result doesn't verify live visibility.

| Check | Result |
|---|---|
| This repository's declaration | `visibility: public`, an `internal_peer` with `on_missing: fail-closed`, and the peer's name under `deliberately_public`. |
| Resolver, this root | `('public', 'public', 'diginsight/smartdocs.internal')` |
| Resolver, peer root, before and after its declaration | `('unknown', 'public-safe', None)`, then `('private', 'private', None)` |
| Anonymous host lookup | This repository: HTTP 200, public. The peer: HTTP 404, which can't distinguish private from absent. |
| Authoring decision | The owner's current confirmation, corroborated by matching repository records, supports private handling for that peer. No authenticated private host reading was obtained. |

### Guidance surface at the baseline

The peer's shared guidance matched this copy: 858 identical shared paths.

| Artifact | Gap at baseline |
|---|---|
| Bootstrap | No visibility rule for non-Markdown files or host text. |
| [Classification instruction](https://github.com/diginsight/smartdocs/blob/53035989f3bad52c2e882d3e1a3ac8f0dc330828/.github/instructions/content-classification.instructions.md#L19) | Rule 0 didn't say which root governs a cross-checkout write; it loads only for Markdown. |
| Procedure snippet | Named by one of 72 prompts. |
| Classification model `10.10`, evidence access policy `10.70` | Taxonomies disagreed; neither named workstation paths, account names, or private-repository paths. |
| Investigation, planning, and refresh prompts | Investigation could bypass checks on a raw private flag. Planning and refresh didn't run the procedure. |
| [Signal capture](https://github.com/diginsight/smartdocs/blob/53035989f3bad52c2e882d3e1a3ac8f0dc330828/.github/skills/signal-capture/SKILL.md#L54) | A host result or user statement could stand in for the declaration. |
| Hooks, checks, `.gitignore` guard | Nothing checks public outputs; the guard comment contradicted path parity. |

Plan tooling doesn't recognize `.internal.md` families or peer outputs; `pe_align.py` already mirrors portable edits with an archive, a receipt, and a verify step.

## 🔬 Analysis

### Request coverage

| Item | Owner | Criterion |
|---|---|---|
| Meaning, order, and location of a companion | Description | `explain-pair` |
| Cause of the stop, and its provenance | Decision path, History | `locate-stop`, `trace-change` |
| Prevention, reaching only the declared peer | Implemented remedy | `safe-route` |
| Requested pair and its placement | This pair | `review-pair` |
| Inventory, evidence, timing, and non-regression | Destination rules and private-repository invariant | `cover-outputs`, `detect-visibility`, `private-noop` |
| Execute through verification | Linked plan and closure | `review-pair` |

### Decision path

1. The [bootstrap](https://github.com/diginsight/smartdocs/blob/53035989f3bad52c2e882d3e1a3ac8f0dc330828/.github/copilot-instructions.md#L3) loads the [repository rules](https://github.com/diginsight/smartdocs/blob/53035989f3bad52c2e882d3e1a3ac8f0dc330828/AGENTS.md#L3), which restricted work to this checkout.
2. The [root declaration](https://github.com/diginsight/smartdocs/blob/53035989f3bad52c2e882d3e1a3ac8f0dc330828/metadata.yml#L7) says `public`, names the internal peer, and specifies `fail-closed`. A destination isn't a grant.
3. The [procedure](https://github.com/diginsight/smartdocs/blob/53035989f3bad52c2e882d3e1a3ac8f0dc330828/.github/prompt-snippets/content-classification-and-split.md#L17) verifies the peer in step 2. **The first unmet prerequisite was authority to inspect the peer's documentation location**, not write access. The owner's placement instruction supplied it for that request only.
4. The [investigation prompt](https://github.com/diginsight/smartdocs/blob/53035989f3bad52c2e882d3e1a3ac8f0dc330828/.github/prompts/04.00-planning/00.10-investigate-work-item.prompt.md#L113) requires a companion for every public issue page, and plans matched the same rules without a prompt that ran the procedure.

### When a repository counts as public

The [classification instruction](../../../../../.github/instructions/content-classification.instructions.md) separates three questions:

1. **Which root receives the output?** Identify the exact repository, not the working directory. Stop if the identity is ambiguous or doesn't match. Read `repository.visibility` only from that root's valid `metadata.yml`.
2. **What supports private handling?** Reuse an established, uncontested private declaration. For a new, changed, stale, or disputed claim, require independent, current confirmation for that identity from the owner, host, or an authoritative record. A provider can retrieve evidence. A failed lookup, an empty search, or a name proves nothing.
3. **What may go there?** Credible public exposure takes precedence. Public, missing, invalid, unknown, conflicting, or unverified policy requires public-safe content, even with an external privacy claim. Report discrepancies. This fallback doesn't prove public visibility or grant access.

Before accessing a peer, check authority. Verify its identity and private handling separately before reading or storing companion content. If that fails, hold the private output and any public sibling that depends on it.

### When the rules apply

Apply the rules before selecting facts, drafting, or choosing storage. Repeat for each copy or changed destination.

| Output | Gap at baseline | Remedy |
|---|---|---|
| Issue analysis pages from `00.10` | Raw private flag could bypass contradictory evidence | R4, R5 |
| Plans and work-item updates from `00.20` and `00.30` | No companion fetch | R5 |
| Other Markdown, such as articles and READMEs | The procedure wasn't named | R5 |
| Portable guidance under `.github/`, `.copilot/`, and shared scripts | Not public content in every tree | R3 |
| `asset/` evidence, scripts, CSV, logs, YAML, JSON, images | No public-safe rule loaded | R2 |
| Commit messages, branch and tag names, pull requests, issues, comments, release notes | Content not classified | R2 |
| Workstation paths, machine and account names | Not named | R6 |

For example, describe a service by role in a public issue. Keep the permitted identifiers in the authorized companion, and store private assets in the peer's `_internal/` folder. Don't paste the identifiers into a draft, branch name, or commit message.

### Implemented remedy

Root files hold local facts. Portable rules use roles.

| Layer | ID | Change | Gap closed |
|---|---|---|---|
| 1 Root | P1 | [AGENTS.md](../../../../../AGENTS.md) line 3 allows necessary local work in the verified, declared peer. | Original stop |
| 1 Root | P2 | The `.gitignore` guard comment states path parity. | Stale comment |
| 1 Root | I1 | Record the confirmed private policy for the exact peer. Only the declaration was committed locally. | Unconfirmed declaration |
| 1 Root | I2 | The peer's `AGENTS.md` finds its counterpart through `repository.internal_peer`, naming no repository. | Direction from a peer session |
| 2 Portable | R1 | Establish each destination's identity and visibility before selecting facts or storage. | Which root decides |
| 2 Portable | R2 | Unless private, public rules cover every file and host text; the bootstrap carries this beyond Markdown. | Markdown-only scope |
| 2 Portable | R3 | Use roles and synthetic examples for portable guidance everywhere. No sensitivity companion. | Shared guidance in the peer |
| 2 Portable | R4 | Reconcile declaration and evidence. Verify the peer independently. | Evidence order |
| 2 Portable | R5 | Investigation, planning, and refresh apply the procedure before drafting and fetch any required companion. | Prompt coverage |
| 2 Portable | R6 | For non-private outputs, include resource names, address ranges, workstation and private-repository paths, and machine and account names. | Taxonomy gap |
| 2 Portable | R7 | Effective private handling ends the sensitivity procedure. Audience rules remain independent. | Non-regression |

**Layer 3, deferred to the park lot:** a public-safety scan fed by the peer's alias registry, plus plan tooling that recognizes `.internal.md` families and binds peer outputs.

**Existing repository doesn't mean existing file.** Read and extend an existing companion first. Create one only after confirming absence. Stop the affected pair on a failed read or divergent history. Don't substitute another location.

### Private-repository invariant

| Change | Effect on an established private destination |
|---|---|
| R1, R2, R5, R7 | Resolution ends the sensitivity procedure before any split, alias, peer step, or scan. |
| R3 | Portable files remain shareable. |
| R4 | Reuse uncontested evidence without a routine lookup or new record. Reassess if it changes or becomes doubtful. |
| R6 | One sentence scoped to non-private destinations; the `10.70` table and its consumers are unchanged. |
| P1, P2, I1, I2 | Public files, or peer root files that make this invariant true. |

## 🔄 Reproduction steps

1. At the baseline revision, follow the investigation prompt's step 0 for a new report with only this checkout in scope. The peer check in step 2 stops it.
2. Repeat with a workspace exposing only a private source subfolder of the peer. It still lacks the documentation destination; after P1, a fully authorized two-root workspace completes the pair.
3. Run `_repository_binding` against synthetic roots declaring `public`, `private`, and nothing. Draft a commit message with a workstation path for a public destination: before R2 no loaded rule covered it.

## ✅ Solution implemented

| Layer | Changed in this repository | Change |
|---|---|---|
| Root | [AGENTS.md](../../../../../AGENTS.md), [.gitignore](../../../../../.gitignore) | P1 and P2 |
| Portable | [content-classification.instructions.md](../../../../../.github/instructions/content-classification.instructions.md), [content-classification-and-split.md](../../../../../.github/prompt-snippets/content-classification-and-split.md), [10.10-classification-and-split-model.md](../../../../../.copilot/context/05.00-security/10.10-classification-and-split-model.md), [10.70-evidence-access-policy.md](../../../../../.copilot/context/10.20-app-documentation/10.70-evidence-access-policy.md) | R1 to R4, R6, R7 |
| Portable | [signal-capture SKILL.md](../../../../../.github/skills/signal-capture/SKILL.md) | R4 replaces the evidence order |
| Portable | [Investigation](../../../../../.github/prompts/04.00-planning/00.10-investigate-work-item.prompt.md), [planning](../../../../../.github/prompts/04.00-planning/00.20-create-work-item-plan.prompt.md), and [refresh](../../../../../.github/prompts/04.00-planning/00.30-update-work-item.prompt.md) | Start with destination resolution. Public request excerpts must be shareable. |
| Portable | [copilot-instructions.md](../../../../../.github/copilot-instructions.md) | R2 bootstrap carrier |
| Metadata | Six `.metadata/` audit companions | Version histories preserved |
| Reference | [Unified metadata contract](../../../06.00-reference/08-unified-metadata-contract.md) | Authoring policy, not runtime permissions |

All nine portable files and six histories match across the two checkouts.

## 📚 Additional information

The owner rejected a blanket exemption for public-only pages. Existing companion requirements still apply.

The sibling report `01-bootstrap-icons-not-rendered` stays deferred.

## ✔️ Resolution status

**Correction, December 29, 2026.** The first closure confused owner confirmation with authenticated host verification. The owner later clarified that the tool was an example. Confirmation for the exact peer supports the authoring decision independently.

- `explain-pair`, `locate-stop`, `trace-change`: verified the path example and revision history. (✅ done)
- `detect-visibility`, `cover-outputs`: checked the resolver, evidence rules, and output coverage. (✅ done)
- `safe-route`, `private-noop`: the expanded replay passed 39/39, replacing the earlier 11-case check. It exercised the local resolver with simulated evidence and decisions, not live visibility or model compliance. (✅ done)
- `review-pair`: verified both pairs and the reference. (✅ done)

## 📚 Documentation closure (✅ done)

| Evidence | Outcome |
|---|---|
| Implementation change set | [Implementation](#-solution-implemented) and peer root files only. |
| Execution reference | [Plan](./02-analysis-guidance-fix.plan.md), `20261229T154004Z-visibility-before-placement`. |
| Resulting behavior | Visibility before placement. |
| Work-item analysis | Updated both pairs, private first. |
| Impact assessment | Authoring behavior, use cases, disclosure safeguards, reference guidance, and synthetic validation changed. No change to logical or physical architecture, runtime access, deployment, or other documentation. |
| Propagation | Both roots aligned. No generated pages or dependent plans. The conversion appendix only maps fields. |
| Product documentation | Clarified the authoring paragraph and `visibility` row in the unified metadata contract. |
| Verification | Alignment: 858 identical, zero failures. Both roots passed guidance, size, lint, and link checks. The public outputs passed the disclosure check. |

## 🎓 Lessons learned

Knowing where a companion belongs doesn't authorize access. Knowing a repository is private doesn't make a copy sent elsewhere private. Check the receiving repository each time.

## 📚 References

- **[Plan](./02-analysis-guidance-fix.plan.md)** 📘 [Work-item evidence]. Steps, checks, and execution record for this fix.
- **[Classification instruction](../../../../../.github/instructions/content-classification.instructions.md)** 📘 [Repository source]. Rule 0 with R1, R2, R4, and R7.
- **[Classification model](../../../../../.copilot/context/05.00-security/10.10-classification-and-split-model.md)** 📘 [Repository source]. The two-repository design and the visibility table.
- **[Signal capture](../../../../../.github/skills/signal-capture/SKILL.md)** 📘 [Repository source]. The visibility evidence order that R4 replaced.
- **[Repository instruction ownership](../../../../../.github/instructions/pe-copilot-instructions-file.instructions.md)** 📘 [Repository source]. Keeps root facts out of portable rules, which is why layers 1 and 2 are separate.
- **Internal companion** 📘 [Work-item evidence]. `src/docs/90.00-issues/202612/20261229.01-desktop-fixes/02-analysis-guidance-fix.analysis.internal.md` in the internal peer, for authorized readers.

<!--
work_item_metadata:
  version: "1.1.0"
  last_updated: "2026-12-29"
  verified_commit: "53035989f3bad52c2e882d3e1a3ac8f0dc330828"
  derivation_context:
    - {ref: "Internal companion at the same relative path in the internal peer", role: "Holds the private evidence: workstation layout, peer revisions, and the sibling report's inputs.", kind: snapshot}
    - {ref: "Guidance, prompt, and tooling investigation, December 29, 2026", role: "Visibility bindings, output coverage, and tooling limits.", kind: snapshot}
    - {ref: "Owner clarification and execution request, December 29, 2026", role: "Evidence before placement, not a mandatory provider. Complete the approved work.", kind: snapshot}
  execution_history: []
-->
