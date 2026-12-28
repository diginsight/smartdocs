---
title: "Desktop support for .spaces and .smartdocs-spaces: implementation plan"
author: "GitHub Copilot"
date: "2026-12-24"
categories: [issue, plan, desktop]
description: "Plan one desktop format for .spaces and .smartdocs-spaces with folder-only entries, full inline definitions, and tests for read-only roots."
goal: "Open .spaces and .smartdocs-spaces directly or through a folder's default collection. Keep single-folder behavior when no default exists. Preserve version 1 and support mixed folder-only, partial, and full definitions without requiring metadata.yml or edits to content or application settings."
status: in-progress
publish: false
---

# Desktop support for .spaces and .smartdocs-spaces: implementation plan

## 🎯 Goal and scope

Choose **Open in SmartDocs** on a file or folder. With one [default collection](./01-spaces-handling.analysis.md#opening-a-folder-with-a-default-collection), opening the folder should show the listed spaces instead of the folder itself. Without a default, the folder remains a single space. In version 2, each entry needs only `root` and can supply any or all 19 non-storage space settings. Save the collection outside the content tree when you can't write there. Reopen the file or folder after changing the selection.

The [two extensions](./01-spaces-handling.analysis.md#choosing-a-file-extension) share one YAML format per version. Neither suffix limits which properties you can use. This plan targets the existing Windows 11 x64 desktop viewer, .NET 10, Edge, and Inno Setup.

Use the same `team` fixture under both suffixes. The first folder has metadata. The second is a read-only manual with no metadata. The third inherits all but its title and search switch:

```yaml
version: 2
spaces:
  - root: 'product\docs'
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
    search: {enabled: true, clientEnabled: false, immutableFileSystem: false}
    prerender: {enabled: false, writeBack: false, minSourceBytes: 0}
  - root: 'releases\docs'
    title: Local changes
    search: {enabled: false}
```

With the [product and release metadata](./01-spaces-handling.analysis.md#minimal-entries-for-self-describing-folders), expect **team** at `/`, then **Product guides** at `/guides`, **Equipment manual** at `/manual`, and **Local changes** at `/changes`. The manual uses host search. The last entry retains `example.releases` but doesn't participate in search.

For the folder test, save the same YAML as `Team\default.spaces` and open `Team`. Expect the same three spaces, not `Team` as a fourth. The index title becomes **default** because the file has no `title`. Opening `Team\default.spaces` explicitly must produce the same result.

## 📚 Table of contents

- [🎯 Goal and scope](#goal-and-scope)
- [📋 Open decisions](#open-decisions)
- [🔎 Discovery](#discovery-done)
- [📂 Read both manifest versions](#read-both-manifest-versions-done)
- [📁 Select a folder's default collection](#select-a-folders-default-collection-done)
- [🧭 Resolve local spaces](#resolve-local-spaces-done)
- [🪟 Register Explorer commands](#register-explorer-commands-done)
- [🧪 Prove the installed workflow](#prove-the-installed-workflow-todo)
- [🚦 Exit criteria and rollback](#exit-criteria-and-rollback-todo)
- [🗂️ Park lot](#park-lot)
- [📚 References](#references)

## 📋 Open decisions

None for this scope. An explicit file always wins. A folder can select one default, never a merge of several files. Version 2 uses explicit entry values first, then folder metadata, then desktop defaults, with stricter access and read-only limits always enforced. Version 1 keeps folder-first presentation. The [compatibility matrix](./01-spaces-handling.analysis.md#compatibility-and-rollout) applies regardless of the Windows default application.

## 🔎 Discovery (✅ done)

- Located preview 0.1.6. No disposable Windows 11 profile is available for this run. Installer sign-off is blocked; leave the working installation and its file associations untouched. (✅ done)

## 📂 Read both manifest versions (✅ done)

1. Captured the pre-change baseline in [MetadataRegressionChecks.cs](../../../../../eng/metadata-checks/MetadataRegressionChecks.cs#L154). `test-metadata` passed for `local` at `/`, all seven presentation fields, separate branding, explicit and default routes, the version 1 slug restriction, and a `demo.spaces` directory. (✅ done)
2. [DesktopViewer.FromArgs](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L45) accepts one target, recognizes both suffixes case-insensitively, and dispatches by the explicit YAML version regardless of key order. The bounded reader and version 1 deserializer passed regression checks. (✅ done)
3. [ReadCollection](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Collections.cs#L14) accepts one UTF-8 version 2 mapping with optional nonblank `title` and 1–32 ordered `spaces` entries. Only `root` is required. Both suffixes passed the minimal and [full definition](./01-spaces-handling.analysis.md#full-definition-for-a-read-only-folder) tests. (✅ done)
4. Mapped camelCase properties, including both nested groups, to the [shared space fields](../../../../Diginsight.SmartDocs.Web/Metadata/MetadataDocument.cs#L27) and [metadata value checks](../../../../Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs#L242). [DesktopCollectionChecks](../../../../../eng/metadata-checks/DesktopCollectionChecks.cs) covers invalid values, unknown and duplicate keys, annotations, storage, policy mappings, multiple documents, aliases, unsupported versions, 0/1/32/33 entries and 65,536/65,537 bytes with multibyte text. (✅ done)
5. Both selection errors list the supported targets. [IsLaunchError](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L460) includes `InvalidDataException`. Checked the [desktop error handler](../../../../Diginsight.SmartDocs.Web/Program.cs#L50) against the packaged executable: one dialog, a correction with the affected entry or entries where applicable, then exit 1. See [nine launch guards](./_validation/20261224.03-validation-sequence.md#launch-guards). (✅ done)

## 📁 Select a folder's default collection (✅ done)

1. The [directory branch of FromArgs](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L52) validates the directory before looking there for `default.spaces` or `default.smartdocs-spaces`. Case-insensitive matches include `defaut.spaces` and `defaut.smartdocs-spaces`. Tests exclude ordinary subdirectories, unrelated names, parents, and descendants. (✅ done)
2. Verified the single-folder branch only for absence. One match uses the explicit file reader with manifest-relative paths. Neither an explicit file nor an entry, including `root: .`, triggers further discovery. (✅ done)
3. The packaged viewer named both conflicting files and suggested opening one or renaming the others. A denied listing, junction, lock or malformed default stopped startup instead of mounting the folder. An absent selected file failed the same reader's existence check. (✅ done)
4. [Desktop regression checks](../../../../../eng/metadata-checks/DesktopCollectionChecks.cs) matched folder and file results for all four names and both versions, including mixed case, a different working directory, `root: .`, a child default, and an unlisted sibling. Compared the title and serialized ordered space options, including routes, access, and search settings. (✅ done)
5. Passed absence, unrelated `team.spaces`, parent/child defaults, both suffixes together, alias conflict, failed lookup, unsafe and unreadable defaults, invalid YAML and missing roots. Explicit selection beside conflicting defaults worked. Only genuine absence produced `local`. (✅ done)

## 🧭 Resolve local spaces (✅ done)

This work depends on version dispatch. Keep the desktop result in the existing in-memory configuration path so all consumers bind the same list.

1. [Local path checks](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Collections.cs#L73) passed for relative paths, `.` and `..`, fully qualified paths, spaces, Unicode, a different working directory and relocating the collection. Rejected ambiguous drive paths, network/device paths, drive roots, missing folders and junctions in both manifest and content ancestry. (✅ done)
2. [ReadMetadata](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Collections.cs#L211) reads a present file once per entry at startup with [MetadataParser.MaxBytes](../../../../Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs#L23) and root scope. Tested missing file, absent `space`, malformed policy, oversized or locked bytes, [retired and misnamed carriers](../../../../Diginsight.SmartDocs.Web/Metadata/ContentMetadataProvider.cs#L113) and a write-denied manual. (✅ done)
3. Verified [per-setting precedence](./01-spaces-handling.analysis.md#resolving-each-space) before [Configure](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L153), including conflicting titles, a cleared `iconPath`, `false`, `0`, omitted siblings, and removing overrides on reopen. (✅ done)
4. Tested dotted IDs, bare folders, generated `space-1` and `space-2`, a single `/`, inherited `/` in a collection, an explicit conflicting `/`, duplicate IDs and routes, and equal or nested paths. A collision rejects both entries by number before [SpaceRegistry](../../../../Diginsight.SmartDocs.Web.Shared/Sites/SpaceRegistry.cs#L112) performs final validation. (✅ done)
5. Verified the stricter `access` and `accessFileRequired` settings, conflicting `roleScope` rejection, and independent policy. Local storage, watching, and reparse exclusion stay on. `allowGptBot`, `search.immutableFileSystem`, `prerender.enabled`, and `prerender.writeBack` stay off with diagnostics. The threshold, [web composer branch](../../../../Diginsight.SmartDocs.Web/Program.cs#L156), packaged settings, and version 1 semantics remain intact. (✅ done)
6. Verified the [mounted image](../../../../Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs#L306) and computed style `rgb(21, 123, 91)` in visible Edge. The [desktop filter](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L270) served the selected stylesheet as `text/css` and another CSS file as `application/octet-stream`. Invalid external and escaping paths failed regression tests. (✅ done)
7. Compared ordered settings, aliases for two checkouts, mixed overrides and invalid entries under both suffixes. The [Edge checks](./_validation/20261224.03-validation-sequence.md) verified host and disabled search, independent restrictions and no restricted shell, navigation, page, asset or search data. The bound `false` settings exclude every entry from [scheduler registration](../../../../Diginsight.SmartDocs.Web/Program.cs#L330). (✅ done)

## 🪟 Register Explorer commands (✅ done)

This section covers the installer definitions and workflow code. Actual installation, registry and Explorer verification remain open below.

1. Compiled [smartdocs-desktop.iss](../../../../../devops/client/smartdocs-desktop.iss#L33) with the original application ID, per-user installation, folder command, icon, and ProgID. Both `OpenWithProgids` entries name `Diginsight.SmartDocs.Spaces` with [empty string data](https://learn.microsoft.com/en-us/windows/win32/shell/how-to-include-an-application-on-the-open-with-dialog-box). (✅ done)
2. Added both classic **Open in SmartDocs** verbs and icons under `SystemFileAssociations`, plus the standard **Open** action. All use `"{app}\Diginsight.SmartDocs.Web.exe" --desktop "%1"` without writing `UserChoice` or YAML associations. Compiled preview 0.1.7; installed behavior remains a separate gate. (✅ done)
3. Compiled the merged-registration guard and conditional legacy cleanup. No `.spaces` default write. New uninstall records target owned verbs, values and ProgID. The handler saves a foreign legacy default before older logs run and restores it only if no replacement exists. (✅ done)
4. Extended [the desktop workflow](../../../../../.github/workflows/04.BuildSmartDocsDesktop.yml#L65) with a hosted-runner guard, clean install, reinstall, competing handlers, changed defaults and uninstall. Assertions cover quoted commands, icons, Open With values, stale registrations and preserved foreign values without assuming shared keys disappear. YAML and PowerShell syntax passed; execution remains a release gate. (✅ done)

## 🧪 Prove the installed workflow (🟡 todo)

1. The isolated [MetadataChecks build](../../../../../eng/metadata-checks/MetadataChecks.csproj) succeeded with zero warnings or errors. [test-metadata, test-authorization, test-navigation, test-search, and test-prerender](../../../../../eng/metadata-checks/Program.cs#L42) passed, including 297 authorization and 52 navigation assertions. (✅ done)
2. On Windows 11, exercise clean install and upgrade from the baseline. Open both suffixes with both YAML versions via **Show more options** > **Open in SmartDocs**, **Open with**, and the quoted command line. Exercise double-click with SmartDocs selected, then with a different default. Leave the upgraded viewer installed for the remaining scenarios. (🟡 todo)
3. Visible Edge opened the non-writable manual without metadata, first as **manual** at `/manual`, then as **Equipment manual** in standalone and mixed collections under both suffixes. The write probe failed as required. Verified order, image, theme, CSS, server search, disabled search, and an unchanged manual tree in the console build. (✅ done)
4. Opened the [minimal fixture](./01-spaces-handling.analysis.md#minimal-entries-for-self-describing-folders) under both suffixes in the console build. Refresh showed **Updated product guide**. Editing the list left two cards until reopen, then only `/guides`. The removed space disappeared from the shell and navigation and its search manifest returned `404`. (✅ done)
5. The mixed-access fixture showed only **Product guides**. The restricted home returned `503`. Malformed YAML, a missing folder and duplicate routes each produced one corrective dialog in the packaged executable. All 22 successful launches in the final Edge run released their ports and removed their profiles. (✅ done)
6. The console run matched the explicit file and `--desktop "Team"` from its parent for both defaults. Renaming the file retained the running collection and restored **Folder home** on reopen. To do: repeat from Explorer with another double-click owner, including conflicting and malformed defaults. Require the same cards, routes, search results, errors and fallback behavior. (🟡 todo)
7. Recorded the [visible console, Edge and packaged launch checks](./_validation/20261224.03-validation-sequence.md) with exact observations, screenshots and exclusions. To do: run the disposable installer checks and repeat steps 3–6 on the upgraded installation. Record the actual Explorer and Windows results in a separate [validation sequence](../../../../../.github/instructions/testing-validation.instructions.md#L29). Block sign-off on missing evidence or any failure. (🟡 todo)

## 🚦 Exit criteria and rollback (🟡 todo)

- Updated the [desktop guide](../../../../../devops/client/README.md#L9) and [metadata reference](../../../06.00-reference/08-unified-metadata-contract.md#L183) with both versions and suffixes, default discovery, examples, precedence, access, limits, collisions, read-only paths, Windows defaults, reopening, migration and rollback. (✅ done)
- The reader and console checks passed folder/file and suffix comparisons, invalid default rejection, read-only loading and policy enforcement. To do: confirm these invariants on the installed build. Any mismatch blocks release. (🟡 todo)
- The five regression suites passed. The [hosted comparison](./_validation/20261224.03-validation-sequence.md#sequence-and-results) matched the [earlier storage-only run](./_validation/20261224.01-validation-sequence.md) for ordered cards, routes and visibility. To do: require passing installer and Explorer evidence, including the same version 1 file before and after upgrade. Any difference in routes, presentation or visibility blocks release. (🟡 todo)
- Rehearse rollback in the test profile. Change the legacy default after upgrade, uninstall the preview, and require both foreign defaults and verbs to survive. In a clean profile, reinstall the baseline and open the retained version 1 `.smartdocs-spaces` file. Require the original collection without metadata or settings changes. A suffix change alone can't convert version 2. (🟡 todo)

## 🗂️ Park lot

- Live membership changes in a running viewer → defer. Reopening creates a coherent new registry, watcher set, and search state. (📌 next steps)
- Remote sources and interactive reader sign-in → defer. They need a separate storage and identity design. (📌 next steps)
- First-level Windows 11 shell integration and executable drag-and-drop → defer. The supported workflows use the classic verb and explicit desktop switch. (📌 next steps)
- Additional renderers → defer. The neutral extension doesn't require a renderer change. (📌 next steps)
- Additional `.mdspaces` and `.filespaces` aliases → closed: no existing compatibility requirement justifies more file associations. (📌 next steps)

## 📚 References

- 📖 [Spaces handling analysis](./01-spaces-handling.analysis.md) [Repository]. This design baseline distinguishes the verified reader from the unverified Windows installation.
- 📘 [Windows file registration](https://learn.microsoft.com/en-us/windows/win32/shell/fa-file-types) and [Inno Setup uninstall events](https://jrsoftware.org/inno-setup/documentation/topic_scriptevents.htm) [Official]. These describe ownership and cleanup. Use them for the competing-handler upgrade tests.

<!--
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
article_metadata:
  filename: "01-spaces-handling.plan.md"
  created: "2026-12-24"
  last_updated: "2026-12-24"
-->
