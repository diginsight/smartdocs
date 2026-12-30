---
title: "Run SmartDocs locally"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, getting-started]
description: "Build SmartDocs from source, start it on your computer and open a first rendered article."
domain: "local development"
audience: "Developer or maintainer"
component_id: "smartdocs-web"
source_sets: [composition-root, settings-sources]
---

# Run SmartDocs locally

This path is for developers and maintainers who want SmartDocs running from source. At the end a site answers on your computer and shows a rendered article, with no cloud resource involved. <!-- ^[smartdocs-web/environment-11] -->

## 📚 Table of contents

- [🎯 Newcomer path](#newcomer-path)
- [📋 Prerequisites](#prerequisites)
- [▶️ Steps](#steps)
- [✅ Check the result](#check-the-result)
- [🛠️ Local developer options](#local-developer-options)
- [➡️ Next](#next)

## 🎯 Newcomer path

SmartDocs is one web application that turns a folder of Markdown files into a site. In the local development settings that folder is the repository's own `src/docs`, and changes to it are watched. <!-- ^[smartdocs-web/environment-11,smartdocs-web/code-08] --> You start the host from source and open it in a browser.

## 📋 Prerequisites

| You need | Why |
|---|---|
| A copy of the [SmartDocs repository](https://github.com/diginsight/smartdocs), made with `git clone` | All commands run from its root folder. From a downloaded ZIP file, SmartDocs doesn't start. <!-- ^[smartdocs-web/environment-zip-copy] --> |
| .NET software development kit (SDK) 10.0.400 or later (a 10.0 SDK) | The projects target .NET 10, <!-- ^[smartdocs-web-client/configuration-05] --> and `global.json` selects the SDK. <!-- ^[smartdocs-web/security-lock-files] --> |
| Access to the public NuGet gallery | Packages are restored from it and from a local package folder in the repository. <!-- ^[smartdocs-web/devops-upstream-inventory] --> |
| A web browser | To open the site. |

## ▶️ Steps

1. **Open a terminal at the repository root** and check that SDK 10.0.400 or later (a 10.0 SDK) is listed. <!-- ^[smartdocs-web/security-lock-files] -->

   ```powershell
   dotnet --list-sdks
   ```

2. **Build and start the host** in a terminal you keep visible. The command builds the projects before it starts them, so the first start takes longer. The `--urls` option sets the address; choose another port if 5412 is taken.

   ```powershell
   dotnet run --project src/Diginsight.SmartDocs.Web -- --urls http://localhost:5412
   ```

   Wait for the line that says where the host is listening. This output comes from a run over a sample copy of the documentation:

   ```text
   Using launch settings from src\Diginsight.SmartDocs.Web\…\launchSettings.json...
   …
   … Now listening on: http://localhost:5412
   … Application started. Press Ctrl+C to shut down.
   … Hosting environment: Development
   … Content root path: <repository>\src\Diginsight.SmartDocs.Web
   …
   ```

   *The [host](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Program.cs) listening, with the log columns and part of a path left out (as of 30/12/2026).*

3. **Open `http://localhost:5412`** in your browser. You see the repository's documentation with its menu on the left. <!-- ^[smartdocs-web/environment-11,smartdocs-web-client/code-15] -->

   In the picture, look at the address (1), the menu (2) and the start page (3).

   ![Browser at localhost:5412 showing the documentation, with its menu on the left](./images/sl-local-site.png)
   <!-- capture: slot=sl-local-site; asset=images/sl-local-site.png; date=2026-12-30 -->

   *The repository's [documentation](https://github.com/diginsight/smartdocs/tree/main/src/docs) on a local run (as of 30/12/2026).*

4. **Select an article in the menu**, for example **Getting started**, then **Explore an existing site**. The host renders the Markdown file and the browser shows it. <!-- ^[smartdocs-web-client/code-04] -->

5. **Stop the host** with `Ctrl+C` in its terminal when you finish.

## ✅ Check the result

**Expected**: the terminal shows `Now listening on`, and the browser shows a formatted article with headings, lists and tables, not raw Markdown.

The picture shows the browser after step 4. The address now ends with the article's path (1), the menu highlights the article you selected (2), and the article is formatted (3).

![Browser showing the selected article, highlighted in the menu, as formatted text](./images/sl-first-article.png)
<!-- capture: slot=sl-first-article; asset=images/sl-first-article.png; date=2026-12-30 -->

*A first rendered [article](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Shared/Components/ContentView.razor) (as of 30/12/2026).*

**If it differs**:

- **The build can't find a `Diginsight` package.** A version may not have reached the public gallery yet. As a fallback, run `eng\Download-Dependencies.cmd`, which needs PowerShell 7 and the GitHub command line (`gh`), then start the host again. <!-- ^[smartdocs-web/devops-upstream-selection,smartdocs-web/devops-upstream-verification] -->
- **The host can't use the port.** Start it again with a different port in `--urls`.
- **The site shows other content than you expect.** Check for a `Site__…` environment variable left in your terminal; it overrides the settings files. <!-- ^[smartdocs-web/configuration-precedence-hosted] -->

## 🛠️ Local developer options

Nothing in this section is needed to run the site.

**Show another folder.** Before you start the host, set this environment variable to the full path of a folder of Markdown files. It overrides the folder from the development settings. <!-- ^[smartdocs-web/configuration-precedence-hosted,smartdocs-web/configuration-space-keys] -->

```powershell
$env:Site__Spaces__0__FileSystem__RootPath = "<content-folder>"
```

To go back to `src/docs`, remove the variable and restart the host.

```powershell
Remove-Item Env:Site__Spaces__0__FileSystem__RootPath
```

**Keep your settings in a file.** To set a title, a folder and more in one place, give your settings an environment name, as in [Render it locally with an environment name](./05-host-and-publish.md#step-2-render-it-locally-with-an-environment-name). <!-- ^[smartdocs-web/environment-named-local-run] -->

**Run against an external overlay.** Some launch profiles read extra settings from a folder held outside this repository. <!-- ^[smartdocs-web/configuration-24,smartdocs-web/configuration-launch-profile-roles] --> Use one only if you already have that folder; the default profiles don't need it. <!-- ^[smartdocs-web/configuration-23,smartdocs-web/configuration-launch-profile-roles] -->

## ➡️ Next

[Prepare Markdown content](./03-prepare-markdown.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.20-doc-getting-started-build-and-run.template.md@2.1.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
