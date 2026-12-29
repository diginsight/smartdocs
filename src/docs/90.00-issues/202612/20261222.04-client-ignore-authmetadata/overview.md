---
title: "Why SmartDocs can hide a local space even in All files"
description: "Distinguish unsupported metadata, role filtering, and article refresh when diagnosing missing spaces or stale pages in SmartDocs Desktop."
analysis_status: current
remediation_status: resolved
documentation_status: blocked
last_verified_at: "2026-12-29"
goal: "Explain the current client issues so authors can tell why a space is unavailable or a page changes while they're reading."
scope:
  covers:
    - "Compatibility of newer optional fields with the version 1 metadata reader"
    - "Desktop sign-in, local authoring, filtered previews, and hosted access boundaries"
    - "The linked navigation findings, remaining work, and limits of the recorded tests"
  excludes:
    - "New implementation, plan execution, and deployment"
boundaries:
  - "Never treat an invalid or missing mandatory policy as permission to show content."
  - "Keep hosted sign-in and configured role providers separate from the local authoring choice."
  - "Distinguish earlier browser observations from the current source review."
success_criteria:
  - "metadata-outcome: Explain why Tolerant guides appeared while the reserved and strict-access fixtures remained unavailable."
  - "reader-outcome: Predict the Staff result for both launch options before and after sign-in, including provider failure."
  - "refresh-outcome: Distinguish a saved revisit, first visit, Markdown save, and visibility refresh using the linked measurements."
  - "issue-record: Trace the requests, evidence, limits, and remaining owners in the requested overview."
rationales:
  - "Anyone with local read access can open the same Markdown outside SmartDocs."
decisions:
  - id: "DEC-local-filter"
    decision: "Offer sign-in in both desktop views and default to showing all valid local files."
    reason: "Authors need an unrestricted view and a separate way to preview reader permissions."
    impact: [scope.covers, boundaries, success_criteria]
    by: user
    state: active
    date: "2026-12-26"
    evidence: "#request"
  - id: "DEC-evidence-ownership"
    decision: "Keep the metadata incident here and reference the existing access and navigation work rather than duplicating those plans."
    reason: "The original request and local validation describe optional fields, while the attached documents measure article refresh."
    impact: [scope.covers]
    by: agent
    state: active
    date: "2026-12-28"
    evidence: "#context-information"
severity: medium
component: "SmartDocs web host, desktop viewer, and interactive reader"
framework: ".NET 10"
domain: application-development
categories: [issue, analysis, desktop]
request: "#request"
work_item_id: "20261222.04-client-ignore-authmetadata"
author: "GitHub Copilot"
date: "2026-12-29"
publish: false
---

# Why SmartDocs can hide a local space even in All files

**All files skips the role check, not the metadata check.** If a space appears only with role-based access control (RBAC) off, check the reader's grants. If the viewer rejects the folder before it opens, check `metadata.yml` first. If a save resets your reading position, check whether you changed the article or the rules that determine who can see it.

## 📚 Table of contents

- [🧭 Decision brief](#decision-brief) · [💬 Request](#request) · [📝 Description](#description)
- [🔍 Context information](#context-information) · [🔬 Analysis](#analysis) · [🔄 Reproduction steps](#reproduction-steps)
- [✅ Solution implemented](#solution-implemented) · [📚 Additional information](#additional-information) · [✔️ Resolution status](#resolution-status)
- [📚 Documentation closure](#documentation-closure-todo) · [🎓 Lessons learned](#lessons-learned) · [📚 References](#references)

## 🧭 Decision brief

**Problem:** An older SmartDocs host hid an entire space when a newer writer added an optional field. Readers saw the same error as for an invalid access policy.

**Cause:** The original parser rejected every unknown top-level or `space` field. Once it rejected the root document, the host couldn't establish the space's access requirements.

**Target picture:** An author sees **Tolerant guides** and its **Guides from metadata** folder even with a new presentation hint. An unsupported access restriction still stops the reader from opening the space.

The choice is how much of a newer document an older reader can safely use.

| Option | What changes | Cost to adopt | Expected effect |
|---|---|---|---|
| Reject every addition | Restore the original parser | Coordinate every writer and reader upgrade | A new display hint can hide valid content again. |
| Ignore the whole document locally | Skip parsing in the authoring view | Maintain two interpretations of the same folder | Authors lose known labels and can't see policy errors before publishing. |
| Keep selective compatibility | Ignore optional additions and check policy separately | Check the spelling of optional fields when authoring | Older readers keep working without silently dropping a required rule. |

**Recommendation:** Keep selective compatibility. Use the desktop switch to compare readers, not to recover a malformed space.

**Decisions needed:** No runtime decision remains. The documentation owner needs to enable verification of the [two generated references](#documentation-closure-todo).

## 💬 Request

December 28, 2026. Linked inputs: [navigation analysis](../20261222.03-client-authmetadata/03-pages-navigation-refresh-improvement.analysis.md) and [navigation plan](../20261222.03-client-authmetadata/03-pages-navigation-refresh-improvement.plan.md).

```text
run
.github\prompts\04.00-planning\00.10-investigate-work-item.prompt.md

create an analysis for the current issues here
src\docs\90.00-issues\202612\20261222.04-client-ignore-authmetadata\overview.md
```

December 29, 2026. Follow-up:

> authorized please proceed and achieve the goal

December 22, 2026. Earlier compatibility request, excerpts:

> metadata attributes can evolve in the future
> and existing versions of smartdocs should not break when additional attributes are added to metadata.yml that are not currently handled

> (without breaking the current implementation)

December 26, 2026. The desktop clarification superseded the earlier anonymous mode:

> sign-in should always be allowed.
> if rbacEnabled $true => visibility should be trimmed according to RBAC
> if rbacEnabled $false => local files should be rendered regardless of the logged on user
>
> you can make it --rbacenabled $false (default should be false), for client app to ensure rbac visibility

## 📝 Description

The [December 22 comparison](./_validation/20261222.01-validation-sequence.md#sequence-and-results) used the same files on two hosts. At `952bc8e`, the **Getting started** route returned Hypertext Transfer Protocol (HTTP) status `503`. The log named `future-section`. The patched host returned `200` and kept the folder label. The desktop viewer showed the title from the same root file.

Two controls still returned `503`. Their logs named `space.source` and `access.future-gate`. Signing in wouldn't repair either file. The distinction matters when an author opens content written for a newer release.

## 🔍 Context information

The current source review and earlier browser runs answer different questions:

| Evidence | What it establishes | What it doesn't establish |
|---|---|---|
| [December 22 metadata comparison](./_validation/20261222.01-validation-sequence.md#environment) | Six visible Edge cases, including the baseline failure and patched desktop text. The record reports 447 metadata assertions. | Desktop styling, remote storage, shared caches, or a real publish. |
| [December 27 provider run](../20261222.03-client-authmetadata/_validation/20261227.01-validation-sequence.md#L38) and [compact header rerun](../20261222.03-client-authmetadata/_validation/20261227.02-validation-sequence.md#L43) | A synthetic reader exercised both views. The second run supersedes the earlier warning and badge screenshots. | Live directory consent, production plugin results, or installed Explorer behavior. |
| [December 28 reader run](../20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md#environment) | Browser requests, real filesystem edits, history, and layout in isolated .NET 10 builds. | A guarantee for metadata changes, offline reading, or every browser. |
| December 29 source verification at `5303598` | The reviewed parser, launch paths, authorization, and refresh handlers still match the analysis. | A fresh application test or browser run. |

## 🔬 Analysis

### Request coverage

The [results](#resolution-status) use these criteria. The two existing plans retain their implementation work.

| Item | Quote | Interpretation | Owner | Criterion |
|---|---|---|---|---|
| Investigation | `00.10-investigate-work-item.prompt.md` | Use the issue template, distinguish evidence, and report closure. | This overview | `issue-record` |
| Destination | `20261222.04-client-ignore-authmetadata\overview.md` | Use the existing empty entry page. | This overview | `issue-record` |
| Current issues | “create an analysis for the current issues here” | Relate the local incident to both linked navigation documents. | This overview | `refresh-outcome` |
| Authorization | “authorized please proceed and achieve the goal” | Finish the paired analysis without publishing. | This overview | `issue-record` |
| Optional fields | “existing versions of smartdocs should not break” | Retain known fields when an extension is unknown. | This overview | `metadata-outcome` |
| Existing behavior | “without breaking the current implementation” | Keep policy, placement, and storage checks. | This overview | `metadata-outcome` |
| Sign-in | “sign-in should always be allowed.” | Offer sign-in in both views. | [Access plan](../20261222.03-client-authmetadata/02-authrbac-handling.plan.md#L65) | `reader-outcome` |
| Filtered view | “visibility should be trimmed according to RBAC” | Compare guest and signed-in visibility. | [Access plan](../20261222.03-client-authmetadata/02-authrbac-handling.plan.md#L24) | `reader-outcome` |
| Authoring view | “local files should be rendered regardless of the logged on user” | Identity doesn't change which valid spaces appear. | [Access plan](../20261222.03-client-authmetadata/02-authrbac-handling.plan.md#L64) | `reader-outcome` |
| Default | “default should be false” | Omitting the switch selects authoring. | [Access plan](../20261222.03-client-authmetadata/02-authrbac-handling.plan.md#L20) | `reader-outcome` |
| Role providers | “custom plugins for roles handling is currently used and need to be preserved” | Keep the installed provider authoritative in filtered mode. | [Access analysis](../20261222.03-client-authmetadata/02-authrbac-handling.analysis.md#preserving-role-provider-plugins) | `reader-outcome` |
| Live edits | “the updaed file should be rendered in 'near real time'” | Compare save-to-text times with the two-second local target. | [Reader plan](../20261222.03-client-authmetadata/03-pages-navigation-refresh-improvement.plan.md#L137) | `refresh-outcome` |
| Passage | “the scroll and caret position should be preserved” | Check surviving text and its place in the pane. | [Reader plan](../20261222.03-client-authmetadata/03-pages-navigation-refresh-improvement.plan.md#L131) | `refresh-outcome` |

### Which fields can an older reader ignore?

The [parser](../../../../Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs#L105) requires `schema: smartdocs-metadata/v1` in every metadata file. It skips unknown, nonreserved fields before building navigation. The [space checks](../../../../Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs#L429) reject storage settings and noncanonical spellings of protected names.

Each example adds one fragment to an otherwise valid version 1 root file:

| Fragment | Result and reason |
|---|---|
| `future-section: {enabled: true}` | Ignored, including the nested value. |
| `space: {title: Tolerant guides, future-presentation: compact}` | The title remains available. The new hint has no effect. |
| `access: {requires: [authenticated]}` | Valid. A filtered reader needs to sign in. |
| `access: {requires: [authenticated], future-gate: true}` | Invalid. The [access parser](../../../../Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs#L342) can't enforce the new rule. |
| `repository: {unexpected: true}` | Invalid. The [repository mapping](../../../../Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs#L217) accepts only known fields. |
| `requires: [authenticated]` | Invalid. A reserved policy name isn't a top-level extension. |
| `space: {source: Blob}` or `space: {role_scope: team}` | Invalid. Storage belongs to the deployment, and `role-scope` requires its documented spelling. |
| `future: {access: {requires: [authenticated]}}` | Ignored. A nested rule in an unknown section can't satisfy a mandatory root `access` section. |

**A different title doesn't prove a parsing error.** The hosted fixture had an explicit title. [Hosted startup](../../../../Diginsight.SmartDocs.Web/Sites/SpaceMetadataComposer.cs#L184) fills omitted presentation fields from the root. A [plain folder or version 1 collection](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L418) prefers the root title. A [version 2 entry](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Collections.cs#L103) can override it. Reopen the viewer or restart the host after changing startup settings.

### Why All files can still reject a space

[Desktop startup](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L64) opens the target before assigning the filter. Invalid root metadata can stop a [folder or version 1 launch](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L419) or a [version 2 launch](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Collections.cs#L218). The hosted `503` isn't a universal desktop result.

After startup, the [access provider](../../../../Diginsight.SmartDocs.Web/Authorization/AccessFileProvider.cs#L28) distinguishes a missing section from an invalid or unreadable document. The [resolver](../../../../Diginsight.SmartDocs.Web/Authorization/AccessRequirementResolver.cs#L49) accepts a missing policy only when it's optional. [All files](../../../../Diginsight.SmartDocs.Web/Authorization/RoleSet.cs#L38) accepts any **resolvable** requirement. For example, `space: {access-file-required: true}` without root `access` leaves the space unavailable in both views.

Suppose **Staff** requires an editor and **Board** requires a director. The sample provider replaced the test reader's Director role with Editor.

| Launch | Signed out | Successful sign-in | Provider behavior |
|---|---|---|---|
| Default or `--rbacenabled $false` | Public, Staff, Board | Public, Staff, Board | No role plugin loads. **All files** remains visible. |
| `--rbacenabled $true` | Public | Public, Staff | The plugin's result replaces token roles. A failed lookup leaves the reader signed out. No RBAC badge appears. |

[Startup registration](../../../../Diginsight.SmartDocs.Web/Program.cs#L194) keeps hosted sign-in separate. The [desktop service](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Access.cs#L20) offers sign-in in both views and [rejects a failed lookup](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Access.cs#L85) before publishing a reader. The button doesn't guarantee a configured identity provider. Neither view protects files the local user can read in another editor.

### When does the page change?

The [navigation analysis](../20261222.03-client-authmetadata/03-pages-navigation-refresh-improvement.analysis.md#what-happens-when-you-save) describes article replacement. A change to the reader's access can require a different response.

| Event | Reader behavior | Evidence |
|---|---|---|
| First interactive visit without a saved copy | Start immediately. A later selection cancels the request but can't undo work already started on the host. | [Five starts, four aborts](../20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md#L85). The initial server-rendered page is a separate handoff. |
| Revisit with a saved copy | Show it immediately. Leaving within [one second](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewController.cs#L11) normally prevents dispatch. Show **Checking for updates…** only if the check still runs 200 milliseconds after dispatch. | [Rapid, mixed, and deliberate runs](../20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md#L83) started 1, 2, and 5 requests versus 5 each without previews. |
| Save the displayed Markdown | [ArticleChanged](../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L111) notifies eligible readers. A [matching save](../../../../Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor.cs#L199) triggers an immediate request even without a preview. An unrelated article edit doesn't. | [Physical saves](../20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md#physical-file-changes) took 398–1,122 milliseconds across 18 measurements. |
| Change metadata or visible spaces | A [metadata notification](../../../../Diginsight.SmartDocs.Web/Navigation/NavChangePublisher.cs#L242) can cause a [full reload](../../../../Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor.cs#L116). Don't expect the same caret or history guarantees. | The [reload test](../20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md#L136) reset the scroll position. This wasn't a timed policy-change test. |

The [tab cache](../../../../Diginsight.SmartDocs.Web.Shared/Rendering/ArticlePreviewCache.cs#L13) holds at most 32 previews and eight mebibytes of estimated text, whichever limit comes first. A saved copy can remain visible while validation is pending. The [host checks the backing file](../../../../Diginsight.SmartDocs.Web/Authorization/AuthorizingRenderedPageResolver.cs#L33) before the [endpoint considers the entity tag](../../../../Diginsight.SmartDocs.Web/Endpoints/ContentEndpoints.cs#L99). An unchanged tag keeps the article. A denial or unavailable route replaces it with the host's status page. A transient check failure instead keeps the page and offers **Retry**.

After replacement, the [reader](../../../../Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js#L675) restores the surviving passage at its relative pane height. In the desktop rename test, inserting 11 paragraphs moved the scroll offset from 3,840 to 4,861 pixels. The heading moved only from +100.2 to +99.8 pixels, and the caret stayed at offset 14. A backward selection survived a later edit. Removed text wasn't reselected.

Fresh links start at the top. Back and Forward restore separate visits. [Resizing to 760 × 700](../20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md#history-and-layout) put the heading at +79.2 pixels against a scaled target of +78.85. A missing block falls back to a preceding heading or scroll progress.

## 🔄 Reproduction steps

Use a disposable local folder without a default collection. Keep the hosted comparison separate from desktop.

1. Create `tolerant\index.md` with `# Tolerant space` and `tolerant\01-guides\01-getting-started.md` with `# Getting started`.
2. Save this `tolerant\metadata.yml`:

   ```yaml
   schema: smartdocs-metadata/v1
   space:
     title: Tolerant guides
     future-presentation: compact
   future-section: {enabled: true, channels: [web, desktop]}
   ```

3. Save this `tolerant\01-guides\metadata.yml`. Expect **Guides from metadata**, not a label derived from the folder name.

   ```yaml
   schema: smartdocs-metadata/v1
   label: Guides from metadata
   custom-field: ignored by this release
   ```

4. With the installed viewer on your path, run these commands in PowerShell from the parent folder. Close each window before the next launch. Both should show the same public content.

   ```powershell
   Diginsight.SmartDocs.Web.exe --desktop .\tolerant
   Diginsight.SmartDocs.Web.exe --desktop --rbacenabled $true .\tolerant
   ```

5. Add `access: {requires: [authenticated]}` at the root's top level and reopen. The default view should show the article. The filtered view should offer sign-in. Replace that line with `access: {future-gate: true}` and reopen. Both launches should reject the invalid file.
6. For the hosted comparison, use the [three configured filesystem fixtures](./_validation/20261222.01-validation-sequence.md#fixture-spaces). Compare the status and log reason, not just the error heading.
7. Restore the valid root and reopen. In a long, watched article, insert paragraphs above the visible passage. Compare the passage and caret before and after saving. For cache timing, [prime each article interactively](../../../../../scripts/performance/replay-timed-articles.js#L104) before switching rapidly.

## ✅ Solution implemented

The earlier change separated optional extensions from reserved fields in the shared parser and structural schema. The [regression cases](../../../../../eng/metadata-checks/MetadataRegressionChecks.cs#L20) keep known values, discard unknown ones, and reject invalid protected fields. The [tree validator](../../../../../eng/metadata-checks/MetadataTreeChecks.cs#L34) uses that parser and still rejects retired files.

The [reader plan](../20261222.03-client-authmetadata/03-pages-navigation-refresh-improvement.plan.md#L139) owns the separate refresh work. Its final correction stopped a temporary `.tmp` notification from forcing a reload before the Markdown rename. The [rerun](../20261222.03-client-authmetadata/_validation/20261228.01-validation-sequence.md#notes) preserved the caret with navigation warmup off.

## 📚 Additional information

Optional typos can go unnoticed. For example, `lable: Guides` won't set a label. Keep new restrictions under `access`, where an older host rejects unknown rules. If a rollback restores the original rejection, remove unsupported presentation hints for that reader, not the policy.

The server's [metadata snapshot](../../../../Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs#L22) uses `metadata-v5`. The December 22 note about `metadata-v4` describes that run only. Neither namespace is the browser preview cache.

## ✔️ Resolution status

The compatibility fix is in place. The remaining documentation work doesn't require another client change.

| Criterion | Result |
|---|---|
| `metadata-outcome` | The comparison and current parser account for all three fixtures. No fresh publish or distributed-cache result is claimed. (✅ done) |
| `reader-outcome` | Both launch paths, synthetic role replacement, and failure handling agree with the access analysis. Live provider parity and [installer rollback](../20261222.03-client-authmetadata/02-authrbac-handling.plan.md#L74) remain separate release checks. (✅ done) |
| `refresh-outcome` | The 33 reader scenarios and current handlers distinguish delayed validation, immediate loads, physical edits, and full reloads. (✅ done) |
| `issue-record` | All 13 request items have owners and criteria. The overview distinguishes the original incident from both linked workstreams. (✅ done) |

## 📚 Documentation closure (🟡 todo)

Only the historical metadata change belongs to this issue:

| Evidence | Outcome |
|---|---|
| Implementation change set | The [December 22 file list](./_validation/20261222.01-validation-sequence.md#L9) identifies the parser, schema, metadata provider, access model, and two check files. No runtime changes in this investigation. |
| Execution reference | The [metadata comparison](./_validation/20261222.01-validation-sequence.md) records baseline `952bc8e` and a patched build, not a separate patch commit. [Navigation execution](../20261222.03-client-authmetadata/03-pages-navigation-refresh-improvement.plan.md#L191) `20261228T121404Z-article-refresh` belongs to the previous item. |
| Resulting behavior | Optional additions no longer hide valid spaces. Unknown policy keys still invalidate the root. |
| Work-item analysis | Updated this entry. Kept the historical validation and sibling access and navigation analyses unchanged. |
| Impact assessment | Behavior: tolerate optional additions. Logical architecture: one parser. Physical architecture: no new host. Use cases: older readers open newer content. Reference: distinguish optional and protected fields. Validation: positive and negative fixtures. Security: strict policy checks. DevOps: same publication gate. Other: no new installer or migration format. |
| Propagation | Skip the [unified contract](../../../06.00-reference/08-unified-metadata-contract.md#L66) and [reference index](../../../06.00-reference/index.md#L39): they already describe compatibility and evidence gaps. The [five navigation pages](../20261222.03-client-authmetadata/03-pages-navigation-refresh-improvement.plan.md#L169) remain with their existing plan. |
| Product documentation | Update [folder fields](../../../06.00-reference/04-folder-metadata-schema.md#L69) and [access fields](../../../06.00-reference/07-access-file-schema.md#L115) after the documentation owner binds the [configuration](../../../../../AGENTS.md#repository-roles) and refreshes the evidence. Both pages flag these claims as unverified. |
| Verification | Checked current source against dated observations. The generated-page workflow lacks current discovery and supporting evidence. No generated pages or verification stamps changed. |

## 🎓 Lessons learned

Check the parser's reason before changing permissions. Test an optional addition alongside an invalid policy. For a page that moves after a save, first distinguish article replacement from a full reload. Then compare the passage, not the scrollbar.

## 📚 References

- **[Metadata contract](../../../06.00-reference/08-unified-metadata-contract.md)** 📘 [Official repository]. Defines the fields and their precedence. The [structural schema](../../../../Diginsight.SmartDocs.Web/Metadata/metadata.schema.json#L5) lists additional host checks.
- **[Desktop reader access](../20261222.03-client-authmetadata/02-authrbac-handling.analysis.md)** 📘 [Official repository]. Explains both launch options and plugin behavior. The [desktop guide](../../../../../devops/client/README.md#choose-reader-access) gives the commands.
- **[Article navigation analysis](../20261222.03-client-authmetadata/03-pages-navigation-refresh-improvement.analysis.md)** 📘 [Official repository]. Explains preview timing, responses, and passage restoration. The [execution plan](../20261222.03-client-authmetadata/03-pages-navigation-refresh-improvement.plan.md#documentation-closure-todo) records the remaining documentation work.
- **[Related findings](../20261222.03-client-authmetadata/03-signals.md)** 📘 [Official repository]. Tracks standalone plan checks, navigation count snapshots, and icon loading. A missing sidebar section alone doesn't establish denial.

### Internal sources

- `src/docs/90.00-issues/202612/20261222.04-client-ignore-authmetadata/overview.internal.md` — Original request context, deployment-specific provider requirements, and verification history.

<!--
work_item_metadata:
  version: "1.0.0"
  last_updated: "2026-12-29"
  verified_commit: "53035989f3bad52c2e882d3e1a3ac8f0dc330828"
  origin_conversation:
    conversation_id: "ahp-session:/66c28165-7a02-4d29-88ee-eac6735165ae"
    conversation_link: "agent-host-session://ahp-session/66c28165-7a02-4d29-88ee-eac6735165ae"
  derivation_context:
    - ref: "December 22, 2026 compatibility conversation, first request"
      role: "Establishes why the older reader should tolerate additional fields."
      kind: snapshot
      unavailable: "The original contains a private workspace path. The public request section quotes the relevant passages."
  execution_history: []
-->