---
title: "Controlling who reads content"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, use-cases]
description: "An author restricts a space to the right readers and previews what a signed-out reader sees."
source_sets: [entry-points, domain-model, authn-authz-surface]
---

# Controlling who reads content

You can limit a space (a set of content with its own address) to signed-in readers, or to readers with certain roles, and preview the result on your own computer. <!-- ^[smartdocs-content/security-access-requires,smartdocs-content/security-access-roles,smartdocs-authorization/security-desktop-reader-preview] -->

## 📚 Table of contents

- [🎯 Goal](#goal)
- [✅ Preconditions](#preconditions)
- [🔬 Flow](#flow)
- [📷 Visual walkthrough](#visual-walkthrough)
- [🔀 Alternate and failure paths](#alternate-and-failure-paths)
- [🔧 Configuration notes](#configuration-notes)
- [🧪 What proves it](#what-proves-it)
- [🔗 Related](#related)

## 🎯 Goal

- **Actors**: an author <!-- ^[smartdocs-content/security-access-carrier] -->
- **Group**: Authoring <!-- ^[smartdocs-content/security-access-carrier] -->
- **Priority**: P1, access rules apply to pages, navigation, search and live updates <!-- ^[smartdocs-authorization/security-surface-filtering] -->
- **Outcome**: only readers who meet the space's requirements see it on the SmartDocs host <!-- ^[smartdocs-authorization/security-permission-evaluation,smartdocs-authorization/security-surface-filtering] -->
- **Components**: the content files hold the policy, the SmartDocs host applies it, and SmartDocs Desktop previews it <!-- ^[smartdocs-content/security-access-carrier,smartdocs-authorization/security-surface-filtering,smartdocs-authorization/security-desktop-reader-preview] -->

## ✅ Preconditions

- You can edit the `metadata.yml` file at the root of the space. <!-- ^[smartdocs-content/security-access-carrier] -->
- Reader sign-in is turned on for the hosted site. Without it every reader is anonymous, so restricted content stays hidden from everyone. <!-- ^[smartdocs-authorization/security-sign-in-enablement] -->
- For the preview, you have SmartDocs Desktop and a local copy of the content. <!-- ^[smartdocs-web/code-desktop-launch-switches] -->

SmartDocs trusts the content it publishes, so give publishing rights only to people you trust. <!-- ^[smartdocs-content/security-publication-copies-tree,smartdocs-content/security-publication-validation] -->

## 🔬 Flow

The policy is the `access` section of the space's root `metadata.yml`, a YAML (YAML Ain't Markup Language) file. It applies to the whole space, not to one folder or article. <!-- ^[smartdocs-content/security-access-carrier,smartdocs-content/security-restriction-granularity] -->

| Step | Action | Expected result | Screen |
|---|---|---|---|
| 1 | Declare the permissions your space uses. <!-- ^[smartdocs-content/security-access-permissions] --> | Each name can be used by the other two keys. <!-- ^[smartdocs-content/security-access-permissions] --> | No new screen |
| 2 | List under `requires` what a reader needs. <!-- ^[smartdocs-content/security-access-requires] --> | A reader needs all of them to see the space. <!-- ^[smartdocs-content/security-access-requires] --> | No new screen |
| 3 | Under `roles`, say which permissions each role gets. <!-- ^[smartdocs-content/security-access-roles] --> | A reader's roles combine, in this space only. <!-- ^[smartdocs-content/security-access-roles] --> | No new screen |
| 4 | Preview a local copy: right-click its folder, select **Show more options**, then **Open in SmartDocs (RBAC enabled)**, where RBAC means role-based access control. <!-- ^[desktop-installer/code-context-menu] --> | The viewer shows what a signed-out reader sees, with a **Sign in** button. <!-- ^[smartdocs-authorization/security-desktop-reader-preview,smartdocs-web-client/code-desktop-signin] --> | [Preview](#visual-walkthrough) |
| 5 | Publish the change the same way as any content change. <!-- ^[smartdocs-content/security-publication-validation] --> | The metadata is checked before upload, and a problem stops the publication. <!-- ^[smartdocs-content/security-publication-validation] --> | No new screen |

For example, this file lets only readers with the `Reader` role see the space: <!-- ^[smartdocs-content/security-access-example,smartdocs-content/data-key-access-roles] -->

```yaml
schema: smartdocs-metadata/v1
access:
  permissions:
    Read: Read documentation
  requires: [Read]
  roles:
    Reader: [Read]
```

To ask only for sign-in, use `requires: [authenticated]`. The name `authenticated` means any signed-in reader and needs no declaration. <!-- ^[smartdocs-content/security-access-example,smartdocs-content/security-access-requires] -->

On the hosted site, a signed-out reader who opens a page that needs access is told to sign in. <!-- ^[smartdocs-web/code-route-page-guard,smartdocs-web/code-route-status-page] --> A signed-in reader without the needed permission is refused. <!-- ^[smartdocs-web/code-route-page-guard] -->

## 📷 Visual walkthrough

The preview below comes from a local run of SmartDocs Desktop over sample content with three spaces, one of which needs sign-in. Look at the **Sign in** button (1) and the two spaces a signed-out reader sees (2). <!-- ^[smartdocs-authorization/security-desktop-reader-preview,smartdocs-web-client/code-desktop-signin] -->

![SmartDocs Desktop with a Sign in button and two of three sample spaces listed for a signed-out reader](./images/sl-desktop-reader-access.png)
<!-- capture: slot=sl-desktop-reader-access; asset=images/sl-desktop-reader-access.png; date=2026-12-30 -->

*The [reader access preview](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Access.cs) for a signed-out reader (as of 30/12/2026).*

The preview filters what the viewer shows. It doesn't protect the files on your computer. <!-- ^[smartdocs-authorization/security-desktop-reader-preview] --> Requirements added in the hosted site's settings aren't previewed. <!-- ^[smartdocs-web/configuration-precedence-desktop,smartdocs-authorization/security-space-policy-settings] -->

## 🔀 Alternate and failure paths

| Situation | What happens |
|---|---|
| The root metadata is invalid or unreadable | The space is hidden. <!-- ^[smartdocs-content/security-access-fail-closed] --> |
| The `access` section name is misspelled | It adds no restriction. Set `access-file-required: true` under `space` to hide the space when no valid policy exists. <!-- ^[smartdocs-content/security-access-misspelled-section] --> |
| An unknown key appears inside `access` | The file is invalid, so check it before publishing. <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> |
| You mark an article `publish: false` or `draft: true` | This isn't access control. Don't rely on it to protect content. <!-- ^[smartdocs-content/security-publish-flag-not-access] --> |
| Sign-in fails in the preview | The viewer reports an error and you stay signed out. <!-- ^[smartdocs-authorization/security-desktop-sign-in-failure] --> |

## 🔧 Configuration notes

- Permission and role names start with a letter, then use letters, digits, `.`, `-` or `_`; letter case doesn't matter. <!-- ^[smartdocs-content/security-access-names] -->
- The site's configuration can add requirements. The space's file can add to them but never remove one. <!-- ^[smartdocs-content/security-restriction-granularity] -->
- A changed policy applies once the host refreshes its saved copy of the file. <!-- ^[smartdocs-authorization/security-policy-freshness] -->
- A reader keeps the roles received at sign-in until that session ends. <!-- ^[smartdocs-authorization/security-session-lifetime] -->
- Signing in within the preview needs desktop sign-in settings, which the public base settings file doesn't include. The signed-out preview needs none. <!-- ^[smartdocs-web/configuration-desktop-signin-keys,smartdocs-authorization/security-desktop-reader-preview] -->

## 🧪 What proves it

The figure above shows the signed-out preview on a local run. <!-- ^[smartdocs-authorization/security-desktop-reader-preview] --> It is a preview of the rules, not a test of a deployed site. <!-- ^[smartdocs-authorization/security-desktop-reader-preview] -->

## 🔗 Related

- [Access policy schema](../06.00-reference/07-access-file-schema.md) — every key of the policy
- [Authentication and access](../03.00-architecture/08-authentication-and-access.md) — how the host decides what a reader sees
- [Publishing content](03-publishing-content.md) — how your change reaches readers
- [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md) — what to do when a page shows a status page

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.60-doc-use-case@3.0.0"
  evidence:
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
