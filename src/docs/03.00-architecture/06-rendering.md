---
title: "Rendering"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, architecture]
description: "When SmartDocs turns Markdown into HTML, what it stores, what the browser draws and which syntax works."
source_sets: [composition-root, entry-points, domain-model]
---

# Rendering

SmartDocs turns your Markdown into web pages while the site runs. Writing a page needs no site build, and an open page follows the changes you save. <!-- ^[smartdocs-web/code-render-on-demand,smartdocs-web-client/code-article-live-refresh] --> This page shows when that happens, what gets stored and which Markdown syntax you can use.

## 📚 Table of contents

- [🎯 Purpose and context](#purpose-and-context)
- [🧱 Structure](#structure)
- [🔀 Key flows](#key-flows)
- [✍️ Markdown syntax](#markdown-syntax)
- [🔗 Dependencies](#dependencies)
- [🧭 Design decisions](#design-decisions)
- [🏗️ Physical placement](#physical-placement)
- [🔗 Related](#related)

## 🎯 Purpose and context

The host, which is the SmartDocs web server, converts Markdown to HyperText Markup Language (HTML). The browser then finishes the job by drawing diagrams. <!-- ^[smartdocs-web-shared/code-07,smartdocs-web/code-render-mermaid,smartdocs-web-client/code-article-enhancement] -->

The host renders an article only when it has no cached or stored result it can use. <!-- ^[smartdocs-web/code-render-on-demand,smartdocs-web/code-render-stored-read] -->

```mermaid
flowchart TB
    Open["<i class='bi bi-browser-edge'></i> A page is asked for"] -->|"reaches the host"| Cache{"<i class='bi bi-database'></i> Already cached?"}
    Cache -->|"yes: reuse"| Send["<i class='bi bi-server'></i> Host sends HTML"]
    Cache -->|"no"| Stored{"<i class='bi bi-database'></i> Usable stored rendering?"}
    Tool["<i class='bi bi-terminal'></i> Prerender tool"] -->|"writes ahead of time"| Files["<i class='bi bi-database'></i> Stored rendering files"]
    Files -.->|"can supply"| Stored
    Stored -->|"yes: load"| Send
    Stored -->|"no, or turned off"| Render["<i class='bi bi-file-code'></i> Render the Markdown"]
    Render -->|"produces HTML"| Send
    Send -->|"browser shows it"| Draw["<i class='bi bi-browser-edge'></i> Browser draws Mermaid"]
```

*When Markdown is turned into HTML: only if neither the cache nor a stored rendering can answer. The dashed arrow applies once the files are where the host reads them.*

## 🧱 Structure

| Part | Responsibility |
|---|---|
| Markdown renderer | Converts Markdown to HTML with the Markdig library <!-- ^[smartdocs-web-shared/code-07,smartdocs-web-shared/code-17] --> |
| Article record | Keeps source, header, page and response bytes together in the host's cache <!-- ^[smartdocs-web/code-render-on-demand] --> |
| Stored rendering | A saved response for one article, reusable only with the same renderer identity <!-- ^[smartdocs-web-shared/code-pipeline-id,smartdocs-web/code-render-artifact-format] --> |
| Prerender tool | Renders articles ahead of time into a local folder <!-- ^[prerender-tool/code-render-per-page,prerender-tool/code-shared-renderer] --> |
| Browser script | Draws Mermaid diagrams after each article appears <!-- ^[smartdocs-web-client/code-article-enhancement] --> |
| Saved copies in the browser | Show a revisited article at once, then check it <!-- ^[smartdocs-web-client/code-article-preview] --> |

## 🔀 Key flows

### Opening a page

The host tries a short list of files for each address and renders the first one that exists. <!-- ^[smartdocs-web/code-render-route-candidates] -->

| Address | Files tried, in order |
|---|---|
| Site root | `index.md`, `readme.md`, `README.md` <!-- ^[smartdocs-web/code-render-page-candidate-order] --> |
| `guides` | `guides.md`, then `index.md`, `overview.md`, `readme.md`, `README.md` inside `guides/` <!-- ^[smartdocs-web/code-render-page-candidate-order] --> |

The first page you load is rendered on the server, and the browser app starts from the data sent with it. <!-- ^[smartdocs-web/code-05,smartdocs-web-client/code-startup-restore] --> Later pages arrive from the host's `_page` route as ready-made HTML, so the browser doesn't convert Markdown itself. <!-- ^[smartdocs-web-client/code-04,smartdocs-web-client/code-article-fetch] -->

If the source file's entity tag (its version marker) hasn't changed, the host reuses the earlier rendering. <!-- ^[smartdocs-web/code-render-on-demand] -->

### Stored renderings

Stored renderings are off by default. When you turn them on with `Site:Prerender:Enabled`, a cold read looks for the saved file before it renders. <!-- ^[smartdocs-web/code-render-stored-read,smartdocs-web/configuration-prerender-keys] -->

**Regenerate after an edit.** Outside a published release, a stored rendering isn't compared with the edited Markdown, so after an edit, regenerate or remove the stored rendering, then refresh the article with `POST /_nav/invalidate` or restart the host. <!-- ^[smartdocs-web/code-render-stored-read,smartdocs-web/code-15] -->

| Question | Answer |
|---|---|
| Where is it? | For example `.smartdocs/render/<pipeline>/guides/setup.md.render` <!-- ^[smartdocs-web/code-render-artifact-format] --> |
| What's inside? | One JavaScript Object Notation (JSON) header line, then the exact response bytes <!-- ^[smartdocs-web/code-render-artifact-format] --> |
| When is it used? | Its format version, renderer identity, article key and content folder match, and it's at most 32 mebibytes (MiB) <!-- ^[smartdocs-web/code-render-stored-read] --> |
| What if it can't be used? | The host renders the Markdown instead <!-- ^[smartdocs-web/code-render-stored-read] --> |

The host can also save what it renders, with `Site:Prerender:WriteBack`. It does this in the background, and drops the work if its queue is full. <!-- ^[smartdocs-web/code-render-write-back] --> A rendering belongs to one mount point, because its links depend on the space's address. <!-- ^[prerender-tool/code-shared-renderer] -->

The prerender tool prepares these files without a running site: <!-- ^[prerender-tool/code-command-line] -->

| Command | What it does |
|---|---|
| `pipeline` | Prints the renderer identity <!-- ^[prerender-tool/code-pipeline] --> |
| `generate --source <root> --list <names-file> --out <dir>` | Writes one `.render` file per rendered article, plus a `generated.json` summary <!-- ^[prerender-tool/code-render-per-page,prerender-tool/code-generate-output] --> |

`generate` exits with code 0 even when it reports articles it couldn't render, so read its output. <!-- ^[prerender-tool/code-exit-codes] -->

A separate setting, `Site:Rendering:WarmupOnStart`, renders a built-in sample once after startup. It's off by default. <!-- ^[smartdocs-web/code-render-warmup] -->

### Revisiting a page

With previews on, which is the default, the browser keeps recently opened pages in memory, up to 32 pages or 8 MiB. <!-- ^[smartdocs-web/code-render-article-preview,smartdocs-web/code-render-client-preview] -->

1. You return to a page, and the saved copy appears at once. <!-- ^[smartdocs-web-client/code-article-preview] -->
2. After you stay for one second, the browser asks the host whether the page changed. <!-- ^[smartdocs-web-client/code-article-preview] -->
3. A slow check shows `Checking for updates…`, and a failed one offers a retry. <!-- ^[smartdocs-web-client/code-article-preview] -->

When the file behind the open page changes, the page rechecks immediately and keeps your reading position where it can. <!-- ^[smartdocs-web-client/code-article-live-refresh] --> Set `Site:ArticlePreviewEnabled` to `false` to turn previews off. <!-- ^[smartdocs-web/code-render-article-preview] -->

## ✍️ Markdown syntax

SmartDocs trusts the content it publishes, so give publishing rights only to people you trust. <!-- ^[smartdocs-web-shared/code-html-unsanitized] -->

### Diagrams with Mermaid

Put diagram source in a fenced block marked `mermaid`. The host passes it on, and the browser draws it with a Mermaid bundle served by the site. <!-- ^[smartdocs-web/code-render-mermaid,smartdocs-web-client/code-article-enhancement] --> Diagrams are redrawn when you change theme. <!-- ^[smartdocs-web-client/code-article-enhancement] -->

````markdown
```mermaid
flowchart TB
    File["Markdown article"]
    Index[("Search index")]
    Reader["Reader"]
    Dialog["Search dialog"]
    Host["SmartDocs host"]
    Worker["Browser search worker"]
    Result["Article and section links"]
    File -->|"is rendered and split"| Index
    Reader -->|"types a query"| Dialog
    Dialog -->|"sends the query"| Host
    Dialog -->|"or queries locally"| Worker
    Host -->|"looks up"| Index
    Worker -->|"uses a downloaded copy"| Index
    Index -->|"returns ranked passages"| Result
```
````

The picture was drawn from that source with an icon added to each box: the browser turned the text into boxes and labelled arrows. <!-- ^[smartdocs-web-client/code-article-enhancement] -->

![A flowchart drawn in the browser, showing how a reader's query reaches the search index](./images/sl-mermaid-render.png)
<!-- capture: slot=sl-mermaid-render; asset=images/sl-mermaid-render.png; date=2026-12-30 -->

*A Mermaid diagram drawn by the [browser script](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/wwwroot/js/app-ui.js) on a local run (as of 30/12/2026).*

### What else works

| Syntax | Example | Note |
|---|---|---|
| Pipe table | Columns separated by vertical bars, shown below the table | Grid tables work too <!-- ^[smartdocs-web-shared/code-markdown-syntax] --> |
| Alert | `> [!NOTE]` | The site's stylesheet has no alert style <!-- ^[smartdocs-web-shared/code-markdown-syntax,smartdocs-web-shared/code-unstyled-syntax] --> |
| Task list | `- [x] Done` | A list item with a check box <!-- ^[smartdocs-web-shared/code-markdown-syntax] --> |
| Footnote | `Text[^1]` and `[^1]: The note` | A numbered note <!-- ^[smartdocs-web-shared/code-markdown-syntax] --> |
| Math | `$a + b$` | The host page loads no script to typeset it <!-- ^[smartdocs-web-shared/code-markdown-syntax,smartdocs-web-shared/code-unstyled-syntax] --> |
| Bare address | `https://example.com` | Becomes a link <!-- ^[smartdocs-web-shared/code-markdown-syntax] --> |
| Attribute block | `## Setup {#install}` | Written in braces after an element <!-- ^[smartdocs-web-shared/code-markdown-syntax] --> |

A pipe table looks like this:

```markdown
| Name | Value |
|------|-------|
| Port | 8080  |
```

Definition lists, abbreviations, citations, custom containers, figures, footers, extra emphasis and list styles, and media links are also enabled. <!-- ^[smartdocs-web-shared/code-markdown-syntax] -->

### Headings, contents list and word count

| Rule | Example |
|---|---|
| Heading ids use ASCII characters and drop leading non-letters <!-- ^[smartdocs-web-shared/code-heading-ids] --> | `## 🎯 Purpose` becomes `#purpose` <!-- ^[smartdocs-web-shared/code-heading-ids] --> |
| Repeated headings get a number <!-- ^[smartdocs-web-shared/code-heading-ids] --> | A second `Purpose` becomes `#purpose-1` <!-- ^[smartdocs-web-shared/code-heading-ids] --> |
| The contents list shows heading levels 2 and 3 <!-- ^[smartdocs-web-shared/code-toc-wordcount] --> | `## Setup` and `### Options` <!-- ^[smartdocs-web-shared/code-toc-wordcount] --> |
| A `word_count` line replaces the computed count <!-- ^[smartdocs-web-shared/code-toc-wordcount] --> | `word_count: 1200` <!-- ^[smartdocs-content/data-front-matter-word-count] --> |

The YAML front matter block at the top of a file doesn't appear in the page. <!-- ^[smartdocs-content/data-front-matter-other-keys] -->

### Relative links and images

Write links relative to the article's folder. The renderer turns them into site addresses. <!-- ^[smartdocs-web-shared/code-link-rewrite] -->

| You write, in `guides/` | The page points to |
|---|---|
| `[Setup](setup.md#first)` | The route `guides/setup`, keeping `#first` <!-- ^[smartdocs-web-shared/code-link-rewrite] --> |
| `![Logo](images/logo.png)` | `/_content/guides/images/logo.png` <!-- ^[smartdocs-web-shared/code-link-rewrite] --> |

A relative image in an HTML `img` tag is rewritten too. Other relative links written as raw HTML stay as you wrote them, except a link that wraps the image and has the same target. <!-- ^[smartdocs-web-shared/code-html-image-rewrite] -->

## 🔗 Dependencies

| Depends on | Direction | Protocol |
|---|---|---|
| Markdig library | Outbound, inside the host | In-process call <!-- ^[smartdocs-web-shared/code-17,smartdocs-web-shared/code-pipeline-id] --> |
| Content source | Outbound | Folder read or blob storage read <!-- ^[smartdocs-web/code-08] --> |
| Browser | Inbound | Hypertext Transfer Protocol (HTTP) requests to `_page` <!-- ^[smartdocs-web-client/code-article-fetch] --> |

## 🧭 Design decisions

| Decision | Consequence |
|---|---|
| Diagrams are drawn in the browser <!-- ^[smartdocs-web/code-render-mermaid] --> | The host's HTML carries diagram source, not a picture <!-- ^[smartdocs-web-shared/code-mermaid-render] --> |
| The host and the prerender tool share the rendering code <!-- ^[prerender-tool/code-shared-renderer] --> | A stored rendering follows the same rules as one made on demand <!-- ^[prerender-tool/code-shared-renderer] --> |
| Every stored rendering records the renderer identity <!-- ^[smartdocs-web-shared/code-pipeline-id] --> | After a renderer upgrade, older files aren't reused <!-- ^[smartdocs-web-shared/code-pipeline-id] --> |

## 🏗️ Physical placement

Conversion runs in the host process, and drawing runs in the reader's browser. <!-- ^[smartdocs-web-shared/code-03,smartdocs-web-client/code-article-enhancement] --> Stored renderings live in the content root's reserved folder, described in [Content sources, storage and dependencies](10-sources-and-storage.md).

The public publish workflow doesn't run the prerender tool itself. <!-- ^[prerender-tool/code-publication-public] --> For what remains unknown about publication, see [open questions on storage](10-sources-and-storage.md#open-questions).

## 🔗 Related

- Next: [Search](07-search.md)
- [Caching and invalidation](05-caching-and-invalidation.md)
- Reference: [Article front matter](../06.00-reference/05-article-front-matter.md)
- Use case: [Reading a document](../04.00-use-cases/01-reading-a-document.md)
- Getting started: [Prepare Markdown content](../02.00-getting-started/03-prepare-markdown.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.20-doc-architecture-page@1.7.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/prerender-tool/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
