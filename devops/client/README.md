# SmartDocs Desktop installer

SmartDocs Desktop opens live Markdown folders on Windows 11 using the same viewer as the web site. Nothing needs to be uploaded or republished, and the existing publishing workflow is unchanged.

## Install and open

Download `SmartDocs-Desktop-<version>-win-x64-Setup.exe` from [GitHub Releases](https://github.com/diginsight/smartdocs/releases) when a signed desktop release is available. The installer is per-user. It includes .NET; it uses the installed Microsoft Edge browser in an app window.

- **One folder:** Right-click a folder, select **Show more options**, then **Open in SmartDocs**. SmartDocs opens `index.md` or a README if present; otherwise it lists the folder's documents.
- **Several folders:** Save the following YAML as `team.smartdocs-spaces`. Right-click the file and choose **Open in SmartDocs**; you can also double-click it if SmartDocs is its default app. The manifest's extension is `.smartdocs-spaces`, not `.yml`, so installing SmartDocs doesn't change how Windows opens other YAML files.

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

From the repository root, with the .NET 10 SDK and Inno Setup 6 installed:

```powershell
winget install --id JRSoftware.InnoSetup --exact --scope user   # once, if Inno Setup 6 isn't installed
.\devops\client\build-installer.ps1 -Version 0.1.0
```

The script finds `ISCC.exe` on `PATH`, through the Inno Setup uninstall registration, or in the per-user and Program Files install folders. Pass `-Iscc <path>` to use a different compiler.

For commercial use of the compiler, see the [Inno Setup licensing terms](https://jrsoftware.org/inno-setup/purchase).

The unsigned development installer is built in `artifacts\smartdocs-desktop`. The installer source lives here in `devops\client`; CI attaches binaries to workflow runs and releases rather than committing them to Git.

To update the bundled Mermaid script, run `npm ci --prefix devops\client` and `npm run build:mermaid --prefix devops\client` before building the installer. Commit the regenerated bundle and its license notices together.

Run **Build SmartDocs Desktop** manually for a preview artifact. Push a tag such as `desktop-v0.1.0` to request a signed GitHub Release. Before tagging, configure a Public Trust profile in [Azure Artifact Signing](https://learn.microsoft.com/azure/artifact-signing/overview) and federate the `smartdocs-desktop-release` GitHub environment to a signing identity with the **Artifact Signing Certificate Profile Signer** role. Set environment secrets `SMARTDOCS_DESKTOP_SIGNING_CLIENT_ID`, `SMARTDOCS_DESKTOP_SIGNING_TENANT_ID`, and `SMARTDOCS_DESKTOP_SIGNING_SUBSCRIPTION_ID`, and variables `SMARTDOCS_DESKTOP_SIGNING_ENDPOINT`, `SMARTDOCS_DESKTOP_SIGNING_ACCOUNT`, and `SMARTDOCS_DESKTOP_SIGNING_PROFILE`. The job won't publish an unsigned installer.
