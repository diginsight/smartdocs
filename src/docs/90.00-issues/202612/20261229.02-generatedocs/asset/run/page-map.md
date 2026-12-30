---
title: "Page map"
description: "One writer per page, one slot id per figure, request coverage and the check rules for the documentation run."
publish: false
---

# Page map

45 existing pages and 40 new ones, at source revision `5f1ba91`, 2026-12-30, with amendments A1 and A2.

## How to read the tables

| Item | Meaning |
|---|---|
| `State` | `new`; `update` (evidence drifted, or new child pages or facts must be added); `check` (marker conversion and stamp only) |
| `Writer` | 8 Architecture · 9 Reference · 10 Getting started and Use cases · 11 Infrastructure and DevOps · 12 Other components and Appendix · 13 Validation and Security · 14 Home and glossary. Session 14 also owns every `metadata.yml` |
| `Source files` | `W/` = `src/Diginsight.SmartDocs.Web/`, `C/` = `src/Diginsight.SmartDocs.Web.Client/`, `S/` = `src/Diginsight.SmartDocs.Web.Shared/`, `A/` = `src/Diginsight.SmartDocs.Authorization.Abstractions/`, `wf/` = `.github/workflows/` |
| `Shape or template` | file name stem under `.github/templates/` |
| `Figures` | `sl-` ids are rows in `shot-list.md`; `dg-` ids are Mermaid diagrams drawn by the writer, each followed by the one question it answers; `none:` gives the reason |

Every existing page needs its visible `^[…]` markers converted to hidden comments and a stamp with a template.

Every use case page states goal, actor, prerequisites, components, workflow, outcome, configuration notes, a visual walkthrough and related reference.

## Home

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures | Drift |
|---|---|---|---:|---|---|---|---|---|---|
| `src/docs/index.md` | update | Diginsight SmartDocs | 14 | `10.41-doc-home` | `smartdocs-web/code`, `smartdocs-content/data` | `README.md`, `W/Program.cs` | What SmartDocs is, problems solved, capabilities, components, how it works, audiences, where each starts, documentation map | `sl-home-reader`; `dg-audience-paths`: where does each reader start? | audience paths, search and Desktop absent |

## Getting started

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures | Drift |
|---|---|---|---:|---|---|---|---|---|---|
| `src/docs/02.00-getting-started/index.md` | update | Getting started | 10 | `10.40-doc-chapter-overview` | `smartdocs-web/configuration` | `W/Properties/launchSettings.json` | Audiences, the six paths, shared prerequisites | `dg-reader-paths`: which path fits my goal? | launch profiles changed; build steps move to child page |
| `src/docs/02.00-getting-started/01-explore-a-site.md` | new | Explore an existing site | 10 | `20.20-doc-getting-started-build-and-run` | `smartdocs-web-client/code`, `smartdocs-web/configuration` | `C/Layout/MainLayout.razor`, `C/Layout/SignInMenu.razor` | Reader steps: navigate, search, sign in, recognise restricted content | `sl-explore-site`, `sl-signin-menu` | - |
| `src/docs/02.00-getting-started/02-run-smartdocs-locally.md` | new | Run SmartDocs locally | 10 | `20.20-doc-getting-started-build-and-run` | `smartdocs-web/configuration`, `smartdocs-web/code` | `src/Directory.Build.props`, `W/appsettings.local.json`, `W/Properties/launchSettings.json` | Prerequisites, build and run commands, first rendered article | `sl-run-console`, `sl-first-article` | - |
| `src/docs/02.00-getting-started/03-prepare-markdown.md` | new | Prepare Markdown content | 10 | `20.20-doc-getting-started-build-and-run` | `smartdocs-content/data`, `smartdocs-web-shared/code` | `S/Navigation/FrontMatter.cs` | Author steps from a new file to a rendered article | `sl-authored-article` | - |
| `src/docs/02.00-getting-started/04-create-a-documentation-space.md` | new | Create a documentation space | 10 | `20.20-doc-getting-started-build-and-run` | `smartdocs-content/configuration`, `smartdocs-web/configuration` | `W/Sites/SpaceMetadataComposer.cs`, `S/Navigation/NavRules.cs` | Steps to create and configure a space, its navigation and search | `sl-space-configured`, `sl-nav-tree` | - |
| `src/docs/02.00-getting-started/05-host-and-publish.md` | new | Host a site and publish to it | 10 | `20.20-doc-getting-started-build-and-run` | `smartdocs-web/devops`, `smartdocs-content/devops` | `wf/03.PublishDocsContent.yml`, `W/ContentSources/BlobContentSource.cs` | Operator steps: host, publish, connect an existing repository, confirm | `dg-host-publish-steps`: what do I set up, in what order? | - |
| `src/docs/02.00-getting-started/06-open-local-folders.md` | new | Open local folders with SmartDocs Desktop | 10 | `20.20-doc-getting-started-build-and-run` | `desktop-installer/code`, `smartdocs-web/code` | `devops/client/README.md`, `W/Desktop/DesktopViewer.cs` | Install, open a folder or a collection | `sl-desktop-window`, `sl-desktop-collection` | - |

## Architecture

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures | Drift |
|---|---|---|---:|---|---|---|---|---|---|
| `src/docs/03.00-architecture/index.md` | update | Architecture | 8 | `10.40-doc-chapter-overview` | `smartdocs-web/code` | `src/Diginsight.SmartDocs.slnx` | Reading order; the logical layers | `dg-logical-architecture`: which layers exist and who depends on whom? | five new child pages to list |
| `src/docs/03.00-architecture/01-system-architecture.md` | check | System architecture | 8 | `10.21-doc-system-architecture` | `smartdocs-web/code` | `W/Program.cs`, `src/Diginsight.SmartDocs.slnx` | Context, main components and interactions | `dg-system-context`: who and what does SmartDocs talk to?; `dg-main-components`: which parts make up the product? | no known drift; link new concern pages |
| `src/docs/03.00-architecture/02-host-application.md` | check | The host — Diginsight.SmartDocs.Web | 8 | `10.20-doc-architecture-page` | `smartdocs-web/code` | `W/Program.cs` | Host composition, request pipeline, how it is deployed | `dg-deployment`: where does each part run once deployed? | no known drift |
| `src/docs/03.00-architecture/03-browser-client.md` | update | The browser client — Diginsight.SmartDocs.Web.Client | 8 | `10.20-doc-architecture-page` | `smartdocs-web-client/code` | `C/Program.cs`, `C/Layout/MainLayout.razor.cs` | Client composition and layout | `dg-client-composition`: how is the browser app put together? | search overlay, content source and layout changed |
| `src/docs/03.00-architecture/04-shared-library.md` | update | The shared library — Diginsight.SmartDocs.Web.Shared | 8 | `10.20-doc-architecture-page` | `smartdocs-web-shared/code` | `S/Navigation/NavRules.cs`, `S/Components/ContentView.razor.cs` | Shared types; how folder metadata becomes navigation | `dg-navigation-metadata`: how does metadata become the navigation tree? | search, article preview and renderer types missing |
| `src/docs/03.00-architecture/05-caching-and-invalidation.md` | update | Caching and invalidation | 8 | `10.20-doc-architecture-page` | `smartdocs-web/code`, `smartdocs-web/data` | `W/Caching/`, `W/ContentSources/CachedContentSource.cs`, `W/Navigation/FolderMetricsIndex.cs` | Cache layers, folder indexing, invalidation, publication revisions | `dg-cache-indexing`: what is cached, and what invalidates it? | release, revision coordination and rendered records changed |
| `src/docs/03.00-architecture/06-rendering.md` | new | Rendering | 8 | `10.20-doc-architecture-page` | `smartdocs-web-shared/code`, `prerender-tool/code` | `S/Rendering/MarkdigMarkdownRenderer.cs`, `W/Rendering/RenderedPageProvider.cs` | Pipeline, Mermaid, stored renderings, previews | `dg-rendering-lifecycle`: when is Markdown turned into HTML?; `sl-mermaid-render` | - |
| `src/docs/03.00-architecture/07-search.md` | new | Search | 8 | `10.20-doc-architecture-page` | `smartdocs-web/code`, `smartdocs-web-client/code` | `W/Endpoints/SearchEndpoints.cs`, `W/Search/SearchIndexBuilder.cs` | Index build, ranking, client search, when the manifest is unavailable | `dg-search-flow`: how does a query reach results? | - |
| `src/docs/03.00-architecture/08-authentication-and-access.md` | new | Authentication and access | 8 | `10.20-doc-architecture-page` | `smartdocs-authorization/code`, `smartdocs-web/code` | `W/Authorization/ReaderAccess.cs`, `A/IRoleProvider.cs` | Sign-in structure, access evaluation, role provider loading | `dg-auth-decision`: how is a reader's access decided? | - |
| `src/docs/03.00-architecture/09-desktop-viewer.md` | new | Desktop viewer | 8 | `10.20-doc-architecture-page` | `smartdocs-web/code`, `desktop-installer/code` | `W/Desktop/DesktopViewer.cs` | Desktop mode structure, collections, file watching | `dg-desktop-viewer`: how does the host become a local viewer? | - |
| `src/docs/03.00-architecture/10-sources-and-storage.md` | new | Content sources, storage and dependencies | 8 | `10.22-doc-data-architecture` | `smartdocs-web/data` | `W/ContentSources/StorageLayout.cs`, `W/ContentSources/BlobContentSource.cs` | Sources, mounted spaces, reserved storage folder, external dependencies | `dg-content-acquisition`: how does content reach the host?; `dg-storage-dependencies`: what is stored where, and what is external? | - |

## Use cases

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures | Drift |
|---|---|---|---:|---|---|---|---|---|---|
| `src/docs/04.00-use-cases/index.md` | update | Use cases | 10 | `30.61-doc-use-case-overview` | `smartdocs-web/code` | `W/Program.cs` | Actors and goals by group | `dg-actors-goals`: which actor pursues which goal? | four new goals and their actors to list |
| `src/docs/04.00-use-cases/01-reading-a-document.md` | update | Reading a document | 10 | `30.60-doc-use-case` | `smartdocs-web-shared/code`, `smartdocs-web/code` | `S/Components/ContentView.razor.cs`, `W/Endpoints/ContentEndpoints.cs` | Reading flow and result | `sl-article-toc`; `dg-reading-flow`: what happens when a reader opens a page? | article preview, fetch and route guard changed |
| `src/docs/04.00-use-cases/02-browsing-the-navigation-tree.md` | update | Browsing the navigation tree | 10 | `30.60-doc-use-case` | `smartdocs-web/code`, `smartdocs-web-client/code` | `W/Navigation/`, `C/Layout/DynNav.razor.cs` | Browsing flow and counts shown | `sl-nav-counts` | navigation publication, watcher and counts changed |
| `src/docs/04.00-use-cases/03-publishing-content.md` | update | Publishing content | 10 | `30.60-doc-use-case` | `smartdocs-content/devops`, `smartdocs-web/devops` | `wf/03.PublishDocsContent.yml`, `eng/Publish-ContentRevision.ps1` | Publishing goal and outcome; procedure stays in DevOps | `dg-publish-flow`: how does a change reach readers? | revisioned publication and checks changed |
| `src/docs/04.00-use-cases/04-deploying-the-application.md` | update | Deploying the application | 10 | `30.60-doc-use-case` | `smartdocs-web/devops` | `wf/00.BuildSmartDocsWeb.yml` | Deployment goal and outcome; procedure stays in DevOps | `dg-deploy-goal`: who triggers what, and what results? | workflows 00 to 02 changed |
| `src/docs/04.00-use-cases/05-running-against-the-private-overlay.md` | check | Running against the private overlay | 10 | `30.60-doc-use-case` | `smartdocs-web/configuration` | `W/Properties/launchSettings.json` | Goal of running with an external overlay | `dg-overlay-resolution`: where does each setting come from? | no known drift |
| `src/docs/04.00-use-cases/06-searching-content.md` | new | Searching content | 10 | `30.60-doc-use-case` | `smartdocs-web-client/code` | `C/Layout/SearchOverlay.razor.cs` | Search goal, flow and result | `sl-search-overlay` | - |
| `src/docs/04.00-use-cases/07-controlling-access.md` | new | Controlling who reads content | 10 | `30.60-doc-use-case` | `smartdocs-content/security`, `smartdocs-authorization/security` | `W/Desktop/DesktopViewer.Access.cs`, `W/Authorization/AccessFile.cs` | Author goal of restricting content and previewing it | `sl-desktop-reader-access` | - |
| `src/docs/04.00-use-cases/08-seeing-live-changes.md` | new | Seeing changes as they happen | 10 | `30.60-doc-use-case` | `smartdocs-web/code` | `W/Navigation/FileSystemContentWatcher.cs`, `W/Navigation/NavChangePublisher.cs` | Live refresh goal and result | `sl-live-change`; `dg-live-refresh`: how does a file change reach an open page? | - |
| `src/docs/04.00-use-cases/09-reading-local-folders.md` | new | Reading local folders on the desktop | 10 | `30.60-doc-use-case` | `desktop-installer/code`, `smartdocs-web/code` | `W/Desktop/DesktopViewer.Collections.cs` | Desktop reading goal and result | `sl-desktop-refresh` | - |

## Infrastructure

Each environment page covers purpose, physical diagram, categorized inventory, roles, connectivity, storage, configuration and security dependencies, operations and differences.

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures | Drift |
|---|---|---|---:|---|---|---|---|---|---|
| `src/docs/05.00-infrastructure/index.md` | update | Infrastructure | 11 | `10.40-doc-chapter-overview` | `smartdocs-web/environment` | `wf/01.DeployLearnHub.yml`, `wf/02.DeployDocsSite.yml` | Generic hosting guidance, labelled apart from the reference environments; inventory and absences | `dg-hosting-topology`: what does a hosted SmartDocs need? | hosting guidance and two child pages missing |
| `src/docs/05.00-infrastructure/01-testmc-environment.md` | update | testmc environment | 11 | `20.40-doc-infrastructure-environment` | `smartdocs-web/environment`, `smartdocs-web/devops`, `smartdocs-web/configuration` | `wf/01.DeployLearnHub.yml`, `W/appsettings.devlearn.json` | `testmc` inventory by role and overlay selection | `dg-testmc-physical`: which resources serve `testmc`?; `sl-devlearn-home` | deploy workflow and devlearn overlay changed |
| `src/docs/05.00-infrastructure/02-testmcdocs-environment.md` | update | testmcdocs environment | 11 | `20.40-doc-infrastructure-environment` | `smartdocs-web/environment`, `smartdocs-web/devops`, `smartdocs-web/configuration` | `wf/02.DeployDocsSite.yml`, `W/appsettings.devdocs.json` | `testmcdocs` inventory by role and overlay selection | `dg-testmcdocs-physical`: which resources serve `testmcdocs`?; `sl-testmcdocs-home` | build workflow changed |
| `src/docs/05.00-infrastructure/03-physical-architecture.md` | new | Physical architecture | 11 | `20.40-doc-infrastructure-environment` | `smartdocs-web/environment` | `wf/00.BuildSmartDocsWeb.yml`, `wf/03.PublishDocsContent.yml` | Resources by role, access routes, declared and observed side by side, environment differences | `dg-physical-architecture`: how do environments share or separate resources? | - |
| `src/docs/05.00-infrastructure/04-desktop-installation.md` | new | Desktop installation | 11 | `20.40-doc-infrastructure-environment` | `desktop-installer/code`, `desktop-installer/devops` | `devops/client/smartdocs-desktop.iss` | Supported systems, install location, update, repair and removal | `sl-desktop-firstrun`; `dg-desktop-install`: what lands on the user's machine? | - |

## Reference

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures | Drift |
|---|---|---|---:|---|---|---|---|---|---|
| `src/docs/06.00-reference/index.md` | update | Reference | 9 | `20.71-doc-reference-overview` | `smartdocs-web/code` | `W/Program.cs` | Index of contracts; links to tool pages in Other components | none: an index of links | three new entries to list |
| `src/docs/06.00-reference/01-configuration-settings.md` | check | Configuration settings | 9 | `20.72-doc-configuration-sources` | `smartdocs-web/configuration` | `W/appsettings.json`, `S/Sites/SiteOptions.cs` | Settings keys, defaults and precedence | `dg-settings-precedence`: which source wins for a setting? | no known drift |
| `src/docs/06.00-reference/02-http-endpoints.md` | update | HTTP and hub endpoints | 9 | `10.10-doc-api-unit` | `smartdocs-web/code` | `W/Endpoints/` | Exact routes, verbs and status codes | `dg-endpoint-map`: which endpoint group serves what? | search, auth and guard endpoints changed |
| `src/docs/06.00-reference/03-navigation-hub-contract.md` | update | Navigation hub contract | 9 | `20.70-doc-reference-entry` | `smartdocs-web/code`, `smartdocs-web-shared/code` | `S/Navigation/NavHubContracts.cs`, `W/Navigation/NavHub.cs` | Hub methods and messages | `dg-hub-messages`: which messages flow in which direction? | hub contracts and client changed |
| `src/docs/06.00-reference/04-folder-metadata-schema.md` | check | Folder metadata schema | 9 | `20.70-doc-reference-entry` | `smartdocs-content/data` | `W/Metadata/metadata.schema.json` | Folder keys | none: a key table is clearer | no known drift |
| `src/docs/06.00-reference/05-article-front-matter.md` | check | Article front matter | 9 | `20.70-doc-reference-entry` | `smartdocs-content/data` | `S/Navigation/FrontMatter.cs` | Front matter keys | none: a key table is clearer | no known drift |
| `src/docs/06.00-reference/06-navigation-rules.md` | check | Navigation rules | 9 | `20.70-doc-reference-entry` | `smartdocs-web-shared/code` | `S/Navigation/NavRules.cs` | Labelling and ordering rules | none: rule tables with examples | no known drift |
| `src/docs/06.00-reference/07-access-file-schema.md` | check | Access-file schema | 9 | `20.70-doc-reference-entry` | `smartdocs-authorization/security`, `smartdocs-content/security` | `W/Authorization/AccessFile.cs` | Access keys and their values | none: keys and examples suffice | no known drift |
| `src/docs/06.00-reference/08-unified-metadata-contract.md` | check | Unified metadata contract | 9 | `20.70-doc-reference-entry` | `smartdocs-content/data`, `smartdocs-web/data` | `W/Metadata/MetadataParser.cs` | Metadata envelope and validation | `dg-metadata-envelope`: which blocks can a metadata file hold? | no markers; stamp and anchors needed |
| `src/docs/06.00-reference/09-observability.md` | new | Logging and telemetry settings | 9 | `20.70-doc-reference-entry` | `smartdocs-web/configuration`, `smartdocs-web/code` | `W/Observability.cs`, `W/DocumentTelemetry.cs` | Log and telemetry settings and signals | `sl-host-log` | - |
| `src/docs/06.00-reference/10-spaces-and-site.md` | new | Spaces and site settings | 9 | `20.70-doc-reference-entry` | `smartdocs-web/configuration`, `smartdocs-web-shared/configuration` | `W/Sites/SpaceMetadataComposer.cs`, `S/Sites/SpaceRegistry.cs` | Space fields, composition precedence, branding | `sl-space-switcher` | - |
| `src/docs/06.00-reference/11-role-provider-contract.md` | new | Role provider extension contract | 9 | `20.70-doc-reference-entry` | `smartdocs-authorization/code`, `smartdocs-authorization/configuration` | `A/IRoleProvider.cs`, `W/Authorization/RoleProviderLoader.cs` | Interfaces, registration and loading settings | `dg-role-provider-load`: how is a provider loaded and called? | - |

## Other components

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures | Drift |
|---|---|---|---:|---|---|---|---|---|---|
| `src/docs/07.00-other-components/index.md` | update | Other components | 12 | `10.40-doc-chapter-overview` | `pe-artifacts/code` | `eng/`, `devops/client/README.md` | Tooling inventory, identity and location | `dg-tool-flow`: which tool works on what, and when? | tools and installer missing |
| `src/docs/07.00-other-components/01-prompt-engineering-artifacts.md` | update | Prompt engineering artifacts | 12 | `10.30-doc-artifact-family` | `pe-artifacts/code` | `.copilot/context/`, `.github/` | That family's composition and use | `dg-pe-authoring`: how is an artifact authored and checked? | guidance roots heavily changed |
| `src/docs/07.00-other-components/02-application-development-artifacts.md` | update | Application development artifacts | 12 | `10.30-doc-artifact-family` | `pe-artifacts/code` | `.copilot/context/`, `.github/agents/` | That family's composition and use | `dg-pe-docs-stream`: how does a documentation run proceed? | guidance roots heavily changed |
| `src/docs/07.00-other-components/03-article-writing-artifacts.md` | update | Article writing artifacts | 12 | `10.30-doc-artifact-family` | `pe-artifacts/code` | `.copilot/context/`, `.github/templates/` | That family's composition and use | `dg-pe-article`: how does an article move to review? | guidance roots heavily changed |
| `src/docs/07.00-other-components/04-learning-hub-artifacts.md` | update | Learning Hub artifacts | 12 | `10.30-doc-artifact-family` | `pe-artifacts/code` | `.copilot/context/`, `.github/` | That family's composition and use | none: a short set of conventions | guidance roots heavily changed |
| `src/docs/07.00-other-components/05-metadata-checks.md` | new | Metadata checker | 12 | `10.50-doc-component-minor` | `metadata-checks/code` | `eng/metadata-checks/Program.cs` | Commands, options and outputs | `sl-validate-tree` | - |
| `src/docs/07.00-other-components/06-prerender-tool.md` | new | Prerender tool | 12 | `10.50-doc-component-minor` | `prerender-tool/code` | `eng/prerender/Program.cs` | Commands, options and outputs | `sl-prerender-run` | - |
| `src/docs/07.00-other-components/07-installer-assets.md` | new | Desktop installer assets | 12 | `10.50-doc-component-minor` | `desktop-installer/code` | `devops/client/smartdocs-desktop.iss` | Installer script and assets; release stays in DevOps | `sl-desktop-release` | - |

## Validation

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures | Drift |
|---|---|---|---:|---|---|---|---|---|---|
| `src/docs/08.00-validation/index.md` | update | Validation | 13 | `30.81-doc-validation-summary` | `metadata-checks/code` | `eng/`, `scripts/docs/` | Six contract parts; strategy, test projects and categories, which checks exist and which have a recorded run | `dg-check-flow`: which check runs at which point? | many new checks and surfaces |
| `src/docs/08.00-validation/01-deployment-smoke-check.md` | update | Deployment smoke check | 13 | `30.80-doc-validation-unit` | `smartdocs-web/devops` | `wf/00.BuildSmartDocsWeb.yml` | Workflow checks on deployment | `sl-smoke-run` | workflows changed since written |
| `src/docs/08.00-validation/02-content-publish-checks.md` | update | Content publish checks | 13 | `30.80-doc-validation-unit` | `smartdocs-content/devops`, `metadata-checks/devops` | `wf/03.PublishDocsContent.yml`, `eng/metadata-checks/Test-Publication.ps1` | Documentation integrity checks at publication | `sl-publish-checks` | publication checks rewritten |
| `src/docs/08.00-validation/03-rendering-navigation-and-links.md` | new | Rendering, navigation and link checks | 13 | `30.80-doc-validation-unit` | `metadata-checks/code` | `eng/metadata-checks/NavigationChecks.cs`, `eng/metadata-checks/PrerenderChecks.cs` | Scope and how to run | none: a case table is clearer | - |
| `src/docs/08.00-validation/04-search-and-indexing.md` | new | Search and indexing checks | 13 | `30.80-doc-validation-unit` | `smartdocs-web-client/code`, `metadata-checks/code` | `eng/search-client-checks/`, `eng/metadata-checks/SearchIndexChecks.cs` | Scope and how to run | `dg-search-check-layers`: which check covers which search layer? | - |
| `src/docs/08.00-validation/05-performance-cache-and-regression.md` | new | Performance, cache and regression checks | 13 | `30.80-doc-validation-unit` | `metadata-checks/code` | `eng/metadata-checks/SearchCapacityCheck.cs`, `eng/metadata-checks/NavigationRegressionChecks.cs`, `scripts/performance/` | Scope, measures and how to run | none: measures and cases in tables | - |
| `src/docs/08.00-validation/06-case-catalogue.md` | new | Case catalogue | 13 | `30.70-doc-validation-catalogue` | `metadata-checks/code`, `smartdocs-web/code` | `eng/metadata-checks/`, `W/Endpoints/` | Cases and their planned sequences | none: a catalogue table | - |
| `src/docs/08.00-validation/07-coverage.md` | new | Coverage by route and page | 13 | `30.80-doc-validation-unit` | `smartdocs-web/code`, `metadata-checks/code` | `W/Endpoints/`, `C/Pages/ContentPage.razor` | Coverage evidence per route and page, untested units | none: a coverage matrix | - |
| `src/docs/08.00-validation/08-recorded-results.md` | new | Recorded results | 13 | `30.83-doc-validation-run` | `metadata-checks/code` | `src/docs/90.00-issues/` | Dated results that exist and their limits | none: dated result tables | - |

## Security

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures | Drift |
|---|---|---|---:|---|---|---|---|---|---|
| `src/docs/09.00-security/index.md` | update | Security | 13 | `10.40-doc-chapter-overview` | `smartdocs-web/security` | `W/Authorization/` | Overview: trust boundaries, model, responsibilities | `dg-trust-boundaries`: where does trust change? | model and responsibilities missing |
| `src/docs/09.00-security/01-security-posture.md` | update | Security posture | 13 | `30.20-doc-security-posture` | `smartdocs-web/security` | `W/Authorization/`, `W/Endpoints/`, `wf/` | All eleven categories: status, how addressed, evidence, limits, link | none: the category table is the view | role provider, search and workflow controls changed |
| `src/docs/09.00-security/02-authentication-and-access-control.md` | new | Authentication and access control | 13 | `30.10-doc-security-model` | `smartdocs-authorization/security`, `smartdocs-web/security`, `smartdocs-content/security` | `W/Authorization/SpaceVisibilityEvaluator.cs`, `W/Endpoints/PageRouteGuard.cs` | Authentication, authorization, identity, content access | `sl-signin-required`; `dg-access-controls`: which control guards which request? | - |
| `src/docs/09.00-security/03-configuration-secrets-and-data.md` | new | Configuration, secrets and data protection | 13 | `10.20-doc-architecture-page` | `smartdocs-web/security`, `smartdocs-web-shared/security` | `W/Program.cs`, `wf/00.BuildSmartDocsWeb.yml` | Configuration and secret roles, data protection | `dg-secret-flow`: how do secret roles reach the host? | - |
| `src/docs/09.00-security/04-supply-chain-deployment-and-logging.md` | new | Supply chain, deployment and logging | 13 | `10.20-doc-architecture-page` | `smartdocs-web/security`, `desktop-installer/security` | `wf/04.BuildSmartDocsDesktop.yml`, `eng/upstream-releases.json`, `W/Observability.cs` | Dependencies, pinning, signing, deployment, network, logging and auditing | `dg-supply-chain`: what is verified between source and release? | - |
| `src/docs/09.00-security/05-public-disclosure-protection.md` | new | Public disclosure protection | 13 | `10.20-doc-architecture-page` | `smartdocs-content/security`, `smartdocs-web/security` | `metadata.yml`, `wf/03.PublishDocsContent.yml` | How restricted material is kept out of public content | `dg-disclosure-gates`: which gates stand before publication? | - |

## DevOps

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures | Drift |
|---|---|---|---:|---|---|---|---|---|---|
| `src/docs/10.00-devops/index.md` | update | DevOps | 11 | `10.61-doc-devops-overview` | `smartdocs-web/devops` | `wf/` | Documentation generation, content deployment, application deployment and site publication kept apart; no infrastructure definition exists | `sl-actions-workflows`; `dg-delivery-map`: which workflow delivers what? | four new pages; delivery kinds not separated |
| `src/docs/10.00-devops/01-build-and-deploy-pipeline.md` | update | Build and deploy pipeline | 11 | `10.60-doc-devops-pipeline` | `smartdocs-web/devops` | `wf/00.BuildSmartDocsWeb.yml` | Stages and gates of workflow 00 | `sl-build-run`; `dg-build-stages`: which gates must pass before deploy? | workflow 00 changed, also on origin |
| `src/docs/10.00-devops/02-learn-hub-deployment.md` | update | Learn Hub deployment | 11 | `10.63-doc-devops-delivery` | `smartdocs-web/devops` | `wf/01.DeployLearnHub.yml` | Triggers and environment of workflow 01 | `sl-learnhub-run` | triggers changed |
| `src/docs/10.00-devops/03-docs-site-deployment.md` | update | Docs site deployment | 11 | `10.63-doc-devops-delivery` | `smartdocs-web/devops` | `wf/02.DeployDocsSite.yml` | Triggers and environment of workflow 02 | `sl-docsite-run` | triggers changed |
| `src/docs/10.00-devops/04-publish-content-pipeline.md` | update | Publish content pipeline | 11 | `10.60-doc-devops-pipeline` | `smartdocs-web/devops`, `smartdocs-content/devops`, `prerender-tool/devops` | `wf/03.PublishDocsContent.yml`, `eng/Publish-ContentRevision.ps1` | Stages and gates of publication | `sl-publish-run`; `dg-publish-stages`: how does a revision become current? | workflow 03 largely rewritten |
| `src/docs/10.00-devops/05-downstream-sync.md` | check | Keeping a private downstream in step | 11 | `10.63-doc-devops-delivery` | `smartdocs-web/devops` | `eng/sync/Sync-Downstream.ps1` | Downstream synchronisation procedure | `dg-downstream-sync`: what flows downstream and what stays? | no markers; stamp and anchors needed |
| `src/docs/10.00-devops/06-desktop-build-and-release.md` | new | Desktop build and release | 11 | `10.63-doc-devops-delivery` | `desktop-installer/devops` | `wf/04.BuildSmartDocsDesktop.yml` | Tag trigger, signing stage, release outputs | `sl-desktop-run`; `dg-desktop-release`: how does a tag become a signed installer? | - |
| `src/docs/10.00-devops/07-packages-and-versioning.md` | new | Packages and versioning | 11 | `10.62-doc-devops-release` | `smartdocs-web/devops` | `eng/Publish-Packages.ps1`, `eng/Download-PackageRelease.ps1`, `eng/upstream-releases.json` | Package publication, upstream release pinning, versions | `dg-package-flow`: where do packages come from and go? | - |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md` | new | Operate, diagnose and recover | 11 | `10.63-doc-devops-delivery` | `smartdocs-web/devops`, `smartdocs-web/configuration` | `W/Observability.cs`, `scripts/`, `wf/00.BuildSmartDocsWeb.yml` | Diagnostics, rollback, troubleshooting, measurement scripts | `dg-recovery-path`: what do I check first, then do? | - |
| `src/docs/10.00-devops/09-maintain-the-documentation.md` | new | Maintain the documentation | 11 | `10.63-doc-devops-delivery` | `pe-artifacts/code` | `scripts/docs/` | How pages are regenerated, checked and kept current | `dg-docs-maintenance`: what happens after source changes? | - |

## Appendix

| Page | State | Title | Writer | Shape or template | Dossiers | Source files | Owns these facts | Figures | Drift |
|---|---|---|---:|---|---|---|---|---|---|
| `src/docs/11.00-appendix/index.md` | update | Appendix | 12 | `10.40-doc-chapter-overview` | `pe-artifacts/code` | `src/docs/` | Appendix records and evidenced absences | none: an index of records | three new pages to list |
| `src/docs/11.00-appendix/01-glossary.md` | update | Glossary | 14 | `20.30-doc-glossary` | `smartdocs-web/code`, `smartdocs-content/data` | `src/docs/` | Term and code definitions | none: term tables | search, access and Desktop terms missing |
| `src/docs/11.00-appendix/02-legacy-metadata-conversion.md` | check | Converting retired metadata formats | 12 | `20.31-doc-appendix-migration-map` | `smartdocs-content/data` | `W/Metadata/MetadataParser.cs` | Retired format mapping | none: before and after examples | no markers; stamp and anchors needed |
| `src/docs/11.00-appendix/03-dependencies.md` | new | Third-party dependencies | 12 | `20.34-doc-appendix-dependencies` | `smartdocs-web/code`, `smartdocs-web-shared/code` | `W/Diginsight.SmartDocs.Web.csproj`, `C/Diginsight.SmartDocs.Web.Client.csproj`, `S/Diginsight.SmartDocs.Web.Shared.csproj` | Packages, versions and purpose | none: an inventory table | - |
| `src/docs/11.00-appendix/04-sample-role-provider.md` | new | Sample role provider | 12 | `10.50-doc-component-minor` | `sample-role-provider/code` | `eng/sample-role-provider/SampleModule.cs` | The sample's identity, location and links | none: one source file | - |
| `src/docs/11.00-appendix/05-conventions-and-references.md` | new | Documentation conventions and public references | 12 | `10.40-doc-chapter-overview` | `smartdocs-content/data` | `src/docs/`, `README.md` | Naming, figure and evidence conventions; public links | none: lists and links | - |

## Request coverage

| Request item | Home page |
|---|---|
| Getting started journey: explore an existing site | `src/docs/02.00-getting-started/01-explore-a-site.md` |
| Getting started journey: run locally and render a first article | `src/docs/02.00-getting-started/02-run-smartdocs-locally.md` |
| Getting started journey: prepare Markdown | `src/docs/02.00-getting-started/03-prepare-markdown.md` |
| Getting started journey: create and configure a space | `src/docs/02.00-getting-started/04-create-a-documentation-space.md` |
| Getting started journey: configure navigation and search | `src/docs/02.00-getting-started/04-create-a-documentation-space.md` |
| Getting started journey: host a site and publish to it | `src/docs/02.00-getting-started/05-host-and-publish.md` |
| Getting started journey: connect an existing repository | `src/docs/02.00-getting-started/05-host-and-publish.md` |
| Getting started journey: open local folders in the Desktop viewer | `src/docs/02.00-getting-started/06-open-local-folders.md` |
| Diagram: system context | `src/docs/03.00-architecture/01-system-architecture.md` |
| Diagram: main components | `src/docs/03.00-architecture/01-system-architecture.md` |
| Diagram: logical architecture | `src/docs/03.00-architecture/index.md` |
| Diagram: rendering lifecycle | `src/docs/03.00-architecture/06-rendering.md` |
| Diagram: content acquisition | `src/docs/03.00-architecture/10-sources-and-storage.md` |
| Diagram: navigation and metadata | `src/docs/03.00-architecture/04-shared-library.md` |
| Diagram: cache and indexing | `src/docs/03.00-architecture/05-caching-and-invalidation.md` |
| Diagram: search | `src/docs/03.00-architecture/07-search.md` |
| Diagram: storage and external dependencies | `src/docs/03.00-architecture/10-sources-and-storage.md` |
| Diagram: authentication and authorization | `src/docs/03.00-architecture/08-authentication-and-access.md` |
| Diagram: deployment | `src/docs/03.00-architecture/02-host-application.md` |
| Validation topic: test projects | `src/docs/08.00-validation/index.md` |
| Validation topic: test categories | `src/docs/08.00-validation/index.md` |
| Validation topic: coverage evidence | `src/docs/08.00-validation/07-coverage.md` |
| Validation topic: workflows | `src/docs/08.00-validation/01-deployment-smoke-check.md` |
| Validation topic: documentation integrity | `src/docs/08.00-validation/02-content-publish-checks.md` |
| Validation topic: rendering | `src/docs/08.00-validation/03-rendering-navigation-and-links.md` |
| Validation topic: navigation and links | `src/docs/08.00-validation/03-rendering-navigation-and-links.md` |
| Validation topic: search and indexing | `src/docs/08.00-validation/04-search-and-indexing.md` |
| Validation topic: performance and cache | `src/docs/08.00-validation/05-performance-cache-and-regression.md` |
| Validation topic: regression | `src/docs/08.00-validation/05-performance-cache-and-regression.md` |
| Security category: authentication | `src/docs/09.00-security/02-authentication-and-access-control.md` |
| Security category: authorization | `src/docs/09.00-security/02-authentication-and-access-control.md` |
| Security category: identity | `src/docs/09.00-security/02-authentication-and-access-control.md` |
| Security category: content access | `src/docs/09.00-security/02-authentication-and-access-control.md` |
| Security category: configuration and secrets | `src/docs/09.00-security/03-configuration-secrets-and-data.md` |
| Security category: data protection | `src/docs/09.00-security/03-configuration-secrets-and-data.md` |
| Security category: network | `src/docs/09.00-security/04-supply-chain-deployment-and-logging.md` |
| Security category: dependencies | `src/docs/09.00-security/04-supply-chain-deployment-and-logging.md` |
| Security category: logging and auditing | `src/docs/09.00-security/04-supply-chain-deployment-and-logging.md` |
| Security category: deployment | `src/docs/09.00-security/04-supply-chain-deployment-and-logging.md` |
| Security category: public disclosure | `src/docs/09.00-security/05-public-disclosure-protection.md` |

## Figure shape

The file name is the slot id, in the chapter's `images/` folder. Mermaid labels may use Bootstrap Icons.

```markdown
![The search overlay listing three matching pages](./images/sl-search-overlay.png)
<!-- capture: slot=sl-search-overlay; asset=images/sl-search-overlay.png; date=2026-12-30 -->

*The [search overlay](../06.00-reference/02-http-endpoints.md) listing three matching pages. Local run, 2026-12-30.*
```

A figure that cannot be captured leaves `<!-- capture-gap: slot=sl-search-overlay; missing=overlay capture; why=search index unavailable; date=2026-12-30 -->` beside its text.

## Check rules

The checker is `tools/checks.py` in the run's state folder (the `smartdocs-docgen` folder under the local application-data folder). Run it with `python` from the repository root. A check passes when the command exits 0.

| Check | Command | Passes when | Allowed exceptions |
|---|---|---|---|
| `ownership-disjoint` | `checks.py map` | Every page has one writer, existing pages are mapped, `new` pages are absent from disk | Appendix and documentation root may have two writers (glossary and Home, session 14) |
| `dossier-anchors` | `checks.py dossiers <component folders>` | No record-shape, location or duplicate-id finding | Run after the owning session refreshes the dossier |
| `figure-trace` | `checks.py pages <chapter folder>` | No figure, anchor, stamp, link or contents finding | A recorded `capture-gap` comment |
| `disclosure-scan` | `checks.py disclosure <paths>` | No GUID, subscription path, workstation path, email address, cloud host or secret-shaped value, and no image metadata | Values under `repository.deliberately_public` in root `metadata.yml`; `document_id` values; the host the root `README.md` publishes |
| `structure-check` | `checks.py pages src/docs`, then the metadata checker's `validate-tree <copy>` on a copy of the content | Both exit 0 | none |
