---
title: "Spaces and site settings"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, reference]
description: "Space fields, which value wins when settings and content metadata meet, branding and desktop collections."
source_sets:
  - settings-sources
  - options-model
  - composition-root
  - domain-model
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.70-doc-reference-entry@1.3.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-11-02"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Spaces and site settings

Read this page when you add a set of content to a site, change how it is named and reached, or brand the site as your own. Use it also when a title or route isn't what you set; [content sources and storage](../03.00-architecture/10-sources-and-storage.md) explains how mounted spaces work. <!-- ^[smartdocs-web-shared/configuration-composition-precedence] -->

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [📋 Space fields](#space-fields)
- [🔀 Which value wins](#which-value-wins)
- [🎨 Brand the site](#brand-the-site)
- [🖥️ Desktop collections](#desktop-collections)
- [🔗 Used by](#used-by)
- [🔗 Related](#related)

## 🎯 Purpose

- **Kind**: configuration
- **Component**: `smartdocs-web`, with types from the shared library
- **Declared in**: `SiteOptions.cs` (`SiteOptions`, `SpaceOptions`) <!-- ^[smartdocs-web-shared/configuration-site-binding,smartdocs-web-shared/configuration-space-fields] -->

A **space** is one set of content mounted at its own address in a site; [Create a documentation space](../02.00-getting-started/04-create-a-documentation-space.md#newcomer-path) shows a folder becoming one. The switcher appears only when the site has more than one space; it lists them and marks the current one. <!-- ^[smartdocs-web-client/code-space-switcher] -->

On a local run with two sample spaces, open the switcher in the top bar. The list (1) names both spaces. <!-- ^[smartdocs-web-client/code-space-switcher] -->

![The space switcher open, listing the Team handbook and Product guide spaces](./images/sl-space-switcher.png)
<!-- capture: slot=sl-space-switcher; asset=images/sl-space-switcher.png; date=2026-12-30 -->

*The [space switcher](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/SpaceSwitcher.razor) listing two sample spaces (as of 30/12/2026).*

## 📋 Space fields

A deployment lists spaces in `Site:Spaces`. Keys below are relative to one entry, `Site:Spaces:<index>`, and all are read at startup. <!-- ^[smartdocs-web/configuration-space-keys] -->

In the picture, each folder in the settings (1 to 3) is one space on the site. Its title, icon and colours come from the folder's own `metadata.yml`. <!-- ^[smartdocs-web/environment-space-samples] -->

![Settings that list three folders, beside the site showing each folder as a space](../02.00-getting-started/images/sl-spaces-in-settings.png)

*Three entries in [`Site:Spaces`](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs), and the site they make (as of 30/12/2026).*

### Say where the content is

Only the storage fields have to come from the deployment when the content's own metadata supplies the rest. <!-- ^[smartdocs-web/configuration-space-keys] -->

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Source`<br>Example: `FileSystem` | Kind of storage <!-- ^[smartdocs-web-shared/configuration-space-storage-fields] --> | `Blob` or `FileSystem`; `Blob`<br>Depends on: any other value stops the host<br>Restart: Yes |
| `Blob:AccountUri`<br>Example: `<storage-account-uri>` | Storage account address <!-- ^[smartdocs-web/configuration-space-keys] --> | string; empty<br>Depends on: needed for `Blob`<br>Restart: Yes |
| `Blob:ContainerName`<br>Example: `<container-name>` | Storage container, not derived from `Id` <!-- ^[smartdocs-web/configuration-space-keys] --> | string; empty<br>Depends on: needed for `Blob`<br>Restart: Yes |
| `FileSystem:RootPath`<br>Example: `../docs` | Content folder, resolved against the host's content root <!-- ^[smartdocs-web-shared/configuration-space-storage-fields] --> | path; `.`<br>Depends on: `Source`<br>Restart: Yes |
| `FileSystem:WatchForChanges`<br>Example: `true` | Refreshes when files change <!-- ^[smartdocs-web/configuration-space-keys] --> | Boolean; `false`<br>Depends on: search availability<br>Restart: Yes |
| `FileSystem:SkipReparsePoints`<br>Example: `true` | Doesn't follow links or junctions <!-- ^[smartdocs-web/configuration-space-keys] --> | Boolean; `false`<br>Depends on: Desktop sets `true`<br>Restart: Yes |

If a watched folder is missing when the host starts, the host logs a warning, never watches it, and new pages stay missing until a restart. <!-- ^[smartdocs-web/code-live-watch-missing-root] -->

### Name and mount it

These fields decide the space's identity, address and look.

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Id`<br>Example: `example.docs` | Stable identity, needed to mount <!-- ^[smartdocs-web/configuration-space-keys] --> | string; empty<br>Depends on: metadata can supply it<br>Restart: Yes |
| `RouteBase`<br>Example: `/guides` | Mount point: `/` or one segment <!-- ^[smartdocs-web-shared/configuration-space-validation] --> | string; `/`<br>Depends on: only one space at the root<br>Restart: Yes |
| `Title`<br>Example: `Guides` | Display name; the `Id` is shown when empty <!-- ^[smartdocs-web-shared/configuration-space-fields] --> | string; empty<br>Depends on: metadata<br>Restart: Yes |
| `Icon`<br>Example: `📘` | Emoji or icon <!-- ^[smartdocs-web/configuration-space-keys] --> | string; empty<br>Depends on: `IconPath` wins<br>Restart: Yes |
| `IconPath`<br>Example: `images/icon.svg` | Image inside the space's content <!-- ^[smartdocs-web/configuration-space-keys] --> | path; empty<br>Depends on: replaces `Icon`<br>Restart: Yes |
| `StylesheetPath`<br>Example: `styles/space.css` | Stylesheet for this space only <!-- ^[smartdocs-web/configuration-space-keys] --> | path; empty<br>Depends on: metadata<br>Restart: Yes |
| `AccentColor`<br>Example: `#0f766e` | Colour of links and selections, and of the title bar when `HeaderColor` is empty <!-- ^[smartdocs-web/configuration-space-colours,smartdocs-content/data-key-space-colours] --> | `#rgb` or `#rrggbb`; empty<br>Depends on: another value stops the host<br>Restart: Yes |
| `AccentColorDark`<br>Example: `#5eead4` | The accent in dark themes <!-- ^[smartdocs-web/configuration-space-colours,smartdocs-content/data-key-space-colours] --> | `#rgb` or `#rrggbb`; `AccentColor`<br>Depends on: `AccentColor`<br>Restart: Yes |
| `HeaderColor`<br>Example: `#0f766e` | Colour of the title bar, behind white text <!-- ^[smartdocs-web/configuration-space-colours,smartdocs-content/data-key-space-colours] --> | `#rgb` or `#rrggbb`; empty<br>Depends on: metadata<br>Restart: Yes |
| `BodyColor`<br>Example: `#f2faf8` | Light background of the article, the side panes and the space's card <!-- ^[smartdocs-web/configuration-space-colours,smartdocs-content/data-key-space-colours] --> | `#rgb` or `#rrggbb`; empty<br>Depends on: metadata<br>Restart: Yes |
| `BodyColorDark`<br>Example: `#10201d` | The same background in dark themes <!-- ^[smartdocs-web/configuration-space-colours,smartdocs-content/data-key-space-colours] --> | `#rgb` or `#rrggbb`; the theme's own<br>Depends on: metadata<br>Restart: Yes |
| `Description`<br>Example: `Product guides` | Summary on the space index <!-- ^[smartdocs-web/configuration-space-keys] --> | string; empty<br>Depends on: metadata<br>Restart: Yes |
| `RepositoryUrl`<br>Example: `https://example.com/repo` | Link to the source repository <!-- ^[smartdocs-web/configuration-space-keys] --> | URL (web address); empty<br>Depends on: metadata<br>Restart: Yes |
| `DefaultTheme`<br>Example: `cosmo` | Theme of this space, with its own saved preference <!-- ^[smartdocs-web/configuration-space-keys] --> | theme id; empty<br>Depends on: a configured unknown id stops startup<br>Restart: Yes |
| `AllowGptBot`<br>Example: `false` | Lets GPTBot crawl public content, through `robots.txt` <!-- ^[smartdocs-web/configuration-space-keys] --> | Boolean; `false`<br>Depends on: anonymous visibility<br>Restart: Yes |

### Restrict a space

Access settings can only add restrictions. <!-- ^[smartdocs-web-shared/configuration-access-combination] --> An invalid or unreadable policy hides the space. A missing one hides it only when `AccessFileRequired` is `true`; otherwise the site default and the space's `Access` still apply. <!-- ^[smartdocs-content/security-access-fail-closed] --> See the [access policy schema](07-access-file-schema.md) for the policy keys.

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Access`<br>Example: `authenticated` | Minimum requirement set by the deployment <!-- ^[smartdocs-web/configuration-36] --> | empty or `authenticated`; empty<br>Depends on: site default and access policy<br>Restart: Yes |
| `AccessFileRequired`<br>Example: `true` | Hides the space unless it has a valid access policy <!-- ^[smartdocs-web/configuration-37] --> | Boolean; `false`<br>Depends on: metadata `access` section<br>Restart: Yes |
| `RoleScope`<br>Example: `example-scope` | Selects which scoped roles apply <!-- ^[smartdocs-web/configuration-45,smartdocs-web/code-108] --> | string; none<br>Depends on: [role provider](01-configuration-settings.md#siteauthorizationroleprovider)<br>Restart: Yes |

### Override stored renderings and search

A space can carry its own `Prerender` and `Search` values; a value left out is inherited from the site. <!-- ^[smartdocs-web-shared/configuration-prerender-options,smartdocs-web-shared/configuration-search-options] -->

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Prerender:Enabled`<br>Example: `true` | Reads stored renderings <!-- ^[smartdocs-web/configuration-prerender-keys] --> | Boolean; inherits<br>Depends on: site value<br>Restart: Yes |
| `Prerender:WriteBack`<br>Example: `false` | Stores renderings after serving <!-- ^[smartdocs-web/configuration-prerender-keys] --> | Boolean; inherits<br>Depends on: `Enabled` and write permission<br>Restart: Yes |
| `Prerender:MinSourceBytes`<br>Example: `4096` | Smallest source worth storing <!-- ^[smartdocs-web/configuration-prerender-keys] --> | integer; inherits<br>Depends on: `WriteBack`<br>Restart: Yes |
| `Search:Enabled`<br>Example: `true` | Includes the space in search <!-- ^[smartdocs-web/configuration-search-keys] --> | Boolean; inherits<br>Depends on: site value<br>Restart: Yes |
| `Search:ClientEnabled`<br>Example: `false` | Allows browser search of public content <!-- ^[smartdocs-web/configuration-search-keys] --> | Boolean; inherits<br>Depends on: site value<br>Restart: Yes |
| `Search:ImmutableFileSystem`<br>Example: `false` | Declares an unwatched folder unchanging <!-- ^[smartdocs-web/configuration-search-keys] --> | Boolean; `false`<br>Depends on: `FileSystem:WatchForChanges`<br>Restart: Yes |

This complete overlay mounts two local spaces and restricts the second:

```json
{
  "Site": {
    "Spaces": [
      {
        "Id": "handbook",
        "Title": "Team handbook",
        "Source": "FileSystem",
        "FileSystem": { "RootPath": "../handbook", "WatchForChanges": true }
      },
      {
        "Id": "guides",
        "RouteBase": "/guides",
        "Title": "Product guide",
        "Access": "authenticated",
        "Source": "FileSystem",
        "FileSystem": { "RootPath": "../guides", "WatchForChanges": true },
        "Search": { "ClientEnabled": false }
      }
    ]
  }
}
```

A restricted space needs sign-in configured; see [reader identity](01-configuration-settings.md#reader-identity-and-authorization). <!-- ^[smartdocs-web/code-route-page-guard] -->

## 🔀 Which value wins

On a site, the host reads each space's root `metadata.yml` once at startup and uses its `space` block to complete the configured entry. <!-- ^[smartdocs-web/configuration-space-composition] --> Restart the host after publishing a change to that block. <!-- ^[smartdocs-web-shared/configuration-composition-source] -->

In the picture, both sides give a title. The site uses the configured one (1), so the title in `metadata.yml` is crossed out. The description is only in `metadata.yml`, so it comes from there (2). <!-- ^[smartdocs-web/environment-space-samples] -->

![Two files that set a space's properties, and the site showing a value from each](../02.00-getting-started/images/sl-space-properties.png)

*A space as the [host](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Sites/SpaceMetadataComposer.cs) composes it from both files (as of 30/12/2026).*

| Fields | Rule |
|---|---|
| `RouteBase`, `Title`, `Icon`, `IconPath`, `StylesheetPath`, the five colours, `Description`, `RepositoryUrl`, `DefaultTheme`, `AllowGptBot` | a key present in configuration wins, even when empty; metadata fills absent keys <!-- ^[smartdocs-web-shared/configuration-composition-precedence,smartdocs-web/configuration-space-colours] --> |
| `Prerender`, `Search` | configuration first, then metadata, then, where there is one, the site value <!-- ^[smartdocs-web-shared/configuration-composition-precedence,smartdocs-web-shared/configuration-prerender-options] --> |
| `Id`, `Access`, `RoleScope` | unlike the keys above, a blank value in configuration counts as unset, so metadata fills it <!-- ^[smartdocs-web-shared/configuration-composition-precedence,smartdocs-web-shared/configuration-access-combination] --> |
| `AccessFileRequired` | `true` when either side sets it <!-- ^[smartdocs-web-shared/configuration-access-combination] --> |

The [unified metadata contract](08-unified-metadata-contract.md#space-identity-and-presentation) lists the matching `space` keys. This complete root file pairs with an entry that states only storage:

```yaml
schema: smartdocs-metadata/v1
space:
  id: example.guides
  route-base: /guides
  title: Product guide
  icon: "📘"
  description: Guides for the product.
```

The entry it completes can be this short:

```json
{
  "Site": {
    "Spaces": [
      { "Source": "FileSystem", "FileSystem": { "RootPath": "../guides" } }
    ]
  }
}
```

A wrong space setting has one of two effects. The host **refuses to start** when there is no space, an identifier is duplicated, a route has more than one segment or is duplicated, two spaces claim the root, the source is unknown, a `Blob` space has no container, a configured colour isn't `#rgb` or `#rrggbb`, or `Access` has another value. <!-- ^[smartdocs-web-shared/configuration-space-validation,smartdocs-web/configuration-space-colours] --> It **leaves one space out** when that space has no identifier after the merge, or when an identifier or route supplied by metadata collides with another. A space with a configured identifier still mounts if its metadata is invalid or unreadable. <!-- ^[smartdocs-web-shared/configuration-composition-skips] -->

A request goes to the prefixed space with the longest matching route, otherwise to the space at the root. With no root space, the root shows a generated index of spaces. <!-- ^[smartdocs-web-shared/configuration-route-resolution] -->

## 🎨 Brand the site

Branding and themes apply to the whole deployment, and all are read at startup. <!-- ^[smartdocs-web/configuration-branding-keys] -->

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Site:Branding:ProductName`<br>Example: `Example Docs` | Publisher name <!-- ^[smartdocs-web/configuration-branding-keys] --> | string; `Diginsight SmartDocs`<br>Depends on: `Site:Title`<br>Restart: Yes |
| `Site:Branding:LogoPath`<br>Example: `_branding/logo.svg` | Logo: a full web address, or a file looked up in the spaces <!-- ^[smartdocs-web-shared/configuration-branding-logo] --> | string; empty<br>Depends on: falls back to the icon<br>Restart: Yes |
| `Site:Branding:IconClass`<br>Example: `bi-book` | Icon when there is no logo <!-- ^[smartdocs-web/configuration-branding-keys] --> | icon class; `bi-lightbulb-fill`<br>Depends on: `LogoPath`<br>Restart: Yes |
| `Site:Branding:DefaultTheme`<br>Example: `cosmo` | Theme applied on first load <!-- ^[smartdocs-web/configuration-branding-keys] --> | theme id; empty<br>Depends on: theme list and space `DefaultTheme`<br>Restart: Yes |
| `Site:Branding:ThemesSelectionEnabled`<br>Example: `false` | Shows the theme list and **Reset theme** in the About menu <!-- ^[smartdocs-web/configuration-theme-switches] --> | Boolean; `true`<br>Depends on: nothing<br>Restart: Yes |
| `Site:Branding:ThemesSwitchEnabled`<br>Example: `false` | Shows the light and dark switch in the title bar <!-- ^[smartdocs-web/configuration-theme-switches] --> | Boolean; `true`<br>Depends on: nothing<br>Restart: Yes |
| `Site:Themes`<br>Example: see below | Replaces the built-in themes when it has an entry with an `Id` <!-- ^[smartdocs-web-shared/configuration-theme-catalog] --> | list of `Id`, `Name`, `Dark`, `Tokens`; empty<br>Depends on: every `DefaultTheme`<br>Restart: Yes |

A logo stored as content is served to everyone, even from a protected space, so don't put anything private in it. A path naming a metadata file is refused and the built-in icon is shown. <!-- ^[smartdocs-web/security-44,smartdocs-web/code-route-branding-logo] -->

The built-in themes are `cosmo`, `sandstone`, `solarized-light`, `minty`, `github-dark`, `darkly`, `nord` and `solarized-dark`. <!-- ^[smartdocs-web-shared/configuration-theme-catalog] --> This complete example brands a site and offers one theme of its own, which sets only four colour tokens:

```json
{
  "Site": {
    "Title": "Example Docs",
    "Branding": {
      "ProductName": "Example Docs",
      "IconClass": "bi-book",
      "DefaultTheme": "example"
    },
    "Themes": [
      {
        "Id": "example",
        "Name": "Example",
        "Dark": false,
        "Tokens": {
          "bg": "#ffffff",
          "fg": "#1f2328",
          "brand": "#2563eb",
          "topbar": "#1f6feb"
        }
      }
    ]
  }
}
```

## 🖥️ Desktop collections

SmartDocs Desktop builds its spaces from the folder or collection file you open, not from `Site:Spaces`. <!-- ^[smartdocs-web/configuration-precedence-desktop] --> A collection is a `.spaces` or `.smartdocs-spaces` YAML file of at most 64 KiB with 1 to 32 entries. A folder holding one `default.spaces` or `default.smartdocs-spaces` opens that file; the viewer also accepts the misspellings `defaut.spaces` and `defaut.smartdocs-spaces`. <!-- ^[smartdocs-web/code-desktop-collections,desktop-installer/configuration-collection-settings,smartdocs-web/code-desktop-target-folder] -->

In the picture, each line with a `root` in the file (1 to 3) is a space in the viewer. <!-- ^[smartdocs-web/environment-space-samples] -->

![A .spaces file that lists three folders, beside SmartDocs Desktop showing them](../02.00-getting-started/images/sl-spaces-in-collection.png)

*A collection file and the [desktop viewer](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.Collections.cs) that opened it (as of 30/12/2026).*

Version 2 needs only `root` for each entry. An entry's settings override the folder's root metadata, except that access requirements only tighten and a `roleScope` differing from the folder's stops the launch. <!-- ^[smartdocs-web/code-desktop-collections,desktop-installer/configuration-collection-settings] --> This complete example mixes a plain folder, a partial override and a full definition:

```yaml
version: 2
title: Team library
spaces:
  - root: guides
  - root: notes
    title: Local changes
    search: {enabled: false}
  - root: 'vendor\manual'
    id: example.manual
    routeBase: /manual
    title: Equipment manual
    icon: "📘"
    iconPath: images/logo.svg
    stylesheetPath: styles/manual.css
    accentColor: "#2563eb"
    accentColorDark: "#60a5fa"
    headerColor: "#1d4ed8"
    bodyColor: "#f1f5fe"
    bodyColorDark: "#161f31"
    description: Installation and maintenance instructions.
    repositoryUrl: https://example.org/manual
    defaultTheme: cosmo
    allowGptBot: false
    access: ""
    accessFileRequired: false
    roleScope: manuals
    search: {enabled: true, clientEnabled: false, immutableFileSystem: false}
    prerender: {enabled: false, writeBack: false, minSourceBytes: 0}
```

Desktop keeps folders watched and switches off unchanging-folder search, stored renderings and crawler opt-in even when a version 2 entry asks for them. <!-- ^[smartdocs-web/configuration-precedence-desktop] -->

Version 1 is the earlier form. It needs a top-level title, and each entry needs an identifier of lowercase letters, digits and hyphens, a title and a root. <!-- ^[smartdocs-web/code-desktop-collections] --> This complete example uses it:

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

## 🔗 Used by

| Consumer | How |
|---|---|
| Host startup | binds `Site`, composes the spaces and validates them <!-- ^[smartdocs-web-shared/configuration-site-binding] --> |
| Browser shell | receives each space's identity and presentation, not its storage settings <!-- ^[smartdocs-web/code-space-shell-projection] --> |

## 🔗 Related

- [Configuration settings](01-configuration-settings.md) — configuration sources and site-wide keys
- [Unified metadata contract](08-unified-metadata-contract.md) — the `space` and `access` sections
- [Content sources, storage and dependencies](../03.00-architecture/10-sources-and-storage.md) — how content reaches the host
- [Create a documentation space](../02.00-getting-started/04-create-a-documentation-space.md) — the steps in order
