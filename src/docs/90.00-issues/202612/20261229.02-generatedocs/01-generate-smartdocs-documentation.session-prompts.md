---
title: "Session prompts for the SmartDocs documentation run"
description: "Session 0 procedure, the sign-in gate and capture rules, shared brief fields, and one brief draft for each of the 16 processing sessions that produce the SmartDocs documentation."
status: "draft"
domain: "documentation"
categories: [plan, prompt-engineering]
work_item_id: "20261229.02-generatedocs"
author: "SmartDocs contributors"
date: "2026-12-30"
publish: false
source_plan: "./01-generate-smartdocs-documentation.plan.md"
---

# Session prompts for the SmartDocs documentation run

These are working drafts for the [plan](./01-generate-smartdocs-documentation.plan.md). Session 0 turns each draft into a frozen brief at `asset/run/session-N.brief.md` immediately before launching that session, after its prerequisites are accepted. Processing sessions never open the plan; the brief must stand alone.

> [!NOTE]
> The run started on 2026-12-30, and the frozen briefs now replace these drafts. They differ in three ways: each component area keeps one evidence file, only a chapter's writer publishes images into that chapter, and the page tree has 85 pages. Use a draft below only to understand the intent.

**In this document:** [Common fields](#-common-fields) · [Session sections](#-session-sections)

## 🧩 Common fields

Session 0 pastes these into every brief, so each processing session sees them once and in one place.

| Field | Common content |
|---|---|
| **Authority** | Write only the write set. No application tests, staging, commit or push. Never read, store or write a credential, cookie or token. Use named environments `testmcdocs` and `devlearn` only with identifiers redacted. Restricted notes go to the state folder, never into a public file. |
| **Decided defaults** | Update an existing page only where the evidence shows drift; a new page takes the next number in its chapter. Mermaid is the default diagram. Alt text is at most 125 characters; every figure has one italic caption that links the item shown; images live in the chapter `images/` folder. Frame captures at 1280×720, scale 1. Evidence anchors sit next to the claims they support. At most six pages per write unit. Missing evidence becomes a dated gap, or a public-only fallback. |
| **Telemetry** | Append JSON events to `asset/run/session-N.beacon.jsonl` using only `started`, `done`, `blocked`, `open-item`, `decision`, `ack` and `end`. Append `blocked`, `ack` and `end` immediately; batch ordinary unit outcomes. No restricted value appears in any event. |
| **Commands** | Accept `[S0 <command> <command-id>]` with `continue`, `answer`, `amend`, `reprioritize`, `pause-after-unit` or `stop-now`. Append an `ack` naming the command id before acting. |
| **Exemptions** | No intake, preflight, board, plan lint, cost report, plan marks or history, replanning, closure or signal work. Ask the owner nothing and message no session. |

**Example.** A writer that finds a port in source but not in the dossier logs `{"event":"open-item","note":"port in source, absent from dossier"}`, records a dated gap on the page, and continues.

The check rows come from the plan's Checks table. Session 0 copies the rows a brief names into its `Checks` table (Check, When, Pass, On failure), with no empty cell.

### Capture rules

These apply to every session that captures images.

1. **Visible window only.** Never capture from an embedded or headless browser. Playwright attaches to the shared Edge window over the loopback debugging port and opens its own window; the fallback is Computer Use on the same visible window.
2. **Local host runs.** Copy sample content to the state folder, build and run the host with an artifacts path outside the repository, and capture from headed Edge at 1280×720. Never serve `src/docs` itself: a write under the served folder rebuilds the search index and the manifest endpoint answers 503 until it is ready.
3. **Sign-in prompts.** If a page asks for credentials, log `blocked` and stop that unit. Never type a credential.
4. **Frame first, overlay last.** Frame the capture so no identifier appears. Where an identifier cannot be framed out, apply an opaque overlay to the derivative only, keep the raw capture in the state folder, and say in the caption that identifiers are redacted. Portal blades are evidence-only: describe them in text, never publish them.
5. **Derivatives.** Re-encode every published image so no metadata survives, name it by its slot id from `./asset/run/shot-list.md`, and place it in the chapter `images/` folder. Raw captures and Playwright output stay in the state folder.
6. **Text over pictures.** Prefer a read-only `az` or `gh` result described in text when a picture would only show a list.

**Example.** Slot `sl-search-overlay` from the shot list becomes `images/sl-search-overlay.png`, with alt text "The search overlay listing three results" and a caption written as `*The search overlay, backed by the [search endpoint](../06.00-reference/02-http-endpoints.md).*`

## 🧭 Session sections

### Session 0: Coordinator

Session 0 owns plan state, dispatch, the sign-in gate and closure. It executes no processing unit.

#### Procedure

1. **Intake.** Verify the plan's `public-baseline` commit and that the working tree holds only this work item. Record the host version, the topology and its reason in the ledger `src/docs/_evidence/_run-state.md` (ignored by Git). The binding and envelope are already approved.
2. **Seed the state folder.** Create the folder named by `SMARTDOCS_DOCGEN_STATE` (default: a `smartdocs-docgen` folder under the local application-data folder) with `edge-profile`, `capture-raw`, `restricted-notes`, `locks` and `tools`. It stays outside the repository.
3. **Open the browser (gate G0).** Start a visible Edge window on the dedicated profile with a free loopback-only debugging port, and write the port to `cdp.json`. Open three tabs: the cloud portal sign-in, the repository on GitHub and the public docs host from the deploy workflow.

   ```text
   msedge --user-data-dir="<state>\edge-profile" --remote-debugging-port=<free port> --remote-debugging-address=127.0.0.1 --no-first-run <three addresses>
   ```

4. **Ask the owner to sign in.** Say which tabs are open and which surfaces to sign in to: the cloud portal for read-only environment evidence, GitHub for workflow pages, and the named environments `testmcdocs` and `devlearn` if they ask for a sign-in. The owner types credentials and completes MFA, then says "done". Offer "skip" per surface; a skip means public-only evidence for that surface.
5. **Verify the state (`signin-state`).** For each surface record `signed-in`, `not-signed-in` or `declined` from the tab address, the tab title, and the booleans of `az account show` and `gh auth status`. Print and store no account, tenant, subscription or token values. Never read cookies or storage.
6. **Smoke tests.** Attach Playwright with `connectOverCDP`, open its own window on a public page, capture to the state folder and close only that window. Then launch a test chat through the host session tool that writes nothing and replies "ok". If attach fails, use Computer Use on the same window, then owner-driven navigation. If launch fails, give the owner each launch message in table order. Record the result of each fallback in the ledger.
7. **Freeze and launch.** For each ready session, compose its brief from the draft below, [Common fields](#-common-fields), the named check rows, the plan's `Goal forecast v1:` line (into Budget) and the session's `Recovery v1:` record (into Stop conditions, separated with `<br>`). Run `python scripts/pe/plan_run.py preflight <plan> --session N`, then launch. Recovery records: Sessions 1 to 3 and 5 to 7 reuse the Session 4 record, Sessions 8 to 12 reuse the Session 13 record, and Sessions 14 and 15 reuse the Session 16 record, each with its own producer, outputs and minimum.
8. **Dispatch loop.** Run two lanes by default and four with the owner's approval. Order ready sessions by the critical path: 1; then 4, 2, 3, 7, 5, 6; then 8 to 13 as their dependencies are accepted; then 14; then 15 and 16. Sessions 4 and 5 start without waiting for sign-in and gate only their live parts on `signin-state`. On every pass read beacons and chat status, accept finished outputs after running the check rows, refill freed lanes in the same pass, and reprioritize a consumer before its window closes.
9. **Watch the sign-in.** On each pass re-check `signin-state`. If a surface expired, send `[S0 pause-after-unit <id>]` to the sessions using it, re-prompt the owner, and resume with `[S0 continue <id>]`. If the owner is unavailable, the run goes public-only and the affected pages carry dated gaps.
10. **Repair wave.** When Sessions 15 and 16 both report, group the defects by owning writer, send each a `[S0 amend <id>]` with its list, and allow one retest. Remaining items go to the owner for acceptance.
11. **Close the run.** Record public-safe findings in `./asset/run/findings-register.md`. Close the browser and the debugging port, delete the profile and `cdp.json`, and ask the owner whether to keep or delete raw captures and restricted notes. Run the three guidance checks, confirm `git status` shows only this work item and `src/docs`, and run the closure skills. Do not stage, commit or push.

**Example.** After the owner says "done", the ledger gets: `signin-state: portal=signed-in, github=signed-in, testmcdocs=declined; az=true, gh=true`. No identifier is recorded.

#### Gate rules

- Port and profile are removed at closure even when the run stops early.
- A new surface needs an owner sign-in; Session 0 never reuses a credential it saw.
- Raw Playwright output and traces stay in the state folder.

### Session 1: Foundation

**Starts after:** Session 0 intake. **Units:** `seed-bindings`, `discover-registry`, `map-pages-and-slots`.

| Field | Draft |
|---|---|
| **Goal and units** | Seed the documentation binding, reconcile the registry of the ten components, then freeze the page map, the shot list and the check rules. |
| **Frozen inputs** | `../../../../../AGENTS.md`, `../../../../../metadata.yml`, `../../../../../authoring-config.yml`, `./01-generate-smartdocs-documentation.analysis.md`, `.copilot/context/10.20-app-documentation/10.50-documentation-bindings.md`, `.github/agents/10.20-app-documentation/10.90-manager.agent.md`, `.github/skills/evidence-capture/SKILL.md`, `src/Diginsight.SmartDocs.slnx` |
| **Write set** | `tests/validation/bindings/10.00-documentation-config.md`, `src/docs/_evidence/_discovery.md`, `./asset/run/page-map.md`, `./asset/run/shot-list.md` |
| **Method** | Seed the binding from the bindings guidance; fill the envelope fields from the recorded owner decisions (approver: the owner, date 2026-12-30). Reconcile the registry to ten components. In the page map give every page a number, title, owner session, evidence dossier and source files; keep the existing 45 file names and take the next number for each new page. In the shot list give every figure a slot id, target page, capturing session and framing. State the check rules as pass conditions Session 0 can run. Leave `AGENTS.md` role rows unchanged. |
| **Checks** | `binding-approved`, `ownership-disjoint` |
| **Stop conditions** | Session 0 copies a `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 50 min, 900 AIU, 8 delegate runs. |

### Session 2: Evidence: host and authorization

**Starts after:** Session 1. **Unit:** `investigate-host`.

| Field | Draft |
|---|---|
| **Goal and units** | Refresh the dossiers for the web host and the authorization abstractions across code, configuration, data, devops, environment and security. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `src/Diginsight.SmartDocs.Web/Program.cs`, `src/Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs`, `src/Diginsight.SmartDocs.Authorization.Abstractions/Diginsight.SmartDocs.Authorization.Abstractions.csproj`, `src/docs/_evidence/smartdocs-web/code.md` |
| **Write set** | `src/docs/_evidence/smartdocs-web/`, `src/docs/_evidence/smartdocs-authorization/` |
| **Method** | Compare each existing dossier with source at the baseline commit; update only drifted claims and add dossiers for areas without one. Every claim carries an anchor next to it. Note endpoints, configuration keys, startup order, authorization hooks, caching, search, and the Desktop host entry. |
| **Checks** | `dossier-anchors` |
| **Stop conditions** | Session 0 copies a `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 55 min, 900 AIU, 10 delegate runs. |

### Session 3: Evidence: client, shared, content, tools, installer

**Starts after:** Session 1. **Unit:** `investigate-components`.

| Field | Draft |
|---|---|
| **Goal and units** | Refresh or create dossiers for the browser client, the shared library, content and storage, the metadata checker, the prerender tool, the sample role provider and the Desktop installer. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `src/Diginsight.SmartDocs.Web.Client/HttpContentSource.cs`, `src/Diginsight.SmartDocs.Web.Shared/Diginsight.SmartDocs.Web.Shared.csproj`, `eng/metadata-checks/MetadataChecks.csproj`, `eng/prerender/Prerender.csproj`, `eng/sample-role-provider/SampleRoleProvider.csproj`, `devops/client/smartdocs-desktop.iss`, `src/docs/_evidence/smartdocs-web-client/code.md`, `src/docs/_evidence/smartdocs-content/data.md` |
| **Write set** | `src/docs/_evidence/smartdocs-web-client/`, `src/docs/_evidence/smartdocs-web-shared/`, `src/docs/_evidence/smartdocs-content/`, `src/docs/_evidence/metadata-checks/`, `src/docs/_evidence/prerender-tool/`, `src/docs/_evidence/sample-role-provider/`, `src/docs/_evidence/desktop-installer/` |
| **Method** | Same as Session 2, per component. Cover rendering, preview cache, live refresh, search client, storage layout and each tool's inputs and outputs. |
| **Checks** | `dossier-anchors` |
| **Stop conditions** | Session 0 copies a `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 55 min, 900 AIU, 10 delegate runs. |

### Session 4: Evidence: environments and infrastructure

**Starts after:** Session 1; the live parts wait for the sign-in. **Units:** `investigate-environments`, `capture-deployed-environments`.

| Field | Draft |
|---|---|
| **Goal and units** | Build the environment dossier from workflows and approved read-only reads, then capture eligible pages and publish redacted derivatives. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `./asset/run/shot-list.md`, `.github/workflows/02.DeployDocsSite.yml`, `.github/workflows/01.DeployLearnHub.yml`, `.github/workflows/03.PublishDocsContent.yml`, `src/docs/05.00-infrastructure/01-testmc-environment.md`, `src/docs/05.00-infrastructure/02-testmcdocs-environment.md` |
| **Write set** | `src/docs/_evidence/environments/`, `src/docs/05.00-infrastructure/images/` |
| **Method** | Keep two views apart: declared (workflows, configuration) and observed (approved reads and captures). Eligible capture surfaces are the local run, public hosts and the named environments `testmcdocs` and `devlearn`, with identifiers redacted. Describe resources by kind, such as "an App Service", and never by name or id on a public page; restricted findings go to the state folder. A deployed settings blade stays evidence-only. Follow the capture rules. If a sign-in is missing, finish the declared view and record dated gaps. |
| **Checks** | `signin-state`, `figure-trace`, `disclosure-scan` |
| **Stop conditions** | Session 0 copies the Session 4 `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 60 min, 900 AIU, 10 delegate runs. |

**Opportunity:** if the owner signs in while this session runs, Session 0 sends `[S0 continue <id>]` and the live units resume.

### Session 5: Evidence: delivery and validation assets

**Starts after:** Session 1; authenticated parts wait for the sign-in. **Units:** `investigate-delivery`, `capture-delivery-pages`.

| Field | Draft |
|---|---|
| **Goal and units** | Build the delivery dossier from the five workflows, runners, checks and publishing scripts, refresh the prompt-engineering dossier, and capture public workflow pages. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `./asset/run/shot-list.md`, `.github/workflows/00.BuildSmartDocsWeb.yml`, `.github/workflows/04.BuildSmartDocsDesktop.yml`, `eng/Publish-ContentRevision.ps1`, `eng/Publish-Packages.ps1`, `eng/metadata-checks/MetadataChecks.csproj`, `src/docs/_evidence/pe-artifacts/code.md` |
| **Write set** | `src/docs/_evidence/delivery/`, `src/docs/_evidence/pe-artifacts/`, `src/docs/08.00-validation/images/`, `src/docs/10.00-devops/images/` |
| **Method** | Read workflow runs through `gh` as read-only text; never run the application tests. Cover triggers, stages, gates, runners, artifacts, secrets by name only, and the validation assets that exist in the repository. Capture public workflow pages following the capture rules. Record the missing validation catalogue as a dated gap. |
| **Checks** | `dossier-anchors`, `figure-trace` |
| **Stop conditions** | Session 0 copies a `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 55 min, 900 AIU, 10 delegate runs. |

### Session 6: Evidence: security posture

**Starts after:** Session 1. **Unit:** `investigate-security`.

| Field | Draft |
|---|---|
| **Goal and units** | Build the security dossier: controls, access model, secrets handling and supply chain, as posture and not as scoring. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `.github/prompts/10.21-app-documentation-chapters/40.09-create-or-update-security-chapter.prompt.md`, `.copilot/context/10.22-app-documentation-security/20.80-security-assessment-model.md`, `.copilot/context/10.22-app-documentation-security/20.90-security-documentation-structure.md`, `.copilot/context/10.22-app-documentation-security/20.91-security-audience-contract.md`, `.copilot/context/10.22-app-documentation-security/20.92-shared-security-requirements.md`, `src/Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs`, `src/docs/_evidence/smartdocs-web/security.md` |
| **Write set** | `src/docs/_evidence/security/` |
| **Method** | Each control has an anchor or a dated gap. Cover authentication, the access file and metadata access rules, role providers, secret names (never values), workflow permissions and dependency handling. Exclude anything exploit-actionable. |
| **Checks** | `dossier-anchors` |
| **Stop conditions** | Session 0 copies a `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 50 min, 900 AIU, 8 delegate runs. |

### Session 7: Capture: local SmartDocs UI

**Starts after:** Session 1. **Unit:** `capture-local-ui`.

| Field | Draft |
|---|---|
| **Goal and units** | Run the host over copied sample content and capture every slot assigned to this session, including the Desktop viewer and the command-line tools. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `./asset/run/shot-list.md`, `src/Diginsight.SmartDocs.Web/Program.cs`, `eng/fixtures/access-tree/home/index.md`, `eng/metadata-checks/MetadataChecks.csproj`, `eng/prerender/Prerender.csproj` |
| **Write set** | `src/docs/_evidence/captures/` |
| **Method** | Copy sample content, for example `eng/fixtures`, to the state folder; build and run the host with an artifacts path outside the repository; capture with headed Edge through Playwright at 1280×720, scale 1 (the embedded editor browser reports a hidden page, so search never runs there). Use Computer Use for the Desktop window and for console tools. Follow the capture rules. Fill every slot or record a dated gap. |
| **Checks** | `figure-trace`, `disclosure-scan` |
| **Stop conditions** | Session 0 copies a `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 55 min, 800 AIU, 6 delegate runs. |

### Session 8: Write: Architecture

**Starts after:** Sessions 2, 3 and 7. **Unit:** `write-architecture`.

| Field | Draft |
|---|---|
| **Goal and units** | Update the six existing pages and add five new ones in `src/docs/03.00-architecture/`. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `./asset/run/shot-list.md`, `.github/prompts/10.21-app-documentation-chapters/40.03-create-or-update-architecture-chapter.prompt.md`, `src/docs/_evidence/smartdocs-web/`, `src/docs/_evidence/smartdocs-web-client/`, `src/docs/_evidence/smartdocs-web-shared/`, `src/docs/_evidence/smartdocs-content/`, `src/docs/_evidence/captures/`, `src/Diginsight.SmartDocs.Web/Program.cs` |
| **Write set** | `src/docs/03.00-architecture/` |
| **Method** | New pages: 06 rendering, 07 search, 08 authentication and access, 09 Desktop viewer, 10 sources and storage. Pages carry front matter and evidence anchors. Do not write `metadata.yml`; Session 14 owns it. Copy only filled image slots into `images/`; leave a captioned placeholder for a gap. |
| **Checks** | `figure-trace` |
| **Stop conditions** | Session 0 copies a `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 60 min, 1100 AIU, 12 delegate runs. |

### Session 9: Write: Reference

**Starts after:** Sessions 2, 3 and 7. **Unit:** `write-reference`.

| Field | Draft |
|---|---|
| **Goal and units** | Update the nine existing pages and add three new ones in `src/docs/06.00-reference/`. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `./asset/run/shot-list.md`, `.github/prompts/10.21-app-documentation-chapters/40.06-create-or-update-reference-chapter.prompt.md`, `src/docs/_evidence/smartdocs-web/`, `src/docs/_evidence/smartdocs-web-client/`, `src/docs/_evidence/smartdocs-content/`, `src/docs/_evidence/captures/`, `src/Diginsight.SmartDocs.Web/Metadata/MetadataParser.cs` |
| **Write set** | `src/docs/06.00-reference/` |
| **Method** | New pages: 10 observability, 11 spaces and site, 12 command-line tools. Check every setting name, default and endpoint against source before keeping it; place a concrete example directly beside every schema or pattern. Do not write `metadata.yml`. |
| **Checks** | `figure-trace` |
| **Stop conditions** | Session 0 copies a `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 60 min, 1100 AIU, 12 delegate runs. |

### Session 10: Write: getting started and use cases

**Starts after:** Sessions 2, 3 and 7. **Unit:** `write-start-and-use-cases`.

| Field | Draft |
|---|---|
| **Goal and units** | Write the Getting started chapter and extend the Use cases chapter so each audience journey has a first page. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `./asset/run/shot-list.md`, `.github/prompts/10.21-app-documentation-chapters/40.02-create-or-update-getting-started-chapter.prompt.md`, `.github/prompts/10.21-app-documentation-chapters/40.04-create-or-update-use-cases-chapter.prompt.md`, `src/docs/_evidence/smartdocs-web/`, `src/docs/_evidence/smartdocs-web-client/`, `src/docs/_evidence/captures/`, `src/Diginsight.SmartDocs.Web.Client/HttpContentSource.cs` |
| **Write set** | `src/docs/02.00-getting-started/`, `src/docs/04.00-use-cases/` |
| **Method** | Chapter 02 new pages: 01 view docs locally, 02 write an article, 03 publish and browse, 04 Desktop viewer, 05 sign in and access. Chapter 04 new pages: 06 search, 07 control access, 08 live refresh, 09 Desktop. Use the repository's use-case document structure for chapter 04. Do not write `metadata.yml`. |
| **Checks** | `figure-trace` |
| **Stop conditions** | Session 0 copies a `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 60 min, 1100 AIU, 12 delegate runs. |

### Session 11: Write: infrastructure and DevOps

**Starts after:** Sessions 4 and 5. **Unit:** `write-infrastructure-devops`.

| Field | Draft |
|---|---|
| **Goal and units** | Update and add pages in `src/docs/05.00-infrastructure/` and `src/docs/10.00-devops/`. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `./asset/run/shot-list.md`, `.github/prompts/10.21-app-documentation-chapters/40.05-create-or-update-infrastructure-chapter.prompt.md`, `.github/prompts/10.21-app-documentation-chapters/40.10-create-or-update-devops-chapter.prompt.md`, `src/docs/_evidence/environments/`, `src/docs/_evidence/delivery/`, `.github/workflows/02.DeployDocsSite.yml` |
| **Write set** | `src/docs/05.00-infrastructure/`, `src/docs/10.00-devops/` |
| **Method** | Chapter 05 new pages: 03 logical view, 04 physical view with declared and observed separated, 05 environment comparison. Chapter 10 new pages: 06 Desktop build and release, 07 tooling and scripts. Describe resources by kind; no identifier, host name or resource id on a public page. Keep the two image folders written by Sessions 4 and 5; add images only for slots this session owns. Do not write `metadata.yml`. |
| **Checks** | `figure-trace` |
| **Stop conditions** | Session 0 copies a `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 60 min, 1100 AIU, 12 delegate runs. |

### Session 12: Write: other components and appendix

**Starts after:** Sessions 2, 3, 5 and 7. **Unit:** `write-components-appendix`.

| Field | Draft |
|---|---|
| **Goal and units** | Update and add pages in `src/docs/07.00-other-components/` and `src/docs/11.00-appendix/`, except the glossary. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `./asset/run/shot-list.md`, `.github/prompts/10.21-app-documentation-chapters/40.07-create-or-update-other-components-chapter.prompt.md`, `.github/prompts/10.21-app-documentation-chapters/40.11-create-or-update-appendix-chapter.prompt.md`, `src/docs/_evidence/metadata-checks/`, `src/docs/_evidence/prerender-tool/`, `src/docs/_evidence/sample-role-provider/`, `src/docs/_evidence/desktop-installer/`, `src/docs/_evidence/captures/`, `.github/workflows/04.BuildSmartDocsDesktop.yml` |
| **Write set** | `src/docs/07.00-other-components/`, `src/docs/11.00-appendix/index.md`, `src/docs/11.00-appendix/02-legacy-metadata-conversion.md`, `src/docs/11.00-appendix/03-troubleshooting.md`, `src/docs/11.00-appendix/04-provenance-and-gaps.md` |
| **Method** | Chapter 07 new pages: 05 metadata checks, 06 prerender, 07 sample role provider, 08 installer assets. Chapter 11 new pages: 03 troubleshooting, 04 provenance and gaps. Leave `01-glossary.md` to Session 14. Do not write `metadata.yml`. |
| **Checks** | `figure-trace` |
| **Stop conditions** | Session 0 copies a `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 60 min, 1100 AIU, 12 delegate runs. |

### Session 13: Write: validation and security

**Starts after:** Sessions 2, 4, 5, 6 and 7. **Unit:** `write-validation-security`.

| Field | Draft |
|---|---|
| **Goal and units** | Pilot one Security page, then write the rest of `src/docs/09.00-security/` and extend `src/docs/08.00-validation/`. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `./asset/run/shot-list.md`, `.github/prompts/10.21-app-documentation-chapters/40.08-create-or-update-validation-chapter.prompt.md`, `.github/prompts/10.21-app-documentation-chapters/40.09-create-or-update-security-chapter.prompt.md`, `.copilot/context/10.22-app-documentation-security/20.80-security-assessment-model.md`, `.copilot/context/10.22-app-documentation-security/20.91-security-audience-contract.md`, `src/docs/_evidence/security/`, `src/docs/_evidence/delivery/`, `src/docs/_evidence/environments/`, `.github/workflows/00.BuildSmartDocsWeb.yml` |
| **Write set** | `src/docs/08.00-validation/`, `src/docs/09.00-security/` |
| **Method** | Write one Security page first and log it as a `decision` event for Session 0 to review before the rest. Chapter 08 new pages: 03 navigation checks, 04 search client checks, 05 validation records. Chapter 09 new pages: 02 authentication and access control, 03 secrets and supply chain. Posture only; no scoring; no exploit-actionable detail. Where the security readiness wiring is missing, write a Security index with dated gaps. Keep the Session 5 images. Do not write `metadata.yml`. |
| **Checks** | `figure-trace` |
| **Stop conditions** | Session 0 copies the Session 13 `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 55 min, 1100 AIU, 12 delegate runs. |

### Session 14: Integration

**Starts after:** Sessions 8 to 13. **Unit:** `integrate-and-check`.

| Field | Draft |
|---|---|
| **Goal and units** | Write Home, the root and chapter metadata, and the glossary, then run the structure and disclosure checks on a copy. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `.github/prompts/10.21-app-documentation-chapters/40.01-create-or-update-home-chapter.prompt.md`, `src/docs/03.00-architecture/index.md`, `src/docs/06.00-reference/index.md`, `src/docs/08.00-validation/index.md`, `src/docs/09.00-security/index.md`, `eng/metadata-checks/MetadataChecks.csproj` |
| **Write set** | `src/docs/index.md`, `src/docs/metadata.yml`, `src/docs/02.00-getting-started/metadata.yml`, `src/docs/03.00-architecture/metadata.yml`, `src/docs/04.00-use-cases/metadata.yml`, `src/docs/05.00-infrastructure/metadata.yml`, `src/docs/06.00-reference/metadata.yml`, `src/docs/07.00-other-components/metadata.yml`, `src/docs/08.00-validation/metadata.yml`, `src/docs/09.00-security/metadata.yml`, `src/docs/10.00-devops/metadata.yml`, `src/docs/11.00-appendix/metadata.yml`, `src/docs/11.00-appendix/01-glossary.md` |
| **Method** | Keep each existing `metadata.yml` field that still holds and add the new pages. Build the metadata checker with an artifacts path outside the repository and run `validate-tree` on a copy of `src/docs` placed outside the repository. Resolve links, anchors and images; fix defects only in your write set and report the rest as `open-item` events naming the owning session. |
| **Checks** | `structure-check`, `disclosure-scan` |
| **Stop conditions** | Session 0 copies the Session 16 `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 55 min, 900 AIU, 6 delegate runs. |

### Session 15: Verify rendered pages, group one

**Starts after:** Session 14. **Unit:** `verify-rendered-group-one`.

| Field | Draft |
|---|---|
| **Goal and units** | Independently review the rendered Home, 02, 03, 04 and 06 pages. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `src/docs/index.md`, `src/docs/02.00-getting-started/index.md`, `src/docs/03.00-architecture/index.md`, `src/docs/04.00-use-cases/index.md`, `src/docs/06.00-reference/index.md` |
| **Write set** | `./asset/run/rendered-review-1.md` |
| **Method** | Copy `src/docs` to the state folder, run the host over the copy (never over `src/docs`), and open every page in headed Edge. Check legibility of diagrams, working links and images, captions, alt text and disclosure. Do not edit pages; list each defect with page, symptom and owning session. |
| **Checks** | `rendered-review-one` |
| **Stop conditions** | Session 0 copies the Session 16 `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 55 min, 900 AIU, 12 delegate runs. |

### Session 16: Verify rendered pages, group two

**Starts after:** Session 14. **Unit:** `verify-rendered-group-two`.

| Field | Draft |
|---|---|
| **Goal and units** | Independently review the rendered 05 and 07 to 11 chapters and run the final disclosure review. |
| **Frozen inputs** | Base inputs as for Session 1, `./asset/run/page-map.md`, `src/docs/index.md`, `src/docs/05.00-infrastructure/index.md`, `src/docs/07.00-other-components/index.md`, `src/docs/08.00-validation/index.md`, `src/docs/09.00-security/index.md`, `src/docs/10.00-devops/index.md`, `src/docs/11.00-appendix/index.md` |
| **Write set** | `./asset/run/rendered-review-2.md` |
| **Method** | As Session 15 for the listed chapters. Then scan text, images, image metadata and file names across `src/docs` for any GUID, resource id, private host, workstation path or secret; list each hit with the page and owner. |
| **Checks** | `rendered-review-two`, `disclosure-scan` |
| **Stop conditions** | Session 0 copies the Session 16 `Recovery v1:` record. |
| **Budget** | Session 0 copies `Goal forecast v1:`. Targets: 55 min, 900 AIU, 12 delegate runs. |
