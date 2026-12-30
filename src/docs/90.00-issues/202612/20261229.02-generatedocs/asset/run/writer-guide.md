---
title: "Writer guide"
description: "Shared rules for every session that writes documentation pages in this run: page shape, evidence markers, diagrams, screenshots, links and checks, each with an example."
publish: false
---

# Writer guide

These rules apply to every writing session. A page's bound template and chapter contract decide its sections; this guide decides how the page reads and how it is checked. Where this guide and the shot list differ on captions, this guide wins.

`<state>` means the run's state folder, `smartdocs-docgen` under the local application-data folder, and `<tools>` means its `tools` folder. Run every command from the repository root.

## Order of work

1. **Repair existing pages by script, once per chapter.** Don't do this by hand.

   ```powershell
   python <tools>/hide_anchors.py src/docs/03.00-architecture --write
   python <tools>/fix_fragments.py src/docs/03.00-architecture --write
   ```

2. **Publish your screenshots** from the captured set into the chapter's `images/` folder.

   ```powershell
   python <tools>/figure.py publish --slot sl-mermaid-render --to src/docs/03.00-architecture/images
   ```

3. **Write.** Follow the page map: `new` pages from their template, `update` pages where evidence drifted, `check` pages only for stamp and layout. Give an author at most six pages at a time, each page to one author, and the overview page last.
4. **Check.** Run both commands and repair what they name.

   ```powershell
   python <tools>/checks.py pages src/docs/03.00-architecture
   python <tools>/checks.py disclosure src/docs/03.00-architecture
   ```

5. **Look at your pages in SmartDocs** before you finish. Use port 5380 plus your session number, so parallel sessions don't collide.

   ```powershell
   python <tools>/copy_docs.py write-8
   python <tools>/run_host.py --content <state>/sample/write-8 --port 5388 --stop-file <state>/locks/stop-5388
   python <tools>/render_check.py --base http://127.0.0.1:5388/ --content <state>/sample/write-8 --shots 03.00-architecture
   ```

   Run the host as a background command. The checker reports diagrams that don't draw, text too small to read, broken images and dead links, and saves one picture per page and one per diagram in `<state>/capture-raw/review`. Open the picture of every page that has a screenshot, and of every diagram, repair what looks wrong, copy again and recheck. Create the stop file when you finish.

## How a page should read

- **Start with what the reader gets.** One or two sentences before the first section say what the thing is and what the reader can do with it.
- **Concept, then picture, then detail.** Explain the idea in plain words before settings, routes or class names. Move exact keys and signatures to Reference and link them.
- **Use the reader's words.** Say "the page updates by itself", then name the mechanism. Never mention dossiers, evidence, sessions, slots or this run.
- **Expand each abbreviation once per page**, at first use: "Hypertext Transfer Protocol (HTTP)".
- **Put a concrete example beside every schema, key table or pattern**, in the same row or directly below it.
- **Put a sentence between two tables**, so the reader knows what the second one adds.
- **Keep code lines to 84 characters**, because the site cuts longer ones off behind a scroll bar. Break JSON over several lines and long PowerShell commands with a backtick. In log output, replace the columns a reader doesn't need with `…` and say so in the caption.
- **Don't use callout blocks** such as `> [!IMPORTANT]`: SmartDocs shows them with a small icon, but without a box or colour. Start the paragraph with a bold word instead: `**Important:** Everything in this folder is published.`
- **Say what is known and how.** "The workflow is configured to…" for a declaration; "On 30 December 2026 the site answered…" for an observation. Never turn one into the other.
- **Keep existing good text.** Update what changed; don't rewrite a page that is still right.

| Instead of | Write |
|---|---|
| "The `FileSystemContentWatcher` emits change events consumed by `NavChangePublisher`." | "When you save a file, open pages refresh by themselves. A file watcher notices the save and the host tells every connected browser." |

## Page skeleton

```markdown
---
title: "Search"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, architecture]
description: "How SmartDocs builds a search index and finds passages as you type."
source_sets: [entry-points, domain-model]
---

# Search

SmartDocs finds passages, not only pages. Select **Search** in the top bar, type a word, and open the exact section that mentions it. <!-- ^[smartdocs-web-client/code-search-shortcut] -->

## 📚 Table of contents

- [🎯 Purpose and context](#purpose-and-context)
- [🔗 Related](#related)

## 🎯 Purpose and context

## 🔗 Related

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: null
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
  gates: "pending"
  open_gaps: 0
-->
```

- `title` equals the H1. Section headings start with an emoji and use sentence case.
- Add the contents list only when the page has more than 500 visible words, with one entry per section.
- List every dossier the page cites in the stamp. Leave `verified: null` and `gates: "pending"`: an independent review sets them.
- Read the template version from the template file's own metadata.
- Existing pages keep their author, date and stamp position; update `generated` when you change the text.

## Evidence markers

Put one hidden marker after each factual sentence or table cell, after the punctuation. Headings, contents lists and link-only cells need none.

| Case | Example |
|---|---|
| Sentence | `The host listens for file changes. <!-- ^[code-live-watch] -->` |
| Table cell | `\| Default \| off <!-- ^[configuration-12] --> \|` |
| Several records | `<!-- ^[code-04,configuration-02] -->` |
| Two dossiers of the same area in one stamp | `<!-- ^[smartdocs-web-client/code-07] -->`, with the component name |
| Something nobody could establish | `> **Not established**: which region hosts the site. <!-- ^[gap] -->` |

Cite only records that exist, and don't read product source to fill a gap.

### Before you write "Not established"

1. **Search every dossier**, also those your brief doesn't name. Search `src/docs/_evidence` for the topic; if a record answers it, cite it and add its dossier to the stamp. The provenance files in `src/docs/_evidence/captures` show what this run started, opened and saw.
2. **Ask whether this reader needs it.** Keep a gap note only when someone would act or decide differently because of it. Otherwise leave the topic out and log an `open-item`.
3. **Never write a gap about a protection of a deployed site**, such as whether a key is set or which security level something uses.

| Weak gap | Better |
|---|---|
| "Not established: how the layout behaves in a running browser. No browser was run." | Leave it out. This run did open the product, and its images show it. |
| "Not established: whether the container has soft delete." | "[Physical architecture](../05.00-infrastructure/03-physical-architecture.md) lists the storage settings of the two reference environments." |

Most pages need no gap note, or one. `open_gaps` is the number of gap markers on the page.

## Diagrams

Draw a diagram when it answers the question written beside its `dg-` id in the page map. Use Mermaid, then one italic caption line.

```mermaid
flowchart TB
    Reader["<i class='bi bi-person'></i> Reader"] -->|"types a word"| Overlay["<i class='bi bi-search'></i> Search overlay"]
    Overlay -->|"asks for passages"| Host["<i class='bi bi-server'></i> SmartDocs host"]
    Host -->|"looks up"| Index[("<i class='bi bi-database'></i> Search index")]
```

*A search goes from the overlay to the host's index and back.*

- **Icons:** use the set below, always the same icon for the same thing, always with a text label. They ship with SmartDocs and need nothing installed.
- **Size:** at most four boxes side by side and about twelve in all. Prefer top to bottom. Split a bigger picture into two diagrams.
- **Arrows:** label each one with what happens. If you use dashed arrows, say in the text what they mean.
- **Colours:** set none. The site has a light and a dark theme.
- **Text:** the paragraph before or after says the same thing in words. Draw only parts and links that a record supports.
- Sequence and state diagrams take no icons.

| Thing | Icon | Thing | Icon |
|---|---|---|---|
| Reader or author | `bi-person` | Group of readers or roles | `bi-people` |
| Browser client | `bi-browser-edge` | SmartDocs host | `bi-server` |
| Desktop viewer | `bi-window` | Command-line tool or script | `bi-terminal` |
| Markdown file | `bi-filetype-md` | Folder or space | `bi-folder2-open` |
| Blob storage | `bi-cloud` | Index, cache or data store | `bi-database` |
| Search | `bi-search` | Live update | `bi-broadcast` |
| Rendering | `bi-file-code` | Settings or metadata | `bi-gear` |
| Identity provider or sign-in | `bi-key` | Access decision or control | `bi-shield-lock` |
| GitHub or a workflow | `bi-github` | Build | `bi-hammer` |
| Package or installer | `bi-box-seam` | Release or deployment | `bi-rocket-takeoff` |
| Check or gate | `bi-patch-check` | Logs and telemetry | `bi-clock-history` |

## Screenshots

Let the helper write the Markdown, so the image, its marker and its caption always match:

```powershell
python <tools>/figure.py markup --slot sl-search-overlay --alt "The search overlay listing three matching pages" --caption "The [search overlay](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/SearchOverlay.razor) with three results (as of 30/12/2026)."
```

- **The caption links the thing shown, never a documentation page.** For a local capture, link the source file that draws it, as a full `https://github.com/diginsight/smartdocs/blob/main/…` address. For GitHub captures, link the page. For a deployed site, name it without a link, except the documentation host that the root README already publishes.
- **The sentence before the image says what to look at** and where it was taken: "On a local run, select **Search** in the top bar. The overlay (1) lists passages (2)."
- Explain every numbered callout in the text. The shot list's `Callouts`, `Frame` and `Alt text` columns say what each captured image really shows.
- In a table of steps, the image goes in the last column. In a list, give each item an image of the same size.
- If a slot has no image, keep the instructions, add `<!-- capture-gap: slot=sl-search-overlay; missing=the overlay; why=the local index did not start; date=2026-12-30 -->`, and mark the visible gap.

## Command output

Four slots hold real command output as text instead of a picture: `sl-run-console`, `sl-host-log`, `sl-validate-tree` (with a failing run in `sl-validate-tree-error`) and `sl-prerender-run`. Find them in `src/docs/_evidence/captures/session-7/`. Show the command in one block and its output in the next, then a caption. Copy the lines exactly, and don't add an image or a capture marker.

````markdown
```powershell
dotnet MetadataChecks.dll validate-tree <content-folder>
```

```text
0 problems found.
```

*A clean run of the metadata checker on a local copy (as of 30/12/2026).*
````

## Easy to get wrong

| Topic | Write | Don't write |
|---|---|---|
| Opening search | Select **Search** in the top bar. | A keyboard shortcut; none exists |
| Live updates | The open page changes by itself. | That a notice or message appears |
| Folder counts | The sidebar footer shows how many articles a folder holds. | That each folder row shows a number |
| Checking metadata | `validate-tree` checks `metadata.yml` files, and reports an unknown key inside `access`. | That it checks article front matter, or catches a misspelled top-level key; it does neither |
| Access policy | The `access` section of a space's root `metadata.yml`. | That a separate or legacy access file is still read |
| Order of configuration sources | Only the order a record states, and for which environment. | A place for Key Vault; that is a visible gap |
| Desktop reader access | It previews what a signed-out reader sees, and protects nothing. | That you can pick a reader |
| Who may publish | SmartDocs trusts the content it publishes, so give publishing rights only to people you trust. | Any detail of how content is or isn't filtered |
| Delivery images | Runs shown in the images built a later commit than the one the page describes. | That both are the same version |

## Links

- Use relative links between pages, and check that the target exists or is a page another session is writing now. The page map lists every final file name.
- A heading link is the heading in lower case with hyphens and **no leading hyphen**: `## 🎯 Purpose and context` is `#purpose-and-context`. GitHub's form, `#-purpose-and-context`, doesn't work in SmartDocs.
- End with a short *Related* section: the next thing to read, the matching reference page, and the matching use case.
- Links to pages that other sessions are still writing can fail the check until those sessions finish. Log them as one `open-item`; the integration session rechecks them.

## Never

- An identifier, private host name, account, person, customer or private environment name.
- A step that a reader could use to defeat a security control.
- Work in progress: no "draft", "to do", "coming soon" or notes about how the page was made.
- `metadata.yml`, the glossary or Home: another session owns those. Log an `open-item` with the label, order or term you need.
