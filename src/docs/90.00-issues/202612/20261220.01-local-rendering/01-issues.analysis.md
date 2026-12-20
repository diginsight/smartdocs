---
title: "SmartDocs Desktop preview: local rendering and release analysis"
author: "GitHub Copilot"
date: "2026-12-20"
categories: [issue, analysis, desktop]
description: "Explains the installer, Explorer menu, startup outline, Mermaid diagram, local space title, and release outcomes for SmartDocs Desktop."
publish: false
---

# SmartDocs Desktop preview: local rendering and release analysis

**Status:** Fixes built locally; visual confirmation and signed release pending  
**Severity:** Medium  
**Component:** SmartDocs Desktop (Web host, Web Client, and desktop release workflow)  
**Framework:** .NET 10, Windows x64, Microsoft Edge

The Desktop preview exposed several different issues during one installation and local-viewer journey. This analysis separates the installer and release questions from the UI symptoms, explains what changed, and makes clear which results still need an installed-client check. You don't need deployment access to understand the local issues.

## 📚 Table of contents

- [📝 Description](#description)
- [🔍 Context information](#context-information)
- [🔬 Analysis](#analysis)
- [🔄 Reproduction steps](#reproduction-steps)
- [✅ Solution implemented](#solution-implemented)
- [📚 Additional information](#additional-information)
- [✔️ Resolution status](#resolution-status)
- [🎓 Lessons learned](#lessons-learned)
- [📎 Appendix and references](#appendix-and-references)

## 📝 Description

| Case | Observation | Expected behavior |
|---|---|---|
| Installer and signing | A preview installer was available, but the distinction between an unsigned artifact and a signed release was unclear. | Explain which one can be installed now and when signing is required for a Release. |
| Explorer command | **Open in SmartDocs** wasn't visible in Windows 11's primary folder menu. | Find the installed command and open a local folder. |
| Startup title | A square outline appeared around the initial page title. | Avoid initial focus styling without removing later navigation focus. |
| Diagram | A Mermaid chart didn't render in the local client. | Render the diagram with locally packaged assets. |
| Local title | A folder named `docs` displayed `docs` instead of its intended space title. | Use root folder metadata for the local presentation. |
| Release | A successful manual workflow run skipped the `release` job. | Publish only after a tagged run completes signing and verification. |

These observations have separate causes. No exception stack or captured failing browser-console trace accompanies the reported UI symptoms.

## 🔍 Context information

SmartDocs Desktop is a per-user Windows 11 installer for the .NET 10 viewer. It opens local Markdown through a loopback host in a Microsoft Edge app window. The host's Content Security Policy (CSP) allows scripts from its own origin, not arbitrary external modules.

The user installed preview `0.1.0`. A later `0.1.2` installer was built but **not installed** during the subsequent visual-test attempt. The [earlier validation sequence](_validation/20261220.01-validation-sequence.md) demonstrates local folder viewing, saved edits after refresh, a multi-space file, a generated no-index landing, loopback isolation, and registry install/uninstall. It predates the new focus, diagram, and space-presentation changes, so it doesn't verify those changes.

No measured performance values, exception stack, or browser-console error trace were captured in this conversation. The release behavior is established by the workflow condition rather than by a failing signing trace.

## 🔬 Analysis

| Case | Cause or established boundary | Impact |
|---|---|---|
| Explorer command | The installer registers a classic folder shell command. Windows 11 normally places it under **Show more options**. Registry installation was checked; an actual menu click wasn't recorded. | Hard to discover the installed viewer. |
| Title outline | Blazor's `FocusOnNavigate` selected the first `<h1>` during initial rendering. | A visible focus outline on startup. |
| Diagram | The previous loader fetched Mermaid from a CDN, which the desktop CSP doesn't allow. | Local diagrams remain unrendered. |
| Local title | Single-folder mode fell back to the folder's basename, such as `docs`, for both site and space presentation. | Generic branding instead of a meaningful title. |
| Release | The `release` job runs only for a pushed `desktop-v*` tag. The reported run was a manual `workflow_dispatch`, so the skip was expected. | An artifact exists, but no signed GitHub Release is created. |

An earlier explanation incorrectly inferred that the Desktop workflow wasn't on GitHub from the local file's tracking state. Later inspection confirmed that **Build SmartDocs Desktop** is active remotely. The relevant distinction is **manual preview run versus tagged release run**. A billing warning shown alongside the run doesn't explain the skipped release job.

## 🔄 Reproduction steps

1. Install a preview and right-click a folder in Windows 11. Expand **Show more options** to find the classic **Open in SmartDocs** command. The registered command comes from [`smartdocs-desktop.iss`](../../../../../devops/client/smartdocs-desktop.iss).
2. Open a local article containing a level-one heading. Before the focus change, [`Routes.razor`](../../../../../src/Diginsight.SmartDocs.Web.Client/Routes.razor) focused that heading on initial entry.
3. Open an article with a fenced `mermaid` diagram in Desktop mode. Before bundling, [`app-ui.js`](../../../../../src/Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js) imported a CDN module blocked by the desktop CSP.
4. Open a folder named `docs` without `space.title`. The viewer uses `docs` as the fallback title. Add a root `metadata.yml` with a `space.title`, then reopen the folder to test the override.
5. Run **Build SmartDocs Desktop** manually. The workflow uploads an unsigned installer artifact, and its tag-gated `release` job is skipped.

## ✅ Solution implemented

- The router skips `FocusOnNavigate` for its initial render and retains it on later navigation.
- The Mermaid loader imports `/js/mermaid.bundle.mjs` rather than a CDN module. The installer includes the bundled script and its license notices.
- Root-only `space:` metadata now accepts `title`, `icon`, `icon-path`, `stylesheet-path`, `description`, `repository-url`, and `default-theme`. The parser, schema, and metadata snapshot preserve and validate these fields.
- The Desktop viewer applies root presentation values over corresponding single-folder or manifest values. It **doesn't** take mount IDs, routes, roots, or permissions from `space:`. A single folder also uses `space.title` as the site title; a multi-space manifest retains its own site title.
- The local documentation root declares its display title in `src/docs/metadata.yml`. Installer documentation explains the Explorer menu and the preview-versus-release distinction.

For example, a folder's root `metadata.yml` can contain:

```yaml
schema: smartdocs-metadata/v1
space:
  title: Project guides
  description: Guides for the project.
```

The workflow's tag condition wasn't removed: it intentionally prevents unsigned releases.

## 📚 Additional information

Targeted metadata regression checks, content-tree validation, an isolated build, and the `0.1.2` installer build passed in the earlier work. A failed rebuild of an in-use executable led to a new output version. Those checks establish packaging and metadata behavior, **not** installed-client rendering.

Signing isn't required to try an unsigned local preview. To publish a signed GitHub Release, push a `desktop-v<version>` tag after configuring the release environment, an Azure Artifact Signing Public Trust profile, federated identity, and the workflow's signing settings. The release job verifies the signature before publication. Earlier checks did not find a desktop tag, Release, or configured signing environment; recheck them before a release attempt.

Opening the folder again picks up startup presentation. Refresh an article already open to see saved Markdown edits. Bundling Mermaid removes a CDN dependency and adds packaged bytes; no runtime performance measurements were made.

## ✔️ Resolution status

| Outcome | Current evidence |
|---|---|
| Installer registration | Earlier install/uninstall check passed; no actual Windows 11 menu click captured. |
| Initial-title focus | Code changed and built; visible-browser verification of the new version is outstanding. |
| Mermaid chart | Bundle packaged; the new installed preview hasn't been visually verified. |
| Space title and fields | Parser and regression checks passed; installed-viewer screenshot still outstanding. |
| GitHub Release | Not created; manual dispatch doesn't satisfy the tag condition. |

- [ ] Install the current preview; check the initial title, local space title, and chart in a visible browser.
- [ ] Record screenshots and a fresh validation sequence under this work item's `_validation/` folder.
- [ ] Verify the actual Windows 11 menu interaction if the command still appears missing.
- [ ] Configure signing and trigger a pushed Desktop tag when a signed release is desired.

## 🎓 Lessons learned

- A new installer build doesn't update the previously installed preview.
- Check workflow event conditions before treating a skipped job as a signing or billing failure.
- A restrictive desktop CSP requires locally packaged diagram scripts.
- Folder presentation and access or mount identity are separate metadata concerns.
- A passing build is narrower evidence than a visible run of the changed installer.

## 📎 Appendix and references

The user supplied screenshots, but none were copied into this document; no new screenshot was captured for this analysis.

- [Desktop preview validation sequence](_validation/20261220.01-validation-sequence.md) — earlier, narrower visible and registry checks.
- [SmartDocs Desktop installer guidance](../../../../../devops/client/README.md) — installation, folder metadata, and release prerequisites.
- [Desktop build workflow](../../../../../.github/workflows/04.BuildSmartDocsDesktop.yml) — preview artifact, tag condition, signing, and signature verification.
- [Desktop viewer](../../../../../src/Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs), [client router](../../../../../src/Diginsight.SmartDocs.Web.Client/Routes.razor), and [Mermaid loader](../../../../../src/Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js) — source paths for the fixes.

### Internal sources

Not resolvable from this repository; listed for provenance.

- **`src/docs/90.00-issues/202612/20261220.01-local-rendering/01-issues.analysis.internal.md`** — reported context, concrete version and file details, and earlier validation boundaries.

<!--
article_metadata:
  filename: "01-issues.analysis.md"
  created: "2026-12-20"
  last_updated: "2026-12-20"
  status: "verification-pending"
-->
