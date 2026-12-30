---
title: "Findings of the documentation run"
description: "What turned up while SmartDocs was documented and can't be fixed by writing a page: product, delivery and guidance findings, each with evidence, effect and a suggested resolution."
author: "GitHub Copilot"
date: "2026-12-30"
categories: [documentation, findings]
publish: false
---

# Findings of the documentation run

Writing the documentation meant reading the source, running a local site and following every instruction. This page lists what turned up on the way and can't be fixed by writing a page. The run changed documentation only, so everything here is still open.

- **Safe to publish:** every row on this page is. Security findings aren't listed; the owner has them outside the repository.
- **Blocks the documentation:** nothing here does. The pages describe today's behaviour, including the limits below.
- **Source:** file and line numbers are those of commit `5f1ba91`.

The rows that need work elsewhere are written up, in order of priority, as [signals](../../02-signals.md).

## 📚 Table of contents

- [🧩 Product](#product)
- [🚚 Build, publication and deployment](#build-publication-and-deployment)
- [🧭 Reusable guidance](#reusable-guidance)
- [📄 Documentation](#documentation)
- [🎓 Lessons for the next run](#lessons-for-the-next-run)

## 🧩 Product

| Finding | Evidence | Effect | Suggested resolution |
|---|---|---|---|
| **`P1-missing-folder`**: a content folder that doesn't exist when the host starts is never watched | `src/Diginsight.SmartDocs.Web/Navigation/FileSystemContentWatcher.cs:45`; reproduced on 30 December 2026 | Pages added to that folder later stay invisible until a restart | Look for the folder again from time to time, or stop at start with a clear message |
| **`P2-stale-rendering`**: outside a sealed Blob release, a stored rendering isn't compared with its Markdown | `ContentSources/RenderedArtifacts.cs:151`, used by `CachedContentSource.cs:226`. The release path does compare: `BlobContentSource.cs:157` | With stored renderings on, an edited article can keep showing its old text, and removing the stored file isn't noticed until a refresh | Compare the source length and hash; the stored header already holds both |
| **`P3-silent-typo`**: `validate-tree` accepts a misspelled top-level key and doesn't read article front matter | `src/Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs:117`; tried with `acces:` | A misspelled `access` section restricts nothing, and no check says so | Warn about unknown top-level names, without rejecting the file |
| **`P4-reconnect-limit`**: the live connection uses the library's default retries, about 40 seconds in all | `src/Diginsight.SmartDocs.Web.Client/NavHubClient.cs:44` | After a longer outage an open tab stops updating until it's reloaded | Keep retrying at a slow pace |
| **`P5-heading-links`**: the site forms a different link than GitHub for a heading that starts with an emoji | `src/Diginsight.SmartDocs.Web.Shared/Rendering/MarkdigMarkdownRenderer.cs:36`; 234 links repaired by this run | A contents list works on GitHub or on the site, not on both | Accept both forms, or choose one and state it (see `G1`) |
| **`P6-plain-callouts`**: a `> [!NOTE]` block gets a small icon and a label, but no box or colour | No stylesheet in `src/` has a rule for it | Warnings hardly stand out, so the pages use bold text instead | Add the styles to the shared stylesheet |
| **`P7-listed-draft`**: a folder whose only article is an `index.md` marked as draft still appears in the menu | `Navigation/DynamicNavBuilder.cs:248` tests articles, not index files | A draft's entry is visible | Apply the same test to index files |
| **`P8-first-search`**: the first search of a new folder says that search is unavailable until you select **Retry** | Seen on a local run, 30 December 2026 | A newcomer may think search is broken | Repeat the search when the index is ready |
| **`P9-idle-settings`**: nothing in the source reads `Site:NotFoundPath` or `AzureKeyVault:Uri` | `src/Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs:17`; `appsettings.json:3` and `:39`. A library may read the second | An operator can't tell whether a value has any effect | Remove them, or say who reads them |
| **`P10-mermaid-licence`**: the bundled Mermaid file comes without Mermaid's own licence text | `wwwroot/js/mermaid.bundle.mjs.LEGAL.txt` names the bundled libraries only | The notice file is incomplete | Add Mermaid's licence text to it |
| **`P11-old-renderings`**: stored renderings are committed, 15 of them from an earlier renderer version | `src/docs/.smartdocs/render/p1-markdig-0.45.0.0`; the renderer is now `p2`, and commit `6e8fd65` added renderings of that version too | The old ones are never used. The current ones can hide later edits (see `P2`), and a local host with write-back adds more | Delete them, and ignore `src/docs/.smartdocs/` |
| **`P12-client-feed`**: the installer's `package-lock.json` points at a feed other than the public npm registry | `devops/client/package-lock.json` | A contributor from outside may not be able to restore the packages | Create the lock file again from the public registry |
| **`P13-unstyled-desktop`**: Desktop mode started from an unpublished build shows pages without styles | Seen on 30 December 2026; the pictures come from a published copy | A developer who starts it this way sees a broken viewer | Load the style files in this mode, or say at start that a published copy is needed |
| **`P14-commented-profile`**: `dotnet run` doesn't apply the launch profile `https - Testmc`, because it holds comments | `src/Diginsight.SmartDocs.Web/Properties/launchSettings.json`; all nine profiles tried in a separate project, only this one failed | The host starts without the profile's settings, after one line of warning | Move the comments out of the profile |
| **`P15-logging-cost`**: console logging is on in the base settings and slows every page | `src/Diginsight.SmartDocs.Web/appsettings.json:198`; measured on 30 December 2026 | An article opens in about 90 ms instead of 10, and counting articles takes about five times as long | Turn it on for development only, or write fewer lines |
| **`P16-filter-list`**: the menu filter loads the list of all articles | `src/Diginsight.SmartDocs.Web.Client/Layout/DynNav.razor.cs:224`; measured with 100,000 articles | 22 MB, and 104 seconds for the first request | Filter on the server and return the first matches |
| **`P17-unfinished-count`**: with 1 GB of memory, the count of 100,000 articles never finishes | Measured on 30 December 2026; with 2 GB it finished | Readers keep seeing an unfinished count, without a reason | Find where the walk ends, and report it on the status page |
| **`P18-content-generator`**: the script for large test sites writes articles that the host hides | `scripts/Smartdocs.ContentTree.Generate.ps1:120` and `:158`; tried on 30 December 2026 | An empty menu, so scale measurements can't be repeated with it | Publish the articles and add the `schema` line |
| **`P19-narrow-menu`**: when a window gets narrower, the menu keeps its wide layout inside the narrow side bar | `src/Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor.cs:175` changes the state, and `DynNav.razor.cs` doesn't listen for it; seen on 30 December 2026 | Labels are cut off until the page is reloaded or the menu changes | Redraw the menu when the side bar changes |
| **`P20-unquoted-colour`**: a space colour written without quotes passes validation and has no effect | `accent-color: #2563eb` tried with `validate-tree` on 30 December 2026, at commit `a13e905`; YAML reads the `#` as a comment | An author sees no colour and no message | Warn when a colour key is present but empty |
| **`P21-zip-copy`**: a copy downloaded as a ZIP file doesn't start on a developer's computer | `dotnet run` in `Development` from a copy without its `.git` folder, 30 December 2026, commit `a13e905`: `ArgumentNullException` for `path` in `ConfigureAppConfiguration2`, called from `Program.cs` | The first try of someone who downloads the ZIP file ends with an error that doesn't name the cause. A clone starts | Let the configuration step go on without a `.git` folder, or name the cause |

## 🚚 Build, publication and deployment

| Finding | Evidence | Effect | Suggested resolution |
|---|---|---|---|
| **`D1-no-pull-request-check`**: no workflow starts on a pull request, and none runs the regression checks | The five files in `.github/workflows/` | A change can reach `main` without a build or a check | Add one workflow that builds, validates the metadata and runs the checks |
| **`D2-source-path`**: a publication with a narrower `source-path` and the default space removes everything else that space had stored | `03.PublishDocsContent.yml:57`, `:79` and `:603` | One wrong input can empty most of a site | Require `space-id` whenever `source-path` changes, or stop above a set number of deletions |
| **`D3-no-way-back`**: when the last check of a deployment fails, the new build stays in place | `00.BuildSmartDocsWeb.yml` has no slot, backup or restore step | The site stays on a failing build until someone corrects it | Deploy beside the running version and swap after the check |
| **`D4-no-failure-notice`**: no workflow has a step that reports a failure | No `failure()` condition in the five files | Only GitHub's own notifications tell anyone | Decide who should know, and add the step |
| **`D5-private-publisher`**: deployment and publication to the current storage layout call scripts from a private repository | `00.BuildSmartDocsWeb.yml:113` | Someone outside can't finish a deployment with this workflow. Since 30 December 2026 `devops/scripts/00.00-deploy-smartdocs.ps1` deploys without it; it hasn't been run on Azure yet | Run the script once on Azure, then let the workflow use it |
| **`D6-no-infrastructure-file`**: no file describes the cloud resources | [Infrastructure overview](../../../../../05.00-infrastructure/index.md) | A new environment has to be planned by hand | Add a definition of the reference environment |
| **`D7-browser-output`**: `.playwright-mcp/` isn't ignored by Git | `.gitignore` | Browser output can be committed by accident | Add one line |
| **`D9-one-upstream`**: downloading the packages of one upstream empties the package folder first, so the other two are gone | `eng/Download-PackageRelease.ps1:536` and `:636` | The next restore works with one third of the packages, or takes them from the public registry | Replace only the files of the named upstream, or download all after a repin |
| **`D8-links-not-found`**: 38 links tried on the deployed Learning Hub answered 404 | Signed-out requests on 30 December 2026; the cause wasn't investigated | Some readers may meet dead links | Check the links of that content repository |

## 🧭 Reusable guidance

| Finding | Evidence | Effect | Suggested resolution |
|---|---|---|---|
| **`G1-heading-link-rule`**: the rules require emoji headings and a contents list, but none says how the target site forms heading links | `.copilot/context/10.20-app-documentation/30.40-verification-gates.md:76` | 234 dead links in old and new pages, which only the rendered site showed | Let the documentation configuration state the form, and check links on the rendered page |
| **`G2-start-numbers`**: the plan tools read every number in **Starts after** as a session | `scripts/pe/plan_lint.py:870` | "After 4 hours" makes Session 4 a prerequisite | Read only numbers that follow the word "Session" |
| **`G3-plan-size`**: the size target of a plan is the same for one session and for seventeen | `scripts/pe/plan_lint.py:28` | A large coordinated plan always carries a warning, so the warning says nothing | Let the target grow with the number of sessions |
| **`G4-image-folder`**: the evidence-capture skill fixes the folder name `assets/`, and this repository uses `images/` | `.github/skills/evidence-capture/SKILL.md:59`, `:78` and `:81`; `AGENTS.md:48` | A session has to decide which rule to break | Take the folder name from the documentation configuration |
| **`G5-scripts-find-nothing`**: two older scripts look for `*.metadata.yml` | `.copilot/scripts/check-stale-validations.ps1:56` and `validate-metadata.ps1:117`; the repository has 308 `*.metadata.md` files and none of the other kind | Both check zero files | Update the pattern, or retire the scripts |
| **`G6-missing-folder-link`**: a structure page links a context folder that no longer exists | `.github/00.00-repository-structure.md:5` and `:35` | The link is dead | Point it to the current index |
| **`G7-known-leftovers`**: the companion check always ends with exit code 1 | `python scripts/pe/doc_metadata.py check` lists 87 old change logs under `.copilot/legacy` and one duplicate identifier | A new problem hides among 88 known ones | Clear the leftovers, or let the check skip the legacy folder |

## 📄 Documentation

These points stay open because the public sources don't answer them. Each page says so, with the date and what to do meanwhile.

| Open point | Page |
|---|---|
| How the cloud resources and their role assignments are created | [Infrastructure overview](../../../../../05.00-infrastructure/index.md), [Host a site](../../../../../02.00-getting-started/05-host-and-publish.md) |
| What the private publisher does: file rules, revisions it keeps, stored renderings and search data | [Content sources and storage](../../../../../03.00-architecture/10-sources-and-storage.md), [Publish content pipeline](../../../../../10.00-devops/04-publish-content-pipeline.md) |
| Whether the hosting platform can restore an earlier deployment | [Deploying the application](../../../../../04.00-use-cases/04-deploying-the-application.md) |
| Where a Key Vault source ranks among the settings, and which keys apply without a restart | [Configuration settings](../../../../../06.00-reference/01-configuration-settings.md), [Logging and telemetry](../../../../../06.00-reference/09-observability.md) |

The evidence behind the pages is in `src/docs/_evidence/`, which Git ignores (`.gitignore:451`). It exists only in the checkout where the run took place, so a later update elsewhere can't look up a claim. The owner decides whether to keep it local.

## 🎓 Lessons for the next run

- **Read the rendered site, not the Markdown.** Dead heading links, unstyled callouts, cut-off code lines and overlapping diagram labels were visible only there.
- **Keep an independent review.** The automated checks passed on all 85 pages, and then two sessions that hadn't written them found 15 blockers, mostly wrong steps and wrong facts.
- **Follow every instruction yourself.** Walking the steps on a clean folder found a wrong site title and a folder whose pages never appeared.
- **Let writers search all the evidence.** Briefs that named only some evidence files led to gaps on pages that another file already answered.
- **Plan a consistency round.** Six writers working side by side used several names for the same thing; one shared word list settled it in half an hour.

<!--
article_metadata:
  filename: "findings-register.md"
  created: "2026-12-30"
  last_updated: "2026-12-30"
-->
