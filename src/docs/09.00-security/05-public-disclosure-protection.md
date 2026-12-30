---
title: "Public disclosure protection"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, security]
description: "How restricted material is kept out of public content, which gates stand before publication and what authors and operators do."
source_sets: [settings-sources, pipeline-definition, domain-model]
---

# Public disclosure protection

Keeping restricted material out of public content starts with what authors commit: this repository keeps private environment detail in a separate private companion, and publication sends the committed source folder to the site. <!-- ^[smartdocs-content/security-classification-declaration,smartdocs-content/security-publication-copies-tree] --> This page shows the gates before publication and what you do at each one.

## 📚 Table of contents

- [🎯 Questions this page answers](#questions-this-page-answers)
- [🚦 Gates before publication](#gates-before-publication)
- [🧰 What each control covers](#what-each-control-covers)
- [📄 After publication](#after-publication)
- [🔎 What has been observed](#what-has-been-observed)
- [🔗 Related](#related)

## 🎯 Questions this page answers

| Question | Short answer | Example |
|---|---|---|
| What gets published? | The source folder, apart from build folders and reserved publication folders. <!-- ^[smartdocs-content/security-publication-copies-tree] --> | Everything under `src/docs` in this repository <!-- ^[smartdocs-content/devops-content-staging] --> |
| Does `publish: false` keep a page private? | No. It affects what is listed and indexed, not who may read. <!-- ^[smartdocs-web/security-listing-flags] --> | A restricted space with an access requirement does protect it. <!-- ^[smartdocs-web/security-listing-flags] --> |
| Who decides that text is safe to publish? | The people who write and merge it. <!-- ^[smartdocs-content/devops-disclosure-pipeline-side] --> | A reviewer reads the change before merging. |

**Treat everything you put in the source folder as published content.** <!-- ^[smartdocs-content/security-publication-copies-tree] -->

## 🚦 Gates before publication

In this repository, a change passes these points on the way to the site: the writing rules, Git's ignore rules, the merge to the main branch and the metadata check in the publication workflow. <!-- ^[smartdocs-content/security-classification-declaration,smartdocs-content/security-internal-files-ignored,smartdocs-content/security-publication-validation] --> The writing rules ask authors to keep restricted values out, the ignore rules are a backstop for private files, and the metadata check covers metadata files. <!-- ^[smartdocs-content/security-internal-files-ignored,smartdocs-content/devops-metadata-gate] -->

```mermaid
flowchart TB
    A["<i class='bi bi-person'></i> Author writes public-safe text"]
    I["<i class='bi bi-patch-check'></i> Ignore rules as a backstop"]
    M["<i class='bi bi-github'></i> Merge to the main branch"]
    V["<i class='bi bi-patch-check'></i> Metadata check"]
    S[("<i class='bi bi-cloud'></i> Published content store")]

    A -->|"commits"| I
    I -->|"is pushed and merged"| M
    M -->|"starts publication"| V
    V -->|"allows upload"| S
```

*Writing rules and ignore rules act before the commit, and the metadata check acts before the upload.*

## 🧰 What each control covers

| Control | What it covers | What you do | Example |
|---|---|---|---|
| Declared classification | The repository's root `metadata.yml` declares it public, names a private companion for internal material and lists values allowed to be public. <!-- ^[smartdocs-content/security-classification-declaration] --> | Declare your own repository's visibility and write to match it. | Name a resource by its role, such as "content storage". |
| Git ignore rules | Internal companion files, internal folders, signing key archives and environment files are excluded from commits as a backstop behind the writing rule. <!-- ^[smartdocs-web/security-repository-exclusions,smartdocs-content/security-internal-files-ignored] --> | Keep private detail in the private repository from the first draft. | A file ending in `.internal.md` <!-- ^[smartdocs-content/security-internal-files-ignored] --> |
| Metadata check | Before cloud sign-in and upload, the publication workflow validates the staged metadata files and stops on a problem, including a space that requires an access policy and has none. It checks metadata, so review article text yourself. <!-- ^[smartdocs-web/security-50,smartdocs-content/devops-metadata-gate] --> | Set `access-file-required: true` on every space that must be restricted. <!-- ^[smartdocs-content/security-access-misspelled-section] --> | A retired metadata file name stops publication. <!-- ^[smartdocs-web/security-50] --> |
| Release packaging | When release publication is enabled, a web build release is packaged before environment settings are added and is refused if they are present. The Desktop publish leaves out environment-specific settings files. <!-- ^[smartdocs-web/security-release-contents] --> | Keep environment settings outside the public project. | A settings file named for an environment <!-- ^[smartdocs-web/security-release-contents] --> |
| Log masking | The deployment and publication workflows mask named values from the private settings in run logs. <!-- ^[smartdocs-web/security-19] --> | Mask any other value you add to a workflow. | The storage account name <!-- ^[smartdocs-web/security-19] --> |

SmartDocs trusts the content it publishes, so give publishing rights only to people you trust. <!-- ^[smartdocs-web-shared/security-raw-markup-output] --> Require a review on the branch whose pushes publish content.

## 📄 After publication

A published space can still be restricted by an access requirement. The controls below apply on the site.

| Behavior | What it means | What you do | Example |
|---|---|---|---|
| Space access rule | Pages, files, menus, search and live updates follow the same visibility rule. <!-- ^[smartdocs-authorization/security-surface-filtering] --> | Put restricted material in a space with a requirement. | `requires: [authenticated]` <!-- ^[smartdocs-content/security-access-example] --> |
| Metadata files stay private | `metadata.yml` and retired metadata file names aren't served as content. <!-- ^[smartdocs-content/security-metadata-not-served] --> | Keep access policy in `metadata.yml`. | A request for the file doesn't return it. <!-- ^[smartdocs-content/security-metadata-not-served] --> |
| Listing flags | `publish: false`, `draft: true`, hidden navigation settings and names starting with `_` or `.` **don't restrict access**. <!-- ^[smartdocs-web/security-listing-flags] --> | Use them to tidy menus, never to protect content. | A draft article with `draft: true` <!-- ^[smartdocs-web/security-listing-flags] --> |
| Public brand logo | The configured logo is served to everyone, even from a restricted space. <!-- ^[smartdocs-web/security-44] --> | Choose an image that everyone may see. | `Site:Branding:LogoPath` <!-- ^[smartdocs-web/security-44] --> |

For the full access rules, see [Authentication and access control](02-authentication-and-access-control.md#content-access).

## 🔎 What has been observed

The sections above describe what the repository's files and workflows declare. These dated records show particular results.

| Date and place | What was recorded | What it doesn't show |
|---|---|---|
| 30 December 2026, publication run | Staged metadata validation passed. <!-- ^[metadata-checks/devops-observed-ci-validation] --> | Whether the article text was suitable for publication |
| 2 November 2026, deployed host | Public content was readable signed out and an internal space wasn't. <!-- ^[smartdocs-web/security-deployed-anonymous-run] --> | Signed-in role access, or the current source <!-- ^[smartdocs-web/security-deployed-anonymous-run] --> |

## 🔗 Related

- [Security posture](01-security-posture.md)
- [Authentication and access control](02-authentication-and-access-control.md)
- [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md): the publication stages
- [Controlling who reads content](../04.00-use-cases/07-controlling-access.md): restricting a space

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
