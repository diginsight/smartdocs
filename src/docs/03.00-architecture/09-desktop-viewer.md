---
title: "Desktop viewer"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, architecture]
description: "How the SmartDocs host turns into a private viewer for folders on your own computer."
source_sets: [composition-root, entry-points, domain-model, infrastructure-definition]
---

# Desktop viewer

SmartDocs Desktop lets you **read Markdown folders on your own computer**, with the same menus and pages as a site, without publishing anything. Open a folder, edit a file in your editor, and the page changes by itself. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-desktop-target-folder,smartdocs-web/code-nav-file-watcher,smartdocs-web-client/code-article-live-refresh] -->

It takes one right-click:

1. In File Explorer, right-click a folder and select **Open in SmartDocs**. On Windows 11 the command is under **Show more options**. <!-- ^[desktop-installer/code-context-menu] -->

   ![File Explorer menu of a folder with Open in SmartDocs outlined](./images/01-right-click-open-in-smartdocs.png)

   *[Open in SmartDocs](https://github.com/diginsight/smartdocs/blob/main/devops/client/smartdocs-desktop.iss) in the menu of this documentation's `docs` folder (as of 30/12/2026).*

2. The folder opens in its own window. Its subfolders become the menu, and its Markdown files are rendered as you open them. <!-- ^[smartdocs-web/code-desktop-target-folder,smartdocs-web/code-desktop-window,smartdocs-web/code-render-on-demand] -->

   ![SmartDocs Desktop showing the docs folder as a site](./images/02-smartdocs-doc-rendered.png)

   *The same `docs` folder in the [desktop viewer](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs) (as of 30/12/2026).*

## 📚 Table of contents

- [🎯 Purpose and context](#purpose-and-context)
- [🧱 Structure](#structure)
- [🔀 Key flows](#key-flows)
- [🔗 Dependencies](#dependencies)
- [🧭 Design decisions](#design-decisions)
- [🔗 Related](#related)

## 🎯 Purpose and context

The viewer isn't a second application. It's the SmartDocs host started with `--desktop` and a folder or collection file, serving only your computer and shown in its own window. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-desktop-launch-switches,smartdocs-web/code-desktop-window] --> So an article looks the same here as on a site, and you can check your files while you write them.

The installer adds **Open in SmartDocs** to the context menu of folders and collection files. <!-- ^[desktop-installer/code-context-menu] --> It installs for the current user without elevation, on Windows build 22000 or later on an x64-compatible processor. <!-- ^[desktop-installer/code-scope-platform] --> See [Desktop installation](../05.00-infrastructure/04-desktop-installation.md).

## 🧱 Structure

| Part | Responsibility |
|---|---|
| Launch switches | `--desktop <target>` selects the viewer; errors are printed and shown in a message box <!-- ^[smartdocs-web/code-desktop-launch-switches] --> |
| Target reader | Turns a folder or collection file into spaces <!-- ^[smartdocs-web/code-desktop-target-folder,smartdocs-web/code-desktop-collections] --> |
| Generated settings | Replace the site's usual configuration sources <!-- ^[smartdocs-web/configuration-precedence-desktop] --> |
| Local host | Listens on a random port of the loopback address, reachable only from this computer <!-- ^[smartdocs-web/code-desktop-host-configuration] --> |
| Request guard | Accepts requests from the viewer's own window and refuses others <!-- ^[smartdocs-web/code-desktop-loopback-guard] --> |
| Window | Microsoft Edge in app mode with a temporary profile <!-- ^[smartdocs-web/code-desktop-window] --> |

```mermaid
flowchart TB
    Start["<i class='bi bi-terminal'></i> Start with --desktop"] -->|"opens"| Target["<i class='bi bi-folder2-open'></i> Folder or collection file"]
    Target -->|"becomes spaces in"| Settings["<i class='bi bi-gear'></i> Generated settings"]
    Settings -->|"configure"| Host["<i class='bi bi-server'></i> SmartDocs host on this computer"]
    Host -->|"serves pages to"| Window["<i class='bi bi-window'></i> Edge app window"]
    Files["<i class='bi bi-filetype-md'></i> Your Markdown files"] -->|"a save is seen by"| Watcher["<i class='bi bi-broadcast'></i> File watcher"]
    Watcher -->|"tells"| Host
```

*The folder you open becomes the configuration of a local host, which follows your saves.* <!-- ^[smartdocs-web/configuration-precedence-desktop,smartdocs-web/code-desktop-window,smartdocs-web/code-nav-file-watcher] -->

### What differs from a site

| Area | In the viewer |
|---|---|
| Configuration | The installed `appsettings.json` plus generated values; no environment variables, command-line settings or overlay files <!-- ^[smartdocs-web/configuration-precedence-desktop] --> |
| Content | Watched folders on local disk; links to other folders are skipped <!-- ^[smartdocs-web/code-desktop-host-configuration] --> |
| Telemetry and logs | Telemetry export and payload logging are off <!-- ^[smartdocs-web/code-desktop-host-configuration] --> |
| Publishing features | Prerendering and GPTBot (a web crawler) access are off <!-- ^[smartdocs-web/code-desktop-host-configuration] --> |
| Search | Search in the browser is allowed <!-- ^[smartdocs-web/code-desktop-host-configuration] --> |

## 🔀 Key flows

### Opening and closing

1. The host reads the target and builds its settings. <!-- ^[smartdocs-web/configuration-precedence-desktop] -->
2. It starts listening and opens Edge, which the viewer requires. <!-- ^[smartdocs-web/code-desktop-window,smartdocs-web/code-desktop-host-configuration] -->
3. When you close that window, the host stops and deletes the temporary browser profile. <!-- ^[smartdocs-web/code-desktop-window] -->

### Folders and collections

| You open | What you get |
|---|---|
| A folder, such as `Guides` | One space named after the folder, at the top of the viewer <!-- ^[smartdocs-web/code-desktop-target-folder] --> |
| A folder holding one `default.spaces` or `default.smartdocs-spaces` file (the spelling `defaut` is accepted too) | The collection in that file; several such files are an error <!-- ^[smartdocs-web/code-desktop-target-folder] --> |
| A `.spaces` or `.smartdocs-spaces` file, such as `team.spaces` | A collection of 1 to 32 spaces, from a file of at most 64 KiB <!-- ^[smartdocs-web/code-desktop-collections] --> |

Drive roots, network paths and linked folders are refused. <!-- ^[smartdocs-web/code-desktop-target-folder] -->

In the picture, each line with a `root` in the collection file (1 to 3) is a space in the viewer. <!-- ^[smartdocs-web/environment-space-samples] -->

![A .spaces file that lists three folders, beside SmartDocs Desktop showing them](../02.00-getting-started/images/sl-spaces-in-collection.png)

*A collection file and the [desktop viewer](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Collections.cs) that opened it (as of 30/12/2026).*

A collection file declares version 1 or 2. Version 1 gives each space an id, a title and a root folder. Version 2 also fills in missing ids and routes and rejects overlapping roots and duplicates. For display settings such as a title, the folder's own metadata wins in version 1, and the collection entry wins in version 2, where access can only get stricter. In both versions, a root is relative to the collection file's folder, or a full path on a local drive. <!-- ^[smartdocs-web/code-desktop-collections] -->

This version 1 file describes two spaces, and the second one sets its own route: <!-- ^[smartdocs-web/code-desktop-collections] -->

```yaml
version: 1
title: Team documentation
spaces:
  - id: guides
    title: Guides
    root: ./projects/guides/docs
  - id: notes
    title: Release notes
    root: ./projects/notes
    routeBase: /release-notes
    description: Changes by version
```

*A version 1 collection file, copied from the [desktop client readme](https://github.com/diginsight/smartdocs/blob/main/devops/client/README.md).*

[Spaces and site settings](../06.00-reference/10-spaces-and-site.md) has the full schema.

To open a collection, right-click its file and choose **Open in SmartDocs**. <!-- ^[desktop-installer/code-context-menu] --> **Open**, or a double-click, does the same once SmartDocs is your Windows default for `.spaces` files. Setup doesn't change that default. <!-- ^[desktop-installer/code-file-types] -->

![File Explorer menu of a collection file with Open highlighted](./images/03-open-spaces-file.png)

*A [collection file](https://github.com/diginsight/smartdocs/blob/main/devops/client/README.md) in File Explorer, with one other name hidden (as of 30/12/2026).*

### File watching

The viewer watches each folder and its subfolders. <!-- ^[smartdocs-web/code-desktop-host-configuration,smartdocs-web/code-nav-file-watcher] --> A burst of saves is merged after 250 milliseconds. Changes inside folders or files whose names start with a dot are ignored, as is a touch that leaves the file's stamp unchanged. <!-- ^[smartdocs-web/code-nav-file-watcher] --> If the watcher itself fails, the host drops everything it cached and reads again. <!-- ^[smartdocs-web/code-nav-file-watcher] --> [Caching and invalidation](05-caching-and-invalidation.md) explains what happens next.

On a local run on 30 December 2026, the viewer opened a sample folder and a sample collection, and a saved edit appeared in the open viewer. <!-- ^[smartdocs-web/code-desktop-target-folder,smartdocs-web/code-desktop-collections,smartdocs-web/code-nav-file-watcher] -->

### Previewing reader access

By default you see every file, whatever the access policy says. <!-- ^[smartdocs-web/code-desktop-reader-access] --> To preview restrictions, turn on role-based access control (RBAC): start with `--rbacenabled true`, or use **Open in SmartDocs (RBAC enabled)**. <!-- ^[smartdocs-web/code-desktop-launch-switches,desktop-installer/code-context-menu] -->

```powershell
<smartdocs-executable> --desktop --rbacenabled true <folder>
```

| Viewer state | What you see |
|---|---|
| Access rules off (default) | All files; `All files` shows in the top bar, and also on the status page <!-- ^[smartdocs-web/code-desktop-reader-access,smartdocs-web-client/code-desktop-signin] --> |
| Rules on, signed out | What an anonymous reader may see <!-- ^[smartdocs-web/code-desktop-reader-access] --> |
| Rules on, signed in | What your own roles allow <!-- ^[smartdocs-web/code-desktop-reader-access] --> |

**This is a preview, not protection.** The files stay on your disk, and anyone who can open them there, or start the viewer without the switch, reads them all. You can't pick another reader: you see the signed-out view or your own. <!-- ^[smartdocs-web/code-desktop-reader-access,smartdocs-web/code-desktop-sign-in] --> To restrict readers, publish to a site; see [Authentication and access](08-authentication-and-access.md).

Signing in uses your system browser and needs a `Desktop:SignIn` registration in the installed settings. <!-- ^[smartdocs-web/code-desktop-sign-in] --> The public base file declares none. <!-- ^[smartdocs-web/configuration-desktop-signin-keys] --> Your roles are kept in memory only, and there's no sign-out command. <!-- ^[smartdocs-web/code-desktop-sign-in] --> A configured role provider loads only when the rules are on; if its lookup fails, the sign-in fails. <!-- ^[smartdocs-authorization/code-desktop-loading,smartdocs-authorization/code-desktop-resolution] -->

## 🔗 Dependencies

| Depends on | Direction | Protocol |
|---|---|---|
| Local content folders | Inbound | File reads and change events <!-- ^[smartdocs-web/code-nav-file-watcher] --> |
| Microsoft Edge | Outbound | Started as the app window <!-- ^[smartdocs-web/code-desktop-window] --> |
| Identity provider, only when you sign in | Outbound | Interactive sign-in through the system browser <!-- ^[smartdocs-web/code-desktop-sign-in] --> |

## 🧭 Design decisions

| Decision | Consequence |
|---|---|
| Reuse the web host <!-- ^[smartdocs-web/code-01] --> | Local folders go through the same content and navigation code as a site. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-nav-file-watcher] --> |
| Ignore the machine's usual configuration sources <!-- ^[smartdocs-web/configuration-precedence-desktop] --> | Environment variables set for another application don't change the viewer. <!-- ^[smartdocs-web/configuration-precedence-desktop] --> |
| Show all files unless asked otherwise <!-- ^[smartdocs-web/code-desktop-reader-access] --> | Check restrictions deliberately, with the rules turned on. <!-- ^[smartdocs-web/code-desktop-reader-access] --> |

## 🔗 Related

- [The host](02-host-application.md): the application the viewer starts
- [Authentication and access](08-authentication-and-access.md): how access is decided on a site
- [Sources and storage](10-sources-and-storage.md): where content comes from
- [Open local folders with SmartDocs Desktop](../02.00-getting-started/06-open-local-folders.md): the first steps
- [Reading local folders on the desktop](../04.00-use-cases/09-reading-local-folders.md): the reading task
- [Spaces and site settings](../06.00-reference/10-spaces-and-site.md): the collection file schema

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
