---
title: "Reader access in SmartDocs Desktop: sign-in, roles, and local files"
author: "GitHub Copilot"
date: "2026-12-25"
categories: [issue, analysis, desktop]
description: "Sign in to SmartDocs Desktop with or without role-based filtering. Preview hosted access rules or author all valid local content by default."
type: explanation
publish: false
---

# Reader access in SmartDocs Desktop: sign-in, roles, and local files

**Sign-in identifies the reader. The launch option decides whether that identity affects visibility.** SmartDocs Desktop starts signed out and offers **Sign in** in either view. By default, it shows all valid local content. Turn on role-based access control (RBAC) to preview the hosted rules.

The [implementation plan](./02-authrbac-handling.plan.md) records what passed locally and which release checks remain open. You don't need an account to open a folder. You do need a configured desktop registration to complete sign-in.

## 📚 Table of contents

- [🧭 Why filtering is optional](#why-filtering-is-optional)
- [🎚️ Choosing a view](#choosing-a-view)
- [🔑 Signing in](#signing-in)
- [🧱 Keeping hosted sign-in separate](#keeping-hosted-sign-in-separate)
- [🔌 Preserving role-provider plugins](#preserving-role-provider-plugins)
- [🔒 Access rules and local files](#access-rules-and-local-files)
- [🔄 Compatibility and rollout](#compatibility-and-rollout)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🧭 Why filtering is optional

Authors need to edit links and review content across spaces, including spaces their hosted accounts can't open. They also need to see what a reader will encounter after publication. A permanently anonymous viewer can't do either job well. Requiring sign-in just to read local files would also prevent offline authoring.

The desktop filter is a preview, **not a security boundary**. Anyone with read access can open the same Markdown in another application. Keep content on a trusted server if the local user mustn't read it.

## 🎚️ Choosing a view

In PowerShell, place the optional Boolean before the folder or collection. The first two commands are equivalent:

```powershell
.\Diginsight.SmartDocs.Web.exe --desktop "C:\docs\Team"
.\Diginsight.SmartDocs.Web.exe --desktop --rbacenabled $false "C:\docs\Team"
.\Diginsight.SmartDocs.Web.exe --desktop --rbacenabled $true "C:\docs\Team"
```

For example, suppose anyone can read Public, only editors can read Staff, and only directors can read Board. The same editor gets these results:

| Filtering | Before sign-in | After sign-in | Explorer command |
|---|---|---|---|
| **RBAC off** (default) | Public, Staff, Board | Public, Staff, Board | **Open in SmartDocs** |
| **RBAC on** | Public | Public, Staff | **Open in SmartDocs (RBAC enabled)** |

Both Explorer commands apply to folders, `.spaces`, and `.smartdocs-spaces`. The **All files** badge in the header means the viewer bypasses access rules. With filtering on, the header shows no access badge. Signing in doesn't change the filtering setting.

[DesktopViewer.FromArgs](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs) accepts `true` and `false` with or without a leading `$`, ignoring case in the value. A missing target, invalid value, repeated switch, or misplaced switch stops the launch. Neither content nor a collection can change this setting. Reopen the viewer to change filtering, switch accounts, or refresh roles.

## 🔑 Signing in

The [shell](../../../../Diginsight.SmartDocs.Web.Client/Layout/SignInMenu.razor) and [standalone status page](../../../../Diginsight.SmartDocs.Web/Components/RouteStatusPage.razor) both offer **Sign in**. With RBAC on, even a folder containing no public page has a way in: its root returns HTTP 401 with **Sign in to continue**.

The [desktop button](../../../../Diginsight.SmartDocs.Web/wwwroot/js/desktop-signin.js) sends a same-origin POST to `/_desktop/signin`. The viewer checks the launch cookie, origin, and desktop request header. It creates the Microsoft Authentication Library (MSAL) client on demand and opens the system browser. It doesn't prompt during startup.

On success the viewer publishes one in-memory reader and returns 204. A full reload of the current address refreshes the page, menu, search state, and live navigation connection together. **Signed in** replaces **Sign in**. A signed-in reader who still lacks permission gets 403 on a restricted page.

Missing registration settings, cancellation, or a failed role lookup produce a message without changing visibility. For example, without a client ID the viewer reports `Set Desktop:SignIn:ClientId in the installed appsettings.json.` Correct the settings and reopen the viewer. Closing it ends the local session, not the system browser's session.

## 🧱 Keeping hosted sign-in separate

[Program](../../../../Diginsight.SmartDocs.Web/Program.cs) chooses the services at startup. [ReaderAccess](../../../../Diginsight.SmartDocs.Web/Authorization/ReaderAccess.cs) and [NavHub](../../../../Diginsight.SmartDocs.Web/Navigation/NavHub.cs) both ask [IReaderRoleSource](../../../../Diginsight.SmartDocs.Web/Authorization/IReaderRoleSource.cs) for the effective roles.

| Responsibility | Hosted site | Desktop |
|---|---|---|
| Sign-in | [OpenID Connect and cookies](../../../../Diginsight.SmartDocs.Web/Endpoints/AuthEndpoints.cs) | [Public client](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Access.cs), system browser, and `http://localhost` redirect |
| Role source | Authenticated request principal, or anonymous | All-files visibility when off. When on, anonymous until sign-in succeeds, then the resolved roles. |
| Shell state | Hosted identity and sign-out form | `Desktop.RbacEnabled` and `Desktop.IsSignedIn`, not a hosted identity |
| Plugin lookup failure | Existing short-lived, authenticated-only session | No new reader. Report the error and retain the signed-out view. |

The desktop cookie admits the viewer to its loopback host. It isn't a hosted login ticket. Desktop tokens stay in process memory. Don't distribute the hosted application's secret or configure desktop callbacks on the hosted registration.

## 🔌 Preserving role-provider plugins

With RBAC off, desktop doesn't load a role plugin or request its scopes. With RBAC on, the [loader](../../../../Diginsight.SmartDocs.Web/Authorization/RoleProviderLoader.cs) reads `Site:Authorization:RoleProvider` from the installed settings. It loads the configured module from the installation's `plugins` folder, never from the content. A missing or invalid configured module stops that filtered launch.

Without a plugin, the viewer uses the reader's app roles. With a plugin, [ReaderRoleEnricher](../../../../Diginsight.SmartDocs.Web/Authorization/RoleProviderSignInHook.cs) **replaces** token roles with the provider's global and scoped assignments. For example, the [sample module](../../../../../eng/sample-role-provider/SampleModule.cs) returned `Editor` for a synthetic `Director`. Staff appeared but Board didn't. A failed lookup never falls back to the original `Director` role.

The [provider contracts](../../../../Diginsight.SmartDocs.Authorization.Abstractions/IRoleProvider.cs) retain `IRoleProvider`, `IRoleProviderModule`, and `IUserDelegatedRoleProviderModule`. The optional `IDelegatedTokenSource` lets a module acquire a reader token for scopes it declared. Hosted acquisition uses the sign-in ticket; desktop acquisition uses the in-memory MSAL account. A module that depends directly on hosted `ITokenAcquisition` still works hosted but needs an adapter for desktop. Don't substitute a developer or application identity.

For a real comparison, use a separate public-client registration, matching role assignments and space scopes, and a compatible installed provider. A delegated role service must consent to the client and accept its tokens. Set `Desktop:SignIn:Scopes` explicitly for sign-in with RBAC off. With RBAC on, the viewer adds the module's scopes. Request scopes for one API audience. See [desktop provisioning](../../202610/20261027.01-smartdocs-authentication/02-reader-access-provisioning.md#optional-desktop-registration).

## 🔒 Access rules and local files

All supported targets read root access metadata. For example, this `metadata.yml` sets a sign-in requirement without assigning a named role:

```yaml
schema: smartdocs-metadata/v1
space:
  title: Staff
  access: authenticated
```

With RBAC on, Staff appears only after sign-in. With RBAC off, Staff appears immediately. A more restrictive `access.requires` still applies in the filtered view. A version 2 entry can't weaken the root's requirements.

[RoleSet.AllFiles](../../../../Diginsight.SmartDocs.Web/Authorization/RoleSet.cs) has its own cache and live-update group ID. It changes the permission verdict, not the metadata parser. The [visibility evaluator](../../../../Diginsight.SmartDocs.Web/Authorization/SpaceVisibilityEvaluator.cs) still rejects unresolvable requirements, including a missing required policy. The viewer doesn't make restricted search indexes public, enable writes, or follow junctions.

## 🔄 Compatibility and rollout

The ordinary Explorer command still passes `--desktop "<target>"`, but now opens all valid local content. Use `--rbacenabled true` for a signed-out preview and sign in when needed. Shortcuts from the three-mode prototype need updating. The hosted site's callbacks, reader cookies, and plugin configuration don't change.

The [sign-in run](./_validation/20261227.01-validation-sequence.md) covered both settings, the protected root, and an unconfigured client. The [compact header run](./_validation/20261227.02-validation-sequence.md) shows the current badge and supersedes the earlier screenshots for header layout. Neither run established live directory or deployment-specific role parity. Compiling the installer and checking its commands also doesn't prove upgrade or rollback in Windows.

## 💡 Conclusion

Open normally to author. Open with RBAC enabled to compare signed-out and signed-in visibility in the same window. Use the hosted site to confirm a deployment until its desktop registration and role provider have been validated.

## 📚 References

- 📖 [Desktop guide](../../../../../devops/client/README.md#choose-reader-access) and [installer](../../../../../devops/client/smartdocs-desktop.iss) [Repository]. Launch options and Explorer commands.
- 📖 [Spaces handling](./01-spaces-handling.analysis.md), [access schema](../../../06.00-reference/07-access-file-schema.md), and [metadata contract](../../../06.00-reference/08-unified-metadata-contract.md) [Repository]. Local file selection and policy rules.
- 📖 `src/docs/90.00-issues/202612/20261222.03-client-authmetadata/02-authrbac-handling.analysis.internal.md` [Repository]. Private companion with deployment-specific plugin evidence and prerequisites.
- 📘 [Interactive MSAL acquisition](https://learn.microsoft.com/en-us/entra/msal/dotnet/acquiring-tokens/desktop-mobile/acquiring-tokens-interactively) and [OAuth 2.0 for native apps](https://www.rfc-editor.org/rfc/rfc8252) [Official]. System-browser authentication, loopback redirects, and proof key for code exchange.

<!--
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
article_metadata:
  filename: "02-authrbac-handling.analysis.md"
  created: "2026-12-25"
  last_updated: "2026-12-27"
-->
