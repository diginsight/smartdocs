---
title: "One collection format for .spaces and .smartdocs-spaces"
author: "GitHub Copilot"
date: "2026-12-24"
categories: [issue, analysis, desktop]
description: "Use the same YAML in .spaces and .smartdocs-spaces to mix folder-only entries, local overrides, and full definitions for read-only folders."
type: explanation
publish: false
---

# One collection format for .spaces and .smartdocs-spaces

**One format, two interchangeable extensions: `.spaces` and `.smartdocs-spaces`.** In version 2, each entry needs only `root`. Supply any or all space properties alongside it when a folder has no `metadata.yml`, you can't change the folder, or you want a different view for this collection. Mix all three cases in one file.

A <mark>manifest</mark> is a saved collection you can keep outside the selected folders. The viewer needs only read access, not an upload, a deployment profile, or an edit to `appsettings.json`. The [visible Edge run](./_validation/20261224.03-validation-sequence.md) verified both versions, both extensions and [folder discovery](#opening-a-folder-with-a-default-collection) through `--desktop`. The Windows 11 **Open in SmartDocs** command is in the compiled installer. Installed Explorer behavior and rollback still need a disposable Windows profile.

## 📚 Table of contents

- [🔎 What works today](#what-works-today)
- [🏷️ Choosing a file extension](#choosing-a-file-extension)
- [📁 Opening a folder with a default collection](#opening-a-folder-with-a-default-collection)
- [📂 Minimal, full, and mixed collections](#minimal-full-and-mixed-collections)
- [🧭 Resolving each space](#resolving-each-space)
- [🔒 Access and local files](#access-and-local-files)
- [🪟 Explorer and installation](#explorer-and-installation)
- [🔄 Compatibility and rollout](#compatibility-and-rollout)
- [💡 Conclusion](#conclusion)
- [📚 References](#references)

## 🔎 What works today

[Program.Main](../../../../Diginsight.SmartDocs.Web/Program.cs#L37) dispatches `--desktop` before normal web startup. [DesktopViewer.FromArgs](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs) accepts an optional `--rbacenabled true` or `--rbacenabled false` followed by exactly one target. An existing directory wins over a filename suffix. Otherwise, either collection extension matches, regardless of case.

### One folder or a version 1 collection

Opening a folder without a default creates `local` at `/`. The folder name supplies the title unless `space.title` replaces it. A version 1 collection instead requires a site title and one to 32 entries, each with `id`, `title`, and `root`. Here's a working format for `team.smartdocs-spaces`:

```yaml
version: 1
title: Team library
spaces:
  - id: guides
    title: Guides
    root: 'product\docs'
  - id: notes
    title: Release notes
    root: 'releases\docs'
    routeBase: /changes
```

The first route defaults to `/guides`. The second stays `/changes`. IDs and route segments must match `[a-z0-9][a-z0-9-]{0,62}`. The reader limits the file to 64 KiB, checks duplicate YAML keys, and resolves relative paths against the file's directory. [Root presentation](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L357) overrides the corresponding entry fields, not the collection title, ID, or route.

### Where the configuration comes from

[DesktopViewer.Configure](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L153) clears the configuration sources, loads the packaged defaults, and adds the selected spaces in memory. It forces `FileSystem`, change watching, and reparse-point exclusion. The [desktop publish settings](../../../../Diginsight.SmartDocs.Web/Diginsight.SmartDocs.Web.csproj#L16) exclude environment files. The manifest replaces the operator's space list, **not** the application's internal configuration system.

Hosted sites take a different branch. [SpaceMetadataComposer](../../../../Diginsight.SmartDocs.Web/Sites/SpaceMetadataComposer.cs#L32) fills missing settings, preserves configured overrides, and can skip unresolved or conflicting entries. [Program.Run](../../../../Diginsight.SmartDocs.Web/Program.cs#L156) deliberately skips this composer for Desktop. Turning it on for every launch would change version 1 precedence and could [enable writes to selected folders](../../../../Diginsight.SmartDocs.Web/Program.cs#L330).

### How well existing roots fit

On December 24, 2026, a two-folder version 1 run through the actual parser and configuration builder produced two local sources at `/smartdocs` and `/telemetry`. The first folder's [metadata.yml](../../../metadata.yml) declares `diginsight.smartdocs` and `/diginsight.smartdocs`. Its display title took effect, but its identity and route didn't. This was a configuration check, not an Explorer interaction.

The `team.smartdocs-spaces` example above also ran through the version 1 reader with and without the two metadata files below. The first title changed from **Guides** to **Product guides**. The site title stayed **Team library**, and the routes stayed `/guides` and `/changes`. The [version 2 reader](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Collections.cs#L14) retained both routes with folder-only entries and used the filename as the title.

A separate read-only comparison used the 29 distinct content roots from the configuration migration. It compared the parsed `space` values to the version 1 rules, counted names case-insensitively, and inspected policy declarations. It didn't assume all roots belong in one collection.

| Observation | Consequence for the design |
|---|---|
| All 29 supply `id`, `route-base`, and `title`. Only four ID/route pairs fit version 1 unchanged. | Removing the required fields without changing validation won't work. All 25 other IDs contain dots. |
| The roots have 25 distinct IDs and 24 distinct routes. Eighteen folders are named `docs`. | Folder names alone aren't reliable. Let a collection disambiguate two checkouts without editing shared metadata. |
| Eighteen declare nonempty `access.requires`; 16 of those also set `space.access: authenticated`. | With RBAC enabled, a collection of protected roots may require sign-in before any content appears. |

## 🏷️ Choosing a file extension

The important distinction is between the *collection*, its *reader*, and the *documents inside it*. Compare the four names against an application rename and a future second renderer:

| Example | What the name communicates | Decision |
|---|---|---|
| `team.spaces` | A collection of spaces. No dependency on a product, storage type, or renderer. The word is generic. | Support both versions without claiming another app's default. |
| `team.mdspaces` | A collection of Markdown spaces. Clear today, misleading for mixed formats. | Don't register a second new spelling. |
| `team.filespaces` | A collection of files or filesystem spaces. More specific, but suggests a storage constraint. | Reasonable alternative, with no demonstrated compatibility advantage. |
| `team.smartdocs-spaces` | A collection associated with SmartDocs by name. | Support both versions, including new folder-only entries. No forced rename. |

On the same date, only `.smartdocs-spaces` had a merged Windows Classes key on the test machine, mapped to `Diginsight.SmartDocs.Spaces`. None of the four had a per-user `UserChoice` entry. An exact extension lookup found none of the four in GitHub Linguist or `mime-db`; both recognized `.md`. No name in the IANA media-type index contained `spaces`. Media-type names aren't an extension registry, and those catalogs don't cover every application. **No confirmed conflict isn't a guarantee of exclusivity.**

Use the suffix for discovery and the YAML `version` for behavior. Both extensions use the same reader, validation, defaults, and diagnostics. Renaming `team.spaces` to `team.smartdocs-spaces` in place mustn't change the result. Windows may have a different default application for each extension.

## 📁 Opening a folder with a default collection

**Opening the folder should give the same result as opening its default file directly.** Save one `default.spaces` or `default.smartdocs-spaces` at the top of the folder. For example, save this as `Team\default.spaces` beside the `product` and `releases` directories:

```yaml
version: 2
title: Team library
spaces:
  - root: 'product\docs'
  - root: 'releases\docs'
```

Select **Open in SmartDocs** on `Team`. With the [two roots' metadata](#minimal-entries-for-self-describing-folders), the index at `/` shows **Product guides** at `/guides` and **Release notes** at `/changes`, in that order. The viewer doesn't add `Team` as a third space, open its `index.md`, or include unlisted folders. Each listed root still has its own access checks.

Match the whole filename case-insensitively. Accept `defaut.spaces` and `defaut.smartdocs-spaces` as alternate spellings of the two recommended names. Only the directly selected directory participates in discovery:

| Selection | Result |
|---|---|
| A file such as `Team\comparison.spaces` | Open that file. Ignore any defaults beside it, even if they conflict. |
| A folder with no matching file | Keep today's `local` space at `/`, including folder presentation. Don't search parents or descendants, or pick an arbitrary collection such as `comparison.spaces`. |
| A folder with one matching file | Use the same version 1 or 2 reader, title rules, and paths relative to that file. With no version 2 title, `default.spaces` gives **default**, just as when opened directly. |
| A folder with multiple matching files | Name the conflicting files and stop. Open one explicitly or rename the others. Neither extension takes precedence. |
| Discovery fails, or the selected default is unsafe, unreadable, or invalid | Report the problem and stop. Never substitute the parent folder or a different file. |

Discovery runs **once per launch**, not for each `root`. For example, `root: .` selects `Team` itself once without reopening its default. A default inside `product\docs` has no effect unless you open that folder directly. The [normal root overlap rules](#resolving-each-space) still apply. Adding, changing, or removing the default takes effect the next time you open the folder.

## 📂 Minimal, full, and mixed collections

Version 2 takes one UTF-8 YAML mapping of at most 64 KiB, with one to 32 entries. Only `version`, `spaces`, and each `root` are required. The optional collection `title` names the window and index, not the individual spaces. The same examples apply to both extensions.

### Minimal entries for self-describing folders

Save this as `team.spaces` or `team.smartdocs-spaces` beside the two project directories:

```yaml
version: 2
spaces:
  - root: 'product\docs'
  - root: 'releases\docs'
```

The product folder owns its identity and appearance. For example, `product\docs\metadata.yml` can contain:

```yaml
schema: smartdocs-metadata/v1
space:
  id: example.product
  route-base: /guides
  title: Product guides
  description: Install and configure the product.
  search: {enabled: true, client-enabled: false}
```

The second folder supplies a different identity. Here's `releases\docs\metadata.yml`:

```yaml
schema: smartdocs-metadata/v1
space:
  id: example.releases
  route-base: /changes
  title: Release notes
```

Open the collection to see **team** at `/`, with **Product guides** at `/guides` and **Release notes** at `/changes`, in that order. Move the three siblings together and the links still resolve. For a different selection, open another file. Editing an article and refreshing uses the existing watcher; changing membership, order, or startup `space` settings requires reopening the file.

The minimal form also works without metadata. For example, a single entry `- root: 'vendor\manual'` defaults to ID `manual`, title **manual**, and route `/manual`. Opening that directory directly without a default collection retains the existing `local` mount at `/`.

### Full definition for a read-only folder

Suppose a supplier distributes `vendor\manual` without `metadata.yml`. You can read the articles, logo, and stylesheet but can't add or modify files there. Keep the entire definition in a collection outside the folder:

```yaml
version: 2
title: Offline library
spaces:
  - root: 'vendor\manual'
    id: example.manual
    routeBase: /manual
    title: Equipment manual
    icon: "📘"
    iconPath: images/logo.svg
    stylesheetPath: styles/manual.css
    description: Installation and maintenance instructions.
    repositoryUrl: https://example.org/manual
    defaultTheme: cosmo
    allowGptBot: false
    access: ""
    accessFileRequired: false
    roleScope: manuals
    search:
      enabled: true
      clientEnabled: false
      immutableFileSystem: false
    prerender:
      enabled: false
      writeBack: false
      minSourceBytes: 0
```

This entry declares all 19 non-storage settings from the [space contract](../../../06.00-reference/08-unified-metadata-contract.md#space-identity-and-presentation). The viewer should show **Equipment manual** at `/manual`, use the existing assets inside `vendor\manual`, and search through the local host. No metadata file is necessary. `access: ""` adds no sign-in requirement; it doesn't remove one. `roleScope` alone grants nothing.

The manifest keeps the existing camelCase convention. For example, `iconPath`, `accessFileRequired`, and `search.clientEnabled` correspond to `space.icon-path`, `space.access-file-required`, and `space.search.client-enabled` in folder metadata. Don't copy the `schema` or `space` wrapper into an entry. `root` is the only location setting; a full definition isn't a deployment profile.

### Mixed entries and local overrides

The same collection can open the product folder unchanged, rename a second checkout, and describe a manual without metadata. The two checkouts both declare `example.product` at `/guides`:

```yaml
version: 2
title: Release comparison
spaces:
  - root: 'product\docs'
  - root: 'previous release\docs'
    id: example.previous
    routeBase: /previous
    title: Previous guides
    search: {enabled: false}
  - root: 'vendor\manual'
    id: example.manual
    routeBase: /manual
    title: Equipment manual
```

The second entry overrides the ID, mount, title, and search switch for this collection only. It inherits the description and `client-enabled: false` from the product metadata. The third needs no folder metadata; omitted properties use desktop defaults. Removing the second entry's `title` restores **Product guides** on reopen. No change reaches either checkout.

## 🧭 Resolving each space

**For version 2, resolve each ordinary setting independently: explicit entry value → corresponding root metadata value → desktop default.** This differs deliberately from version 1, where the folder wins for presentation. It lets two collections present the same read-only folder differently. Access restrictions combine, and desktop safety limits apply last.

Read and validate any existing metadata with the [canonical parser](../../../../Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs#L242), even for a fully specified entry. Map the entry to the same [space properties](../../../../Diginsight.SmartDocs.Web/Metadata/MetadataDocument.cs#L27), preserving which values were supplied. Resolve in manifest order before constructing the [shared registry](../../../../Diginsight.SmartDocs.Web.Shared/Sites/SpaceRegistry.cs#L17).

| Value | Precedence and example |
|---|---|
| Collection title | Nonblank `title`, otherwise filename without the suffix: `team.spaces` → `team`. Require an explicit title if the stem is blank. |
| Source | `root` always selects a local folder. `D:\Team notes` is valid on a local drive but isn't portable. |
| Identity | Entry `id`, then `space.id`, then a unique usable folder basename. A desktop ID must match `[A-Za-z0-9][A-Za-z0-9._-]*`. If neither source supplies an ID and the basename is unsuitable or repeated among unnamed folders, use `space-<position>` with a one-based position. For example, two bare `docs` folders get `space-1` and `space-2`. Set `id` for links that must survive reordering. |
| Mount | Entry `routeBase`, then normalized `space.route-base`, then `/<id>`. Require `/` followed by one ID-shaped segment for an entry prefix, such as `/guides`. For a single entry, accept `/` from either source. |
| Multiple roots | Reserve `/` for the index. Treat an inherited `/` as `/<id>`; reject an explicit `routeBase: /` with a correction. Two roots named `a` and `b` that normally own `/` become `/a` and `/b`. |
| Presentation | Entry `title` wins over nonblank `space.title`, then the folder name. Merge `icon`, `iconPath`, `stylesheetPath`, `description`, `repositoryUrl`, and `defaultTheme` separately. An explicit `iconPath: ""` clears an inherited image so `icon` can show. Validate nonempty repository links as HTTP(S) and themes against the desktop catalog. |
| Assets | Resolve `iconPath` and `stylesheetPath` inside the selected root, not beside the manifest. For `/manual`, `images/logo.svg` maps to `/_content/manual/images/logo.svg`. Never accept external or escaping asset paths. |
| Access | Either `access: authenticated` wins. Either `accessFileRequired: true` requires a real root policy. Use a nonblank `roleScope` from either source; reject conflicting nonblank scopes instead of redirecting role grants. See [access limits](#access-and-local-files). |
| Search | Merge `search.enabled` and `search.clientEnabled` separately. If the entry says `search: {enabled: true}` and metadata says `client-enabled: false`, search uses the host. Keep watching live folders and force `search.immutableFileSystem` off. |
| Stored rendering and crawlers | Accept and validate `prerender.enabled`, `prerender.writeBack`, `prerender.minSourceBytes`, and `allowGptBot`. Desktop keeps stored renders, write-back, and crawling off. Preserve the nonnegative 64-bit byte threshold, including `0`, but it has no effect while stored rendering is off. |

Omission means inheritance. Explicit `false`, `0`, and empty optional display strings are values, not missing keys. Reject explicit nulls in the manifest and blank `root`, `id`, `routeBase`, or `title`. Validate both inputs before merging. Report requests that the desktop limits turn off, identifying the entry and setting. A complete definition never enables writing into the folder.

[The shell builds a stylesheet URL](../../../../Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs#L306), and [the client loads it as CSS](../../../../Diginsight.SmartDocs.Web.Client/Layout/SpaceStylesheet.razor#L4). The [desktop response filter](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L270) permits `text/css` for a successful request for a selected version 2 stylesheet. In Edge the manual heading took the expected color, `rgb(21, 123, 91)`. Another CSS file in the same folder still returned `application/octet-stream`.

The desktop ID rule is intentionally narrower than the web parser's nonblank, control-free ID rule. It accepts all 29 sampled IDs and provides a usable default URL. An entry alias handles other valid web IDs. A present but invalid metadata file is never repaired by an override.

After applying defaults, reject duplicate effective IDs, normalized routes, and identical normalized roots case-insensitively. Never renumber a declared ID or silently displace a mount. Reject nested roots in the same version 2 collection: a parent and its child shouldn't expose the same tree under two policies. Compare whole path segments, not text prefixes. Fail the entire launch for invalid input rather than silently dropping a selection. For example: “Entries 1 and 2 both use `/guides`. Set a distinct `routeBase` on entry 2.”

## 🔒 Access and local files

### A folder list isn't a grant

The packaged [base settings](../../../../Diginsight.SmartDocs.Web/appsettings.json) don't include a desktop registration. The desktop session cookie admits requests to the local viewer; it doesn't identify a reader. Direct folders and both collection versions read `space.access`, `space.access-file-required`, and `space.role-scope` alongside the [top-level access policy](../../../../Diginsight.SmartDocs.Web/Authorization/AccessFileProvider.cs).

For version 2, merge the entry and folder restrictions before binding the existing options. The [requirement resolver](../../../../Diginsight.SmartDocs.Web/Authorization/AccessRequirementResolver.cs#L34) adds the site and space minimums to `access.requires`. The [visibility evaluator](../../../../Diginsight.SmartDocs.Web/Authorization/SpaceVisibilityEvaluator.cs#L131) gives anonymous readers no permissions. For example, consider this root file:

```yaml
schema: smartdocs-metadata/v1
space:
  id: example.staff
  access: authenticated
  access-file-required: true
access: {}
```

The empty policy satisfies the presence requirement, not the sign-in requirement. An entry with `access: ""` and `accessFileRequired: false` can't relax either restriction. Conversely, setting `accessFileRequired: true` on a folder with no policy makes access unresolvable. A manifest can't supply top-level policy, permissions, role mappings, or credentials.

By default, the viewer shows all valid local files regardless of sign-in. With [RBAC enabled](./02-authrbac-handling.analysis.md#choosing-a-view), a mixed collection shows only the reader's visible spaces. When all valid spaces require access, the [root page](../../../../Diginsight.SmartDocs.Web/Endpoints/PageRouteGuard.cs) offers **Sign in** (HTTP 401). A signed-in reader without permission gets 403. Unresolvable policy isn't a permission grant in either view.

Don't pass local paths into [shell data](../../../../Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs#L263). Keep filtering navigation, pages, raw assets, and [search delivery](../../../../Diginsight.SmartDocs.Web/Endpoints/SearchEndpoints.cs#L221) through the existing reader. Refresh policy changes through the normal metadata provider. Don't turn a startup snapshot into a permanent permission decision. Desktop filtering doesn't replace operating-system file permissions.

### Invalid input and local boundaries

Treat a collection like an explicit selection of every listed folder. Before opening an unfamiliar folder, inspect its default file too: relative `..` and absolute local paths can name folders outside the collection directory. Don't discover siblings, expand variables, or follow links automatically.

For version 2, validate the manifest path, each root, and its metadata file before reading. Reject network shares, mapped network drives, device paths, drive roots as content roots, missing directories, and reparse points including ancestors. Keep [read and listing checks](../../../../Diginsight.SmartDocs.Web/ContentSources/FileSystemContentSource.cs#L45) after startup. Keep the loopback host, per-launch cookie, origin checks, content security policy, isolated Edge profile, and shutdown behavior.

**Not writable isn't the same as unreadable.** Missing metadata is normal. Read valid metadata even on read-only media. Never create, repair, or update it. A misnamed or retired carrier without a canonical file, unreadable bytes, or an invalid policy mustn't look like an empty folder, even when every property appears in the manifest.

Root metadata remains tolerant of future optional attributes. In version 2 entries, `x-` keys are ignorable annotations, for example `x-category: reference`. They never bind settings or permissions. The reader rejects other unknown manifest keys, including misspellings, storage settings and unknown nested switches. It also rejects duplicate keys, aliases, explicit tags, multiple documents, unsupported versions and files or lists outside the limits. Future required behavior needs a new version, not another extension.

The [reader](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L85) throws `InvalidDataException` for several validation failures. The previous error filter accepted `IOException` but missed `InvalidDataException` on .NET 10. [IsLaunchError](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L460) now accepts both. The packaged executable showed one corrective dialog and exited with code 1 for each of nine invalid launches.

## 🪟 Explorer and installation

The [installer](../../../../../devops/client/smartdocs-desktop.iss#L33) defines a folder command, a shared `open` action and an independent right-click command for each suffix. The folder command passes the directory to `--desktop`. The viewer resolves the default file itself, regardless of which application Windows associates with that extension.

Both suffixes reference the Windows program identifier (ProgID) `Diginsight.SmartDocs.Spaces` under `OpenWithProgids`. Their commands under `SystemFileAssociations` use the same quoted invocation, for example:

```text
"C:\Apps\SmartDocs Desktop\Diginsight.SmartDocs.Web.exe" --desktop "%1"
```

Use **Show more options** on Windows 11 for the classic commands. **Open in SmartDocs (RBAC enabled)** adds `--rbacenabled true` before the target. Leave `.spaces` default selection to Windows and the user. Double-click opens SmartDocs only when selected as the default. Keep the folder command. Don't claim `.yaml` or `.yml`. Dropping a file on the bare executable doesn't supply `--desktop` and isn't a supported launch path.

The earlier installer scheduled unconditional deletion of the legacy default. The new installer sets that default only for an unassociated type and removes it only when owned. An Inno Setup upgrade can append to the old uninstall log, so the uninstaller also saves a foreign legacy default and restores it if the old log removes it without a replacement. The [workflow](../../../../../.github/workflows/04.BuildSmartDocsDesktop.yml#L65) checks clean installation, competing registrations, reinstall and uninstall on a disposable runner. It doesn't prove a baseline upgrade or actual menu selection. Those remain [release gates](./01-spaces-handling.plan.md#exit-criteria-and-rollback-todo).

## 🔄 Compatibility and rollout

The reader separates filename recognition from version dispatch. Use this matrix when sharing a collection across installations:

| Input | Earlier viewer | New reader |
|---|---|---|
| Directory without a default | `local` at `/` | Unchanged, even for a directory named `demo.spaces`. |
| Directory with one valid default | `local` at `/` | Open the listed spaces instead, exactly as for the selected file. |
| Directory with conflicting or invalid defaults | `local` at `/` | Report the error before launching the viewer. Don't mount the directory instead. |
| `.smartdocs-spaces`, version 1 | Supported | Same IDs, routes, branding, and presentation precedence. Root access settings now participate in the optional RBAC preview. |
| `.spaces`, version 1 | Unsupported suffix | Same version 1 behavior; renaming alone doesn't opt into new semantics. |
| Either accepted suffix, version 2 | Unsupported | Identical minimal, partial, full, and mixed entries, with or without root metadata. |
| `.mdspaces`, `.filespaces`, arbitrary YAML, or an unknown version | Unsupported | Reject with the supported choices. |

Upgrade the reader first. Keep the original version 1 file and write a separate version 2 copy. Keep custom presentation inline when there's no metadata. Where both sources set a display field, remove the entry value to preserve version 1's folder preference, or keep it to override the folder in version 2. Retain explicit IDs and routes for old links. Compare visible titles, routes, access, and search results before switching. No migration writes to the content folders.

To restore single-folder opening, rename the only default to a non-default name such as `team.spaces` and reopen the folder. To roll back the viewer, open the untouched `.smartdocs-spaces` version 1 file explicitly in the earlier viewer. Renaming version 2 won't downgrade it. Live changes to the set of roots would require replacing the registry, content sources, watchers, cached navigation, search state, and browser state together. Reopening a collection avoids that complexity.

## 💡 Conclusion

Choose either suffix. Give a folder one default collection to open all its listed spaces, or open a named file to choose a different set. Start with `root`, add only the settings you want to change, or keep the full definition outside a read-only folder. That flexibility doesn't grant access to restricted content, add remote storage, or make older readers understand future mandatory behavior.

## 📚 References

- 📖 [Desktop installer guide](../../../../../devops/client/README.md) and [desktop validation record](../20261220.01-local-rendering/_validation/20261220.01-validation-sequence.md) [Repository]. These document the current workflow and earlier two-folder run. The record doesn't demonstrate a real Explorer menu selection.
- 📖 [Unified metadata contract](../../../06.00-reference/08-unified-metadata-contract.md), [legacy regression cases](../../../../../eng/metadata-checks/MetadataRegressionChecks.cs#L154) and [collection checks](../../../../../eng/metadata-checks/DesktopCollectionChecks.cs) [Repository]. These define field ownership and exercise both precedence rules.
- 📘 [Choosing a Windows file extension](https://learn.microsoft.com/en-us/windows/win32/shell/how-to-choose-a-file-type-extension) and [IANA media types](https://www.iana.org/assignments/media-types/media-types.xml) [Official]. Microsoft recommends checking existing registrations. IANA lists media types, not all products' suffixes.
- 📗 [GitHub Linguist language definitions](https://github.com/github-linguist/linguist/blob/main/lib/linguist/languages.yml) and [mime-db mappings](https://github.com/jshttp/mime-db/blob/master/db.json) [Verified community]. Both provide extension lists for comparison. Neither establishes ownership.
- 📘 [File types](https://learn.microsoft.com/en-us/windows/win32/shell/fa-file-types), [association arrays](https://learn.microsoft.com/en-us/windows/win32/shell/fa-associationarray), and [shell verbs](https://learn.microsoft.com/en-us/windows/win32/shell/fa-verbs) [Official]. These describe per-user registration and command quoting. They explain why a command can coexist with another default handler.
- 📘 [Windows 11 context menus](https://blogs.windows.com/windowsdeveloper/2021/07/19/extending-the-context-menu-and-share-dialog-in-windows-11/) and [default apps](https://support.microsoft.com/en-us/windows/apps/change-default-apps-in-windows) [Official]. These distinguish classic menu commands from modern integration. Windows lets the user choose the opener per suffix.
- 📘 [Inno Setup registry flags](https://jrsoftware.org/inno-setup/documentation/topic_registrysection.htm) and [uninstall log mode](https://jrsoftware.org/inno-setup/documentation/topic_setup_uninstalllogmode.htm) [Official]. Cleanup depends on the flags used at installation. Old log entries can survive an upgrade.

<!--
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
article_metadata:
  filename: "01-spaces-handling.analysis.md"
  created: "2026-12-24"
  last_updated: "2026-12-27"
-->
