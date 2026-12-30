---
title: "Desktop installation"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, infrastructure]
description: "What SmartDocs Desktop needs, what setup puts on a Windows machine, and how to update, repair and remove it."
source_sets: [infrastructure-definition, deployment-descriptor, settings-sources]
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.40-doc-infrastructure-environment@1.5.0"
  evidence:
    - {dossier: "_evidence/desktop-installer/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Desktop installation

SmartDocs Desktop is a viewer for Markdown folders on your own Windows machine. This page tells you what you need to install it, what setup changes, and how to update, repair and remove it.

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [🧭 Kind and deployment state](#kind-and-deployment-state)
- [💻 Supported systems and prerequisites](#supported-systems-and-prerequisites)
- [📦 Installer and package](#installer-and-package)
- [🗺️ What lands on your machine](#what-lands-on-your-machine)
- [🚀 First run](#first-run)
- [⚙️ Configuration selection](#configuration-selection)
- [🔄 Update, repair and removal](#update-repair-and-removal)
- [🔐 Access and restrictions](#access-and-restrictions)
- [🔗 Relationships](#relationships)
- [🧾 Provenance](#provenance)
- [🔗 Related](#related)

## 🎯 Purpose

The installer packages the SmartDocs host in its viewer mode for one Windows user. <!-- ^[code-scope-platform,configuration-launch-arguments] --> You can then open a folder, or a collection file that lists several folders, from File Explorer. <!-- ^[code-context-menu,configuration-collection-settings] -->

## 🧭 Kind and deployment state

This is a user-machine deployment. On 30 December 2026 the public repository listed releases 0.1.5, 0.9.0 and 0.9.1, each with one setup file. <!-- ^[devops-releases-observed] -->

The installer behaviour below is what the installer script and workflow declare at commit `5f1ba91`. <!-- ^[code-scope-platform,devops-pipeline] --> The workflow at that commit is newer than the one that built release 0.9.1 (commit `5303598`) and has no listed run. <!-- ^[devops-definition-unrun] -->

## 💻 Supported systems and prerequisites

| Requirement | Value | Example or note |
|---|---|---|
| Windows | Build 22000 or later <!-- ^[code-scope-platform] --> | A machine on an earlier build doesn't qualify <!-- ^[code-scope-platform] --> |
| Processor | x64-compatible <!-- ^[code-scope-platform] --> | The published build targets `win-x64` <!-- ^[configuration-build-workflow] --> |
| Rights | A standard user account is enough <!-- ^[configuration-setup-directives] --> | Installs for the current user only <!-- ^[code-scope-platform] --> |
| Browser | Microsoft Edge <!-- ^[configuration-runtime-writes] --> | The viewer starts it to show content <!-- ^[configuration-runtime-writes] --> |

Make sure Microsoft Edge is installed before you start the viewer. <!-- ^[configuration-runtime-writes] --> The application is published self-contained. <!-- ^[configuration-build-workflow] -->

## 📦 Installer and package

Download the setup file from the repository's [releases page](https://github.com/diginsight/smartdocs/releases). The workflow attaches one file per release, named like `SmartDocs-Desktop-0.9.1-win-x64-Setup.exe`. <!-- ^[devops-release-assets] -->

The workflow signs the setup file with a self-signed certificate. <!-- ^[code-release-signing] --> Because the certificate is self-signed, Windows may warn about an unknown publisher. <!-- ^[code-signature-limits] --> A valid signature can show that the file hasn't changed since it was signed with the matching key. <!-- ^[code-signature-limits] --> To check a signature, follow the [installer README](https://github.com/diginsight/smartdocs/blob/main/devops/client/README.md#build-and-release). How a release is produced is described in [Desktop build and release](../10.00-devops/06-desktop-build-and-release.md).

## 🗺️ What lands on your machine

Setup copies the application files and an icon into one folder, then adds File Explorer commands and a file type for the current user. <!-- ^[code-payload,code-file-types,code-context-menu] --> When the viewer runs, it creates a temporary browser profile and deletes it when you close the viewer. <!-- ^[configuration-runtime-writes] -->

```mermaid
flowchart TB
    Setup["<i class='bi bi-box-seam'></i> Setup file"] -->|"copies files"| Folder["<i class='bi bi-folder2-open'></i> Install folder"]
    Setup -->|"registers"| Explorer["<i class='bi bi-gear'></i> Explorer commands and file type"]
    Explorer -->|"starts"| Viewer["<i class='bi bi-window'></i> Desktop viewer"]
    Folder -->|"contains"| Viewer
    Viewer -->|"reads"| Content["<i class='bi bi-filetype-md'></i> Your Markdown folders"]
    Viewer -->|"creates and deletes"| Profile["<i class='bi bi-folder2-open'></i> Temporary browser profile"]
```

*Setup adds an install folder and per-user Explorer entries; your content stays where it is.*

| Item | Where or what | Example |
|---|---|---|
| Install folder | `SmartDocs Desktop` under your local programs folder by default <!-- ^[configuration-setup-directives] --> | `%LOCALAPPDATA%\Programs\SmartDocs Desktop` <!-- ^[configuration-setup-directives] --> |
| Commands on folders and collection files | `Open in SmartDocs` and `Open in SmartDocs (RBAC enabled)`; RBAC is role-based access control <!-- ^[code-context-menu] --> | Right-click a folder, then **Show more options** |
| File type | A SmartDocs collection type, offered under **Open with** <!-- ^[code-file-types] --> | `.spaces`, `.smartdocs-spaces` <!-- ^[code-file-types] --> |
| Default handler | Only for `.smartdocs-spaces`, and only if nothing else handles it <!-- ^[configuration-legacy-association] --> | `.spaces` and YAML files keep their handlers <!-- ^[code-file-types] --> |

Setup creates no shortcut and runs nothing after installing. <!-- ^[configuration-setup-directives] --> Start the viewer from the File Explorer commands above.

## 🚀 First run

Right-click a folder of Markdown files, select **Show more options**, then **Open in SmartDocs**. <!-- ^[code-context-menu] --> The image shows a local run on a folder without `index.md` or a README: the first view lists the folder's documents.

![SmartDocs Desktop first view listing the three documents of a folder named Project notes](./images/sl-desktop-firstrun.png)
<!-- capture: slot=sl-desktop-firstrun; asset=images/sl-desktop-firstrun.png; date=2026-12-30 -->

*The first view of a local folder in the [Desktop viewer](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs) (as of 30/12/2026).*

[Open local folders with SmartDocs Desktop](../02.00-getting-started/06-open-local-folders.md) walks through folders and collections.

## ⚙️ Configuration selection

The installed viewer reads only the `appsettings.json` in its install folder and the settings it derives from what you open. <!-- ^[configuration-settings-sources] --> Environment variables, command-line settings and overlay files don't apply. <!-- ^[configuration-settings-sources] -->

| Choice | How to make it | Example |
|---|---|---|
| What to open | A folder or a collection file <!-- ^[configuration-collection-settings] --> | `--desktop <folder>` <!-- ^[configuration-launch-arguments] --> |
| Role filtering, off by default | `--rbacenabled` <!-- ^[configuration-launch-arguments] --> | `--desktop --rbacenabled true <folder>` <!-- ^[configuration-launch-arguments] --> |
| Sign-in | `Desktop:SignIn` keys that you add to `appsettings.json`; the shipped file has none <!-- ^[configuration-signin-settings] --> | `ClientId`, `TenantId`, `Scopes` <!-- ^[configuration-signin-settings] --> |

A role provider can contribute the scopes, in which case you don't have to list them. <!-- ^[configuration-signin-settings] --> See [desktop sign-in settings](../06.00-reference/01-configuration-settings.md#desktop-sign-in) for the format.

## 🔄 Update, repair and removal

You update or repair by running a setup file, and remove the viewer by uninstalling it. <!-- ^[code-repair-update,code-removal] -->

| Task | What to do | What happens |
|---|---|---|
| Update | Download a newer setup file and run it | It uses the same application identity and overwrites the shipped files <!-- ^[code-repair-update] --> |
| Repair | Run setup again | Shipped files are overwritten whatever their version <!-- ^[configuration-installed-files] --> |
| Remove | Uninstall SmartDocs Desktop | The Explorer commands and file type are removed; a `.smartdocs-spaces` default is removed only if it still points to SmartDocs <!-- ^[code-removal] --> |

**Back up `appsettings.json` before you update or repair** if you edited it, for example to add sign-in: setup replaces it. <!-- ^[configuration-upgrade-overwrites-settings] -->

A release is produced when a `desktop-v*` tag is pushed. <!-- ^[devops-triggers] --> The installer's README also describes a local release route. <!-- ^[devops-local-route] -->

## 🔐 Access and restrictions

| Environment or store | Authorized role | Mechanism | Forbidden target or restriction | Evidence |
|---|---|---|---|---|
| Your machine | The current Windows user | Per-user installation without elevation <!-- ^[code-scope-platform] --> | Not offered for Windows builds before 22000 <!-- ^[code-scope-platform] --> | Declared |
| Running viewer | The window that the viewer opened | Loopback address only, with a per-launch cookie <!-- ^[security-desktop-loopback] --> | Requests are checked for the cookie, host and origin <!-- ^[security-desktop-loopback] --> | Declared |

Role filtering changes what the viewer shows. <!-- ^[configuration-launch-arguments] --> It doesn't protect the files, which you can still open in any editor.

## 🔗 Relationships

| From | To | Relationship or protocol | Status |
|---|---|---|---|
| Releases page | Your machine | Deploy: you download and run the setup file <!-- ^[devops-release-assets] --> | Declared |
| Desktop viewer | Your folders | Read, and watch for changes <!-- ^[configuration-settings-overrides] --> | Declared |
| Desktop viewer | Microsoft Edge | Invoke, with sync and background mode off <!-- ^[configuration-runtime-writes] --> | Declared |

## 🧾 Provenance

| Field | Value |
|---|---|
| Evidence type | Declarations, plus a public release listing and a local run |
| Source | `devops/client/smartdocs-desktop.iss`, `.github/workflows/04.BuildSmartDocsDesktop.yml`, host Desktop sources <!-- ^[code-scope-platform,devops-pipeline,configuration-settings-sources] --> |
| Environment or class | Windows user machine <!-- ^[code-scope-platform] --> |
| Observed | 30/12/2026 |
| Reachable | Release listing read on this date; no published setup file was downloaded or run <!-- ^[devops-releases-observed,code-releases-observed] --> |

## 🔗 Related

- [Open local folders with SmartDocs Desktop](../02.00-getting-started/06-open-local-folders.md): use the viewer after installing it
- [Desktop viewer](../03.00-architecture/09-desktop-viewer.md): how the viewer is built
- [Desktop build and release](../10.00-devops/06-desktop-build-and-release.md): how a tag becomes a setup file
- [Access policy schema](../06.00-reference/07-access-file-schema.md): the rules that role filtering applies
