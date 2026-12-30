---
title: "Open local folders with SmartDocs Desktop"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, getting-started]
description: "Install SmartDocs Desktop on Windows and read a folder, or a collection of folders, of Markdown files without publishing them."
domain: "local reading"
audience: "Desktop user"
component_id: "desktop-installer"
source_sets: [entry-points, deployment-descriptor, authn-authz-surface]
---

# Open local folders with SmartDocs Desktop

This path is for anyone who wants to read or write Markdown folders on a Windows computer. At the end a folder, or several folders together, opens in a window with a menu, search and live updates, and nothing is uploaded.

## 📚 Table of contents

- [🎯 Newcomer path](#newcomer-path)
- [📋 Prerequisites](#prerequisites)
- [▶️ Steps](#steps)
- [✅ Check the result](#check-the-result)
- [➡️ Next](#next)

## 🎯 Newcomer path

SmartDocs Desktop runs the SmartDocs host on your computer and shows it in a Microsoft Edge app window. Closing the window stops the host. <!-- ^[smartdocs-web/code-desktop-window] --> It reads the files where they are and watches them for changes. <!-- ^[smartdocs-web/code-desktop-host-configuration] -->

**Important:** Filtering in SmartDocs Desktop is a preview of what a reader would see, not protection. It doesn't protect the files on your computer. <!-- ^[smartdocs-authorization/security-desktop-reader-preview] -->

## 📋 Prerequisites

- Windows 11 (build 22000 or later) on an x64-compatible processor. <!-- ^[desktop-installer/code-scope-platform] -->
- Microsoft Edge. <!-- ^[smartdocs-web/code-desktop-window] -->
- A folder of Markdown files on a local drive. Network folders, whole drives and linked folders are refused. <!-- ^[smartdocs-web/code-desktop-target-folder] -->

You don't need administrator rights or a separate .NET installation. <!-- ^[desktop-installer/code-scope-platform,desktop-installer/code-build] -->

## ▶️ Steps

1. **Download the installer.** From [GitHub Releases](https://github.com/diginsight/smartdocs/releases), download `SmartDocs-Desktop-<version>-win-x64-Setup.exe`, the file outlined in the picture. <!-- ^[desktop-installer/devops-release-assets] -->

   ![Release page of SmartDocs Desktop with the installer outlined under Assets](./images/00-download-the-installer.png)

   *The [release page](https://github.com/diginsight/smartdocs/releases), with the installer under Assets (as of 30/12/2026).*

2. **Run it.** The installer is signed with a self-signed certificate, so expect an unknown-publisher warning. <!-- ^[desktop-installer/code-signature-limits] --> Continue only if you trust where the file came from. The [installer guide](https://github.com/diginsight/smartdocs/blob/main/devops/client/README.md) explains how to check the signature. Setup installs for your account only, into `%LOCALAPPDATA%\Programs\SmartDocs Desktop`, and adds no shortcut. <!-- ^[desktop-installer/configuration-setup-directives] -->

   ![Setup window while it installs SmartDocs Desktop](./images/01-run-the-installer.png)

   *[Setup](https://github.com/diginsight/smartdocs/blob/main/devops/client/smartdocs-desktop.iss) copying the files, with the user name hidden (as of 30/12/2026).*

3. **Open a folder.** In File Explorer, right-click the folder, select **Show more options**, then **Open in SmartDocs**. <!-- ^[desktop-installer/code-context-menu] -->

   ![File Explorer menu of a folder with Open in SmartDocs outlined](../03.00-architecture/images/01-right-click-open-in-smartdocs.png)

   *[Open in SmartDocs](https://github.com/diginsight/smartdocs/blob/main/devops/client/smartdocs-desktop.iss) in the menu of a `docs` folder (as of 30/12/2026).*

   A window opens with the folder's menu and page. You can also start the viewer from its installation folder:

   ```powershell
   .\Diginsight.SmartDocs.Web.exe --desktop "D:\Team notes"
   ```

   In the picture, taken on a local run over a sample handbook folder, look at the menu (1) and the article (2). The **All files** badge in the top bar (3), also shown on the status page, means that access rules aren't being applied. <!-- ^[smartdocs-web-client/code-desktop-signin] -->

   ![SmartDocs Desktop in its own window, showing a local folder](./images/sl-desktop-window.png)
   <!-- capture: slot=sl-desktop-window; asset=images/sl-desktop-window.png; date=2026-12-30 -->

   *The [Desktop viewer](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs) on a local folder (as of 30/12/2026).*

4. **Put several folders in one collection.** In the folder that holds them, create a text file named `team.spaces`. Each `root` names a folder, and each `title` names it in the viewer. <!-- ^[smartdocs-web/code-desktop-collections] --> A `root` is either relative to the folder that holds the collection file or a full path on a local drive. <!-- ^[smartdocs-web/code-desktop-collections] -->

   ```yaml
   version: 2
   spaces:
     - root: handbook
       title: Team handbook
     - root: guide
       title: Product guide
   ```

   The folders must be separate, not one inside another. <!-- ^[smartdocs-web/code-desktop-collections] -->

5. **Open the collection.** Right-click `team.spaces`, select **Show more options**, then **Open in SmartDocs**. <!-- ^[desktop-installer/code-context-menu] --> From the installation folder, the command form is:

   ```powershell
   .\Diginsight.SmartDocs.Web.exe --desktop "D:\Team notes\team.spaces"
   ```

   In the picture, taken on a local run with a sample collection of two spaces, the space switcher (1) moves between them, and the page lists both. <!-- ^[smartdocs-web-client/code-space-switcher] -->

   ![Desktop viewer showing a collection of two spaces](./images/sl-desktop-collection.png)
   <!-- capture: slot=sl-desktop-collection; asset=images/sl-desktop-collection.png; date=2026-12-30 -->

   *The [space switcher](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/SpaceSwitcher.razor) over a collection (as of 30/12/2026).*

6. **Write with the viewer open.** Edit a file in any editor and save it. The viewer watches the folder and updates the open page, so you read the result while you write, and nothing is compiled. <!-- ^[smartdocs-web/code-desktop-host-configuration,smartdocs-web-client/code-hub-events,smartdocs-web/code-render-on-demand] -->

   In the picture, from a local run, the outlined sentence (1) was saved a moment before, and the open page already shows it.

   ![SmartDocs Desktop showing a sample handbook with the newly saved sentence outlined](../04.00-use-cases/images/sl-desktop-refresh.png)

   *The [Desktop viewer](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs) after a saved edit (as of 30/12/2026).*

To preview access rules, choose **Open in SmartDocs (RBAC enabled)** from **Show more options** instead, where RBAC means role-based access control. You start signed out, and after sign-in the viewer applies your roles. <!-- ^[desktop-installer/code-context-menu,smartdocs-authorization/security-desktop-reader-preview] --> Sign-in needs [desktop sign-in settings](../06.00-reference/01-configuration-settings.md#desktop-sign-in) first. <!-- ^[desktop-installer/configuration-signin-settings] -->

## ✅ Check the result

**Expected**: the window shows your folder's files in the menu and the selected page as a formatted article. A collection also shows the space switcher. <!-- ^[smartdocs-web/code-desktop-target-folder,smartdocs-web-client/code-space-switcher] -->

**If it differs**:

- **You don't see Open in SmartDocs.** Look under **Show more options**. If it isn't there either, start the viewer with the command in step 3, from the installation folder.
- **A folder opens something you didn't expect.** A file named `default.spaces` or `default.smartdocs-spaces` (the spelling `defaut` is accepted too) in that folder opens in place of the folder. <!-- ^[smartdocs-web/code-desktop-target-folder] --> Read such a file before you open a folder you got from someone else.
- **The viewer reports an error and closes.** Check that the path is on a local drive and isn't a drive root or a linked folder, and that the folder holds only one default collection file. <!-- ^[smartdocs-web/code-desktop-launch-switches,smartdocs-web/code-desktop-target-folder] -->
- **The installation itself needs attention.** [Desktop installation](../05.00-infrastructure/04-desktop-installation.md) covers what setup puts on your computer and how to update, repair and remove it.

## ➡️ Next

[Reading local folders on the desktop](../04.00-use-cases/09-reading-local-folders.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.20-doc-getting-started-build-and-run.template.md@2.1.0"
  evidence:
    - {dossier: "_evidence/desktop-installer/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
