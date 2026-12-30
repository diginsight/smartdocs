---
title: "Plan the complete SmartDocs documentation set"
description: "Assess the repository, reference implementations, guidance and environments, then recommend the documentation tree, image and evidence strategy and the coordinated multi-session plan that produce Home and ten chapters."
analysis_status: "current"
remediation_status: "resolved"
documentation_status: "updated"
last_verified_at: "2026-12-30"
goal: "Decide how coordinated Copilot sessions produce complete, evidence-backed, public-safe SmartDocs documentation (Home and ten chapters) with real images, using owner-authorised access that is established at the start of the run."
scope:
  covers:
    - "Repository, product, component, guidance, reference-implementation and environment findings that shape the documentation."
    - "Documentation tree, chapter coverage, visual assets, evidence acquisition, sign-in gate, disclosure controls and acceptance criteria."
    - "Session decomposition, dependencies, file ownership, shared state and finding handling, recorded in the linked plan."
  excludes:
    - "Generating documentation pages or images, changing product code, shared guidance, infrastructure or internal configuration, deploying, publishing, running tests, and staging, committing or pushing."
boundaries:
  - "Public files hold only public-safe facts; restricted evidence stays outside the repository or in the authorised private peer."
  - "Distinguish verified facts, conclusions, proposals, assumptions, unresolved questions and blocked work; never present planned work as done."
  - "Credentials are entered only by the owner; no session reads, stores or writes them."
success_criteria:
  - "request-trace: Every explicit request item maps to an analysis section and a plan step."
  - "decision-ready: The owner can approve or amend the plan from the decision brief and the recorded owner decisions."
  - "evidence-honest: Each conclusion states its evidence kind, and each unavailable source is named as a gap."
  - "disclosure-safe: This analysis and its plan contain no restricted identifier, hostname, credential or workstation path."
rationales: []
decisions:
  - {id: "DEC-1-coordinated-topology", decision: "Run a coordinator session and 16 processing sessions in dependency waves.", reason: "Evidence areas and chapters are independent once the shared foundation exists, so waves shorten elapsed time.", impact: [scope.covers], by: agent, state: active, date: "2026-12-30", evidence: "#recommendations-for-organizing-the-execution"}
  - {id: "DEC-2-signin-gate-first", decision: "Open a visible, dedicated-profile browser at the start so the owner signs in before evidence sessions need access.", reason: "The owner asked for credentials to be provided at the start, and authenticated evidence has the longest lead time.", impact: [scope.covers, boundaries], by: user, state: active, date: "2026-12-30", evidence: "#-request"}
  - {id: "DEC-3-update-not-recreate", decision: "Update the 45 existing pages and add about 33 pages instead of regenerating the set.", reason: "All ten chapters exist, and Architecture and Reference are already strong.", impact: [scope.covers], by: agent, state: active, date: "2026-12-30", evidence: "#existing-documentation"}
  - {id: "DEC-4-capture-safe-first", decision: "Frame captures safely first; where an identifier cannot be framed out, the owner allows an opaque overlay on the derivative only, with the raw kept outside the repository and the redaction disclosed in the caption.", reason: "The capture skill prefers recapture, and the owner approved the named environments on condition that identifiers are redacted.", impact: [boundaries], by: user, state: active, date: "2026-12-30", evidence: "#recorded-decisions"}
  - {id: "DEC-5-evidence-stays-local", decision: "Keep public-safe dossiers in the ignored evidence folder; keep the browser profile, raw captures and restricted notes in a state folder outside the repository.", reason: "Dossiers are an established convention, while restricted material must never sit in the public tree.", impact: [boundaries], by: agent, state: active, date: "2026-12-30", evidence: "#public-versus-restricted-evidence"}
  - {id: "DEC-6-document-existing-validation", decision: "Document the existing checks and validation records; record the absent catalogue as a gap and seed nothing.", reason: "No validation binding exists, and seeding one is outside documentation work.", impact: [scope.covers, scope.excludes], by: agent, state: active, date: "2026-12-30", evidence: "#guidance-assessment"}
  - {id: "DEC-7-posture-only-security", decision: "Write Security as an evidence-based posture with no scored conclusions.", reason: "No requirements catalogue is bound.", impact: [scope.covers], by: agent, state: active, date: "2026-12-30", evidence: "#guidance-assessment"}
  - {id: "DEC-8-session-budget", decision: "Plan each processing session at 45 minutes, 800 AI units and up to 12 delegate runs.", reason: "A chapter group needs investigation, authoring and verification in one run; smaller sessions add briefing overhead.", impact: [scope.covers], by: agent, state: active, date: "2026-12-30", evidence: "#recommendations-for-organizing-the-execution"}
severity: "medium"
component: "SmartDocs repository documentation"
framework: "SmartDocs (.NET, Blazor), Azure App Service, GitHub Actions"
domain: "documentation"
categories: [issue, analysis]
request: "#-request"
work_item_id: "20261229.02-generatedocs"
author: "SmartDocs contributors"
date: "2026-12-30"
publish: false
---
<!-- 📖 Apply compact intent in `10.80-work-item-north-star-contract.md` and identity capture in `10.70-work-item-execution-tracking.md`, under `.copilot/context/`. -->
# Plan the complete SmartDocs documentation set

This analysis records what the investigation established about SmartDocs, its documentation, its reference implementations and its environments, and what it recommends for generating the full documentation set. The [plan](./01-generate-smartdocs-documentation.plan.md) turned the recommendation into sessions, which ran on 30 December 2026. [Solution implemented](#-solution-implemented) gives the result; the sections before it describe the state before the run.

## 📚 Table of contents

- [🧭 Decision brief](#-decision-brief) · [💬 Request](#-request) · [📝 Description](#-description)
- [🔍 Context information](#-context-information) · [🔬 Analysis](#-analysis) · [🔄 Reproduction steps](#-reproduction-steps)
- [✅ Solution implemented](#-solution-implemented) · [📚 Additional information](#-additional-information) · [✔️ Resolution status](#️-resolution-status)
- [📚 Documentation closure](#-documentation-closure--done) · [🎓 Lessons learned](#-lessons-learned) · [📚 References](#-references)

## 🧭 Decision brief

**Problem:** The public documentation has 45 pages across Home and ten chapters, no screenshots, two weak chapters, and no binding that authorises evidence-backed generation. Environment, delivery and security facts also need authenticated access that a session cannot obtain by itself.

**Cause:** The pages were written chapter by chapter before search, the Desktop viewer, access control and observability matured, without a capture strategy and without the safety envelope that the Documentation Manager guidance requires for live reads.

**Target picture:** About 78 pages (33 new), each with a diagram or screenshot where it clarifies, built from refreshed evidence dossiers by a coordinator and 16 processing sessions. The owner signs in once, in a browser that Session 0 opens first, and sessions reuse that access without ever seeing credentials.

| Option | What changes | Cost to adopt | Expected effect |
|---|---|---|---|
| One long session | A single chat does everything | Lowest setup | Context exhaustion, no parallelism, late discovery of access gaps |
| One session per chapter | 11 sessions, each investigates and writes | Medium | Shared components investigated repeatedly; inconsistent facts |
| Evidence-first waves (recommended) | Foundation, then parallel evidence and capture sessions, then chapter writers, integration, independent verification | 17 sessions including the coordinator | One owner per fact, early sign-in, chapters written in parallel |
| Branch per session | Each writer works in its own worktree | Merge effort | Avoids file conflicts but adds integration risk; kept as a fallback |

**Recommendation:** Evidence-first waves with a sign-in gate before any evidence session that needs access.

**Decisions:** The owner approved the three decisions on 2026-12-30 (see [Recorded decisions](#recorded-decisions)). Two remain recommendations that need owner approval: four concurrent lanes instead of two, and the Session 0 launch method. The plan records defaults for the other choices.

## 💬 Request

> **2026-12-29.** please run the following prompt — *(a 20-section specification, held in the chat attachment, not copied here)* — to generate an analysis and plan for the full smartdocs repository documentation creation.
>
> for best performance documentation can be generated by multiple sessions coordinated by a coordinator session 0 that can be run concurrently, according to their dependencies
>
> analysis and plan files should be: this work item's `01-generate-smartdocs-documentation.analysis.md` and `.plan.md`
>
> example repositories documentations are *[first reference set, private]* and *[second reference set, private]*
>
> final documentation will be created here *[the repository's `src\docs`]*

> **2026-12-29.** the plan should be able to use playwright or computer use or any other strategy to gather proper images and information about smartdocs and its resources and environments

> **2026-12-29.** the plan should open a browser at the beginning of processing so that the user can provide credentials to enable sessions access all resources, confiigurations and any needed information

Workstation paths and private reference names are replaced by bracketed roles because this file is public. The verbatim text is in the originating chat.

**Request coverage**

| Item | Interpretation | Owner | Criterion |
|---|---|---|---|
| Analysis and plan files at the two named paths | Both files exist beside each other in this folder | This session | request-trace |
| Multiple sessions under a coordinator Session 0, concurrent by dependency | Coordinated plan, dependency diagram, waves | Plan | Plan Exit criterion `waves-and-ownership-held` |
| Two reference documentation sets | Methodology findings only, no private content copied | [Reference findings](#reference-implementations) | evidence-honest |
| Final documentation under the repository's `src\docs` | Update and extend the existing tree | [Tree](#proposed-documentation-tree-and-coverage) | Plan Exit criterion `coverage-complete` |
| Playwright, Computer Use or other strategies for images and information | Tool matrix per surface, fallbacks | [Capture strategy](#visual-assets-and-capture-strategy) | Plan Exit criterion `figures-traceable` |
| Open a browser first so the owner can provide credentials | Sign-in gate run by Session 0 before dependent sessions | [Sign-in gate](#sign-in-gate) | Plan Exit criterion `signin-gate-clean` |
| The pasted specification's 20 sections, including 14 final deliverables | Covered below and in the plan; the prompts are in the sessions file | This analysis and plan | decision-ready |

## 📝 Description

**Expected behavior:** After execution approval, the coordinator runs the sessions in dependency order and the repository holds a complete, verified, public-safe documentation set with traceable figures.

**Observed behavior:** The tree is partly complete and stale in places. Every ordinary investigation tool except authenticated browsing is available locally, and the sign-in step cannot be done by an agent.

**Audience:** The repository owner who approves decisions, the coordinator and processing sessions, and the independent reviewers.

**Investigation scope:** Read-only inspection of the repository, its guidance, the internal peer's structure, two private reference sets, workflows, tooling and one anonymous probe of a deliberately public host. Excluded: authenticated reads, test execution, builds, any write other than the two work-item files.

## 🔍 Context information

### Baseline

- **Repository (V):** public `diginsight/smartdocs`, branch `main`, commit `5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b`, observed 2026-12-30. The only untracked path is this work-item folder.
- **Roles (V):** source `src/`, docs `src/docs/`, work items `src/docs/90.00-issues/`, pipelines `.github/workflows/`. Binding root, documentation configuration, validation root and validation catalogue are `none`, so dependent actions are blocked until the owner approves values.
- **Worktrees (V):** Git 2.56 supports worktrees; none exist. No branch, worktree or commit was created.

### Evidence sources and access

| Source | Access | Used for |
|---|---|---|
| This repository | Read | Product, documentation, guidance, workflows, tooling |
| Internal peer (private, declared in metadata) | Local read of structure only | Confirming that alias registry and environment companions exist; nothing copied |
| Two private reference sets | Local read | Methodology only |
| GitHub and Azure command-line tools | Present and signed in; not queried | Planned read-only inventory |
| Deliberately public documentation host | Anonymous probe | `/` and `/_site` returned 200, `/_nav/spaces` 404, `/_search/manifest` 400 (V). This says nothing about access to protected spaces. |
| Playwright, Edge, Computer Use, VS Code browser tools, Pillow | Present; no browser opened | Capture (see strategy) |
| Tests | Not run | Planning grants no permission to run them; no pass claim is made |

## 🔬 Analysis

Kinds: **(V)** verified fact, **(C)** conclusion from evidence, **(P)** proposal, **(A)** assumption, **(U)** unresolved question, **(B)** blocked investigation.

### Product and capabilities

- **(V)** SmartDocs is an ASP.NET host with a Blazor WebAssembly client and a shared library. It serves Markdown from a file system or Blob source. It renders with Markdig, draws Mermaid diagrams in the browser, and has no syntax highlighter.
- **(V)** Features present in source: spaces and navigation rules, a SignalR navigation hub for live refresh, SQLite-backed search (enabled on the server, client search off by default), smart caching, prerendering, Entra sign-in (off when the client id is empty) with per-space access, themes and branding, a Desktop viewer, and OpenTelemetry settings.
- **(V)** Existing pages cover host, client, shared library, caching, configuration, endpoints, metadata schemas and the two deployments. They do not cover search, authentication and access, the Desktop viewer, rendering, storage layout, observability or the command-line tools.

### Component registry

| Component | Evidence | Confidence | Note |
|---|---|---|---|
| `smartdocs-web` (host, `src/Diginsight.SmartDocs.Web`) | Source, settings, workflows | High | Includes the Desktop viewer mode |
| `smartdocs-web-client` (WebAssembly client) | Source | High | |
| `smartdocs-web-shared` (renderer, spaces, page loader) | Source | High | |
| `smartdocs-content` (content and metadata model) | Source, schemas | High | Existing dossier id retained |
| `smartdocs-authorization` (abstractions) | Source | Medium | |
| `metadata-checks` (`eng/metadata-checks`) | Source | High | Documentation validator |
| `prerender-tool` (`eng/prerender`) | Source | Medium | |
| `sample-role-provider` (`eng/sample-role-provider`) | Source | Low | |
| `desktop-installer` (`devops/client`) | Source, workflow | Low | Installer script and signing assets |
| `pe-artifacts` (repository guidance) | Source | Medium | Public description only |

**(C)** The first eight ids keep existing dossier names where they exist (`smartdocs-web*`), because evidence ids are permanent. Session 1 confirms the registry at its first checkpoint.

### Audiences and journeys

**(P)** Five audiences drive Home and Getting started: a reader of published docs, a content author, an operator who deploys and publishes, a contributor who builds the product, and a security reviewer. Home links each to a first page; Getting started holds one journey per audience.

### Reference implementations

- **(V)** The first reference set has 43 pages in its Architecture chapter, many screenshots with date-stamped names, standalone diagrams with Azure icons and recorded icon provenance, a capture comment beside each figure, verification stamps with `pass-with-gaps`, and a coordinated remediation work item.
- **(V)** The second reference set has a very large Security chapter, audience-specific Getting started journeys, declared-versus-observed topology, chapter-local figure folders and a figure evidence script.
- **(C)** Adopt: figure rule (alt text, image, italic caption naming item, environment, date and source), declared-versus-observed labelling, "Not established" wording, verification stamps, chapter icons and order in chapter metadata.
- **(C)** Avoid: broken anchors, pages too large to read, undated screenshots, inconsistent annotation, uneven depth.

### Guidance assessment

- **(V)** The Documentation Manager sequence is: binding, intake, discovery and registry, map, investigate, freeze dossiers, author in waves of at most six pages per write unit, verify, close. It never investigates or writes itself and delegates to six investigators, an author and a verifier.
- **(V)** Chapter contracts exist for ten of eleven slots. Security uses a separate guidance set and no readiness contract wiring was found. **(U)** Whether this is intentional. **(P)** Do not claim Security completeness until the binding passes; record a proposal to reconcile the wiring.
- **(V)** The evidence-capture skill demands a visible, undocked browser or desktop window, never embedded or headless; stores captures with provenance; treats a capture older than 180 days as stale; and says to recapture instead of editing. It names `assets/` while this repository's rule names `images/`. **(P)** Publish into chapter `images/` and keep the skill's `assets/` layout inside the ignored evidence folder.
- **(V)** The skill does not address overlays. **(V)** The owner allows an opaque overlay on a derivative when an identifier cannot be framed out, with the raw kept outside the repository and the redaction disclosed in the caption (see [Recorded decisions](#recorded-decisions)). Record the gap as a proposed guidance change, not applied.
- **(V)** The delivery contract forbids exposing secret names, while the repository metadata lists secret names as deliberately public. **(P)** Describe secret roles; use a name only where metadata lists it.
- **(V)** The manager's scope excludes scripts, so capture helpers cannot be created in the repository. **(P)** Keep them in the state folder; promotion to `scripts/docs/` is parked.
- **(V)** No tests, product execution or live reads are permitted without a binding that holds an envelope of environments, resource kinds, data classes, read-only operations, exclusions, approver and date.

### Existing documentation

| Chapter | Pages | Verdict | Main gaps |
|---|---:|---|---|
| Home | 1 | Adequate | No audience paths |
| 02 Getting started | 1 | Adequate | One page for five audiences |
| 03 Architecture | 6 | Strong | Search, access, rendering, Desktop, storage |
| 04 Use cases | 6 | Adequate | Search, access, live refresh, Desktop |
| 05 Infrastructure | 3 | Adequate | No logical or physical views |
| 06 Reference | 9 | Strong | Observability, spaces, tools |
| 07 Other components | 5 | Weak, stale | Tools and installer missing |
| 08 Validation | 3 | Adequate | Navigation, search and sync checks |
| 09 Security | 2 | Adequate | Access control, supply chain |
| 10 DevOps | 6 | Weak, stale | Desktop release, tooling |
| 11 Appendix | 3 | Adequate | Troubleshooting, gaps |

**(V)** The ignored evidence folder holds 13 files for five components; **(C)** treat them as stale and refresh them. **(V)** No raster image exists outside the work-item area; the only other image is the branding logo. **(U)** A full disclosure scan of existing pages was not done; the plan makes it a gate. A pattern search of the infrastructure chapter for identifier-shaped GUIDs, generated web-app and storage host suffixes and subscription path fragments found no match (V).

### Proposed documentation tree and coverage

Counts include each chapter's index page. **(P)** New pages are marked with their number; existing file names do not change.

| Chapter | Pages (existing → target) | New pages | Writer session |
|---|---|---|---|
| Home | 1 → 1 | Audience paths | Integration |
| 02 Getting started | 1 → 6 | 01 view docs locally, 02 write an article, 03 publish and browse, 04 Desktop viewer, 05 sign in and access | 10 |
| 03 Architecture | 6 → 11 | 06 rendering, 07 search, 08 authentication and access, 09 Desktop viewer, 10 sources and storage | 8 |
| 04 Use cases | 6 → 10 | 06 search, 07 control access, 08 live refresh, 09 Desktop | 10 |
| 05 Infrastructure | 3 → 6 | 03 logical, 04 physical (declared versus observed), 05 environment comparison | 11 |
| 06 Reference | 9 → 12 | 10 observability, 11 spaces and site, 12 command-line tools | 9 |
| 07 Other components | 5 → 9 | 05 metadata checks, 06 prerender, 07 sample role provider, 08 installer assets | 12 |
| 08 Validation | 3 → 6 | 03 navigation checks, 04 search client checks, 05 validation records | 13 |
| 09 Security | 2 → 4 | 02 authentication and access control, 03 secrets and supply chain | 13 |
| 10 DevOps | 6 → 8 | 06 Desktop build and release, 07 tooling and scripts | 11 |
| 11 Appendix | 3 → 5 | 03 troubleshooting, 04 provenance and gaps | 12 |

**(C)** The page count is a planning target. The map step may merge or drop a page when evidence is thin; it may not silently omit a chapter. The 15 existing Architecture and Reference pages are updated only where evidence shows drift.

### Visual assets and capture strategy

**Visual plan per chapter**

| Chapter | Diagram | Screenshot | Source and disclosure |
|---|---|---|---|
| Home, 02, 04 | Reader paths; publish flow | Article, navigation, search, live refresh, theme, Desktop window, sign-in page | Local run over a sample content root, public |
| 03 | Component, request, rendering, search, access, storage, cache | Rendered Mermaid example | Source-derived, public |
| 05 | Logical and physical views as typed models | None published; portal captures stay evidence-only | Resource names are internal unless metadata lists them |
| 06 | Settings and endpoint maps | Tool console output | Local, public |
| 07 | Tool flow | Metadata checker and prerender console | Local visible terminal, public |
| 08, 10 | Pipeline and check flow | Workflow runs and environments page on the public repository | Public-repository pages, public |
| 09 | Trust boundaries (roles only) | Authentic sign-in and access-denied states if captioned | No identity or token visible |

**Tools by surface**

| Surface | Primary | Fallback |
|---|---|---|
| Web (local or deployed) | Playwright attached to the shared Edge window; fixed viewport; element and page screenshots | Computer Use on the same visible window |
| Desktop viewer, terminals, native dialogs | Computer Use on a visible window | Owner-driven capture |
| Azure and GitHub state | `az` and `gh` read-only commands (text beats screenshots); portal in the shared browser for facts text cannot give | Dated gap |
| Quick inspection | VS Code browser tools (never used for captures: the embedded tab reports itself hidden, so search never runs there) | None |

**Rules (P):** 16:9 frames at 1280 by 720 and scale 1; crop browser chrome, never identity, legends or units; alt text up to 125 characters, one italic caption linking the item; capture date and environment in the caption only when public-safe; unavailable captures get a captioned placeholder and a dated gap, never an invented or borrowed image. Raw captures go to the state folder first. The local host must serve a copied sample content root outside the repository, because writes under the served docs folder rebuild the search index and make the manifest return 503. Mermaid is the diagram default; its bundle has no icon pack, so an icon pass is parked until sources and licences are recorded.

### Reference environments

- **(V)** Public workflows deploy a Learning Hub (overlay `Testmc`, environment `testmc`) and a Docs site (overlay `TestmcDocs`, environment `testmcdocs`) to Azure App Service, publish content to Blob storage, and build a signed Desktop installer on a tag. Both app deploys use self-hosted runners. No infrastructure-as-code file exists.
- **(V)** The internal peer holds deployment scripts, space definitions and environment companions, not copied here.
- **(V)** The overlay `devdocs` targets the `testmcdocs` app and `devlearn` targets the `testmc` app, confirmed read-only at the start of the run.
- **(U)** Whether deployed spaces require sign-in; configuration suggests some do. **(B)** Authoritative resource inventory needs the sign-in gate.
- **(V)** Eligible for screenshots per the owner (see [Recorded decisions](#recorded-decisions)): local runs, public hosts and the named environments `testmcdocs` and `devlearn`, with identifiers redacted. Portal blades stay evidence-only unless the owner says otherwise.

### Public versus restricted evidence

| Class | Handling |
|---|---|
| Source, workflows, public docs, local-run captures | Public, with the disclosure scan |
| Environment short names, peer repository name, secret names, public run ids and error codes | Public by declaration |
| Resource ids, subscription or tenant ids, private hostnames, runner hosts, variable values | Restricted: state folder or peer companion; never in public files |
| Credentials, tokens, cookies, secret values | Never captured or stored by any session |
| Public-safe dossiers and run state | Ignored evidence folder, never committed |
| Browser profile, raw captures, restricted notes | State folder outside the repository, removed at closure unless the owner keeps it |

### Sign-in gate

**(P)** Session 0's first action after intake is to open a headed Edge window on a dedicated profile in the state folder, with the debugging port bound to loopback, showing the Azure portal, the GitHub repository and the public documentation host. Session 0 asks the owner which surfaces to sign in to, waits, then confirms each by reading only the tab address and title, and `az` and `gh` status as true or false. Sessions attach to this browser and open their own windows. No session reads cookies, storage state or tokens. If the owner declines or multi-factor prompts block automation, evidence sessions run public-only and record dated gaps, or the owner drives while Computer Use captures. **(A)** Playwright can attach to Edge this way and keep the Entra session; the gate includes a smoke test and a fallback. **(C)** Risk: any local process could use the loopback port while the profile is signed in, so the port closes and the profile is deleted at closure.

### Security documentation

**(P)** Describe the controls actually implemented (authentication, access files, secret handling, supply chain, publication safeguards) with evidence anchors, state what is not established, and avoid scored conclusions (DEC-7). Run the Security shape pilot before the wider Security fan-out.

### Recorded decisions

The owner answered the three decisions on 2026-12-30.

| Decision | Answer | Effect |
|---|---|---|
| `approve-binding-and-envelope` | Approved: read-only `az` and `gh`, portal and Actions reads, a local host run over sample content, the metadata checker run; no tests, writes, publication or secret access | Session 1 seeds the documentation configuration; evidence sessions may start |
| `eligible-screenshot-environments` | Local runs, public hosts and the named environments `testmcdocs` and `devlearn`, as long as identifiers are redacted | Raw captures stay in the state folder; derivatives are framed safely first, an opaque overlay covers any identifier that cannot be framed out, the caption discloses it and `disclosure-scan` runs; portal blades stay evidence-only |
| `restricted-notes-location` | The state folder, never the private peer | A resource name goes to a note there; the public page says "an App Service" |

Settled at the start of the run on 2026-12-30: `devdocs` targets the `testmcdocs` app and `devlearn` the `testmc` app; a shared browser keeps the owner's sign-in; Session 0 can launch sessions itself. Still open: whether deployed spaces require sign-in.

**Plan size and status.** The plan body is just under its 3,000-word limit and above its 2,000-word target, and the promotion preflight reports only that warning. The owner started Session 0 with this disclosed, so the run proceeds with 17 sessions and the warning stands.

### Gaps, uncertainties and blockers

| Item | Kind | Effect and handling |
|---|---|---|
| Binding values and safety envelope | B | Approved by the owner; Session 0 still reconciles the blocker table at intake |
| Sign-in not yet performed | B | Blocks authenticated evidence only; public work proceeds |
| Overlay name mapping, sign-in requirement of deployed spaces | U | Resolved by the first authenticated pass |
| Nested chat launch by Session 0 | U | Host exposes session tools; Session 0 proves it, else gives the owner all launch messages |
| Playwright attach and Entra session reuse | A | Smoke test, then computer-use fallback |
| Security readiness wiring, `images` versus `assets`, secret-name rule | U | Applied conservatively; proposed guidance fixes recorded, not applied |
| Tests never run | U | No pass claim anywhere |

**Outcome, 30 December 2026:** all of these are settled. The owner approved the envelope and signed in, sessions started as nested chats, Playwright reused the sign-in, and the overlay names were matched to their sites. The deployed sites show public content to everyone and ask for sign-in only for restricted content. No test was run, so the pages quote dated records.

### Acceptance criteria

1. **Coverage:** Home and all ten chapters have pages that map to the tree; every component has a dossier or a dated gap; each audience journey has a first page.
2. **Accuracy:** Every material claim carries an evidence anchor; implemented, deployed and observed are distinguished; configuration examples match source; unverified claims are labelled.
3. **Understanding:** Concepts precede detail; each page names where to start and what next; large tables are grouped by purpose.
4. **Visual:** Pages that need a figure have one with alt text and caption; diagrams stay readable at article width; no restricted identifier is visible.
5. **Structure:** `validate-tree` passes on a content copy; links, anchors and images resolve; pages render through SmartDocs.
6. **Disclosure:** A scan of text, image content, image metadata and file names finds no restricted value; publication suitability is stated.
7. **Independent review:** Two verifier sessions that did not write the pages inspect rendered pages in a headed browser, not only Markdown and check output.

### Findings handling

**(P)** Five classes: documentation, product, infrastructure or deployment, security, and reusable guidance. Each finding records description, evidence, impact, proposed resolution, dependencies, disclosure class and whether it blocks generation or publication. Public-safe findings go to one register in the work-item folder at closure; restricted findings stay in the state folder. Documentation never describes desired behavior in place of actual behavior, and no session edits product code, infrastructure or shared guidance.

### Recommendations for organizing the execution

**(P)** Details are in the [plan](./01-generate-smartdocs-documentation.plan.md); the main points:

- **Waves:** foundation; six evidence and capture sessions; six chapter writers; integration; two verifiers; a repair wave reserved by Session 0.
- **Ownership:** one writer per chapter folder and per figure slot; Session 0 alone owns run state, plan state and acceptance; the integration session alone owns Home, glossary and all metadata files.
- **Lanes:** the default is 2; four fit the machine and the dependency graph, and need owner approval.
- **Concurrency control:** disjoint write sets, a shared state file written only by Session 0, and file ownership frozen in each brief. Worktrees stay a fallback.

## 🔄 Reproduction steps

Not applicable: this is a planning analysis. To re-verify the baseline, read the root roles in `AGENTS.md`, list `src/docs`, read the workflow files and run `git worktree list`. Do not run tests or builds.

## ✅ Solution implemented

A coordinator and 16 sessions wrote the documentation on 30 December 2026 (✅ done).

- **Pages:** 85, which are Home and ten chapters. 45 existing pages were updated and 40 are new.
- **Pictures:** 52 new ones, each with a caption, a description and a recorded origin.
- **Paths for newcomers:** six Getting started pages, from reading a site to hosting one. The two local set-up paths were followed step by step on a test host.
- **Reviews:** two sessions that hadn't written the pages read all of them in a browser and reported 15 blockers, 79 major and 141 minor defects ([first report](./asset/run/rendered-review-1.md), [second report](./asset/run/rendered-review-2.md)). The writers corrected them.
- **Retest:** 89 of the 94 blockers and majors were fixed. The other five, and six more found on the way, were corrected afterwards and checked by the coordinator.
- **Key messages:** at the owner's request, Home, Getting started and Architecture were revised the same day. They now lead with four ideas: hyper-scale, dynamic, multisource, and one rendering on a server and on your computer. [How it scales](../../../03.00-architecture/01-system-architecture.md#how-it-scales) backs the first one with a measurement of 1,000 and 100,000 articles.
- **Concept pictures:** also at the owner's request, each major concept that a reader sets up is now shown right after its definition: a space, its properties, several spaces at a time, folder settings, front matter, the menu rules and an access policy. The space colours and theme switches added in commit `6e8fd65` are documented too.
- **Manual deployment first:** also at the owner's request, [Host a site and publish to it](../../../02.00-getting-started/05-host-and-publish.md) now leads from a folder to a site in four illustrated steps, and CI/CD comes after. The work added a public deployment script, `devops/scripts/00.00-deploy-smartdocs.ps1`, with its test. It was tried up to the finished package, not on Azure.
- **Follow-up:** the [findings register](./asset/run/findings-register.md) and the [signals](./02-signals.md) hold what a page can't fix.

## 📚 Additional information

- **Alternatives:** see the decision brief. Worktrees are kept as a fallback if concurrent writes conflict.
- **Risk and rollback:** the work only adds or edits documentation files and local state; rollback restores tracked files from Git and deletes the state folder.
- **Validation:** per-session checks, one `validate-tree` run on a content copy at integration, and two independent verifications.

## ✔️ Resolution status

Resolved. The documentation is complete and verified, and the owner committed and published it on 30 December 2026. Twelve pages say openly what the public sources don't answer, mainly how the cloud resources are created and what the private publisher does.

## 📚 Documentation closure (✅ done)

| Evidence | Outcome |
|---|---|
| Change set | `src/docs`: 85 pages, 52 pictures and 3 menu files. `tests/validation/bindings/10.00-documentation-config.md`: new. `devops/scripts`: the public deployment script and its test, new. This work item. No product, workflow or guidance file changed |
| Execution reference | [Plan](./01-generate-smartdocs-documentation.plan.md), execution history of Sessions 0 to 16 |
| Resulting behaviour | The product is unchanged. Its documentation now covers search, SmartDocs Desktop, access control, publication and operation |
| Work-item analysis | This page is updated. [Findings register](./asset/run/findings-register.md), [signals](./02-signals.md) and [other signals](./03-other-signals.md) are new |
| Impact assessment | All nine dimensions, because the whole set was the goal: behaviour (every chapter), logical architecture (03), physical architecture (05), use cases (04), reference (06), validation (08), security (09), DevOps (10), other (Home, 02, 07, 11) |
| Propagation | One consistency round over all chapters and two repair rounds; no page outside the set needed a change |
| Product documentation | 45 pages updated, 40 created, none left unchanged |
| Verification | Two independent reviews with a retest. Final pass on 30 December 2026: every page rendered cleanly in Edge, `validate-tree` passed on a copy, links and pictures resolved, and the disclosure scan found nothing. 73 pages are marked `pass` and 12 `pass-with-gaps` |
| Dependent plans | None registered (`plan_run.py dependents`) |

## 🎓 Lessons learned

The five [lessons for the next run](./asset/run/findings-register.md#lessons-for-the-next-run) are in the findings register. They stay there because this repository binds no effectiveness log.

## 📚 References

- **[Plan](./01-generate-smartdocs-documentation.plan.md)** 📘 [Official] — Sessions, steps, checks and decisions.
- **[Session prompts](./01-generate-smartdocs-documentation.session-prompts.md)** 📘 [Official] — Copy-ready prompts for Session 0 and every processing session.
- **Documentation Manager agent and chapter prompts** 📘 [Official] — `.github/agents/10.20-app-documentation/` and `.github/prompts/10.21-app-documentation-chapters/`.
- **Evidence-capture skill** 📘 [Official] — `.github/skills/evidence-capture/SKILL.md`.
- **Planning context** 📘 [Official] — `.copilot/context/04.00-planning/`.

<!--
work_item_metadata:
  version: "1.0.0"
  last_updated: "2026-12-30"
  verified_commit: "5f1ba91e4b3ccb9bf31f8166db9f4aebfd79db4b"
  origin_conversation: {conversation_id: "d0e150f6-cbe0-4753-924c-32672818ab87", conversation_link: null}
  derivation_context:
    - {ref: "Two private reference documentation sets, read locally", role: "Methodology findings only; no content copied.", kind: snapshot}
    - {ref: "Anonymous probe of the deliberately public host, 2026-12-30", role: "Status codes for four paths.", kind: snapshot}
    - {ref: "Local tooling survey, 2026-12-30", role: "Browser, scripting and Azure and GitHub tooling availability.", kind: snapshot}
  execution_history: []
-->
