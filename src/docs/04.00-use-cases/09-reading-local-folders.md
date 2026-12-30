---
title: "Reading local folders on the desktop"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, use-cases]
description: "A reader opens a folder of Markdown files on their own computer and reads it as a site."
source_sets: [entry-points, domain-model, deployment-descriptor]
---

# Reading local folders on the desktop

SmartDocs Desktop opens a folder of Markdown files on your computer as a documentation site, and shows your saved edits without a restart. <!-- ^[smartdocs-web/code-desktop-target-folder,smartdocs-web/code-desktop-host-configuration,smartdocs-web/code-nav-article-changed] -->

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

- **Actors**: a reader working with files on their own computer <!-- ^[smartdocs-web/code-desktop-target-folder] -->
- **Group**: Reading <!-- ^[smartdocs-web/code-desktop-target-folder] -->
- **Priority**: P1, it has its own installer and folder menu commands <!-- ^[desktop-installer/code-scope-platform,desktop-installer/code-context-menu] -->
- **Outcome**: the folder is readable as a site, and saved edits show in the open window <!-- ^[smartdocs-web/code-desktop-window,smartdocs-web/code-desktop-host-configuration,smartdocs-web/code-nav-article-changed] -->
- **Components**: the installer adds the folder commands, the SmartDocs host runs on your computer, and Microsoft Edge shows the window <!-- ^[desktop-installer/code-context-menu,smartdocs-web/code-desktop-host-configuration,smartdocs-web/code-desktop-window] -->

## ✅ Preconditions

- Microsoft Edge is installed. <!-- ^[smartdocs-web/code-desktop-window] -->
- To use the installer: Windows build 22000 or later on an x64-compatible processor. It installs for your user account and needs no elevation. <!-- ^[desktop-installer/code-scope-platform] -->
- The folder is on a local drive. A drive root, a network path or a linked folder is refused. <!-- ^[smartdocs-web/code-desktop-target-folder] -->

## 🔬 Flow

Use the folder menu if you installed SmartDocs Desktop. Use the command line if you start the host yourself. <!-- ^[desktop-installer/code-context-menu,smartdocs-web/code-desktop-launch-switches] -->

### From the folder menu

| Step | Action | Expected result | Screen |
|---|---|---|---|
| 1 | Right-click a folder, select **Show more options**, then **Open in SmartDocs**. <!-- ^[desktop-installer/code-context-menu] --> | An app window opens on the folder. <!-- ^[smartdocs-web/code-desktop-window] --> | [Viewer](#visual-walkthrough) |
| 2 | Read, and move around with the navigation tree. <!-- ^[smartdocs-web-client/code-16] --> | The folder is shown as one space, named after the folder unless its `metadata.yml` sets `space.title`. <!-- ^[smartdocs-web/code-desktop-target-folder,smartdocs-content/data-key-space-presentation] --> | [Viewer](#visual-walkthrough) |
| 3 | Edit a Markdown file in your editor and save it. <!-- ^[smartdocs-web/code-nav-file-watcher] --> | The open article changes by itself. <!-- ^[smartdocs-web/code-nav-article-changed,smartdocs-web-client/code-article-live-refresh] --> | [Viewer](#visual-walkthrough) |
| 4 | Close the window. <!-- ^[smartdocs-web/code-desktop-window] --> | The host stops. <!-- ^[smartdocs-web/code-desktop-window] --> | No new screen |

### From the command line

| Step | Action | Expected result | Command |
|---|---|---|---|
| 1 | In PowerShell, from the installation folder, run the program with `--desktop` and a folder. <!-- ^[smartdocs-web/code-desktop-launch-switches,desktop-installer/code-context-menu] --> | An app window opens on the folder, and editing works as above. <!-- ^[smartdocs-web/code-desktop-window,smartdocs-web/code-desktop-host-configuration] --> | `.\Diginsight.SmartDocs.Web.exe --desktop <folder>` <!-- ^[smartdocs-web/code-desktop-launch-switches] --> |

## 📷 Visual walkthrough

On a local run, a sample handbook was open while one of its files was edited and saved. Look at the new sentence (1) in the article. **All files** in the top bar means access rules are off. <!-- ^[smartdocs-web/code-nav-file-watcher,smartdocs-web-client/code-desktop-signin] -->

![SmartDocs Desktop showing a sample handbook with the newly saved sentence outlined](./images/sl-desktop-refresh.png)
<!-- capture: slot=sl-desktop-refresh; asset=images/sl-desktop-refresh.png; date=2026-12-30 -->

*The [Desktop viewer](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs) after a file was saved (as of 30/12/2026).*

## 🔀 Alternate and failure paths

| Situation | What happens |
|---|---|
| The folder holds one `default.spaces` or `default.smartdocs-spaces` file | The viewer opens the collection that the file describes. <!-- ^[smartdocs-web/code-desktop-target-folder] --> |
| The folder holds several such files | Opening fails; open the file you want instead. <!-- ^[smartdocs-web/code-desktop-target-folder,smartdocs-web/code-desktop-collections] --> |
| The launch is invalid | The error is printed and, on Windows, shown in a message box. <!-- ^[smartdocs-web/code-desktop-launch-switches] --> |

## 🔧 Configuration notes

A collection file (`.spaces` or `.smartdocs-spaces`) opens from one to 32 folders as separate spaces. <!-- ^[smartdocs-web/code-desktop-collections] --> Right-clicking one offers the same **Open in SmartDocs** command under **Show more options**. <!-- ^[desktop-installer/code-context-menu] -->

The viewer watches the folders it opens and skips linked files and folders. It listens only on your own computer and doesn't export telemetry. <!-- ^[smartdocs-web/code-desktop-host-configuration] -->

The second folder command, **Open in SmartDocs (RBAC enabled)**, turns on role-based access control (RBAC) to [preview restrictions](07-controlling-access.md). <!-- ^[desktop-installer/code-context-menu] -->

## 🧪 What proves it

The figure above shows one saved edit on a local run. <!-- ^[smartdocs-web-client/code-article-live-refresh] --> The installer build also installs, checks the registrations and uninstalls on a test runner; that check doesn't cover reading or refreshing. <!-- ^[desktop-installer/code-installer-check] -->

## 🔗 Related

- [Desktop installation](../05.00-infrastructure/04-desktop-installation.md) — get SmartDocs Desktop
- [Desktop viewer](../03.00-architecture/09-desktop-viewer.md) — how it works
- [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md) — what to do when the viewer misbehaves
- [Seeing changes as they happen](08-seeing-live-changes.md) — the same updates on a hosted site

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.60-doc-use-case@3.0.0"
  evidence:
    - {dossier: "_evidence/desktop-installer/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
