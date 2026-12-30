---
title: "Rendered review 2: group two and disclosure"
description: "Independent review of the rendered Infrastructure, Other components, Validation, Security, DevOps and Appendix pages, and the final disclosure review."
date: "2026-12-30"
publish: false
---

# Rendered review 2: group two and disclosure

Reviewed on 30 December 2026 at commit `5f1ba91` plus the uncommitted pages. No page was changed.

## Counts

| Measure | Result |
|---|---|
| Pages reviewed | 44 of 44 |
| Pages accepted with no defect | 2 |
| Pages with minor defects only | 13 |
| Pages with a blocker or major defect | 29 |
| Defects | 2 blocker, 57 major, 95 minor |
| Images inspected at full size | 31 (30 published screenshots and the logo) |
| Disclosure scan | Passed, 0 findings; no restricted value seen |

## What the results rest on

- **Tool result:** `render_check.py` opened all 44 group pages from a served copy and reported `44 of 44 pages clean`. `checks.py pages` on the six chapters passed with 0 findings.
- **Looked-at images:** all 63 sheets in the state folder's `capture-raw/review/sheets`, covering every page of chapters 05, 07, 08, 09, 10 and 11, plus the diagram pictures for the pages where text looked small or crossed. Blank last panels on a few sheets come from the sheet tool, not from the pages.
- **Source checks:** eight read-only verifier runs, at most six pages each, re-derived claims on every page from source and workflow files. The reviewer rechecked both blockers and a sample of the majors against source.
- **Limits:** this is a content review, not stamp acceptance. No application test ran. Behaviour of the private publisher and of commit `935f970` rests on the dossiers.

## Defects

Owner is the writing session. Line numbers are approximate.

### Infrastructure

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `src/docs/05.00-infrastructure/index.md:116` | major | The inventory of infrastructure in use has no self-hosted runner. | Every deployment and publication workflow needs one. An operator wouldn't provision it. | 11 | Add a runner row, and one to Physical architecture. |
| `src/docs/05.00-infrastructure/01-testmc-environment.md:127` | major | The 32-bit worker flag is "set only when the runtime identifier is `win-x86`". | The workflow sets bitness on every deployment, so a manual change is overwritten. | 11 | Say it is set each time: 64-bit here, 32-bit for `win-x86`. |
| `src/docs/05.00-infrastructure/01-testmc-environment.md:129` | major | The public `devlearn` settings file is called an overlay of the app service. | It is a local folder profile. Editing it doesn't change the site. | 11 | Delete the sentence, or call it a local launch profile. |
| `src/docs/05.00-infrastructure/02-testmcdocs-environment.md:130` | major | The same claim for the public `devdocs` file. | Same as above. | 11 | Same fix. |
| `src/docs/05.00-infrastructure/04-desktop-installation.md:136` | major | "Programs on the same machine" may use the running viewer. | The viewer also checks host, origin and a per-launch cookie, so the table overstates access. | 11 | Name the window the viewer opened as the authorized role, and list the checks. |
| `src/docs/05.00-infrastructure/04-desktop-installation.md:96` | major | "Right-click a folder, select Open in SmartDocs." | On Windows 11, the only supported system, it is under **Show more options**. A first-time user is stuck. | 11 | Add that step here and in the table. |
| `src/docs/05.00-infrastructure/01-testmc-environment.md` (topology) | minor | Arrows run across the "Shared App Service plan" title. | The box label is harder to read. | 11 | Shorten the label or reorder the arrows. |
| `src/docs/05.00-infrastructure/02-testmcdocs-environment.md` (topology) | minor | The same crossed title. | Same. | 11 | Same fix. |
| `src/docs/05.00-infrastructure/03-physical-architecture.md:116` | minor | "They differ in these points" reads as complete. | Logging settings also differ. | 11 | Don't claim completeness. |
| `src/docs/05.00-infrastructure/01-testmc-environment.md:158` | minor | The publication step is called check-only, without the `main` behaviour. | The reader can't tell what a run does now. | 11 | Add the settled sentence about `935f970`. |
| `src/docs/05.00-infrastructure/02-testmcdocs-environment.md:161` | minor | The same omission. | Same. | 11 | Same fix. |
| `src/docs/05.00-infrastructure/01-testmc-environment.md:89` | minor | "Log files and OpenTelemetry", with no location. | Someone diagnosing the app can't find the logs. | 11 | Name the log folder and say export is off until configured. |
| `src/docs/05.00-infrastructure/02-testmcdocs-environment.md:92` | minor | The same. | Same. | 11 | Same fix. |
| `src/docs/05.00-infrastructure/01-testmc-environment.md:144` | minor | Security dependencies omit the notification key. | A reviewer misses a secret. | 11 | Add it. |
| `src/docs/05.00-infrastructure/02-testmcdocs-environment.md:146` | minor | They omit the key and the publisher's storage write access. | A reviewer misses a secret and a write path. | 11 | Add both. |
| `src/docs/05.00-infrastructure/03-physical-architecture.md:130` | minor | The access table omits the invalidation route. | A reviewer misses an inbound route. | 11 | Add the route and its key. |
| `src/docs/05.00-infrastructure/02-testmcdocs-environment.md:48` | minor | The picture shows several repositories' spaces. | An operator may expect workflow `03` to update all of them. | 11 | Say this workflow publishes one space of this repository per run. |
| `src/docs/05.00-infrastructure/04-desktop-installation.md:96` | minor | "A folder without `index.md`" lists its documents. | A README is shown instead. | 11 | Say "without `index.md` or README". |
| `src/docs/05.00-infrastructure/04-desktop-installation.md:125` | minor | "Registrations marked for removal go." | It suggests some stay. | 11 | "The Explorer commands and file type are removed." |
| `src/docs/05.00-infrastructure/04-desktop-installation.md:67` | minor | No link for checking the signature or for the sign-in settings format. | The reader can't complete either task. | 11 | Link the installer README and the configuration reference. |

### Other components

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `src/docs/07.00-other-components/01-prompt-engineering-artifacts.md:59` | major | Help to "create or change" guidance is promised, but no prompt does it and no agent is listed. | The reader's main task is missing. | 12 | Add the create, investigate and update prompts, and name the agents. |
| `src/docs/07.00-other-components/01-prompt-engineering-artifacts.md:63` | major | `guidance_checks.py check` and `generate-readme` as examples. | Both stop with a usage error because arguments are mandatory. | 12 | Use `check-categories`; show the full `generate-readme` arguments. |
| `src/docs/07.00-other-components/01-prompt-engineering-artifacts.md:31` | major | Context files live only under one folder. | Most of the family's context files are elsewhere. | 12 | Name `.copilot/context/`, or list every folder. |
| `src/docs/07.00-other-components/02-application-development-artifacts.md:31` | major | The same narrow root list. | Fourteen context files sit in folders not listed. | 12 | Same fix. |
| `src/docs/07.00-other-components/03-article-writing-artifacts.md:54` | major | "Not established": no record of the review steps. | Two workflow files under `.copilot/context/01.00-writing/` give them. | 12 | Remove the note, summarize the steps and link both files. |
| `src/docs/07.00-other-components/03-article-writing-artifacts.md:83` | major | Advice to use the stale-validation helper. | It reads only `*.metadata.yml`; none exist, so it checks nothing and looks clean. | 12 | Remove the advice or state the limit. |
| `src/docs/07.00-other-components/04-learning-hub-artifacts.md:48` | major | One of four prompts is named, with no purposes. | The reader can't choose; one prompt declares itself deprecated. | 12 | List all four with their purpose and mark the deprecated one. |
| `src/docs/07.00-other-components/06-prerender-tool.md:48` | major | The names file is "one article per line". | Wrong names are dropped silently, and `search` ignores folder rules unless `metadata.yml` files are listed. | 12 | Give a sample list that includes them. |
| `src/docs/07.00-other-components/06-prerender-tool.md:54` | major | `--settings search.json`, never described. | The command can't be run from the page. | 12 | Add a JSON example with placeholders. |
| `src/docs/07.00-other-components/07-installer-assets.md:40` | major | The list of changes to the computer omits the file type, default handler and install folder. | An operator wouldn't expect a file association to change. | 12 | Add them and link Desktop installation. |
| `src/docs/07.00-other-components/07-installer-assets.md:63` | major | Nothing about the Microsoft Edge requirement or **Show more options**. | A user may think setup failed. | 12 | Add both. |
| `src/docs/07.00-other-components/01-prompt-engineering-artifacts.md:32` | minor | The prompt count includes non-callable support files. | The count misleads. | 12 | Say how many are support documents. |
| `src/docs/07.00-other-components/02-application-development-artifacts.md:32` | minor | The same. | Same. | 12 | Same fix. |
| `src/docs/07.00-other-components/02-application-development-artifacts.md:59` | minor | No hardening, update or work-item prompts. | A developer doesn't learn they exist. | 12 | Add rows. |
| `src/docs/07.00-other-components/02-application-development-artifacts.md:64` | minor | `plan` and `freeze` examples without required arguments. | Both fail as written. | 12 | Show the arguments. |
| `src/docs/07.00-other-components/02-application-development-artifacts.md:61` | minor | "Invoked by declared name", but the example is a path. | The reader doesn't know what to type. | 12 | Give the name. |
| `src/docs/07.00-other-components/03-article-writing-artifacts.md:63` | minor | The same. | Same. | 12 | Same fix. |
| `src/docs/07.00-other-components/04-learning-hub-artifacts.md:49` | minor | The same. | Same. | 12 | Same fix. |
| `src/docs/07.00-other-components/04-learning-hub-artifacts.md:31` | minor | Roots omit two context files. | The reader looks in the wrong place. | 12 | Correct the roots. |
| `src/docs/07.00-other-components/05-metadata-checks.md:64` | minor | Only `test-blob-recovery --serve`, which keeps running. | A reader thinks it hangs. | 12 | Add the form without `--serve`. |
| `src/docs/07.00-other-components/05-metadata-checks.md` | minor | No mention that the .NET 10 SDK is needed. | The first command can fail. | 12 | Link the local run page. |
| `src/docs/07.00-other-components/06-prerender-tool.md` | minor | The same. | Same. | 12 | Same fix. |
| `src/docs/07.00-other-components/07-installer-assets.md:38` | minor | The folder contents omit `package.json` and `mermaid.js`. | A contributor misses the Mermaid rebuild. | 12 | Mention them and link the release page. |
| `src/docs/07.00-other-components/07-installer-assets.md:59` | minor | The masking note is in the caption. | Figure rules put it in the introducing sentence. | 12 | Move it. |
| `src/docs/07.00-other-components/index.md:105` | minor | Numbered subfolders "using the same numbers in each". | Several kinds have none, and one number differs. | 12 | Say "broadly matching" and name the kinds. |
| `src/docs/07.00-other-components/index.md:51` | minor | "Files are labelled for this group". | The label is never explained. | 12 | Say they declare this domain. |
| `src/docs/07.00-other-components/index.md` (tool diagram) | minor | Very small diagram text. | Hard to read at normal zoom. | 12 | Lay it out top to bottom or split it. |

### Validation

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `src/docs/08.00-validation/06-case-catalogue.md:74` | blocker | RD-09: post the body `{` and expect 400. | The host reads the body only as declared JSON. Without the header it answers 200 and flushes the whole cache. | 13 | Add `Content-Type: application/json` to the input and the sequence. |
| `src/docs/08.00-validation/06-case-catalogue.md:117` | major | Publication and deployment setup: publish "a commit" with the test change. | The workflows always use the tip of `main`, so a side-branch commit publishes `main` and the case writes instead of stopping. | 13 | Require a repository copy with its own environments, and change its `main`. |
| `src/docs/08.00-validation/05-performance-cache-and-regression.md:39` | major | `test-blob-recovery --serve` as the pass or fail check. | It never returns until a stop request. | 13 | List the form without `--serve`; explain `--serve`. |
| `src/docs/08.00-validation/04-search-and-indexing.md:103` | major | "Not established": how to run the browser script checks. | The test file and the search plan give the command. | 13 | Give the `node --test` command and assertions; set `open_gaps` to 0. |
| `src/docs/08.00-validation/04-search-and-indexing.md:32` | major | No real browser check of the search dialog. | `eng/search-client-checks/browser-smoke.py` exists; a contributor won't run it. | 13 | Add it to the diagram, table and dependencies. |
| `src/docs/08.00-validation/04-search-and-indexing.md:68` | major | "No capacity measurement is recorded." | The search plan records a 100,000-article run, including a gate that did not pass. | 13 | Link the figures as a plan record with limits and the failed gate. |
| `src/docs/08.00-validation/04-search-and-indexing.md:69` | major | "Search is off unless a space or the site enables it." | The shipped settings turn it on. | 13 | "On in the shipped settings." |
| `src/docs/08.00-validation/07-coverage.md:59` | major | Search description route: no check, no run. | `test-search` requests it and has a recorded pass. | 13 | Name the group and result. |
| `src/docs/08.00-validation/07-coverage.md:76` | major | Sign out from a refused page: no check names it. | `test-login` asserts the sign-out form. | 13 | Name it and say what it checks; keep the recorded FAIL. |
| `src/docs/08.00-validation/07-coverage.md:52` | major | Raw content and page data rows omit `test-blob-recovery`. | The matrix understates one group and overstates what navigation checks reach. | 13 | Add the group to those rows and limit `test-navigation`. |
| `src/docs/08.00-validation/index.md:96` | major | Every project treats nullable warnings as errors. | Only projects under `src` do. | 13 | Limit the sentence. |
| `src/docs/08.00-validation/08-recorded-results.md:43` | major | MD-01 and MD-02 pass, "no recorded sequence". | Dated capture records exist but aren't cited, so the pass can't be confirmed from the page. | 13 | Cite both records; call the MD-02 input a small sample. |
| `src/docs/08.00-validation/08-recorded-results.md:12` | major | Every result comes from an earlier record or run. | The two checker results were produced on 30 December. | 13 | Say application tests weren't run and the checker was. |
| `src/docs/08.00-validation/02-content-publish-checks.md:54` | minor | "Passed: 8 assertions" with no command. | The script now has more assertions. | 13 | Say the run predates them; give the command. |
| `src/docs/08.00-validation/02-content-publish-checks.md:59` | minor | `dotnet run` with no package download step. | It can fail on a clean clone. | 13 | Add the prerequisite. |
| `src/docs/08.00-validation/02-content-publish-checks.md:50` | minor | A run number beside a run identifier. | The reader can't tell whether they are one run. | 13 | Use one, or pair them. |
| `src/docs/08.00-validation/03-rendering-navigation-and-links.md:68` | minor | "Replace `test-navigation`" with another command; `test` isn't in the table. | `validate-tree` and `validate-file` need a path. | 13 | Show the arguments and fix the dependency row. |
| `src/docs/08.00-validation/03-rendering-navigation-and-links.md:2` | minor | The title promises link checks. | No command checks article links. | 13 | Say so, or retitle. |
| `src/docs/08.00-validation/03-rendering-navigation-and-links.md:49` | minor | Hidden markers cite a record that only lists scripts. | The dates and figures aren't supported by that record. | 13 | Cite a record that holds them. |
| `src/docs/08.00-validation/04-search-and-indexing.md:83` | minor | A failure "during a change to the check". | The record says it failed during a metadata change. | 13 | Reword. |
| `src/docs/08.00-validation/05-performance-cache-and-regression.md:43` | minor | "plug-ins". | The agreed term is "role provider". | 13 | Replace it. |
| `src/docs/08.00-validation/05-performance-cache-and-regression.md:67` | minor | Markers that don't support the figures. | Same evidence gap as page 03. | 13 | Cite the result record. |
| `src/docs/08.00-validation/05-performance-cache-and-regression.md` (tools table) | minor | No invocation or link for any measurement tool. | The reader can't run them from here. | 13 | Link the operations page. |
| `src/docs/08.00-validation/06-case-catalogue.md:69` | minor | RD-04 expects 401. | With automatic redirect on, it redirects. | 13 | State the setting. |
| `src/docs/08.00-validation/06-case-catalogue.md` (search setup) | minor | A folder space without watching or an immutability flag. | Its index never counts as current. | 13 | Add the setting. |
| `src/docs/08.00-validation/07-coverage.md:94` | minor | "Latest entry of each kind" omits the 30 December results. | It looks stale. | 13 | Name the two kinds meant. |
| `src/docs/08.00-validation/07-coverage.md:79` | minor | Installer pass with no qualifier. | It ran on an earlier workflow definition. | 13 | Add the qualifier. |
| `src/docs/08.00-validation/08-recorded-results.md:59` | minor | The hand-run table omits `validate-tree`. | Two recorded passes are missing. | 13 | Add a row. |
| `src/docs/08.00-validation/index.md:113` | minor | The same omission. | Same. | 13 | Add a row. |
| `src/docs/08.00-validation/index.md:149` | minor | Category labels with one example in brackets. | They read as the whole scope. | 13 | Drop them or say "for example". |
| `src/docs/08.00-validation/index.md` (flow diagram) | minor | Very small diagram text. | Hard to read at normal zoom. | 13 | Split it or stack it. |

### Security

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `src/docs/09.00-security/02-authentication-and-access-control.md:166` | major | Advice for when the existence of pages is sensitive. | It points an attacker at what can be learned on a site without that setting. | 13 | State only what the `authenticated` site default does. |
| `src/docs/09.00-security/01-security-posture.md:57` | major | The key check "applies once a value is configured". | It reads as an optional protection, against the settled wording. | 13 | "Set a key for every hosted site; requests must present it." |
| `src/docs/09.00-security/02-authentication-and-access-control.md:192` | major | The same. | Same. | 13 | Same fix. |
| `src/docs/09.00-security/03-configuration-secrets-and-data.md:81` | major | The same, with the key listed among empty settings and written "when you supply that secret". | Same. | 13 | Remove all three phrasings (also near lines 37 and 52). |
| `src/docs/09.00-security/05-public-disclosure-protection.md:35` | major | Writing rules and ignore rules "keep restricted files and values out of commits". | False assurance: writing rules aren't enforced and ignore rules match names, not values. | 13 | Say authors are asked to keep values out and ignore rules are a backstop. |
| `src/docs/09.00-security/04-supply-chain-deployment-and-logging.md:64` | major | "The page loads scripts and styles from the host itself." | It holds for the application shell, not for everything an article references. | 13 | Say "the application's own page shell". |
| `src/docs/09.00-security/01-security-posture.md:44` | minor | "The limits listed cover search." | It draws attention to where no product limit applies. | 13 | Say network paths are set at deployment. |
| `src/docs/09.00-security/04-supply-chain-deployment-and-logging.md:94` | minor | Site-wide limits next to search limits. | Same. | 13 | "Review request limits on your hosting platform." |
| `src/docs/09.00-security/04-supply-chain-deployment-and-logging.md:80` | minor | A row on queued or repeated runs building the latest `main`. | It reads as a release weakness. The public workflow and DevOps pages already show it. | 13 | Keep only the review advice. |
| `src/docs/09.00-security/01-security-posture.md:45` | minor | "Decide how you follow security advisories." | It hints at a missing review. | 13 | End at "download integrity". |
| `src/docs/09.00-security/01-security-posture.md:47` | minor | "A signed installer". | A reader may assume Windows trusts it. | 13 | "A self-signed installer." |
| `src/docs/09.00-security/index.md:63` | minor | "Filters every surface." | The brand logo is public. | 13 | List the filtered surfaces. |
| `src/docs/09.00-security/02-authentication-and-access-control.md:214` | minor | A policy change may wait 31 days. | Blob readers also recover from a stored revision marker. | 13 | Confirm, then name the fallback per storage layout. |
| `src/docs/09.00-security/02-authentication-and-access-control.md:74` | minor | "Deployed test host". | The settled name is Learning Hub. | 13 | Rename in text and caption. |
| `src/docs/09.00-security/02-authentication-and-access-control.md` (controls diagram) | minor | Small diagram text. | Hard to read at normal zoom. | 13 | Split or stack it. |
| `src/docs/09.00-security/03-configuration-secrets-and-data.md:82` | minor | A row about the content-changing test endpoint. | It draws attention to it in the Security chapter. | 13 | Move it to the configuration reference. |
| `src/docs/09.00-security/03-configuration-secrets-and-data.md:106` | minor | "Other storage layouts don't carry this record"; "isn't served as that artifact". | The first lists a missing protection; the second is unclear. | 13 | Drop the first; say "isn't served from that release". |
| `src/docs/09.00-security/03-configuration-secrets-and-data.md:111` | minor | Remarks on what the repository doesn't declare and which roles an identity holds. | Notes on unknowns about deployed protections. | 13 | "Set at deployment." |
| `src/docs/09.00-security/04-supply-chain-deployment-and-logging.md:83` | minor | The runner type behind the deployments. | Detail a reader doesn't need here. | 13 | "Protect build machines like the deployment identity." |
| `src/docs/09.00-security/05-public-disclosure-protection.md:60` | minor | A web release "is packaged". | Release publication is off for both sites. | 13 | "When release publication is enabled." |

### DevOps

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `src/docs/10.00-devops/04-publish-content-pipeline.md:65` | blocker | `source-path`: "Publish another folder", with no warning. | Publication removes stored files that aren't in the source. A subfolder with the default space deletes the rest of the site's content. | 11 | Say the folder replaces the space's whole content, and to set `space-id` with it. |
| `src/docs/10.00-devops/01-build-and-deploy-pipeline.md:104` | major | The pictured commit `0d73f75` is "later" than the described one. | The page describes `935f970`, and `0d73f75` is earlier. | 11 | "An earlier `main` commit with the same build workflow." |
| `src/docs/10.00-devops/04-publish-content-pipeline.md:74` | major | Runner prerequisites without the GitHub command line (`gh`). | The package download step fails without it. | 11 | Add `gh`, and link the list from page 01. |
| `src/docs/10.00-devops/04-publish-content-pipeline.md:76` | major | Secrets described but not named. | An operator can't configure or diagnose the run. | 11 | Name the four secrets. |
| `src/docs/10.00-devops/04-publish-content-pipeline.md:137` | major | A failed publication or invalidation gives no next step. | The operator is left with a failed run. | 11 | Give the log order to check, and that a re-run flushes the cache. |
| `src/docs/10.00-devops/06-desktop-build-and-release.md:42` | major | The release environment and signing secrets aren't named. | A missing-secret failure can't be acted on. | 11 | Name the environment and both secrets. |
| `src/docs/10.00-devops/06-desktop-build-and-release.md:104` | major | No recovery or rollback for a failed or bad release. | Page 08 sends readers here for it. | 11 | Say when to re-run failed jobs, that nothing withdraws a release, and that a fix needs a new tag. |
| `src/docs/10.00-devops/07-packages-and-versioning.md:92` | major | "`-Version` repins one upstream." | It needs a repository URL, regenerated lock files and a commit. | 11 | Give the three steps. |
| `src/docs/10.00-devops/07-packages-and-versioning.md:98` | major | "When the download fails" tells a past event only. | No action to take. | 11 | Say what to check and how to run the script and re-run. |
| `src/docs/10.00-devops/07-packages-and-versioning.md:34` | major | Upstream packages are verified before the build can restore them. | nuget.org packages aren't, and the Desktop build doesn't run the download. | 11 | Limit the claim to web deployment and publication builds. |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md:66` | major | It isn't established that a repeat run clears pages; a key mismatch isn't mentioned. | The workflow flushes everything on a re-run or manual run when storage matches. | 11 | Say to re-run, and add the key check. |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md:55` | major | No row for a current-layout publisher failure, a failed or timed-out deploy, or a failed download. | These are likely failures, and line 48 points here. | 11 | Add the rows, saying where recovery isn't known. |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md:63` | major | "Read host logs", then only a local path and an export setting. | A deployed site's logs can't be reached from this. | 11 | Give the route, or say it isn't established. |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md:45` | major | "Publish with a publisher that produces the index." | No publisher is named. | 11 | Name it or say none is established. |
| `src/docs/10.00-devops/09-maintain-the-documentation.md:81` | major | "Run them yourself before you merge." | No command or prompt is named. | 11 | Name `/run-documentation-verification` and its input. |
| `src/docs/10.00-devops/09-maintain-the-documentation.md:72` | major | `traceability_records.py` under "Tools you can run". | It is a library with no command line. | 11 | Remove or label it. |
| `src/docs/10.00-devops/09-maintain-the-documentation.md:58` | major | The change-driven command without its input. | The prompt stops without `changes=`, and runs in the default agent chat. | 11 | Show the full call and where to type it. |
| `src/docs/10.00-devops/09-maintain-the-documentation.md:59` | major | "A manager session" and "the matching prompt". | The routes aren't named. | 11 | Name the agent and the prompts. |
| `src/docs/10.00-devops/09-maintain-the-documentation.md:66` | major | The tools table has no install or test command, and one row overstates Git range support. | The tools can't be run from the page. | 11 | Correct the row; add install, one example and tests. |
| `src/docs/10.00-devops/01-build-and-deploy-pipeline.md:131` | minor | One sentence holding three failures. | Hard to parse. | 11 | One sentence each. |
| `src/docs/10.00-devops/01-build-and-deploy-pipeline.md:145` | minor | "Plus an offset". | The variable isn't named. | 11 | Name `BUILD_NUMBER_OFFSET`. |
| `src/docs/10.00-devops/02-learn-hub-deployment.md:51` | minor | A docs edit "starts content publication instead". | It suggests the Learning Hub content updates. | 11 | Say which site is published. |
| `src/docs/10.00-devops/02-learn-hub-deployment.md:44` | minor | Trigger list; authorization contracts missing. | A change only there deploys nothing. | 11 | Say so and point to a manual run. |
| `src/docs/10.00-devops/03-docs-site-deployment.md:44` | minor | The same. | Same. | 11 | Same fix. |
| `src/docs/10.00-devops/02-learn-hub-deployment.md:75` | minor | Output omits publication markers. | On `935f970` the run can write them. | 11 | Add them. |
| `src/docs/10.00-devops/03-docs-site-deployment.md:72` | minor | The same. | Same. | 11 | Same fix. |
| `src/docs/10.00-devops/02-learn-hub-deployment.md:87` | minor | "A later commit than the one this page describes", with none named. | The reader can't compare. | 11 | Name the commit or drop it. |
| `src/docs/10.00-devops/03-docs-site-deployment.md:84` | minor | The same. | Same. | 11 | Same fix. |
| `src/docs/10.00-devops/04-publish-content-pipeline.md:66` | minor | `internal-config-path` with no required form. | Another form makes publication fail. | 11 | State the form. |
| `src/docs/10.00-devops/05-downstream-sync.md:54` | minor | Managed paths omit some root build files and `eng` scripts. | A merged release can fail to build downstream. | 11 | List them as unmanaged. |
| `src/docs/10.00-devops/05-downstream-sync.md:73` | minor | `"synced": "<timestamp>"`. | The script writes a date. | 11 | Use a date placeholder. |
| `src/docs/10.00-devops/06-desktop-build-and-release.md:78` | minor | "On a hosted runner only". | Elsewhere the checks fail rather than skip. | 11 | "Requires a hosted runner." |
| `src/docs/10.00-devops/06-desktop-build-and-release.md:112` | minor | A Mermaid rebuild under the release route, with no install step. | The command fails from the root. | 11 | Move it and give both commands. |
| `src/docs/10.00-devops/07-packages-and-versioning.md:84` | minor | `publishing`, then `ready`, as a version example. | They are states, not versions. | 11 | Relabel. |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md:65` | minor | "Resume with that same run." | A new run is refused. | 11 | "Use **Re-run jobs** on the original run." |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md:88` | minor | "Then run the deployment." | A matching push already starts both sites. | 11 | Say so. |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md:117` | minor | The kill script "stops local hosts". | It also closes the installed viewer. | 11 | Say so. |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md:46` | minor | Setting names without their space path. | They are per space. | 11 | Give the full keys. |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md:148` | minor | A row with no date under "Run, date". | The record is incomplete. | 11 | Add dates. |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md:71` | minor | "Desktop viewer" without the product name. | Settled wording. | 11 | Use "SmartDocs Desktop", then "the viewer". |
| `src/docs/10.00-devops/index.md:33` | minor | The same. | Same. | 11 | Same fix. |
| `src/docs/10.00-devops/09-maintain-the-documentation.md:83` | minor | "File-system links". | Reads as links in pages. | 11 | "Symbolic links." |
| `src/docs/10.00-devops/09-maintain-the-documentation.md:25` | minor | Hook scripts "you start yourself or through an agent". | Hooks start them. | 11 | Separate them. |
| `src/docs/10.00-devops/09-maintain-the-documentation.md:89` | minor | A capture gap only in a hidden comment. | The reader sees no gap. | 11 | Add the visible note. |

### Appendix

| Page | Severity | What a reader sees | Why it matters | Owner | Suggested fix |
|---|---|---|---|---:|---|
| `src/docs/11.00-appendix/02-legacy-metadata-conversion.md:269` | major | Converted-file counts and test passes "recorded on 3 December 2026". | No such record was found in the evidence or work items, so a reader trusts an unproven pass. | 12 | Link a dated record, or remove the counts and passes. |
| `src/docs/11.00-appendix/02-legacy-metadata-conversion.md:261` | major | "Not established": whether adopting stored content validates metadata. | A dossier record and the settled wording answer it. | 12 | State it and cite the record. |
| `src/docs/11.00-appendix/02-legacy-metadata-conversion.md:233` | major | Four `dotnet run` commands with no prerequisite. | A clean checkout needs the package download first. | 12 | Add the step. |
| `src/docs/11.00-appendix/03-dependencies.md:93` | major | Copied libraries "come with licence texts"; Mermaid and Bootstrap Icons have no version. | The Mermaid link holds no Mermaid licence, which misleads a reviewer. | 12 | Add versions and say Mermaid's licence text is absent. |
| `src/docs/11.00-appendix/02-legacy-metadata-conversion.md:252` | minor | "Coordinated publisher with pruning", unexplained. | The reader can't act. | 12 | Link the publication page. |
| `src/docs/11.00-appendix/02-legacy-metadata-conversion.md` (end) | minor | No Related section. | No next step. | 12 | Add one. |
| `src/docs/11.00-appendix/03-dependencies.md:14` | minor | "Three application projects". | There are four under `src`. | 12 | Say why the fourth adds nothing. |
| `src/docs/11.00-appendix/04-sample-role-provider.md:24` | minor | "Entry-point analysis" and `smartdocs-authorization`. | Internal wording, not a project name. | 12 | Use the real project name. |
| `src/docs/11.00-appendix/05-conventions-and-references.md:53` | minor | A "Not established" note "with a date". | Several notes have none. | 12 | Drop the phrase or date them. |
| `src/docs/11.00-appendix/01-glossary.md:35` | minor | Articles "use the `.md` extension". | `.qmd` files count too. | 14 | Mention both. |
| `src/docs/11.00-appendix/01-glossary.md:71` | minor | A floor is added by the deployment. | Root metadata can also declare one. | 14 | Mention it. |
| `src/docs/11.00-appendix/01-glossary.md:110` | minor | `DEP-01` defined as the whole case family. | One code isn't a family. | 14 | Use `DEP-nn`. |

## Accepted pages

These pages have no defect:

- `src/docs/08.00-validation/01-deployment-smoke-check.md`
- `src/docs/11.00-appendix/index.md`

Every other page in the group appears in a table above.

## Disclosure review

- **Scan:** `checks.py disclosure` on `src/docs/index.md`, `src/docs/images` and the ten chapter folders exited 0. It also passed on `_evidence`, `_branding` and `.smartdocs`.
- **Images:** all 30 published screenshots were inspected at their own size, and the logo by its source. Account names, one avatar and one repository name are covered. No name, address, private host, tab, path or identifier shows.
- **Evidence folder:** `src/docs/_evidence` is ignored by git and has no tracked file, so a publication run from a checkout doesn't contain it.
- **Render cache:** `src/docs/.smartdocs` holds tracked rendered pages that this run didn't change. It scans clean.
- **Security chapter, read as an attacker:** no identifier, secret or bypass step. The wording that helps an attacker or overstates a protection is in the Security table.

## Findings not carried into the tables

| Verifier finding | Decision | Reason |
|---|---|---|
| The evidence dossiers' gap lists would be published | Rejected | The folder is ignored by git and has no tracked file. |
| Page-existence advice rated blocker | Lowered to major | The same page already shows the 401 and 404 answers. |
| Unrecorded migration passes rated blocker | Lowered to major | Unproven, not shown to be wrong. |

## Outside this group

- `src/docs/02.00-getting-started/06-open-local-folders.md` also lacks the **Show more options** step (session 10).
- The settled wording for what `test` runs leaves out the prerender checks, which it does run. Session 0 decides whether to amend it.

## Retest, 30 December 2026

**Counts:** of 59 blocker and major rows, 56 are fixed (both blockers among them), 1 is not fixed and 2 were replaced by a new problem; the repairs also introduced 3 minor defects. The rendered check of a fresh copy passed on 84 chapter pages. Minor rows weren't retested.

**Disclosure:** the scan passed on Home, images and the ten chapters, and all 30 published screenshots are unchanged since they were inspected; no restricted value seen.

| Page | What you saw | What a reader would do wrong | Suggested change |
|---|---|---|---|
| `src/docs/10.00-devops/07-packages-and-versioning.md:101` | New, major: the repin command names one upstream, and the script then deletes every other package in `artifacts/packages`. The example version is the current pin. | Run the next restore without the other two upstreams' packages, and fail or lock a different Components version. | Run `./eng/Download-PackageRelease.ps1` with no arguments before the restore; use `<earlier-version>`. |
| `src/docs/08.00-validation/06-case-catalogue.md:117` | New, major: the setup asks for a repository copy, but both workflows clone the original private configuration repository from a fixed address. | Run the cases from a copy that can't reach its own storage, or that targets the original destination if given access. | Require the copy's own configuration repository, the clone address changed in both workflows, and a self-hosted runner. |
| `src/docs/10.00-devops/08-operate-diagnose-and-recover.md:65` and `:107` | Not fixed, major: deployed logs are "in the hosting platform's log view"; nothing in the web project shows that view receives them. | Open an empty or partial log view after a failed smoke check. | Give a route checked on a deployed site, or say none is established and set up Azure Monitor export beforehand. |
| `src/docs/10.00-devops/04-publish-content-pipeline.md:146` | New, minor: after a failed publication, **Re-run jobs** on the original run. A re-run keeps its inputs. | Repeat a run that had a wrong `space-id` or `source-path`. | Start a new run when an input was wrong. |
| `src/docs/05.00-infrastructure/index.md:121` | New, minor: every deployment and publication workflow needs the self-hosted runner. The Desktop release runs on GitHub-hosted runners. | Look at the self-hosted runner when a Desktop release fails. | Limit the sentence to workflows `00` to `03`. |
| `src/docs/07.00-other-components/03-article-writing-artifacts.md:55` | New, minor: the listed review steps omit running stale validations, which the linked workflow has. | Update an article without those results. | Add the step after research. |
