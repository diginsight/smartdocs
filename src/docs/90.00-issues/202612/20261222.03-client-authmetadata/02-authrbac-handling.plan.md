---
title: "Desktop reader access: implementation plan"
author: "GitHub Copilot"
date: "2026-12-25"
categories: [issue, plan, desktop]
description: "Offer desktop sign-in independently of optional RBAC filtering while preserving hosted sign-in and custom role providers."
goal: "Show all valid local content by default, allow sign-in in either view, and apply hosted access rules only when --rbacenabled is true. Preserve hosted sign-in and custom role providers."
status: in-progress
publish: false
---

# Desktop reader access: implementation plan

## 🎯 Goal and scope

Offer **Sign in** whether or not role-based access control (RBAC) is enabled. Choose filtering at launch, not identity. Start signed out without prompting. Hosted sign-in, cookies and custom role-provider plugins stay as they are. Filtering previews hosted visibility. It can't protect files that a local reader can open in a text editor.

```powershell
.\Diginsight.SmartDocs.Web.exe --desktop "C:\docs\Team"                       # RBAC off
.\Diginsight.SmartDocs.Web.exe --desktop --rbacenabled $false "C:\docs\Team"  # same
.\Diginsight.SmartDocs.Web.exe --desktop --rbacenabled $true "C:\docs\Team"   # preview roles
```

**Revision, 2026-12-26:** The [original run](./_validation/20261226.01-validation-sequence.md) documents the superseded three-mode prototype, not acceptance of this revision. The following matrix is authoritative.

| RBAC | Signed out | Signed in as a staff editor |
|---|---|---|
| Off (default) | Public, Staff, Board | Public, Staff, Board |
| On | Public | Public, Staff |

## 📚 Table of contents

- [🎯 Goal and scope](#goal-and-scope)
- [📋 Open decisions](#open-decisions)
- [🔎 Discovery and shared implementation](#discovery-and-shared-implementation-done)
- [🎚️ Separate sign-in from filtering](#separate-sign-in-from-filtering-done)
- [🚦 Exit criteria and rollback](#exit-criteria-and-rollback-todo)
- [🗂️ Park lot](#park-lot)
- [📚 References](#references)

## 📋 Open decisions

None blocking local execution. The [analysis](./02-authrbac-handling.analysis.md) explains these decisions.

| Decision | Settled answer | Example |
|---|---|---|
| D1-launch-time-filter | Only the launch command controls filtering. | `--desktop --rbacenabled true "C:\docs\Team"` |
| D2-context-selected-source | Register `IReaderRoleSource` by host. | Desktop returns all-files visibility when off, otherwise the signed-in snapshot or anonymous visibility. |
| D3-permission-verdict-only | Bypass only valid permission decisions. | Malformed policy still reports an error. |
| D4-shared-enricher | Share role replacement. Only the hosted hook issues a degraded session. | Desktop rejects a failed role lookup. |
| D5-additive-token-source | Keep the plugin contract unchanged. | A plugin using `ITokenAcquisition` still works hosted. |
| D6-session | Sign in on demand. Reload the current page after success. | Reopen to change the flag or reader. |

## 🔎 Discovery and shared implementation (✅ done)

1. [ReaderAccess](../../../../Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs) and [NavHub](../../../../Diginsight.SmartDocs.Web/Navigation/NavHub.cs) use the same source. [Program](../../../../Diginsight.SmartDocs.Web/Program.cs) selects the cookie flow and principal source only for hosted startup. The original hosted fixtures matched for navigation, 401/403 and deterministic bootstrap JSON. (✅ done)
2. [RoleSet](../../../../Diginsight.SmartDocs.Web/Authorization/RoleSet.cs) isolates the all-files group. The [evaluator](../../../../Diginsight.SmartDocs.Web/Authorization/SpaceVisibilityEvaluator.cs) still resolves policy. Tests cover site floors, scoped grants, assets, live counts, malformed policy and server-only search indexes. (✅ done)
3. Extracted [ReaderRoleEnricher](../../../../Diginsight.SmartDocs.Web/Authorization/RoleProviderSignInHook.cs). Compared claims, degradation and ticket cleanup for success, timeout, failure and scoped overflow. The original hosted sample plugin still loaded. (✅ done)
4. Added the optional [IDelegatedTokenSource](../../../../Diginsight.SmartDocs.Authorization.Abstractions/IRoleProvider.cs). Hosted acquisition uses the ticket principal. Desktop uses the in-memory MSAL account. The sample acquired only its declared scope. The existing web project already provides MSAL. (✅ done)
5. Recorded the deployment constraint: the existing delegated module loaded offline but required hosted `ITokenAcquisition`. No desktop registration, consent or service acceptance was supplied. Use a test reader locally. Don't claim real deployment parity. (✅ done)

## 🎚️ Separate sign-in from filtering (✅ done)

1. [DesktopViewer](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs) defaults to RBAC off. [DesktopCollectionChecks](../../../../../eng/metadata-checks/DesktopCollectionChecks.cs) covers Boolean spelling, invalid or duplicate options, and root policy and scope for folders and both collection versions. (✅ done)
2. Registered the [desktop client](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Access.cs) lazily in both views. [RoleProviderChecks](../../../../../eng/metadata-checks/RoleProviderChecks.cs) confirmed that RBAC off skips plugins, concurrent requests publish one reader, and failure preserves visibility without exposing provider errors. (✅ done)
3. [SignInMenu](../../../../Diginsight.SmartDocs.Web.Client/Layout/SignInMenu.razor) and [RouteStatusPage](../../../../Diginsight.SmartDocs.Web/Components/RouteStatusPage.razor) offer the guarded desktop action. A protected root returned 401 with one sign-in button and reloaded to 200 after sign-in. (✅ done)
4. Updated the [installer](../../../../../devops/client/smartdocs-desktop.iss) and [workflow](../../../../../.github/workflows/04.BuildSmartDocsDesktop.yml). Compiled preview 0.1.8 and checked all six expanded Explorer commands. Only **Open in SmartDocs (RBAC enabled)** passes `--rbacenabled true`. (✅ done)
5. Passed 354 authorization/provider, 104 login, and 52 navigation assertions. The [visible Edge run](./_validation/20261227.01-validation-sequence.md) covered the matrix, protected root, and missing registration. The reader was synthetic. Live registration and deployment-specific plugin parity remain unverified. (✅ done)
6. Updated the [desktop guide](../../../../../devops/client/README.md#choose-reader-access), analyses, provisioning, host, and metadata references. The documentation tree and local links passed validation. (✅ done)

## 🚦 Exit criteria and rollback (🟡 todo)

- All four visibility results, protected-root sign-in, plugin replacement without fallback, and hosted regressions passed locally. (✅ done)
- **Blocked on a disposable Windows profile.** Install and upgrade the preview, exercise both verbs on all three targets, uninstall, confirm foreign handlers survive and owned verbs disappear, then reinstall the baseline and verify its original commands. Until then, don't approve installer rollout. To return to local authoring, reopen without the flag. (🟡 todo)

## 🗂️ Park lot

- Simulate named roles or mark restricted spaces in the unfiltered view → defer. (📌 next steps)
- Change RBAC, sign out or switch accounts without reopening → defer. (📌 next steps)
- Persist a user-level launch preference → defer. (📌 next steps)
- Ship a deployment-specific plugin installer or automatic sign-in verb → defer. (📌 next steps)
- Support remote and blob sources → defer per the [spaces plan](./01-spaces-handling.plan.md#park-lot). (📌 next steps)
- Protect content from the local user → closed: keep that content on a trusted server. (📌 next steps)

## 📚 References

- 📖 [Reader access in SmartDocs Desktop](./02-authrbac-handling.analysis.md) [Repository]. Design and plugin prerequisites.
- 📖 [Desktop navigation counts](./03-signals.md) [Repository]. Separate finding about stale counts across launches.
- 📖 [Reader access provisioning](../../202610/20261027.01-smartdocs-authentication/02-reader-access-provisioning.md) [Repository]. Registration, role grants and access files.
- 📖 `src/docs/90.00-issues/202612/20261222.03-client-authmetadata/02-authrbac-handling.analysis.internal.md` [Repository]. Private companion with the deployment-specific evidence.
- 📘 [Acquiring tokens interactively](https://learn.microsoft.com/en-us/entra/msal/dotnet/acquiring-tokens/desktop-mobile/acquiring-tokens-interactively) and [OAuth 2.0 for native apps (RFC 8252)](https://www.rfc-editor.org/rfc/rfc8252) [Official]. System-browser and loopback sign-in.

<!--
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
article_metadata:
  filename: "02-authrbac-handling.plan.md"
  created: "2026-12-25"
  last_updated: "2026-12-27"
-->
