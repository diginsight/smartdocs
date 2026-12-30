# SmartDocs Desktop installer

SmartDocs Desktop opens live Markdown folders on Windows 11 using the same viewer as the web site. Nothing needs to be uploaded or republished, and the existing publishing workflow is unchanged.

## Install and open

Download `SmartDocs-Desktop-<version>-win-x64-Setup.exe` from [GitHub Releases](https://github.com/diginsight/smartdocs/releases) when a desktop release is available. Releases are signed with a **self-signed** Diginsight certificate: this allows independent integrity checks against the published public certificate, but Windows does not trust this publisher by default. Expect an unknown-publisher or SmartScreen warning; don't treat this signature as a publicly trusted code-signing certificate. The installer is per-user. It includes .NET; it uses the installed Microsoft Edge browser in an app window.

- **One folder:** Right-click the folder, select **Show more options**, then **Open in SmartDocs**. Without a default collection, SmartDocs opens the folder at `/` as `local`. It shows `index.md`, a README, or a document listing.
- **A collection:** Save the YAML below as `team.spaces` or `team.smartdocs-spaces`. Both extensions use exactly the same format. Use **Open in SmartDocs** or **Open with**. Double-click uses your Windows default for that extension. Choose it under **Settings > Apps > Default apps**. The installer doesn't claim `.spaces` or ordinary YAML files. It registers the legacy default only if unassociated.
- **A folder that opens a collection:** Put one `default.spaces` or `default.smartdocs-spaces` directly in the folder. Opening the folder then opens that file instead, without adding the parent as another space. The alternate spellings `defaut.spaces` and `defaut.smartdocs-spaces` also work. Matching ignores case.

If **Open with** > **Diginsight.SmartDocs.Web** shows a generic icon, install the updated desktop build. Explorer uses the icon embedded in the viewer for that entry and for **Open** when SmartDocs is the default. Replacing `smartdocs.ico` alone won't update the executable.

Before opening an unfamiliar folder, inspect its default file: `..` and absolute paths can select folders outside it. SmartDocs doesn't search parents or descendants, expand defaults inside entries (even `root: .`), or choose between conflicting files. An unreadable, invalid, or ambiguous default stops the launch. Open a specific file to bypass discovery. Rename the only default to `team.spaces` and reopen the folder to restore single-folder behavior.

You can also run the viewer directly from the installation directory:

```powershell
.\Diginsight.SmartDocs.Web.exe --desktop "D:\Team notes"
.\Diginsight.SmartDocs.Web.exe --desktop "D:\Team notes\team.spaces"
```

Edge runs in an isolated temporary profile with sync disabled. Closing the viewer stops its local host.

When you save the open Markdown file, the connected viewer updates it automatically. It keeps your passage in view and restores the caret or selection when it can identify the same text. If you don't see an edit, refresh the page. Reopen the collection after changing its membership, order or space settings.

## Choose reader access

**Desktop filtering is a preview, not a lock.** Anyone who can read the files can open them in another editor. If a reader must not see the source, keep it on a protected server.

**Sign in** is available in both views. The viewer starts signed out, without prompting. Choose whether to apply role-based access control (RBAC) before the folder or collection path:

| Filtering | Launch from the installation directory | What you see |
|---|---|---|
| Off (default) | `.\Diginsight.SmartDocs.Web.exe --desktop --rbacenabled $false "D:\Team notes"` | The **All files** badge means you can see all valid local files before and after sign-in. No role plugin loads. |
| On | `.\Diginsight.SmartDocs.Web.exe --desktop --rbacenabled $true "D:\Team notes\team.spaces"` | No access badge. You see public content before sign-in. After sign-in, the viewer uses your app roles or the configured plugin's replacement roles. |

Omitting `--rbacenabled` is the same as passing `$false`. Outside PowerShell, use `true` or `false`. In Explorer, use **Show more options** > **Open in SmartDocs** for authoring or **Open in SmartDocs (RBAC enabled)** for the filtered preview. Both commands work with folders and both collection extensions. The extra command doesn't change double-click behavior.

Select **Sign in** in the header or on a protected page. Sign-in uses the system browser and reloads the current page on success. Missing registration settings, cancellation, or a failed role lookup leave visibility unchanged. Reopen to change filtering, switch accounts, refresh roles, or pick up new settings. The viewer keeps tokens in memory. Closing it doesn't sign you out of your system browser.

To enable sign-in, [configure a desktop public client](../../src/docs/06.00-reference/01-configuration-settings.md#desktop-sign-in) in the installed settings. Set `Desktop:SignIn:Scopes` explicitly so sign-in also works with RBAC off. For a hosted preview, match the site's access rules, assignments, and role scopes. Package any required plugin under `plugins`. A missing configured plugin stops an RBAC-enabled launch rather than silently using token roles.

Direct folders and both collection versions read the top-level `access` policy plus `space.access`, `space.access-file-required`, and `space.role-scope`. Neither metadata nor a collection can switch RBAC on or off. Bypassing permissions doesn't repair invalid policy, supply a missing required policy, enable writes, or follow junctions.

## Version 2: start with folders

For example, save this beside two folders named `guides` and `notes`. Neither needs `metadata.yml`:

```yaml
version: 2
spaces:
  - root: guides
  - root: notes
```

Without metadata, `team.spaces` shows **team** at `/`, with links to `/guides` and `/notes`. Set a collection `title` to replace the filename. Save one UTF-8 YAML document of at most 64 KiB with 1–32 entries. Each `root` is relative to the file or a fully qualified local drive path. Use separate, non-nested directories. Network and device paths, drive roots, symbolic links and junctions aren't supported.

### Mix folder settings, overrides and complete definitions

Here `guides` supplies its own settings, `notes` gets a local title and search override, and the read-only `vendor\manual` needs no metadata. The third entry shows all 19 supported settings. You can also use it alone.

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

An entry overrides individual [root metadata settings](../../src/docs/06.00-reference/08-unified-metadata-contract.md#space-identity-and-presentation). Omit a field to inherit it. For example, this `guides\metadata.yml` makes the first entry **Product guides** at `/product`:

```yaml
schema: smartdocs-metadata/v1
space:
  id: example.product
  route-base: /product
  title: Product guides
  search: {client-enabled: false}
```

- **Identity and routing:** `id` defaults to `space.id`, then a unique folder name, then `space-<position>` (two unnamed `docs` folders get `space-1` and `space-2`). Use ASCII letters, digits, `.`, `-` or `_`, starting with a letter or digit. Set a stable `id` before reordering. `routeBase` defaults to `space.route-base`, then `/<id>`. Use a single segment such as `/manual`. Only a single entry may explicitly mount at `/`; with multiple entries, an inherited `/` becomes `/<id>`. Give duplicate checkouts distinct IDs **and** routes, compared without case.
- **Display:** `title` defaults to the root title, then the folder name. Use `iconPath: ""` to clear an inherited image. Image and CSS paths are relative to the content root, not the collection. Only the selected local stylesheet is served as CSS. Use a built-in theme and an HTTP(S) repository URL. External media remain blocked; Mermaid uses the bundled script.
- **Access:** The folder and entry can each require authentication or a policy file. Neither can relax the other. Conflicting role scopes stop the launch. With RBAC on, a fully restricted collection shows **Sign in to continue** before sign-in. Invalid or unreadable metadata stops a version 2 launch even with a complete entry.
- **Search and storage:** `search.enabled: false` excludes a space. `clientEnabled: false` keeps searches on the local host; otherwise eligible public content may use browser search. Nested settings inherit independently. Explicit `false` and `0` count. Desktop watches live folders and disables immutable snapshots, stored renders, write-back and crawler opt-in even when requested.
- **Editing the collection:** Use `x-category: reference` for inert entry annotations. Don't add provider settings, credentials, permissions, YAML aliases, explicit tags or unknown options. A new required behavior needs a new format version.

## Version 1 and rollback

Keep an original `team.smartdocs-spaces` for older viewers. Both extensions accept version 1 in the new reader:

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

Version 1 requires a collection title plus `id`, `title` and `root` for every entry. IDs and route segments use `[a-z0-9][a-z0-9-]{0,62}`. The file owns the IDs, routes and branding; missing routes default to `/<id>`. The folder wins for display settings. As with a folder opened without a default, the viewer filters by root policy only with RBAC on.

Upgrade the reader first. Convert a **copy** to version 2, keep explicit IDs and routes, and omit duplicate display values where the folder should still win. Compare titles, routes, visibility and search before switching. To roll back, reinstall the earlier viewer and open the original version 1 `.smartdocs-spaces` file. Changing the extension doesn't convert a version 2 file.

## Build and release

With the public `smartdocs` and private `smartdocs.internal` checkouts as siblings, run from
the `smartdocs.internal` root with the .NET 10 SDK and Inno Setup 6 installed:

```powershell
winget install --id JRSoftware.InnoSetup --exact --scope user   # once, if Inno Setup 6 isn't installed
.\devops\scripts\02.01-build-installer.ps1 -Version 0.1.0
.\devops\scripts\02.02-run-installer.ps1 -Version 0.1.0 -Interactive $true
.\devops\scripts\02.03-publish-installer.ps1 -Version 0.1.0 -Environment devdoc -WhatIf
```

The scripts locate a sibling public checkout named `smartdocs.01` or `smartdocs`; pass `-PublicFolder <path>` if it is elsewhere. The build script finds `ISCC.exe` on `PATH`, through the Inno Setup uninstall registration, or in the per-user and Program Files install folders. Pass `-Iscc <path>` to use a different compiler. All three scripts require the same `-Version` and use the public checkout's `artifacts\smartdocs-desktop` by default; `-OutputDirectory <path>` overrides that location. The run script launches the specified installer and waits for it to finish. Pass `-Interactive $false` for a silent install, or `-WhatIf` to preview without installing.

The run script reports successful installations. Inno Setup exit code 2 means setup was cancelled before installation began; code 5 means it was cancelled or aborted during installation and may be incomplete. Both are reported as failures.

The publish script maps `-Environment devdoc` (also `devdocs`) to `diginsight/smartdocs`. It signs and timestamps a temporary copy with the matching private key in `Cert:\CurrentUser\My`, verifies it, and creates a release with the `desktop-v<version>` tag, generated notes, and `--latest=false`, like CI. It needs GitHub CLI authentication with release permission, Windows SDK SignTool, and network access to the timestamp service. It creates a missing tag at the public checkout's `HEAD`, which must already exist on GitHub; an existing tag must point to the same commit. Commit the source used for the build before publishing: a tag cannot represent uncommitted changes. It never replaces a tag or release; a failed publication can leave its newly created tag behind. If the tag was pushed separately, that push also triggers the CI release workflow, so coordinate the two publishers. `-WhatIf` previews without signing, creating the tag, or publishing; it does not verify the remote tag. The original local installer remains unsigned.

For commercial use of the compiler, see the [Inno Setup licensing terms](https://jrsoftware.org/inno-setup/purchase).

The unsigned development installer is built in `artifacts\smartdocs-desktop`. The installer source lives here in `devops\client`; CI attaches binaries to workflow runs and releases rather than committing them to Git.

The desktop publish sets `SmartDocsDesktopPublish=true` to embed [smartdocs.ico](smartdocs.ico) in the Windows executable. The installer check compares the executable's default icon with the installed icon file at all six sizes.

To update the bundled Mermaid script, run `npm ci --prefix devops\client` and `npm run build:mermaid --prefix devops\client` before building the installer. Commit the regenerated bundle and its license notices together.

Run **Build SmartDocs Desktop** manually for an unsigned preview artifact. Push a tag such as `desktop-v0.1.0` to request a self-signed GitHub Release. The release environment needs two encrypted secrets: `SMARTDOCS_DESKTOP_SIGNING_PFX` (base64-encoded password-protected signing key) and `SMARTDOCS_DESKTOP_SIGNING_PFX_PASSWORD`. Restrict this environment to `desktop-v*` tags so ordinary branch runs cannot access the signing key; protect who can create release tags as well. Never commit the PFX or its password, including to a private repository. The public certificate is [smartdocs-desktop-signing.cer](smartdocs-desktop-signing.cer); another public copy can be published on a Diginsight-controlled site. Its SignTool SHA-1 thumbprint is `9F098FB7CADD4F15F11A6D0BB1C3C4125E0A64ED`; the SHA-256 digest of the certificate file is `036D59F25AC345FEF859B0689CFC668AD6C762A7D97146E27FFAE5EFC68197E7`. Compare the SHA-256 digest through a separate trusted channel before relying on a downloaded certificate; downloading both the installer and certificate from the same compromised source does not establish identity.

To inspect an installer, use `Get-AuthenticodeSignature` in PowerShell and compare its `SignerCertificate.Thumbprint` with the independently confirmed fingerprint. SignTool `verify /pa /sha1 <fingerprint> <installer>` checks the signature and file digest, but returns an *untrusted root* error on an ordinary Windows machine; that error is expected for a valid self-signed signature, whereas a digest mismatch is not. The release job accepts only the expected untrusted-root result after checking the exact signer and never claims public Windows trust. Avoid installing this certificate in your trusted root store just to suppress a warning. A publicly trusted publisher requires a certificate issued through a trusted code-signing provider.
