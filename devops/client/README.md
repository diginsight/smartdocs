# SmartDocs Desktop installer

SmartDocs Desktop opens live Markdown folders on Windows 11 using the same viewer as the web site. Nothing needs to be uploaded or republished, and the existing publishing workflow is unchanged.

## Install and open

Download `SmartDocs-Desktop-<version>-win-x64-Setup.exe` from [GitHub Releases](https://github.com/diginsight/smartdocs/releases) when a desktop release is available. Releases are signed with a **self-signed** Diginsight certificate: this allows independent integrity checks against the published public certificate, but Windows does not trust this publisher by default. Expect an unknown-publisher or SmartScreen warning; don't treat this signature as a publicly trusted code-signing certificate. The installer is per-user. It includes .NET; it uses the installed Microsoft Edge browser in an app window.

- **One folder:** Right-click a folder, select **Show more options**, then **Open in SmartDocs**. SmartDocs opens `index.md` or a README if present; otherwise it lists the folder's documents.
- **Several folders:** Save the following YAML as `team.smartdocs-spaces`. Right-click the file and choose **Open in SmartDocs**; you can also double-click it if SmartDocs is its default app. The manifest's extension is `.smartdocs-spaces`, not `.yml`, so installing SmartDocs doesn't change how Windows opens other YAML files.

The installer gives both Explorer commands and `.smartdocs-spaces` files the blue document icon. The viewer launches Edge with a temporary isolated profile and disables browser-data sync for that launch; it doesn't change your normal Edge profile or device policies. If an already-installed preview shows an Edge sync-consent popup, dismiss it and install a rebuilt preview to pick up the new launch option.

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

Paths are relative to the manifest's directory; absolute paths to local folders also work. Space IDs and routes must be unique. If `routeBase` is omitted, the ID supplies it (`guides` becomes `/guides`). The viewer watches the selected folders; refresh an open article to pick up saved edits. Reopen the manifest to change which folders are mounted. The viewer doesn't write to the source folders or bypass their SmartDocs access rules.
Each folder can set its own display properties in its root `metadata.yml`:

```yaml
schema: smartdocs-metadata/v1
space:
  title: Project guides
  icon: "📚"
  description: Guides for the project.
  repository-url: https://github.com/example/project
```

The folder's `space:` values override the corresponding display values in a `.smartdocs-spaces` manifest; the manifest still defines each space's `id`, `routeBase`, and `root`. You can also set `icon-path`, `stylesheet-path`, and `default-theme` in `space:`. Keep `access` in the root metadata for reader permissions; display fields don't change access. A single-folder viewer uses the folder name as its site title when `space.title` is absent. Mermaid diagrams render from a bundled local script without a CDN connection; external media URLs remain unavailable in desktop mode.

## Build and release

With the public `smartdocs` and private `smartdocs.internal` checkouts as siblings, run from
the `smartdocs.internal` root with the .NET 10 SDK and Inno Setup 6 installed:

```powershell
winget install --id JRSoftware.InnoSetup --exact --scope user   # once, if Inno Setup 6 isn't installed
.\devops\scripts\02.00-build-installer.ps1 -Version 0.1.0
.\devops\scripts\02.01-run-installer.ps1 -Version 0.1.0 -Interactive $true
.\devops\scripts\02.02-publish-installer.ps1 -Version 0.1.0 -Environment devdoc -WhatIf
```

The scripts locate a sibling public checkout named `smartdocs.01` or `smartdocs`; pass `-PublicFolder <path>` if it is elsewhere. The build script finds `ISCC.exe` on `PATH`, through the Inno Setup uninstall registration, or in the per-user and Program Files install folders. Pass `-Iscc <path>` to use a different compiler. All three scripts require the same `-Version` and use the public checkout's `artifacts\smartdocs-desktop` by default; `-OutputDirectory <path>` overrides that location. The run script launches the specified installer and waits for it to finish. Pass `-Interactive $false` for a silent install, or `-WhatIf` to preview without installing.

The run script reports successful installations. Inno Setup exit code 2 means setup was cancelled before installation began; code 5 means it was cancelled or aborted during installation and may be incomplete. Both are reported as failures.

The publish script maps `-Environment devdoc` (also `devdocs`) to `diginsight/smartdocs`. It signs and timestamps a temporary copy with the matching private key in `Cert:\CurrentUser\My`, verifies it, and creates a release with the `desktop-v<version>` tag, generated notes, and `--latest=false`, like CI. It needs GitHub CLI authentication with release permission, Windows SDK SignTool, and network access to the timestamp service. It creates a missing tag at the public checkout's `HEAD`, which must already exist on GitHub; an existing tag must point to the same commit. Commit the source used for the build before publishing: a tag cannot represent uncommitted changes. It never replaces a tag or release; a failed publication can leave its newly created tag behind. If the tag was pushed separately, that push also triggers the CI release workflow, so coordinate the two publishers. `-WhatIf` previews without signing, creating the tag, or publishing; it does not verify the remote tag. The original local installer remains unsigned.

For commercial use of the compiler, see the [Inno Setup licensing terms](https://jrsoftware.org/inno-setup/purchase).

The unsigned development installer is built in `artifacts\smartdocs-desktop`. The installer source lives here in `devops\client`; CI attaches binaries to workflow runs and releases rather than committing them to Git.

To update the bundled Mermaid script, run `npm ci --prefix devops\client` and `npm run build:mermaid --prefix devops\client` before building the installer. Commit the regenerated bundle and its license notices together.

Run **Build SmartDocs Desktop** manually for an unsigned preview artifact. Push a tag such as `desktop-v0.1.0` to request a self-signed GitHub Release. The release environment needs two encrypted secrets: `SMARTDOCS_DESKTOP_SIGNING_PFX` (base64-encoded password-protected signing key) and `SMARTDOCS_DESKTOP_SIGNING_PFX_PASSWORD`. Restrict this environment to `desktop-v*` tags so ordinary branch runs cannot access the signing key; protect who can create release tags as well. Never commit the PFX or its password, including to a private repository. The public certificate is [smartdocs-desktop-signing.cer](smartdocs-desktop-signing.cer); another public copy can be published on a Diginsight-controlled site. Its SignTool SHA-1 thumbprint is `9F098FB7CADD4F15F11A6D0BB1C3C4125E0A64ED`; the SHA-256 digest of the certificate file is `036D59F25AC345FEF859B0689CFC668AD6C762A7D97146E27FFAE5EFC68197E7`. Compare the SHA-256 digest through a separate trusted channel before relying on a downloaded certificate; downloading both the installer and certificate from the same compromised source does not establish identity.

To inspect an installer, use `Get-AuthenticodeSignature` in PowerShell and compare its `SignerCertificate.Thumbprint` with the independently confirmed fingerprint. SignTool `verify /pa /sha1 <fingerprint> <installer>` checks the signature and file digest, but returns an *untrusted root* error on an ordinary Windows machine; that error is expected for a valid self-signed signature, whereas a digest mismatch is not. The release job accepts only the expected untrusted-root result after checking the exact signer and never claims public Windows trust. Avoid installing this certificate in your trusted root store just to suppress a warning. A publicly trusted publisher requires a certificate issued through a trusted code-signing provider.
