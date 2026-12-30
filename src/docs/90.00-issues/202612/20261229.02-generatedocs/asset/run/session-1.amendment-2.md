---
title: "Session 1 amendment 2: page tree ruling and request coverage"
description: "Rules on the proposed page changes, sets the page tree against the owner's original request, and corrects two rows of the documentation configuration."
publish: false
---

# Session 1 amendment 2

Issued 2026-12-30 by Session 0 after rereading the owner's original request, which outranks the page counts in the analysis. It changes unit `map-pages-and-slots` and adds two small corrections to `seed-bindings`. Amendment 1 stands.

## 1. Ruling on your page proposals

| Proposal | Ruling |
|---|---|
| One physical-architecture page instead of logical and comparison pages | Accepted. It states declared and observed facts side by side and the differences between environments |
| Drop the Reference page for command-line tools | Accepted. The Reference overview links the tool pages in Other components |
| Sample role provider moves to the Appendix | Accepted, as a Peripheral component |
| Drop the Appendix troubleshooting page | Accepted there, but the content stays: it goes to the new DevOps operations page |
| Drop the Appendix provenance and gaps page | Accepted. The owner asked that unresolved findings stay out of the public Appendix |
| Add a dependency inventory | Accepted |

## 2. Target tree

Existing file names stay. New pages take the next free number in their chapter; choose clear file names. About 82 pages is fine: coverage decides, not the count. Drop or merge a page only when its evidence is too thin, with a `decision` event.

| Chapter | New pages, and what each must cover |
|---|---|
| Home | No new page. What SmartDocs is, the problems it solves, capabilities, components, how it works, who it is for, where each reader starts, a documentation map |
| 02 Getting started | Six paths that together cover the owner's eight journeys: explore an existing site; run SmartDocs locally and render a first article; prepare Markdown; create and configure a space, with navigation and search; host a site, publish to it and connect an existing repository; open local folders in the Desktop viewer |
| 03 Architecture | Rendering; search; authentication and access; Desktop viewer; content sources and storage. Give each of these eleven diagrams one home: system context, main components, logical architecture, rendering lifecycle, content acquisition, navigation and metadata, cache and indexing, search, storage and external dependencies, authentication and authorization, deployment |
| 04 Use cases | Search; control access; live refresh; read with the Desktop viewer. Every use case states goal, actor, prerequisites, components, workflow, outcome, configuration notes, a visual walkthrough and related reference |
| 05 Infrastructure | Physical architecture; Desktop installation (user-machine deployment). The overview holds generic hosting guidance, labelled apart from the reference environments. Each environment page covers purpose, physical diagram, categorized inventory, roles, connectivity, storage, configuration and security dependencies, operations and differences |
| 06 Reference | Observability; spaces and site settings; the role provider extension contract |
| 07 Other components | Metadata checker; prerender tool; installer assets |
| 08 Validation | By the chapter contract, covering test projects and categories, coverage evidence, workflows, documentation integrity, rendering, navigation and links, search and indexing, performance and cache, regression. Say which checks exist and which have evidence of a run |
| 09 Security | Three levels. Overview: trust boundaries, model, responsibilities. Posture: every category with status, how it is addressed, evidence, limits and a link. Detail pages: authentication and access control; configuration, secrets and data protection; supply chain, deployment and logging; public disclosure protection. Categories to cover: authentication, authorization, identity, content access, configuration and secrets, data protection, network, dependencies, logging and auditing, deployment, public disclosure |
| 10 DevOps | Desktop build and release; packages and versioning; operate, diagnose and recover (diagnostics, rollback, troubleshooting); maintain the documentation. The overview keeps documentation generation, content deployment, application deployment and site publication apart, and says that no infrastructure definition exists |
| 11 Appendix | Third-party dependencies; sample role provider; documentation conventions and public references |

**Example of a coverage row.** Add a section `Request coverage` to the page map: `Getting started journey: configure navigation and search → src/docs/02.00-getting-started/04-create-a-documentation-space.md`. Give one row to each of the eight journeys, eleven diagrams, ten validation topics and eleven security categories.

## 3. Visuals

- Plan a visual for every page where one helps, and mark a page `none` with a reason when it doesn't.
- When a screenshot shows several elements, name in the shot list what to outline or number, for example `callouts: 1 filter box, 2 tree, 3 contents list`. The capture helper draws outlines and numbered callouts.
- Each diagram answers one question. Write that question beside its slot id.
- Captions give the capture date and environment when they are public-safe.

## 4. Corrections to the documentation configuration

- `devdocs` is settled: its deployment target is the App Service of `testmcdocs` (confirmed by Session 0 on 2026-12-30). Remove the sentence that names other launch profiles as not established.
- Add to `exclusions`: customer-specific and private environments are never evidence sources, and their names are never published.
