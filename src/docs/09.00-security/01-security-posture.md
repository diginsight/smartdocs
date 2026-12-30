---
title: "Security posture"
author: "Dario Airoldi"
date: "2026-08-18"
categories: [repository-documentation, security]
description: "Eleven security categories for SmartDocs: what each protects, its status, how it is addressed, the evidence and its scope."
source_sets: [authn-authz-surface, transport-and-crypto, secret-references, entry-points, pipeline-definition, settings-sources, composition-root, domain-model]
---

# Security posture

This page shows, category by category, what SmartDocs does to protect a documentation site and what it leaves to you and your platform. Start here, then follow a link to the mechanism you care about.

## 📚 Table of contents

- [📊 At a glance](#at-a-glance)
- [🧰 What you do](#what-you-do)
- [🎯 Scope](#scope)
- [🧭 Limits of this assessment](#limits-of-this-assessment)
- [🔎 What has been observed](#what-has-been-observed)
- [🔗 Related](#related)

## 📊 At a glance

A status is one of four words. It describes how a category is addressed, not how safe a particular site is.

| Status | Meaning | Example |
|---|---|---|
| *Implemented* | SmartDocs has controls for the category in its code or workflows. | Space access rules |
| *Partly implemented* | SmartDocs covers part of the category; you or your platform provide the rest. | Transport is covered; storage encryption is set at deployment. |
| *Relies on the platform* | Hosting, repository or identity services provide the protection; SmartDocs supplies the settings or references. | Keeping secrets |
| *Not established* | There isn't enough evidence to give one of the other statuses. | No category below has this status. |

The table below lists all eleven categories. Each category name links to its detail page.

| Category and purpose | Status | How SmartDocs addresses it | Evidence | Limits |
|---|---|---|---|---|
| [Authentication](02-authentication-and-access-control.md#authentication): know who the reader is. | *Implemented* <!-- ^[smartdocs-web/security-02] --> | Optional sign-in with a work or school identity and a fixed-length session. Example: eight hours by default. <!-- ^[smartdocs-web/security-02,smartdocs-web/security-28] --> | Code; local run with a five-minute session <!-- ^[smartdocs-web/security-28] --> | On once you set the sign-in registration <!-- ^[smartdocs-web/security-sign-in-off] --> |
| [Authorization](02-authentication-and-access-control.md#authorization): decide what a reader may see. | *Implemented* <!-- ^[smartdocs-web/security-24] --> | Each space states what it requires and which roles grant it. Example: `requires: [authenticated]`. <!-- ^[smartdocs-web/security-24,smartdocs-content/security-access-example] --> | Code; local run of access scenarios <!-- ^[smartdocs-web/security-24,smartdocs-web/security-34] --> | Applies to whole spaces; open by default <!-- ^[smartdocs-web/security-default-visibility] --> |
| [Identity](02-authentication-and-access-control.md#identity-and-roles): establish roles and service identities. | *Implemented* <!-- ^[smartdocs-web/security-role-source] --> | Roles come from the sign-in token or a role provider; blob storage is read with an Azure identity. Example: the role `Reader`. <!-- ^[smartdocs-web/security-role-source,smartdocs-web/security-08] --> | Code <!-- ^[smartdocs-web/security-role-source] --> | Roles are fixed at sign-in; a role provider is trusted as part of the deployment. <!-- ^[smartdocs-web/security-41,smartdocs-web/security-role-provider-loading] --> |
| [Content access](02-authentication-and-access-control.md#content-access): apply the decision to everything sent. | *Implemented* <!-- ^[smartdocs-authorization/security-surface-filtering] --> | One visibility rule covers pages, files, menus, search and live updates. Example: a restricted image answers 404. <!-- ^[smartdocs-authorization/security-surface-filtering,smartdocs-web/security-26] --> | Code; local run <!-- ^[smartdocs-authorization/security-surface-filtering,smartdocs-web/security-37] --> | The brand logo is public by design. <!-- ^[smartdocs-web/security-44] --> |
| [Configuration and secrets](03-configuration-secrets-and-data.md#secrets-by-role): keep settings sound and secrets private. | *Relies on the platform* <!-- ^[smartdocs-web/security-secret-settings] --> | Secrets come from hosting settings, repository secrets or private settings files; the host validates key settings at startup. Example: a notification key you set for every hosted site. <!-- ^[smartdocs-web/security-secret-settings,smartdocs-web/security-startup-validation,smartdocs-web/security-06] --> | Settings and code <!-- ^[smartdocs-web/security-secret-settings] --> | Secret storage and rotation are set at deployment. <!-- ^[smartdocs-web/configuration-secret-references] --> |
| [Data protection](03-configuration-secrets-and-data.md#data-protection-controls): protect data in transit, in caches and at rest. | *Partly implemented* <!-- ^[smartdocs-web/security-15,smartdocs-web/security-27] --> | HTTPS (encrypted web traffic) redirection, private caching rules and release integrity checks. Example: restricted raw files aren't to be stored. <!-- ^[smartdocs-web/security-15,smartdocs-web/security-27,smartdocs-web/security-artifact-integrity] --> | Code; reference environments observed <!-- ^[smartdocs-web/security-27,smartdocs-web/environment-docs-storage-observed] --> | Encryption of stored data is set at deployment; integrity records cover immutable releases. <!-- ^[smartdocs-web/security-artifact-integrity] --> |
| [Network](04-supply-chain-deployment-and-logging.md#network): control how requests reach the site. | *Partly implemented* <!-- ^[smartdocs-web/security-15,smartdocs-web/security-search-limits] --> | HTTPS enforcement, request forgery checks and search limits. Example: too many search requests answer 429. <!-- ^[smartdocs-web/security-15,smartdocs-web/security-16,smartdocs-web/security-search-limits] --> | Code; reference environments observed <!-- ^[smartdocs-web/security-16,smartdocs-web/environment-docs-https-observed] --> | Network paths and host names are set at deployment. <!-- ^[smartdocs-web/security-browser-boundary] --> |
| [Dependencies](04-supply-chain-deployment-and-logging.md#from-source-to-release): control what goes into a build. | *Partly implemented* <!-- ^[smartdocs-web/security-lock-files] --> | Lock files, checked upstream downloads and pinned assets. Example: a changed version fails the web build. <!-- ^[smartdocs-web/security-lock-files,smartdocs-web/security-upstream-releases,smartdocs-web/security-pinned-assets,smartdocs-web/devops-locked-restore] --> | Build files and workflows <!-- ^[smartdocs-web/security-lock-files] --> | Covers version selection and download integrity. <!-- ^[smartdocs-web/security-lock-files] --> |
| [Logging and auditing](04-supply-chain-deployment-and-logging.md#logging-and-auditing): see what happened. | *Partly implemented* <!-- ^[smartdocs-web/security-audit-scope] --> | Security events go into application logs. Example: a rejected notification key. <!-- ^[smartdocs-web/security-audit-scope] --> | Code and settings <!-- ^[smartdocs-web/security-logging-defaults] --> | Sign-in records come from your identity provider and platform; retention is set at deployment. <!-- ^[smartdocs-web/security-audit-scope] --> |
| [Deployment](04-supply-chain-deployment-and-logging.md#deployment): release only through a controlled path. | *Implemented* <!-- ^[smartdocs-web/security-pipeline-gates] --> | Federated cloud sign-in, limited permissions, checks before deployment and a self-signed installer. Example: an incomplete settings file stops deployment. <!-- ^[smartdocs-web/security-09,smartdocs-web/security-pipeline-permissions,smartdocs-web/security-pipeline-gates] --> | Workflows; recorded runs <!-- ^[smartdocs-web/security-pipeline-gates,smartdocs-web/devops-run-deploy-20261229] --> | Approval and branch rules are repository settings you choose. <!-- ^[smartdocs-web/devops-27] --> |
| [Public disclosure](05-public-disclosure-protection.md): keep restricted material out of public content. | *Partly implemented* <!-- ^[smartdocs-content/security-publication-validation] --> | Declared classification, Git ignore rules, a metadata check and log masking. Example: files ending in `.internal.md` are ignored. <!-- ^[smartdocs-content/security-classification-declaration,smartdocs-content/security-internal-files-ignored,smartdocs-content/security-publication-validation,smartdocs-web/security-19] --> | Repository files and workflows <!-- ^[smartdocs-web/security-repository-exclusions] --> | The suitability of article text is for authors and reviewers to decide. <!-- ^[smartdocs-content/devops-disclosure-pipeline-side] --> |

## 🧰 What you do

These actions matter for almost every hosted site.

| Action | Why | Example |
|---|---|---|
| Set an access requirement on each restricted space, and require the policy. | A space with no requirement is open when the site default is empty. <!-- ^[smartdocs-web/security-default-visibility,smartdocs-content/security-access-fail-closed] --> | `access-file-required: true` |
| Set a notification key for every hosted site. | Requests to refresh its content must then present it. <!-- ^[smartdocs-web/security-06] --> | `Site:InvalidateApiKey` |
| Give publishing rights only to people you trust. | SmartDocs trusts the content it publishes. <!-- ^[smartdocs-web-shared/security-raw-markup-output] --> | Required review on the publishing branch |
| Limit who can change deployed files, settings and runners. | A role provider runs inside the host and is trusted as part of the deployment. <!-- ^[smartdocs-authorization/security-provider-trust-boundary,smartdocs-web/devops-04] --> | Restricted access to the `plugins` folder <!-- ^[smartdocs-authorization/security-provider-load-path] --> |

## 🎯 Scope

The assessment covers the SmartDocs web host and browser app, shared rendering, the role provider contracts, content metadata, the Desktop installer and this repository's workflows. <!-- ^[smartdocs-web/security-35,desktop-installer/security-signing-stage] --> It rests on source code and settings read on 30 December 2026, plus the dated records below. <!-- ^[smartdocs-web/security-35] --> This is a snapshot of available evidence, not a security audit.

## 🧭 Limits of this assessment

Statuses aren't measured against a security standard: the repository declares no security requirement catalogue. <!-- ^[smartdocs-web/security-01] --> Source code shows what is declared, not how your deployment is set. Platform settings, repository protection rules and identity registrations are chosen at deployment, so check them for your site.

## 🔎 What has been observed

These records are narrower than the statuses above.

| Date and place | What was recorded | What it doesn't show |
|---|---|---|
| 2 November 2026, local host with sample content and one test account | Reader-access scenarios passed, including broken policies and session expiry. <!-- ^[smartdocs-web/security-34,smartdocs-web/security-39,smartdocs-web/security-38] --> | A deployed host, or the current policy file format <!-- ^[smartdocs-web/security-34,smartdocs-web/security-39] --> |
| 2 November 2026, deployed host | Public content was readable signed out, an internal space wasn't, and sign-in reached the identity provider. <!-- ^[smartdocs-web/security-deployed-anonymous-run] --> | Signed-in role access, or the current source <!-- ^[smartdocs-web/security-deployed-anonymous-run] --> |
| 30 December 2026, both reference environments | HTTPS was enforced, and content storage had anonymous and shared-key access off and public network access off. <!-- ^[smartdocs-web/environment-learning-https-observed,smartdocs-web/environment-docs-https-observed,smartdocs-web/environment-learning-storage-observed,smartdocs-web/environment-docs-storage-observed] --> | The settings of your deployment |

## 🔗 Related

- [Authentication and access control](02-authentication-and-access-control.md)
- [Configuration, secrets and data protection](03-configuration-secrets-and-data.md)
- [Supply chain, deployment and logging](04-supply-chain-deployment-and-logging.md)
- [Public disclosure protection](05-public-disclosure-protection.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.20-doc-security-posture@3.2.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/security.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

