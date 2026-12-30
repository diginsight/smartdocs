---
title: "Authentication and access control"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, security]
description: "How SmartDocs signs readers in, decides what each one may read, and what you set to restrict content."
source_sets: [authn-authz-surface, entry-points, composition-root, domain-model]
---

# Authentication and access control

SmartDocs can keep a space (a section of the site with its own content) open to everyone, to signed-in readers, or to readers with a particular role. <!-- ^[smartdocs-web/security-default-visibility,smartdocs-web/security-24] --> This page explains which control guards each kind of request and what you set as the operator or author.

## 📚 Table of contents

- [🎯 Four ideas to start with](#four-ideas-to-start-with)
- [🛡️ Which control guards which request](#which-control-guards-which-request)
- [🔑 Authentication](#authentication)
- [🪪 Identity and roles](#identity-and-roles)
- [⚖️ Authorization](#authorization)
- [📄 Content access](#content-access)
- [🧰 What you set](#what-you-set)
- [🔎 What has been observed](#what-has-been-observed)
- [🔗 Related](#related)

## 🎯 Four ideas to start with

| Idea | The question it answers | Example |
|---|---|---|
| Authentication | Who is the reader? | A reader signs in with a work or school account. <!-- ^[smartdocs-web/security-02] --> |
| Identity | What does SmartDocs know about that reader? | The reader holds the role `Reader`. <!-- ^[smartdocs-web/security-role-source] --> |
| Authorization | What may the reader see? | A space maps `Reader` to the permission it requires. <!-- ^[smartdocs-content/security-access-roles] --> |
| Content access | Is that decision applied to what is sent? | A restricted space stays out of menus and search for other readers. <!-- ^[smartdocs-authorization/security-surface-filtering,smartdocs-web/security-search-access] --> |

**If neither a space nor the site declares a requirement, everyone can read it, signed in or not.** <!-- ^[smartdocs-web/security-default-visibility] -->

## 🛡️ Which control guards which request

The host decides what a reader may see; the browser app doesn't. <!-- ^[smartdocs-web-client/security-server-decides-access] --> In the diagram, sign-in establishes who is asking, and one visibility rule then decides for pages, files, menus, search and live updates. <!-- ^[smartdocs-authorization/security-surface-filtering] --> The publication workflow's change notification has its own check, a shared key. <!-- ^[smartdocs-web/security-05] -->

```mermaid
flowchart TB
    R["<i class='bi bi-browser-edge'></i> Reader"]
    S["<i class='bi bi-key'></i> Sign-in"]
    G["<i class='bi bi-shield-lock'></i> Page guard"]
    F["<i class='bi bi-server'></i> Data requests"]
    V["<i class='bi bi-shield-lock'></i> Visibility rule"]
    P["<i class='bi bi-gear'></i> Requirements"]
    C[("<i class='bi bi-folder2-open'></i> Content")]

    R -->|"signs in"| S
    R -->|"opens"| G
    R -->|"asks"| F
    S -->|"roles"| V
    G -->|"asks"| V
    F -->|"ask"| V
    V -->|"reads"| P
    V -->|"filters"| C
```

*Sign-in, page requests and data requests all lead to one visibility rule.*

## 🔑 Authentication

Authentication is optional. The hosted site turns reader sign-in on when the `AzureAd:ClientId` setting has a value. It uses OpenID Connect (a standard sign-in protocol) through Microsoft Identity Web, then keeps a session cookie. <!-- ^[smartdocs-web/security-02] --> While the setting is blank, every visitor is anonymous, spaces that require sign-in stay hidden, and a page that needs sign-in answers with status 503. <!-- ^[smartdocs-web/security-sign-in-off] -->

By default, a signed-out reader who opens a protected page gets a status page with a sign-in link. <!-- ^[smartdocs-web/security-sign-in-entry] --> The picture below, from the Learning Hub, shows that page: the message (1) asks the reader to sign in before the documentation opens.

![Sign-in page with the callout 1 on the message asking the reader to sign in to open the documentation](./images/sl-signin-required.png)
<!-- capture: slot=sl-signin-required; asset=images/sl-signin-required.png; date=2026-12-30 -->

*The [sign-in status page](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Components/RouteStatusPage.razor) on the Learning Hub, shown to a signed-out reader (as of 30/12/2026).*

The session works as follows.

| Behaviour | What it means | Example |
|---|---|---|
| Fixed lifetime | Eight hours by default, configurable; activity doesn't extend it. <!-- ^[smartdocs-authorization/security-session-lifetime] --> | A session started at 09:00 ends at 17:00. <!-- ^[smartdocs-authorization/security-session-lifetime] --> |
| Protected cookie | Page scripts can't read it, it travels only over encrypted connections, and it is marked `SameSite=Lax`. <!-- ^[smartdocs-authorization/security-session-lifetime] --> | `HttpOnly; Secure; SameSite=Lax` <!-- ^[smartdocs-web/security-28] --> |
| Local return only | After sign-in the reader returns only to a path on the same site. <!-- ^[smartdocs-authorization/security-sign-in-out-endpoints] --> | `/_auth/signin` <!-- ^[smartdocs-authorization/security-sign-in-out-endpoints] --> |
| Protected sign-out | Sign-out is a form post with an antiforgery token (a check against forged requests). It ends the site and identity provider sessions. <!-- ^[smartdocs-authorization/security-sign-in-out-endpoints] --> | `POST /_auth/signout` <!-- ^[smartdocs-authorization/security-sign-in-out-endpoints] --> |

Signing out ends the session, but don't treat it as erasing copies of opened articles from the browser's own cache. <!-- ^[smartdocs-web-client/security-page-http-cache] -->

## 🪪 Identity and roles

The browser app receives only a display name for the signed-in reader, with no roles or tokens. <!-- ^[smartdocs-web-client/security-reader-state] --> The host works with roles, which come from one of two sources.

| Role source | When it applies | Example |
|---|---|---|
| Sign-in token | By default, the app role claims in the reader's token. <!-- ^[smartdocs-web/security-role-source] --> | A token carrying the role `Reader` <!-- ^[smartdocs-web/security-role-source] --> |
| Role provider | When configured and enabled, its roles replace the token's role claims. <!-- ^[smartdocs-web/security-role-source] --> | `Contributor`, for the role scope `product-a` only <!-- ^[smartdocs-authorization/security-role-scope-filtering] --> |

Roles are fixed at sign-in, so a membership change takes effect at a later sign-in, once the role source returns it. <!-- ^[smartdocs-web/security-41] --> An open session keeps a removed role until it ends. <!-- ^[smartdocs-web/security-38] -->

A role provider supplies role names only; each space still decides what those roles permit. <!-- ^[smartdocs-authorization/security-role-provider-contract,smartdocs-authorization/security-role-provider-authority] --> Treat a role provider as part of the host: it runs inside the host process. <!-- ^[smartdocs-authorization/security-provider-trust-boundary] --> It is trusted as part of the deployment, so limit who can change the deployed files and settings. <!-- ^[smartdocs-authorization/security-provider-load-path] -->

- **At startup:** a configured provider that can't be loaded or is set up wrongly stops the host. It doesn't fall back to token roles. <!-- ^[smartdocs-web/security-role-provider-loading] -->
- **At sign-in:** if the role lookup fails or times out, the reader is signed in with no roles for a shorter session, five minutes by default. <!-- ^[smartdocs-web/security-role-provider-failure] --> Content that requires only `authenticated` stays visible to that reader, so require a declared permission where a role matters. <!-- ^[smartdocs-authorization/security-provider-runtime-failure] -->
- **Calls on the reader's behalf:** a role provider can declare delegated scopes (named permissions for calling another service). It can obtain tokens for those scopes only, and on the hosted site only during sign-in. <!-- ^[smartdocs-web/security-delegated-tokens] -->

The host also has its own identity toward blob storage: it uses an Azure credential and accepts no account key, shared-access signature or connection string. <!-- ^[smartdocs-web/security-08] -->

## ⚖️ Authorization

Authorization works on whole spaces. An article's front matter has no access key. <!-- ^[smartdocs-content/security-restriction-granularity] --> A space's policy is the `access` section of the `metadata.yml` file at the root of its content. <!-- ^[smartdocs-content/security-access-carrier] --> It declares permissions, says which ones the space requires, and says which roles grant them. <!-- ^[smartdocs-content/security-access-permissions,smartdocs-content/security-access-requires,smartdocs-content/security-access-roles] -->

```yaml
schema: smartdocs-metadata/v1
access:
  permissions:
    Read: Read this documentation
  requires: [Read]
  roles:
    Reader: [Read]
    Contributor: [Read]
```

| Key | Meaning | Example |
|---|---|---|
| `permissions` | The permission names this space declares, each with a description <!-- ^[smartdocs-content/security-access-permissions] --> | `Read: Read this documentation` |
| `requires` | Permissions a reader needs, all of them <!-- ^[smartdocs-content/security-access-requires] --> | `[Read]` |
| `roles` | Which permissions each role grants, in this space only <!-- ^[smartdocs-content/security-access-roles] --> | `Reader: [Read]` |

Names start with a letter and may continue with letters, digits, `.`, `-` or `_`, and case is ignored. <!-- ^[smartdocs-content/security-access-names] --> The built-in name `authenticated` means any signed-in reader. You can require it without declaring it, but a role can't grant it. <!-- ^[smartdocs-content/security-access-requires,smartdocs-content/security-access-names] --> For a space open to any signed-in reader, `requires: [authenticated]` is enough. <!-- ^[smartdocs-content/security-access-example] -->

SmartDocs decides in this order:

1. It combines the site default, the space floor (a minimum set for that space) and the `requires` list. Each can add a requirement; none can remove one. <!-- ^[smartdocs-authorization/security-effective-requirement] -->
2. It collects the reader's permissions. An anonymous reader has none. A signed-in reader has `authenticated` plus what the space grants to their roles. <!-- ^[smartdocs-authorization/security-permission-evaluation] -->
3. It shows the space only when those permissions cover every requirement. <!-- ^[smartdocs-authorization/security-permission-evaluation] -->

For example, a signed-in reader with the role `Reader` sees the space above, and a signed-in reader with no mapped role doesn't. <!-- ^[smartdocs-authorization/security-permission-evaluation,smartdocs-authorization/security-role-provider-authority] -->

### When a policy is wrong or missing

| Situation | Result | Example |
|---|---|---|
| Policy invalid or unreadable | The space is hidden from every reader. <!-- ^[smartdocs-content/security-access-fail-closed] --> | `requires` names an undeclared permission. <!-- ^[smartdocs-authorization/security-access-file-validation] --> |
| No policy, and one is required | The space is hidden. <!-- ^[smartdocs-content/security-access-fail-closed] --> | `access-file-required: true` with no `access` section <!-- ^[smartdocs-content/security-access-fail-closed] --> |
| No policy, and none is required | Only the site default and space floor apply. <!-- ^[smartdocs-content/security-access-fail-closed] --> | An open space when both are empty <!-- ^[smartdocs-web/security-default-visibility] --> |

A misspelled top-level section name, such as `acces`, is ignored rather than reported. <!-- ^[smartdocs-content/security-access-misspelled-section] --> Set `access-file-required: true` on every space that must be restricted, so a missing policy hides it. <!-- ^[smartdocs-content/security-access-misspelled-section] -->

## 📄 Content access

The same space rule applies to pages, raw files, menus, site information, search and live updates. <!-- ^[smartdocs-authorization/security-surface-filtering] --> Search looks only in spaces the reader can see. <!-- ^[smartdocs-web/security-search-access] --> A search index that the browser can download is off by default and, when on, is offered only for an unrestricted space. <!-- ^[smartdocs-web/security-search-access] --> A live message that names a changed article goes only to readers who can see its space. <!-- ^[smartdocs-web/security-live-article-messages] -->

A refused request gets one of these answers.

| Request | Answer | Example |
|---|---|---|
| Page that needs sign-in | 401 <!-- ^[smartdocs-web/security-26] --> | A signed-out reader opens a restricted page. <!-- ^[smartdocs-web/security-26] --> |
| Page the signed-in reader may not see | 403 <!-- ^[smartdocs-web/security-26] --> | A reader without the required role <!-- ^[smartdocs-web/security-26] --> |
| Page where nothing is published | 404 <!-- ^[smartdocs-web/security-26] --> | A mistyped address <!-- ^[smartdocs-web/security-26] --> |
| Policy or sign-in not usable | 503 <!-- ^[smartdocs-web/security-26] --> | An invalid access policy <!-- ^[smartdocs-web/security-26] --> |
| Raw file the reader may not see | 404, as for a missing file <!-- ^[smartdocs-web/security-26] --> | A restricted image <!-- ^[smartdocs-web/security-26] --> |

The status page carries no protected title, text or navigation. <!-- ^[smartdocs-web/security-26] --> With the site default requirement set to `authenticated`, every signed-out page request gets the sign-in answer without a page lookup. <!-- ^[smartdocs-web/security-26,smartdocs-authorization/security-route-guard-disclosure] -->

Restricted raw files are marked for the browser not to store. Rendered pages are marked private and must be checked again before reuse. <!-- ^[smartdocs-web/security-27] --> `metadata.yml` files aren't served as content. <!-- ^[smartdocs-content/security-metadata-not-served] --> The configured brand logo is public by design, even if its file sits in a restricted space, so choose an image that everyone may see. <!-- ^[smartdocs-web/security-44] -->

### Listing flags don't restrict access

`publish: false`, `draft: true`, hidden navigation settings and names starting with `_` or `.` **don't restrict access**. They control what is listed and indexed. <!-- ^[smartdocs-web/security-listing-flags] --> Put content that needs protection in a space with an access requirement. <!-- ^[smartdocs-web/security-listing-flags] -->

### Who may publish

SmartDocs trusts the content it publishes, so give publishing rights only to people you trust. <!-- ^[smartdocs-web-shared/security-raw-markup-output] -->

### SmartDocs Desktop

In SmartDocs Desktop, the viewer you run on your own computer, access rules are off by default. Started with `--rbacenabled true`, it previews what a signed-out reader sees, then applies your own roles after you sign in. <!-- ^[smartdocs-authorization/security-desktop-rbac-default,smartdocs-authorization/security-desktop-reader-preview] --> It is a preview filter and doesn't protect the underlying local files. <!-- ^[smartdocs-web/security-desktop-sign-in] -->

## 🧰 What you set

Values for a deployed site are set at deployment. In the table, keys that start with a dot belong under `Site:Authorization`.

| Setting | What to set | Example |
|---|---|---|
| `AzureAd:ClientId` | The sign-in registration's identifier, to turn sign-in on <!-- ^[smartdocs-web/security-02,smartdocs-web/security-secret-settings] --> | `<your-client-id>` |
| `.DefaultRequirement` | Empty (the default) or `authenticated` <!-- ^[smartdocs-web/security-default-visibility] --> | `authenticated` |
| `.AutoRedirectToSignIn` | Off by default; on sends page requests straight to sign-in <!-- ^[smartdocs-web/security-sign-in-entry] --> | `true` |
| `.SessionLifetime` | A positive duration; eight hours by default <!-- ^[smartdocs-authorization/configuration-session-lifetime] --> | `04:00:00` |
| `Site:InvalidateApiKey` | Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[smartdocs-web/security-06] --> | `<random-secret>` |
| `.RoleProvider:Assembly` and `.RoleProvider:Type` | The role provider module and its class; leave `Assembly` blank to use token roles <!-- ^[smartdocs-authorization/configuration-role-provider-module-path,smartdocs-authorization/configuration-role-provider-module-type] --> | See below the table |
| <code>.RoleProvider:<wbr>DegradedSessionLifetime</code> | The shorter session after a failed role lookup; five minutes by default, never longer than the session lifetime <!-- ^[smartdocs-authorization/configuration-role-provider-degraded-lifetime] --> | `00:02:00` |

For example, the role provider `Assembly` can be `plugins/sample/SampleRoleProvider.dll` and its `Type` can be `SampleRoleProvider.SampleModule`. <!-- ^[smartdocs-authorization/configuration-role-provider-module-path,smartdocs-authorization/configuration-role-provider-module-type] -->

In deployment configuration, each space can also set `Access` (its floor), `AccessFileRequired` and `RoleScope` under `Site:Spaces:{index}`, for example `Site:Spaces:0:AccessFileRequired`. The root `metadata.yml` fills a blank `Access` or `RoleScope`, and either place can turn the required-policy flag on. Content therefore can't lower a deployment's requirement. <!-- ^[smartdocs-web/configuration-space-composition,smartdocs-web/security-storage-ownership] --> In the metadata file, the keys look like this.

```yaml
schema: smartdocs-metadata/v1
space:
  access: authenticated
  access-file-required: true
  role-scope: product-a
```

| Key under `space` | Meaning | Example |
|---|---|---|
| `access` | The space floor: empty or `authenticated` <!-- ^[smartdocs-content/security-space-access-keys] --> | `authenticated` |
| `access-file-required` | Hide the space when it has no `access` section <!-- ^[smartdocs-content/security-space-access-keys,smartdocs-content/security-access-fail-closed] --> | `true` |
| `role-scope` | Which scoped role assignments apply here <!-- ^[smartdocs-content/security-space-access-keys] --> | `product-a` |

A changed policy applies when the host is notified of it. <!-- ^[smartdocs-authorization/security-policy-freshness] --> With blob storage, the host also checks the publication's revision on requests, so a published change applies even if the notification is lost. <!-- ^[smartdocs-web/code-cache-blob-revision-check,smartdocs-web/code-cache-keys] --> A folder space with file watching on picks up a saved change itself. <!-- ^[smartdocs-web/code-nav-file-watcher] --> Otherwise the cached policy lasts up to its age limit, 31 days in the committed settings. <!-- ^[smartdocs-authorization/security-policy-freshness] -->

## 🔎 What has been observed

Unless a date is given, the sections above describe what the source code declares. These recorded runs show narrower results.

| Date and place | What was recorded | What it doesn't show |
|---|---|---|
| 2 November 2026, local host with sample content and one test account | The reader-access scenarios were recorded as passing, including hidden spaces, broken policies and session expiry. <!-- ^[smartdocs-web/security-34,smartdocs-web/security-39,smartdocs-web/security-38] --> | Behaviour on a deployed host, or with the current policy file, which has since replaced the one used in the run <!-- ^[smartdocs-web/security-34,smartdocs-web/security-39] --> |
| 2 November 2026, deployed host | Public content was readable signed out, an internal space wasn't, and sign-in reached the identity provider. <!-- ^[smartdocs-web/security-deployed-anonymous-run] --> | Signed-in role access, or the current source <!-- ^[smartdocs-web/security-deployed-anonymous-run] --> |

After you deploy, check your own site with accounts that should and shouldn't have access.

## 🔗 Related

- [Security posture](01-security-posture.md)
- [Authentication and access](../03.00-architecture/08-authentication-and-access.md): the parts and flows behind these controls
- [Access policy schema](../06.00-reference/07-access-file-schema.md): every access key and its values
- [Controlling who reads content](../04.00-use-cases/07-controlling-access.md): the author's task, step by step

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.10-doc-security-model@3.1.1"
  evidence:
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
