---
title: "Desktop installer assets"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, other-components]
description: "The script and certificate that package SmartDocs Desktop for Windows, and what the installer does."
source_sets:
  - entry-points
  - composition-root
---

# Desktop installer assets

These files turn the published SmartDocs host into a Windows setup file for SmartDocs Desktop. Use this page to find them and to know what the setup file changes on your computer. <!-- ^[code-payload,code-context-menu] -->

- **Priority**: 🟡 Tooling <!-- ^[_discovery:component-registry] -->
- **Path**: `devops/client` <!-- ^[_discovery:component-registry] -->
- **Deployed**: yes, as a file attached to GitHub releases <!-- ^[devops-releases-observed] -->

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [⚙️ What it does](#what-it-does)
- [▶️ How it is used](#how-it-is-used)
- [📦 Outputs](#outputs)
- [⚠️ What can go wrong](#what-can-go-wrong)
- [🔗 Dependencies](#dependencies)

## 🎯 Purpose

The component packages and signs SmartDocs Desktop for Windows. <!-- ^[_discovery:component-registry] -->

- **Derived from**: the folder's `README.md`, the installer script and the desktop workflow <!-- ^[_discovery:component-registry] -->

## ⚙️ What it does

The installer script is `devops/client/smartdocs-desktop.iss`, written for Inno Setup. <!-- ^[code-scope-platform] --> The folder also holds the public signing certificate. <!-- ^[devops-script-inputs] -->

Setup installs for the current user only, without elevation, into a `SmartDocs Desktop` folder under that user's local programs folder. <!-- ^[code-scope-platform] --> It adds **Open in SmartDocs** and **Open in SmartDocs (RBAC enabled)** to the menu of folders, `.spaces` files, and `.smartdocs-spaces` files; role-based access control (RBAC) is off with the first command. <!-- ^[code-context-menu] --> It registers a collection file type under **Open with**, and becomes the default for `.smartdocs-spaces` only if nothing else handles it. <!-- ^[code-file-types] --> It creates no shortcuts. <!-- ^[code-payload] --> [Desktop installation](../05.00-infrastructure/04-desktop-installation.md) lists what lands on your machine.

`package.json` and `mermaid.js` in the same folder rebuild the bundled Mermaid diagram script; after changing them, run these commands and commit the result: <!-- ^[devops-desktop-client-bundle] -->

```powershell
npm ci --prefix devops\client
npm run build:mermaid --prefix devops\client
```

## ▶️ How it is used

These are the entry points: two start a build, and the last is what the installed menu command runs. <!-- ^[devops-triggers,code-context-menu] -->

| Command or action | Use it when | Result |
|---|---|---|
| Run **Build SmartDocs Desktop** by hand in GitHub Actions, with a version such as `0.1.0` <!-- ^[devops-triggers] --> | You want a test build <!-- ^[devops-jobs] --> | An unsigned setup file as a run artifact; no release <!-- ^[devops-jobs,devops-release-assets] --> |
| Push a tag such as `desktop-v0.9.1` <!-- ^[devops-triggers] --> | You release a new version <!-- ^[devops-pipeline] --> | A signed setup file on a GitHub release <!-- ^[devops-pipeline,code-release-signing] --> |
| `Diginsight.SmartDocs.Web.exe --desktop <folder>` in the install folder <!-- ^[code-context-menu] --> | You want what **Open in SmartDocs** runs <!-- ^[code-context-menu] --> | The viewer opens that folder <!-- ^[code-context-menu] --> |

## 📦 Outputs

On the releases page, shown here with the publisher's avatar redacted, look for the setup file (1) under **Assets**. It's the installer to download; the source code archives aren't installers. <!-- ^[devops-release-assets] -->

![A GitHub release page listing the SmartDocs Desktop installer among its assets](./images/sl-desktop-release.png)
<!-- capture: slot=sl-desktop-release; asset=images/sl-desktop-release.png; date=2026-12-30 -->

*A [Desktop release](https://github.com/diginsight/smartdocs/releases) and its installer. GitHub (as of 30/12/2026).*

The file is named `SmartDocs-Desktop-{version}-win-x64-Setup.exe`, for example `SmartDocs-Desktop-0.9.1-win-x64-Setup.exe`. <!-- ^[devops-release-assets] -->

## ⚠️ What can go wrong

- **Setup won't fit every computer.** It requires Windows build 22000 or later on an x64-compatible processor. <!-- ^[code-scope-platform] -->
- **The viewer needs Microsoft Edge.** It uses the installed Edge to show content, and setup doesn't check for it, so install Edge first. <!-- ^[configuration-runtime-writes,code-payload] -->
- **The menu command can look missing.** On Windows 11, right-click, select **Show more options**, then **Open in SmartDocs**. <!-- ^[code-context-menu] -->
- **Windows may not know the publisher.** The certificate is self-signed, so expect unknown-publisher warnings. <!-- ^[code-signature-limits] -->
- **Your settings edits can be lost.** Running a later setup overwrites shipped files, including settings files you edited, so keep a copy. <!-- ^[code-repair-update] -->
- **A release can stop part way.** A failed build or signing step prevents publication. <!-- ^[devops-failure-stops] -->

## 🔗 Dependencies

| Depends on | For |
|---|---|
| The published SmartDocs host <!-- ^[code-payload] --> | The files that setup copies <!-- ^[code-payload] --> |
| Inno Setup 6.7.4 <!-- ^[code-build] --> | Compiling the setup file in the workflow <!-- ^[code-build] --> |

- [Desktop build and release](../10.00-devops/06-desktop-build-and-release.md) owns the build checks, signing, and release steps.

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.50-doc-component-minor@1.3.0"
  evidence:
    - {dossier: "_evidence/desktop-installer/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
