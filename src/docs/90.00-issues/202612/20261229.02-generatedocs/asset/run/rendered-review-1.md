---
title: "Rendered review, group one"
description: "Independent review of the rendered Home, Getting started, Architecture, Use cases and Reference pages."
publish: false
---

# Rendered review, group one

Session 15, 30 December 2026, working tree over commit `5f1ba91`. No page was changed.

## Counts

| Item | Count |
|---|---:|
| Pages reviewed | 41 of 41 |
| Accepted | 8 |
| With defects | 33 |
| Blocker defects | 13 |
| Major defects | 22 |
| Minor defects | 46 |

A **blocker** is a statement or step that is wrong: a reader who trusts it fails or gets an unintended result. A **major** defect makes the reader struggle. A defect shared by two pages is counted once.

**Fix first:** the two *Getting started* pages that can't be completed as written (*Host a site and publish to it* and *Create a documentation space*), then the other blockers.

## Accepted pages

- `src/docs/index.md`
- `src/docs/02.00-getting-started/01-explore-a-site.md`
- `src/docs/03.00-architecture/index.md`
- `src/docs/03.00-architecture/03-browser-client.md`
- `src/docs/03.00-architecture/04-shared-library.md`
- `src/docs/04.00-use-cases/index.md`
- `src/docs/04.00-use-cases/01-reading-a-document.md`
- `src/docs/06.00-reference/index.md`

Acceptance covers content and rendering. The stamps are still drafts, so it isn't final page acceptance.

## Defects

Paths are relative to `src/docs/`. Short source names are files under `src/Diginsight.SmartDocs.*`, `.github/workflows/` or `eng/`. *Seen* means observed in the running product; the rest comes from reading source.

### Getting started (owner 10)

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `02.00-getting-started/02-run-smartdocs-locally.md` | blocker | Step 1 accepts any "10.x SDK". | `global.json` needs 10.0.400 or a later 10.0 band, so an older SDK passes the check and the build then fails. | 10 | Write "10.0.400 or later (a 10.0 SDK)" here and in the prerequisite tables, including the chapter overview. |
| `02.00-getting-started/04-create-a-documentation-space.md` | blocker | Step 4 sets only the space title, and the text and picture promise "Team handbook" in the header. *Seen:* the header reads "Diginsight SmartDocs". | Every reader who follows the steps gets a different screen, and the troubleshooting bullet blames a variable they did set. The header shows `Site:Title`. | 10 | Add `$env:Site__Title` to step 4 and to the cleanup, explain the two titles, and correct the bullet. |
| `02.00-getting-started/05-host-and-publish.md` | blocker | The identity is "allowed to write the container and read the web app". | Deployment uses it to change app configuration and upload the application (`00.BuildSmartDocsWeb.yml:346-401`). With read access, step 6 fails. | 10 | Say that it must configure and deploy to the web app and write the container. |
| `02.00-getting-started/05-host-and-publish.md` | blocker | Publication verification "also uses a publisher script" from the private configuration repository. | An operator with their own repository has no such script: it isn't in this one, and deployment calls it (`00.BuildSmartDocsWeb.yml:113`, `:312`). Step 6 can't succeed, and *Open gaps* omits this. | 10 | Say up front which scripts are needed, and that outside operators can't use this deployment path without them. |
| `02.00-getting-started/05-host-and-publish.md` | blocker | "A push to `main` that changes `src/docs` publishes the default space." | In the reader's own copy, the default is this project's space and settings file, not theirs (`03.PublishDocsContent.yml:77-85`), so their updates don't arrive. | 10 | In step 3, tell the reader to change the default space ID, settings path, source folder and push filter. |
| `02.00-getting-started/05-host-and-publish.md` | major | Prerequisite: "A web app and a storage account". | The workflow publishes `win-x64` and sets Windows worker options. | 10 | Write "a 64-bit Windows Azure App Service". |
| `02.00-getting-started/05-host-and-publish.md` | major | "Declare the space in your private settings file." No file name or place. | The name must match the deployment environment name, so the reader can't guess it. | 10 | Give the path pattern `appsettings.<environment-name>.json`. |
| `02.00-getting-started/05-host-and-publish.md` | major | No step says who can read the finished site. | With the example settings and no access policy, anyone who can reach the site can read it. | 10 | Warn before publishing and link the access page. |
| `02.00-getting-started/05-host-and-publish.md` | minor | `space-index` is needed for a first publication into a container that doesn't declare the space. | The example entry has an `Id`, so `space-id` is enough. | 10 | Add "only if your entry has no `Id`". |
| `02.00-getting-started/02-run-smartdocs-locally.md` | major | *Seen:* in the output block, the line "Now listening on" is scrolled out of sight. Only times and `INFO` show. | The step tells the reader to wait for that line, and the picture of it doesn't contain it. | 10 | Trim each line to its message. |
| `02.00-getting-started/02-run-smartdocs-locally.md` | major | Recovery: run `eng\Download-Dependencies.cmd`. | It needs PowerShell 7 and the GitHub command line, neither listed. | 10 | Name both in that bullet. |
| `02.00-getting-started/04-create-a-documentation-space.md` | major | Step 4 starts a host on port 5412 without stopping the one from the previous paths. | A reader continuing from *Prepare Markdown* meets a busy port. Not reproduced. | 10 | Start step 4 with "Stop any running host with `Ctrl+C`". |
| `02.00-getting-started/06-open-local-folders.md` | major | "Right-click the folder and select **Open in SmartDocs**" (also steps 5, access preview and troubleshooting). | On Windows 11 this classic menu command normally sits under **Show more options**. No menu click was observed. Also affects use cases 07 and 09. | 10 | Add **Show more options** in all places. |
| `02.00-getting-started/index.md` | minor | Two pictures carry numbered boxes and an **All files** badge that the text doesn't explain. | The reader can't tell what to look at. | 10 | Explain the numbers and the badge before each picture. |
| `02.00-getting-started/03-prepare-markdown.md` | minor | Only `_`, `.` and attachment folder names are listed as hidden. | `bin`, `obj`, `node_modules`, and root folders such as `scripts` or `docs` are also left out. | 10 | Add them to step 1. |
| `02.00-getting-started/04-create-a-documentation-space.md` | minor | The `route-base: /handbook` example. | In this local walk the development settings set the address, so it has no effect. | 10 | Say so beside the example. |
| `02.00-getting-started/04-create-a-documentation-space.md` | minor | Step 6, try search. *Seen:* the first query on a new folder answered "Search is temporarily unavailable"; **Retry** then showed results. | The reader may think search is broken. | 10 | Say that the first search can ask for **Retry** while the index is built. |

### Architecture (owner 8)

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `03.00-architecture/07-search.md` | blocker | The browser "leaves the work to the host when it's offline". | Offline, search is simply unavailable (`SearchOverlay.razor.cs:189`). | 8 | Remove "offline" and say search is unavailable offline. |
| `03.00-architecture/07-search.md` | blocker | The dialog "waits as `Retry-After` asks before it tries again". | It doesn't retry; it enables **Retry** (`SearchOverlay.razor.cs:282-284`, `:302`). Only a 409 restarts by itself. The reader would wait for nothing. | 8 | "The **Retry** button works once that time has passed." |
| `03.00-architecture/06-rendering.md` | major | A stored rendering is used when version, article key and folder match (also on *Caching and invalidation*). | Neither page says the Markdown isn't compared outside a release, so an edited article can keep showing the old rendering (`RenderedArtifacts.cs:151-155`). | 8 | Say on both pages to regenerate or remove stored renderings after a source change. |
| `03.00-architecture/02-host-application.md` | major | *Seen:* under "Selecting reader roles", one indented block of dense migration advice about `ITokenAcquisition` and "hosted acquisition". | A reader of a host overview can't follow it or tell whether it applies to them. | 8 | Move it to the role provider contract page, or cut it to one sentence and a link. |
| `03.00-architecture/08-authentication-and-access.md` | major | "set `AccessFileRequired`", with no full key or place. | A reader may put it in the `access` section, where it doesn't work. This setting stops a space becoming public by accident. | 8 | Write `Site:Spaces:<index>:AccessFileRequired` or `space.access-file-required`. |
| `03.00-architecture/10-sources-and-storage.md` | major | The marker is shown only as `.smartdocs/revision.json`; `_smartdocs/` is "older". | The publish workflow still writes `_smartdocs/revision.json` for any container without `.smartdocs/`, new ones included. | 8 | Say which layout the workflow writes today. |
| `03.00-architecture/10-sources-and-storage.md` | major | "Search index: publisher for blob spaces". | The workflow's own publication steps build no search index or renderings, as *Publish content pipeline* already says. | 8 | Say so under the table and narrow the gap note to the private publisher. |
| `03.00-architecture/01-system-architecture.md` | minor | Its parts diagram nearly repeats the layer diagram on the chapter overview. | The recommended next page shows the same picture. | 8 | Show only runtime exchanges here. |
| `03.00-architecture/06-rendering.md` | minor | "When you turn them on", with no setting named; `WriteBack` has no full key. | The reader can't act. | 8 | Name `Site:Prerender:Enabled` and `Site:Prerender:WriteBack`. |
| `03.00-architecture/06-rendering.md` | minor | *Seen:* after a two-box `Write --> Read` sample, the picture shows the Search page's diagram. | The reader expects the sample's output. | 8 | Capture the sample, or drop the picture. |
| `03.00-architecture/07-search.md` | minor | "Client search is on", with no key. | It is off in the base settings. | 8 | Name `Site:Search:ClientEnabled` and its default. |
| `03.00-architecture/07-search.md` | minor | "Search dialog". | Other pages call it the search overlay. | 8 | Use one name. |
| `03.00-architecture/08-authentication-and-access.md` | minor | "Nothing exists at the address → 404". | A site that requires sign-in by default answers 401 to an anonymous reader. | 8 | Add the exception. |
| `03.00-architecture/08-authentication-and-access.md` | minor | Sample `plugins/example/Example.Roles.dll`. | The settled sample name is `plugins/sample/SampleRoleProvider.dll`. | 8 | Use the settled names. |
| `03.00-architecture/09-desktop-viewer.md` | minor | Only version 2 precedence is described. | In version 1, folder metadata wins for display values; in version 2 access can only get stricter. | 8 | Add both rules. |
| `03.00-architecture/10-sources-and-storage.md` | minor | Access table: the publisher writes only the marker. | It also uploads content, and the deployment check can write the marker. | 8 | Add both, with the commit qualification. |
| `03.00-architecture/10-sources-and-storage.md` | minor | "Publisher tool or host" stores renderings. | The prerender tool "uploads nothing", so the two are confused. | 8 | Say "prerender tool (local output) or host". |
| `03.00-architecture/05-caching-and-invalidation.md` | major | Same stored-rendering omission as *Rendering*, in "Stored renderings" (counted once above). | The page promises that a saved change updates the page. | 8 | Add the same sentence. |

### Use cases (owner 10)

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `04.00-use-cases/02-browsing-the-navigation-tree.md` | blocker | Step 2 opens a folder with its arrow; step 3 selects the folder name to open its first article. | On an open folder the name only closes it (`DynNavNode.razor.cs:95-99`). | 10 | "Select the name of a closed folder." |
| `04.00-use-cases/04-deploying-the-application.md` | blocker | "Merge…, or start a deployment by hand" → workflows `01` and `02` start. | A manual start runs only the chosen workflow, so one site stays old. | 10 | Separate the two triggers. |
| `04.00-use-cases/08-seeing-live-changes.md` | blocker | "The connection drops and comes back: the browser reconnects and reloads the page." | The default reconnect gives up after four tries, about 40 seconds (`NavHubClient.cs:44`). The page then stays old. | 10 | Say that after a longer outage the reader must reload. |
| `04.00-use-cases/08-seeing-live-changes.md` | blocker | Folder settings and labels "update in place". | A `metadata.yml` change reloads the page, as *Caching and invalidation* says. | 10 | Split the row: counts in place, `metadata.yml` reloads. |
| `04.00-use-cases/05-running-against-the-private-overlay.md` | major | "Choose a launch profile… Start the host." No file, profile or command. | The flow can't be carried out. | 10 | Link `launchSettings.json` and give the `dotnet run --launch-profile` command. |
| `04.00-use-cases/06-searching-content.md` | major | *Seen:* the rule "2 to 128 characters and one to eight words" has the example "`.net` and `dotnet` find each other". | The table reads as nonsense. | 10 | Give the spelling example its own row. |
| `04.00-use-cases/07-controlling-access.md` | major | Right-click command without **Show more options** (counted above). | Same Windows 11 menu problem. | 10 | Add it. |
| `04.00-use-cases/09-reading-local-folders.md` | major | Same right-click step (counted above). | Same problem. | 10 | Add it. |
| `04.00-use-cases/09-reading-local-folders.md` | major | Command: `--desktop <folder>`. | No program is named, so it can't be run. | 10 | `.\Diginsight.SmartDocs.Web.exe --desktop <folder>` from the installation folder. |
| `04.00-use-cases/02-browsing-the-navigation-tree.md` | minor | "The browser reconnects by itself and then reloads." | Not after a longer outage. | 10 | Same fix as page 08. |
| `04.00-use-cases/03-publishing-content.md` | minor | A push under `src/docs` publishes. | It publishes only the default space; other spaces need a manual start. | 10 | Say so, and mention `space-index`. |
| `04.00-use-cases/03-publishing-content.md` | minor | A problem in "file links" stops the run. | The check rejects symbolic links; document links aren't checked. | 10 | Write "symbolic links". |
| `04.00-use-cases/03-publishing-content.md` | minor | "Everything… is uploaded", then "not established" for the current layout. | The two disagree. | 10 | Limit the first to the older layout's steps. |
| `04.00-use-cases/04-deploying-the-application.md` | minor | "The step only checks" before any step is named. | The reader can't tell which. | 10 | "The publication verification step". |
| `04.00-use-cases/04-deploying-the-application.md` | minor | The run number follows the version prefix. | `BUILD_NUMBER_OFFSET` is added to it. | 10 | Mention the offset. |
| `04.00-use-cases/05-running-against-the-private-overlay.md` | minor | Gap note on where Key Vault ranks. | *Configuration settings* adds the useful advice not to rely on it. | 10 | Add it and link. |
| `04.00-use-cases/06-searching-content.md` | minor | "The overlay says so in a status line." | It also offers **Retry**, never mentioned. | 10 | Add it. |
| `04.00-use-cases/07-controlling-access.md` | minor | The preview "filters what the viewer shows". | Requirements added in the hosted site's settings aren't previewed. | 10 | Say so. |
| `04.00-use-cases/08-seeing-live-changes.md` | minor | The open page always changes by itself. | Not for `.qmd` files or a full flush. | 10 | Add both to the failure paths. |
| `04.00-use-cases/09-reading-local-folders.md` | minor | The space is "named after the folder". | A `space.title` in the folder replaces the name. | 10 | Add the exception. |
| `04.00-use-cases/06-searching-content.md` | minor | *Seen:* template text, "Concept or wizard step", and an "Evidence sources" table. | It reads as authoring notes, and pages 01 to 05 have no such table. Pages 07 to 09 too. | 10 | Drop both tables, or give them reader wording. |
| `04.00-use-cases/07-controlling-access.md` | minor | Same template tables (counted above). | Same. | 10 | Same fix. |
| `04.00-use-cases/08-seeing-live-changes.md` | minor | Same template tables (counted above). | Same. | 10 | Same fix. |
| `04.00-use-cases/09-reading-local-folders.md` | minor | Same template tables (counted above). | Same. | 10 | Same fix. |

### Reference (owner 9)

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `06.00-reference/06-navigation-rules.md` | blocker | Hidden documents are excluded (also *Article front matter*). | A folder whose only article is `index.md` with `draft: true` or `publish: false` still appears in the menu (`DynamicNavBuilder.cs:248` checks non-index articles only). | 9 | State the exception on both pages and point to folder `hidden: true`. |
| `06.00-reference/08-unified-metadata-contract.md` | blocker | A configured key is kept "even when its value is empty". | Blank `Id`, `Access` and `RoleScope` are filled from content (`SpaceMetadataComposer.cs:191-248`), so `"RoleScope": ""` doesn't block a content scope. *Spaces and site settings* says the opposite. | 9 | Limit the rule to the other keys. |
| `06.00-reference/01-configuration-settings.md` | major | Desktop sign-in settings are read "when you first sign in, not at launch". | They are loaded at launch and only checked at first sign-in, so an edit needs a restart. | 9 | Say "restart the viewer after editing". |
| `06.00-reference/02-http-endpoints.md` | major | `POST /_test/article` without a query. | It needs `folder` and `name`, like the delete. | 9 | Add them. |
| `06.00-reference/06-navigation-rules.md` | major | A folder with a subfolder is a section. | Asset, `_`, `.` and build subfolders don't count. | 9 | Say "a subfolder that isn't excluded", with an `images/` example. |
| `06.00-reference/08-unified-metadata-contract.md` | major | Every explicit collection entry setting wins (also *Spaces and site settings*). | A `roleScope` that differs from the folder's stops the launch. | 9 | Add that exception on both pages. |
| `06.00-reference/08-unified-metadata-contract.md` | major | A direct folder or version 1 space is named by the folder or the file. | The folder's `space` title and presentation replace them (`DesktopViewer.cs:412-433`). | 9 | State the precedence. |
| `06.00-reference/09-observability.md` | major | *Seen:* the log sample is cut at the screen edge; no message or `START`/`END` is visible. | The section exists to show what a request looks like. | 9 | Shorten or wrap the lines. |
| `06.00-reference/10-spaces-and-site.md` | major | The host refuses to start when an identifier is empty, then says such a space is left out. | The rules contradict; after composition it is skipped. | 9 | Remove "empty or". |
| `06.00-reference/01-configuration-settings.md` | minor | "Seven other" launch profiles plus a fixture profile. | The fixture is one of the seven. | 9 | Say "six other". |
| `06.00-reference/01-configuration-settings.md` | minor | `Example.Roles` sample names. | They aren't the settled sample names. | 9 | Use `SampleRoleProvider` names. |
| `06.00-reference/02-http-endpoints.md` | minor | The navigation version "only grows". | It restarts with the host. | 9 | "Treat any difference as a change." |
| `06.00-reference/02-http-endpoints.md` | minor | `{documentName}` and an unnamed rate limit. | A script author needs `search` and 40 tokens, 20 every 5 seconds. | 9 | Give the values. |
| `06.00-reference/02-http-endpoints.md` | minor | Example with `"icon": null` and `"order": 1` with empty `metadata` (also on the hub contract). | The host can't send that. | 9 | Use a real record. |
| `06.00-reference/03-navigation-hub-contract.md` | minor | Two messages are sent on connection. | `CountsReady` is sent only when counts are known. | 9 | Say so. |
| `06.00-reference/03-navigation-hub-contract.md` | minor | `classification` is "what kind of node it is". | A client author needs the values. | 9 | List `site`, `hidden`, `asset`, `folder`, `section`. |
| `06.00-reference/03-navigation-hub-contract.md` | minor | *Seen:* two payload examples are one long line that runs off the block. | Most of each example is hidden. | 9 | Break the lines. |
| `06.00-reference/04-folder-metadata-schema.md` | minor | The invalidity rules omit root-only blocks and most reserved names. | `access` in a subfolder file also loses `hidden` and `label`. | 9 | Add the rule and names. |
| `06.00-reference/05-article-front-matter.md` | minor | "Write the two switches without quotes." | A trailing comment also defeats a switch. | 9 | "Nothing may follow `true` or `false`." |
| `06.00-reference/06-navigation-rules.md` | minor | A folder with no keyword gets `folder2`. | Collapsed folders get none, and keywords match substrings. | 9 | Limit to sections and list keywords. |
| `06.00-reference/06-navigation-rules.md` | minor | Date prefixes are ordered newest first. | All `YYYYMM` names sort after all `YYYYMMDD` names. | 9 | State it. |
| `06.00-reference/07-access-file-schema.md` | minor | Names use "letters, digits". | Only ASCII ones. Also on the role provider contract. | 9 | Add "ASCII". |
| `06.00-reference/09-observability.md` | minor | The `Development` overlay raises log levels. | It also turns console logging off and debug logging on. | 9 | Mention both. |
| `06.00-reference/09-observability.md` | minor | *Seen:* "Restart: Open" in the settings tables (also on *Configuration settings*). | "Open" means "not established", which the reader can't guess. | 9 | Write "Not established". |
| `06.00-reference/10-spaces-and-site.md` | minor | Version 1 entries need an identifier, title and root. | Identifiers allow only lowercase letters, digits and hyphens, and a top title is required. | 9 | State both. |
| `06.00-reference/10-spaces-and-site.md` | minor | The theme example has `"Tokens": {}`. | It replaces all built-in themes with one that sets no colour. | 9 | Give a few tokens. |
| `06.00-reference/11-role-provider-contract.md` | minor | Role names use "letters, digits" (counted above). | Only ASCII. | 9 | Add "ASCII". |
| `06.00-reference/11-role-provider-contract.md` | minor | Other dependencies come from the module's layout. | Assemblies the host already ships come from the host. | 9 | Say so. |
| `06.00-reference/11-role-provider-contract.md` | minor | Sign-in is turned on by `AzureAd:ClientId`. | That is the hosted site; the viewer uses `Desktop:SignIn`. | 9 | Name both. |
| `06.00-reference/05-article-front-matter.md` | blocker | Same hidden-folder exception as *Navigation rules* (counted above). | "Hidden means excluded from navigation" isn't true there. | 9 | Same fix. |

## Across pages

| Check | Result |
|---|---|
| Same fact told two ways | Folder settings refresh (use case 08 and *Caching*), blank configured keys (pages 08 and 10), stored renderings and live updates. All are in the tables. |
| Two names | Search dialog and search overlay; two sample role provider names. |
| Repeated diagrams | Architecture overview and *System architecture*; *Rendering* reuses the search diagram. |
| Pages nothing links to | None. Every group page has at least one inbound link. |
| *Not established* notes | Eight notes checked across the group. None is answered elsewhere in a way that removes it; two could point further, as listed above. |

## Evidence

| Step | Result |
|---|---|
| Tool result | `render_check.py`: 41 of 41 pages clean. `checks.py pages` and `disclosure`: 0 findings in all five scopes. |
| Looked-at images | Every sheet of all 41 pages, in the state folder under `capture-raw/review/sheets`. The sheets showed defects that the tool passed, marked *Seen*. |
| Facts from source | Seven read-only verifier runs over at most six pages each, with five or more claims confirmed on every new page. The blockers for identity, publisher script, SDK, title, folder click, hidden index, blank keys, reconnect and retry were also confirmed by this session. |
| Getting started paths | *Create a documentation space* and *Prepare Markdown content* were followed on a local host, using the prebuilt binary instead of `dotnet run`. The new article appeared in the menu; the header title failed; search worked after **Retry**. |
| Not observed | The Windows 11 context menu, the busy port, the reconnect limit and offline search weren't reproduced. |

## Retest, 30 December 2026

Of the 35 blocker and major rows, 33 are fixed, 2 are replaced by a new problem and 0 are untouched. The table holds 2 blockers, 1 major and 2 minor defects.

| Page | What I saw | What a reader would do wrong | Suggested change |
|---|---|---|---|
| `04.00-use-cases/05-running-against-the-private-overlay.md` | **Blocker, new with the repair.** The command uses `https - Testmc`, the only launch profile with comments inside it. In a throwaway project with such a profile, `dotnet run` answered "could not be applied" and then ran the program without the profile's variables. | Believe the external overlay is in use while the host runs without it. | Use `https - devlearn` in step 1 and in the command (owner 10). |
| `02.00-getting-started/05-host-and-publish.md` | **Blocker, missed by the first review.** The runner prerequisite omits the GitHub command line, which `Download-PackageRelease.ps1` needs in both the publication and deployment workflows. | Set up a runner on which both workflows stop. | Add "the GitHub command line (`gh`)" and write "PowerShell 7" (owner 10). |
| `03.00-architecture/06-rendering.md` and `05-caching-and-invalidation.md` | **Major, the repair is incomplete.** They say to regenerate or remove a stored rendering after changing an article. The save has already dropped the cached page, a later request can cache the old rendering again, and changes under `.smartdocs/` aren't watched. | Remove the file and still see the old page. | Add: "then call `POST /_nav/invalidate` for the article, or restart the host" (owner 8). |
| `06.00-reference/09-observability.md` | **Minor, new with the repair.** Lines 52 and 161 say `Development` turns console logging off. The tracked `appsettings.local.json` turns it on again, and a local run with these settings printed the method lines. My first-round suggestion missed that file. | Set a variable that isn't needed. | Say that the local settings file keeps console logging on, and drop the instruction to set it (owner 9). |
| `04.00-use-cases/02-browsing-the-navigation-tree.md` | **Minor, left over.** It still says articles with `publish: false` or `draft: true` aren't listed, without the index exception now on *Navigation rules*. | Mark a folder's only `index.md` as draft and expect the folder to leave the menu. | Add the exception and point to folder `hidden: true` (owner 10). |

The retest used a fresh copy: the checker passed all 41 pages, and `checks.py pages` found nothing in the four chapters. Step 4 of *Create a documentation space* was re-run with the prebuilt host and untouched `Development` settings: the header took `Site__Title`, "Now listening on" appeared and search worked after **Retry**. Two read-only verifiers checked the rows against source. The launch profile problem was reproduced on a probe project, not on the SmartDocs host.
