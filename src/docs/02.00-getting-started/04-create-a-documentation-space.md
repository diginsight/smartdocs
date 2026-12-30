---
title: "Create a documentation space"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, getting-started]
description: "Give a folder of Markdown files its own title, ordered navigation and search, and see it in your local site."
domain: "documentation space setup"
audience: "Space owner"
component_id: "smartdocs-content"
source_sets: [domain-model, settings-sources]
---

# Create a documentation space

This path is for the person who sets up a new documentation collection. At the end your own folder opens in a local SmartDocs site with a title, an ordered menu and search.

## 📚 Table of contents

- [🎯 Newcomer path](#newcomer-path)
- [📋 Prerequisites](#prerequisites)
- [▶️ Steps](#steps)
- [✅ Check the result](#check-the-result)
- [➡️ Next](#next)

## 🎯 Newcomer path

A *space* is **one folder of documentation** that SmartDocs shows as a collection of its own, with its own title, address and menu. <!-- ^[smartdocs-web/data-mounted-namespace,smartdocs-content/data-key-space-presentation] -->

In the picture, from a local run, the folder `team-handbook` is shown as a space (1). Each article in it is a menu entry (2), and so is each subfolder (3). <!-- ^[smartdocs-web/environment-space-samples] -->

![A folder in an editor, beside the same folder shown as a space with its own menu](./images/sl-one-space.png)
<!-- capture: slot=sl-one-space; asset=images/sl-one-space.png; date=2026-12-30 -->

*One folder, and the [space](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs) it becomes (as of 30/12/2026).*

### Where a space gets its properties

A space has properties, such as its title, icon and colours. You can set them in two places:

- **In the content**, in a file named `metadata.yml` at the top of the folder, written in YAML Ain't Markup Language (YAML). It travels with the articles. <!-- ^[smartdocs-content/configuration-root-only-blocks] --> Another `metadata.yml` in a subfolder shapes that folder's menu entry. <!-- ^[smartdocs-content/configuration-folder-keys] -->
- **In the site's settings**, in an `appsettings` file. A value here overrides the same property in `metadata.yml`. <!-- ^[smartdocs-content/data-space-composition] -->

In the picture, both files give the space a title. The site uses the one from the settings (1), so the title in `metadata.yml` is crossed out. The description is only in `metadata.yml`, so it comes from there (2). <!-- ^[smartdocs-web/environment-space-samples] -->

![Two files that set a space's properties, and the site showing a value from each](./images/sl-space-properties.png)
<!-- capture: slot=sl-space-properties; asset=images/sl-space-properties.png; date=2026-12-30 -->

*A space built from [both files](../06.00-reference/10-spaces-and-site.md#which-value-wins) (as of 30/12/2026).*

### Several spaces at a time

SmartDocs can show several spaces together. Where you list them depends on how you read them:

- **On a site**, list them under `Site:Spaces` in an `appsettings` file. Each entry only has to say where its content is: a folder, or a container in an Azure storage account. <!-- ^[smartdocs-web/configuration-space-keys,smartdocs-web/data-mounted-namespace] --> In the picture, each folder in the settings (1 to 3) is a space on the site. <!-- ^[smartdocs-web/environment-space-samples] -->

  ![Settings that list three folders, beside the site showing each folder as a space](./images/sl-spaces-in-settings.png)
  <!-- capture: slot=sl-spaces-in-settings; asset=images/sl-spaces-in-settings.png; date=2026-12-30 -->

  *Three spaces in the [site's settings](../06.00-reference/10-spaces-and-site.md#space-fields), and the site that shows them (as of 30/12/2026).*

- **In SmartDocs Desktop**, list the folders in a file whose name ends in `.spaces`, also written in YAML. Open that file, and all its folders open in one window. <!-- ^[smartdocs-web/code-desktop-collections] --> In the picture, each line with a `root` (1 to 3) is a space in the viewer. <!-- ^[smartdocs-web/environment-space-samples] -->

  ![A .spaces file that lists three folders, beside SmartDocs Desktop showing them](./images/sl-spaces-in-collection.png)
  <!-- capture: slot=sl-spaces-in-collection; asset=images/sl-spaces-in-collection.png; date=2026-12-30 -->

  *The same three spaces in a [collection file](../06.00-reference/10-spaces-and-site.md#desktop-collections) and in SmartDocs Desktop (as of 30/12/2026).*

The steps below create one space from a folder on your computer.

## 📋 Prerequisites

- SmartDocs running from source, as in [Run SmartDocs locally](./02-run-smartdocs-locally.md#steps).
- A new, empty folder for the space, outside the repository.
- A text editor.

## ▶️ Steps

1. **Create the files.** In your folder, create this layout. Give every `.md` file a `#` heading and a line or two of text.

   ```text
   team-handbook/
     metadata.yml
     index.md
     01-welcome.md
     working-together/
       metadata.yml
       01-planning.md
       02-meetings.md
   ```

   Use at least two articles in a subfolder that you want as a menu section, because a folder with a single article appears as one entry. <!-- ^[smartdocs-content/data-09] -->

2. **Describe the space** in the top-level `metadata.yml`.

   ```yaml
   schema: smartdocs-metadata/v1
   space:
     id: example.handbook
     title: Team handbook
     description: What a new colleague needs in the first week
   ```

   The file starts with the `schema` line, and its keys are lowercase. <!-- ^[smartdocs-content/configuration-metadata-parse-rules] --> These are the keys you are likely to use first:

   | Key under `space` | What it does | Example |
   |---|---|---|
   | `id` | Identifies the space when the host's settings give no identifier; a space without one isn't shown. <!-- ^[smartdocs-content/data-key-space-id] --> | `id: example.handbook` |
   | `title` | Names the space. <!-- ^[smartdocs-content/data-key-space-presentation] --> | `title: Team handbook` |
   | `route-base` | Sets the address the space starts at; the default is the site's root. <!-- ^[smartdocs-content/data-key-space-route-base] --> | `route-base: /handbook` |
   | `description` | A short summary of the space. <!-- ^[smartdocs-content/data-key-space-presentation] --> | `description: How our team works` |

   A setting that the host's configuration already has wins over the same key in this file. <!-- ^[smartdocs-content/data-space-composition] --> In this local walk the development settings set the address, so `route-base` has no effect. <!-- ^[smartdocs-web/configuration-space-composition] --> The [unified metadata contract](../06.00-reference/08-unified-metadata-contract.md) lists every key.

3. **Order and label the menu** with the `metadata.yml` in `working-together`.

   ```yaml
   schema: smartdocs-metadata/v1
   label: Working together
   icon: people
   order: 2
   ```

   `label` is the menu text, `icon` is a Bootstrap icon name and `order` places the folder among numbered entries. <!-- ^[smartdocs-content/data-key-label,smartdocs-content/data-key-icon,smartdocs-content/data-key-order] --> Articles are ordered by file name alone, so number them `01-`, `02-` and so on. <!-- ^[smartdocs-web-shared/code-nav-order] --> See the [folder metadata schema](../06.00-reference/04-folder-metadata-schema.md) for the other keys.

4. **Point the host at your folder and start it.** Stop any running host with `Ctrl+C`. From the repository root, use the folder's full path. `Site__Title` names the header, and `Site__Spaces__0__Title` names the space in the space switcher and space index. <!-- ^[smartdocs-web/configuration-site-shell-keys,smartdocs-web/configuration-space-keys] --> Set both, because `metadata.yml` can't set the header and the development settings already name their space, which wins over the file. <!-- ^[smartdocs-content/configuration-space-block-keys,smartdocs-web/configuration-space-composition] -->

   ```powershell
   $env:Site__Spaces__0__FileSystem__RootPath = "<full-path-to-team-handbook>"
   $env:Site__Title = "Team handbook"
   $env:Site__Spaces__0__Title = "Team handbook"
   dotnet run --project src/Diginsight.SmartDocs.Web -- --urls http://localhost:5412
   ```

   Wait for `Now listening on`, then open `http://localhost:5412`. You see your `index.md` and your menu. <!-- ^[smartdocs-web/code-render-page-candidate-order] -->

   In the picture, taken on a local run of a sample space titled *Team handbook*, look at the title (1), the menu (2) and **Search** (3).

   ![A configured space with its title, tree and search](./images/sl-space-configured.png)
   <!-- capture: slot=sl-space-configured; asset=images/sl-space-configured.png; date=2026-12-30 -->

   *A sample space in the [page layout](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor) (as of 30/12/2026).*

5. **Try the menu.** Open a folder and check its label and the order of its pages.

   This second picture comes from a local run over a copy of this project's documentation, not from your sample. Look at a folder label set by metadata (1) and the ordered pages under it (2).

   ![Navigation tree with two folders expanded](./images/sl-nav-tree.png)
   <!-- capture: slot=sl-nav-tree; asset=images/sl-nav-tree.png; date=2026-12-30 -->

   *The [navigation tree](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor) with two folders open (as of 30/12/2026).*

6. **Try search.** Select **Search** in the top bar and type a word from one of your articles, at least two characters long. <!-- ^[smartdocs-web/code-search-query-syntax] --> The first search of a new folder can say that search is temporarily unavailable while the index is built; select **Retry**. <!-- ^[smartdocs-web/code-search-manifest-unavailable] --> To leave a space out of search, add this under `space` and restart. <!-- ^[smartdocs-content/data-key-space-search,smartdocs-content/data-space-composition] -->

   ```yaml
     search:
       enabled: false
   ```

When you finish, stop the host with `Ctrl+C`. To go back to the repository's own content and titles, remove the three variables.

```powershell
Remove-Item Env:Site__Spaces__0__FileSystem__RootPath
Remove-Item Env:Site__Title
Remove-Item Env:Site__Spaces__0__Title
```

## ✅ Check the result

**Expected**: the site shows your menu with **Working together** as a section, and a search for a word from an article lists that article. <!-- ^[smartdocs-content/data-key-label,smartdocs-web/code-search-corpus] -->

**If it differs**:

- **A change under `space` has no effect.** The host reads that block once, at startup, so restart it. <!-- ^[smartdocs-web/configuration-space-composition] -->
- **The header says Diginsight SmartDocs, not Team handbook.** `Site__Title` isn't set in the terminal that started the host. Set it there and start the host again. <!-- ^[smartdocs-web/configuration-site-shell-keys,smartdocs-web/configuration-precedence-hosted] -->
- **The site is empty, or new pages don't appear.** The folder probably didn't exist when the host started. Create it and restart the host. <!-- ^[smartdocs-web/code-live-watch-missing-root] -->
- **A folder ignores its label or order.** Check the `schema` line, the lowercase keys and the file name `metadata.yml`; an invalid folder file leaves the folder with its defaults. <!-- ^[smartdocs-content/data-metadata-document,smartdocs-content/data-metadata-failure-effect] -->

## ➡️ Next

[Host a site and publish to it](./05-host-and-publish.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.20-doc-getting-started-build-and-run.template.md@2.1.0"
  evidence:
    - {dossier: "_evidence/smartdocs-content/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
