---
title: "Authentication and access"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, architecture]
description: "How SmartDocs signs readers in, decides what each one may read, and loads an optional role provider."
source_sets: [composition-root, entry-points, domain-model]
---

# Authentication and access

SmartDocs can keep a space for signed-in readers, or for readers with a particular role, while other spaces stay public. <!-- ^[smartdocs-web/code-47] --> To restrict a space, you declare what it requires. **If you declare nothing, everyone can read it, signed in or not.** <!-- ^[smartdocs-web/code-47,smartdocs-web/configuration-34,smartdocs-web/configuration-36,smartdocs-web/code-81] -->

## 📚 Table of contents

- [🎯 Purpose and context](#purpose-and-context)
- [🧱 Structure](#structure)
- [🔀 Key flows](#key-flows)
- [🔗 Dependencies](#dependencies)
- [🧭 Design decisions](#design-decisions)
- [🔗 Related](#related)

## 🎯 Purpose and context

Two questions are kept apart. **Authentication** establishes who the reader is. **Authorization** decides what that reader may see, using a policy that each space holds with its own content. <!-- ^[smartdocs-web/code-54,smartdocs-web/code-48,smartdocs-authorization/code-permission-authority] -->

This page covers the hosted site. [SmartDocs Desktop](09-desktop-viewer.md) handles readers differently.

## 🧱 Structure

| Part | Responsibility |
|---|---|
| Sign-in | Microsoft Identity Web with OpenID Connect, then a session cookie <!-- ^[smartdocs-web/code-54] --> |
| Role source | The roles in the reader's sign-in token, or those returned by a role provider <!-- ^[smartdocs-authorization/code-builtin-entra-provider,smartdocs-authorization/code-provider-input] --> |
| `ReaderAccess` | Set up once per request, before navigation, the page guard and the endpoints <!-- ^[smartdocs-web/code-46] --> |
| Space policy | The `access` section of a space's root `metadata.yml` <!-- ^[smartdocs-web/data-metadata-root-blocks] --> |
| Page guard | Turns a refused page request into the right status and page <!-- ^[smartdocs-web/code-route-page-guard,smartdocs-web/code-route-status-page] --> |

### Sign-in

A nonblank `AzureAd:ClientId` turns sign-in on. <!-- ^[smartdocs-web/configuration-28] --> **Sign in** starts at `/_auth/signin` and returns you to a page on the same site. **Sign out** is a form that posts to `/_auth/signout` and is protected against request forgery. <!-- ^[smartdocs-web/code-54] -->

The session lasts eight hours by default (`Site:Authorization:SessionLifetime`), and activity doesn't extend it. <!-- ^[smartdocs-web/configuration-35] --> Page scripts can't read the session cookie, it travels only over encrypted connections, and it's marked `SameSite=Lax`. <!-- ^[smartdocs-web/code-54] --> Roles are read from that session, so a change to a reader's roles arrives at the next sign-in. <!-- ^[smartdocs-authorization/code-provider-no-result-cache,smartdocs-authorization/code-session-lifetime] -->

### Space policy

A policy names permissions, says which ones the space requires, and says which roles grant them. <!-- ^[smartdocs-content/data-key-access] -->

```yaml
schema: smartdocs-metadata/v1
access:
  permissions: {Read: Read documentation}
  requires: [Read]
  roles: {Reader: [Read]}
```

| Key | Meaning | Example |
|---|---|---|
| `permissions` | The permission names this space declares <!-- ^[smartdocs-content/data-key-access-permissions] --> | `{Read: Read documentation}` |
| `requires` | What a reader needs, all of it <!-- ^[smartdocs-content/data-key-access-requires] --> | `[Read]` |
| `roles` | What each role grants in this space <!-- ^[smartdocs-content/data-key-access-roles] --> | `{Reader: [Read]}` |

In the picture, the space **Release notes** only asks its readers to sign in (1). This reader hasn't (2), so only the other two spaces are shown (3). It was taken in SmartDocs Desktop with access rules turned on. <!-- ^[smartdocs-web/environment-access-sample] -->

![An access section that requires sign-in, beside the two spaces a signed-out reader sees](../06.00-reference/images/sl-access-policy.png)

*An access policy and its effect in the [desktop viewer](09-desktop-viewer.md#previewing-reader-access) (as of 30/12/2026).*

The built-in permission `authenticated` means "any signed-in reader". A space can require it, but can't declare it or grant it through a role. <!-- ^[smartdocs-web/code-80] --> The [Access policy schema](../06.00-reference/07-access-file-schema.md) lists the exact rules.

## 🔀 Key flows

### How one request is decided

```mermaid
flowchart TB
    Ask["<i class='bi bi-person'></i> Reader asks for content"] -->|"session gives"| Roles["<i class='bi bi-people'></i> Reader's roles"]
    Ask -->|"address names"| Space["<i class='bi bi-folder2-open'></i> Space"]
    Space -->|"settings and policy give"| Need["<i class='bi bi-gear'></i> Required permissions"]
    Need --> Usable{"<i class='bi bi-patch-check'></i> Can they be worked out?"}
    Usable -->|"no"| Refuse["<i class='bi bi-shield-lock'></i> Refused"]
    Usable -->|"yes"| Cover{"<i class='bi bi-shield-lock'></i> Reader holds them all?"}
    Roles -->|"grant permissions"| Cover
    Cover -->|"yes, or none required"| Show["<i class='bi bi-file-code'></i> Content is served"]
    Cover -->|"no"| Refuse
```

*A reader gets content only when every required permission can be worked out and is held.* <!-- ^[smartdocs-web/code-47,smartdocs-web/code-82] -->

1. **Identify the reader.** The host takes the role set from the signed-in session; without one, the reader is anonymous. <!-- ^[smartdocs-web/code-access-role-set] -->
2. **Find the space.** The longest matching route base wins, so `/guides/setup` belongs to a space mounted at `/guides`. <!-- ^[smartdocs-web/code-07] -->
3. **Collect the requirement.** It combines the site default, the deployment's floor for the space, and the space's own policy. Each can only add to what's required. <!-- ^[smartdocs-web/code-47] -->
4. **Check that it's usable.** If the policy is invalid or unreadable, or a required policy is missing, no reader is covered. <!-- ^[smartdocs-web/code-82] -->
5. **Work out what the reader holds.** A signed-in reader holds `authenticated`, plus what this space's policy grants to their roles. <!-- ^[smartdocs-web/code-47,smartdocs-authorization/code-permission-authority] -->
6. **Compare.** The reader needs every required permission. <!-- ^[smartdocs-web/code-47] -->

### What applies when nothing is declared

| Setting | When you leave it out |
|---|---|
| `Site:Authorization:DefaultRequirement` | Empty: the site adds no requirement. The other accepted value is `authenticated`. <!-- ^[smartdocs-web/configuration-34] --> |
| `Site:Spaces:<index>:Access` | Empty: the deployment adds no floor. The other accepted value is `authenticated`. <!-- ^[smartdocs-web/configuration-36] --> |
| `access` in the space's root `metadata.yml` | No policy, so it requires nothing. <!-- ^[smartdocs-web/code-47,smartdocs-content/data-key-access] --> |
| `AccessFileRequired` | `false`. Set it to `true` to hide the space whenever a valid policy is absent. <!-- ^[smartdocs-web/code-81,smartdocs-web/configuration-37] --> |

For a space that must never be public by accident, set `Site:Spaces:<index>:AccessFileRequired` in the deployment settings, or `space.access-file-required: true` in the space's root `metadata.yml` (not in `access`). <!-- ^[smartdocs-web/configuration-37,smartdocs-content/data-key-space-policy] --> A missing policy then hides the space instead of opening it. <!-- ^[smartdocs-web/code-81,smartdocs-web/code-82] -->

Access is decided by space: only a space's root `metadata.yml` carries a policy. <!-- ^[smartdocs-web/data-metadata-root-blocks] --> Setting `publish: false` on an article hides it from menus and search but isn't access control. <!-- ^[smartdocs-content/data-front-matter-publish-draft] -->

### What a refused reader gets

| Situation on a page request | Status |
|---|---|
| Sign-in is needed | 401, with a sign-in link <!-- ^[smartdocs-web/code-route-page-guard,smartdocs-web/code-route-status-page] --> |
| Signed in without the permission | 403, with a way to sign out <!-- ^[smartdocs-web/code-route-page-guard,smartdocs-web/code-route-status-page] --> |
| Nothing exists at the address | 404; on a site that requires sign-in by default, an anonymous reader gets 401 instead <!-- ^[smartdocs-web/code-route-page-guard] --> |
| The policy can't be used, or sign-in is needed but not configured | 503 <!-- ^[smartdocs-web/code-route-page-guard] --> |

With `Site:Authorization:AutoRedirectToSignIn`, an anonymous reader who needs to sign in is sent straight to sign-in. <!-- ^[smartdocs-web/code-route-status-page] -->

The same decision shapes what surrounds a page. Menus, folder records, counts and the space list are filtered for the reader, and a file the reader may not see answers 404. <!-- ^[smartdocs-web/code-49,smartdocs-web/code-50,smartdocs-web/code-10] --> Live updates are grouped by role set, and the connection is configured to close when the sign-in expires. <!-- ^[smartdocs-web/code-52,smartdocs-web/code-18] -->

### Role provider loading

By default, roles come from the sign-in token. <!-- ^[smartdocs-authorization/code-builtin-entra-provider] --> If your roles live elsewhere, a **role provider** can supply them. It's a .NET assembly you place under the application's `plugins` folder and name in `Site:Authorization:RoleProvider`. <!-- ^[smartdocs-authorization/code-provider-selection,smartdocs-authorization/code-module-path-rules] -->

| Setting | Meaning | Example |
|---|---|---|
| `Assembly` | The module file <!-- ^[smartdocs-web/configuration-role-provider-keys] --> | `plugins/sample/SampleRoleProvider.dll` |
| `Type` | The module class in it <!-- ^[smartdocs-web/configuration-role-provider-keys] --> | `SampleRoleProvider.SampleModule` |
| `TimeoutSeconds` | Limit for one lookup, 1 to 30, default 10 <!-- ^[smartdocs-web/configuration-43] --> | `10` |

At startup the host loads the named class, lets it register its services and requires exactly one provider. <!-- ^[smartdocs-authorization/code-module-activation,smartdocs-authorization/code-module-registration-rule] --> A configured role provider that can't be loaded stops startup; the host doesn't fall back to token roles. <!-- ^[smartdocs-authorization/code-load-failure] -->

At each sign-in:

1. The host asks the provider for the reader's roles. <!-- ^[smartdocs-authorization/code-signin-hook] -->
2. The provider's answer replaces the token's roles. Invalid names and unknown scopes are dropped. <!-- ^[smartdocs-authorization/code-provider-input,smartdocs-authorization/code-role-filtering] -->
3. If the lookup fails or times out, the reader is signed in without roles, for five minutes at most by default. <!-- ^[smartdocs-authorization/code-provider-failure-degraded,smartdocs-web/configuration-43] -->

A role can be global or tied to a scope. A scoped role counts only in a space whose `RoleScope` matches, for example `example-scope`. <!-- ^[smartdocs-authorization/code-resolved-roles-shape,smartdocs-authorization/code-permission-authority] --> The provider returns role names; each space's policy still decides what they allow. <!-- ^[smartdocs-authorization/code-permission-authority] -->

A role provider runs inside the host process, so install only role providers you trust. <!-- ^[smartdocs-authorization/code-module-trust-boundary] --> The [role provider contract](../06.00-reference/11-role-provider-contract.md) describes the interfaces.

### What has been tried on a running site

Two recorded runs of 2 November 2026 show parts of this behaviour. Both describe the software as it was then.

| Run | What it showed | Limits |
|---|---|---|
| A local host with sample content | Sign-in, filtering, a role change and session expiry passed. <!-- ^[smartdocs-web/security-34] --> | One test account and a development sign-in registration; no deployed site. <!-- ^[smartdocs-web/security-34] --> |
| A deployed site, visited anonymously | Public content was readable, an internal space wasn't, and sign-in reached the identity provider's prompt. <!-- ^[smartdocs-web/security-deployed-anonymous-run] --> | Signed-in role access wasn't checked, and the run predates the current source. <!-- ^[smartdocs-web/security-deployed-anonymous-run] --> |

## 🔗 Dependencies

| Depends on | Direction | Protocol |
|---|---|---|
| Identity provider (Microsoft Entra ID) | Outbound | OpenID Connect <!-- ^[smartdocs-web/code-54,smartdocs-web/configuration-29] --> |
| Content source of each space | Outbound | Read of the root `metadata.yml` <!-- ^[smartdocs-web/code-48] --> |
| Role provider (optional) | Outbound | In-process call at sign-in <!-- ^[smartdocs-authorization/code-signin-hook] --> |

## 🧭 Design decisions

| Decision | Consequence |
|---|---|
| Each space's policy is the permission authority <!-- ^[smartdocs-authorization/code-permission-authority] --> | The same role can allow different things in different spaces. <!-- ^[smartdocs-authorization/code-permission-authority] --> |
| Roles are resolved at sign-in <!-- ^[smartdocs-authorization/code-provider-no-result-cache] --> | Later requests don't call the provider, and role changes wait for a new sign-in. <!-- ^[smartdocs-authorization/code-provider-no-result-cache,smartdocs-authorization/code-session-lifetime] --> |
| An unusable policy covers nobody <!-- ^[smartdocs-web/code-82] --> | A broken access policy hides its space until you fix it. <!-- ^[smartdocs-web/code-82] --> |

## 🔗 Related

- [System architecture](01-system-architecture.md): where access sits among the other parts
- [The host](02-host-application.md): the startup that wires sign-in
- [Caching and invalidation](05-caching-and-invalidation.md): why cached content doesn't carry a reader's answer
- [Desktop viewer](09-desktop-viewer.md): previewing restrictions on local files
- [Access policy schema](../06.00-reference/07-access-file-schema.md): the policy keys
- [Role provider extension contract](../06.00-reference/11-role-provider-contract.md): writing a role provider
- [Controlling who reads content](../04.00-use-cases/07-controlling-access.md): the author's task

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-11-02"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
