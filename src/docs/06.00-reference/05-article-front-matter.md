---
title: "Article front matter"
author: "Dario Airoldi"
date: "2026-08-18"
description: "The YAML block at the head of a document, and what the application does with it."
source_sets:
  - domain-model
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.70-doc-reference-entry@1.3.0"
  evidence:
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Article front matter

Read this page when you want to set an article's menu title, date or author, or keep it out of the menu. It lists every value SmartDocs reads for this, with an example of each; [the shared library](../03.00-architecture/04-shared-library.md) explains how they become the navigation tree.

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [📋 Members](#members)
- [🔑 Keys and constraints](#keys-and-constraints)
- [⚠️ Usage constraints](#usage-constraints)
- [🔗 Used by](#used-by)
- [🔗 Related](#related)

## 🎯 Purpose

- **Kind**: document schema
- **Component**: `smartdocs-web-shared`
- **Declared in**: `Navigation/FrontMatter.cs` <!-- ^[smartdocs-content/data-06] -->

The YAML block at the head of a Markdown document. It is parsed for navigation purposes, <!-- ^[smartdocs-web-shared/code-18] --> and separately understood by the renderer, whose pipeline includes YAML front matter support. <!-- ^[smartdocs-web-shared/code-17] -->

In the picture, the `title` names the article in the menu and on the browser tab (1). The heading on the page comes from the `#` line in the text (2). <!-- ^[smartdocs-web/environment-menu-samples] -->

![An article's source with a title and a heading, beside the page that shows where each one appears](./images/sl-front-matter.png)
<!-- capture: slot=sl-front-matter; asset=images/sl-front-matter.png; date=2026-12-30 -->

*An article's [front matter](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Shared/Navigation/FrontMatter.cs) and heading, in the file and on the site (as of 30/12/2026).*

## 📋 Members

Every key is optional. <!-- ^[smartdocs-content/data-06] -->

| Key | Type | Default | Effect | Example |
|---|---|---|---|---|
| `title` | string | the document's first H1, else a label from the file name <!-- ^[smartdocs-content/data-front-matter-title] --> | The navigation label and the browser tab's title <!-- ^[smartdocs-content/data-front-matter-title] --> | `title: "Getting started"` <!-- ^[smartdocs-content/data-front-matter-title] --> |
| `publish` | boolean | `true` <!-- ^[smartdocs-web-shared/code-18] --> | `false` marks the document hidden <!-- ^[smartdocs-web-shared/code-19] --> | `publish: false` <!-- ^[smartdocs-content/data-front-matter-publish-draft] --> |
| `draft` | boolean | `false` <!-- ^[smartdocs-web-shared/code-18] --> | `true` marks the document hidden <!-- ^[smartdocs-web-shared/code-19] --> | `draft: true` <!-- ^[smartdocs-content/data-front-matter-publish-draft] --> |
| `author` | string | — | Travels with the article's navigation entry <!-- ^[smartdocs-content/data-front-matter-author-date] --> | `author: "Alex Example"` <!-- ^[smartdocs-content/data-front-matter-author-date] --> |
| `date` | date, Coordinated Universal Time (UTC) assumed | — | Travels with the navigation entry; a value that can't be parsed is dropped <!-- ^[smartdocs-content/data-front-matter-author-date] --> | `date: "2026-12-30"` <!-- ^[smartdocs-content/data-front-matter-author-date] --> |
| `word_count` | integer, optionally prefixed `~` | computed from the text <!-- ^[smartdocs-web-shared/code-toc-wordcount] --> | Replaces the computed word count; the line is found anywhere in the file <!-- ^[smartdocs-content/data-front-matter-word-count] --> | `word_count: 1200` <!-- ^[smartdocs-content/data-front-matter-word-count] --> |

This complete block is valid and uses every key once. <!-- ^[smartdocs-content/data-06] -->

```yaml
---
title: "Getting started"
publish: true
draft: false
author: "Alex Example"
date: "2026-12-30"
word_count: 1200
---
```

## 🔑 Keys and constraints

**A document is hidden when `publish` is false *or* `draft` is true.** `Hidden` is computed as `!publish || draft`. <!-- ^[smartdocs-web-shared/code-19] --> For example, `publish: true` with `draft: true` hides the article. <!-- ^[smartdocs-web-shared/code-19] -->

**Write the two switches without quotes, with nothing after `true` or `false`.** Neither `publish: "false"` nor `draft: true # later` is recognised. <!-- ^[smartdocs-content/data-front-matter-publish-draft] -->

**Only the leading block, up to 64 KB, is read** for the navigation values. <!-- ^[smartdocs-web-shared/code-18] --> The block runs from a leading `---` to the next `---` line, as in the example above. <!-- ^[smartdocs-content/data-front-matter-parsing] -->

**Lines are matched by pattern, not parsed as YAML.** The first matching line wins, even when it is indented, and matching outer quotes are removed from text values. <!-- ^[smartdocs-content/data-front-matter-parsing] --> For example, an indented `title:` under another key wins over a `title:` written after it. <!-- ^[smartdocs-content/data-front-matter-parsing] -->

**Title falls back to content.** A document with no declared `title` takes its first H1, such as `# Getting started`. <!-- ^[smartdocs-web-shared/code-20] -->

**The title isn't shown as a heading.** The page shows only the headings in the text, so start the text with a line such as `# Getting started`. <!-- ^[smartdocs-content/data-front-matter-title] -->

**Other keys are ignored by navigation.** Keys such as `description` or `categories` aren't read, and the rendered page omits the whole block. <!-- ^[smartdocs-content/data-front-matter-other-keys] -->

**Hidden means excluded from navigation and search.** <!-- ^[smartdocs-content/data-front-matter-publish-draft] --> One exception: a folder whose only article is `index.md` or `readme.md` stays in the menu even when that file is hidden. To remove it, set `hidden: true` in the [folder's metadata](04-folder-metadata-schema.md). <!-- ^[smartdocs-web/code-43,smartdocs-web/code-45] -->

Hiding isn't access control: the flags don't decide who can read a page. <!-- ^[smartdocs-content/security-publish-flag-not-access] --> The publish workflow also stages a hidden file like any other, so it can still be requested by key, subject to the reader's access. <!-- ^[smartdocs-content/data-13] --> To restrict readers, use the [access policy](07-access-file-schema.md).

## ⚠️ Usage constraints

Navigation counts a file as Markdown only when its extension is `.md` or `.qmd`, <!-- ^[smartdocs-web-shared/code-16] --> but use `.md`: page routes and search don't handle `.qmd`. <!-- ^[smartdocs-content/data-05] --> Level construction excludes names beginning `_` or `.` and files ending `.changelog.md`, such as `_notes.md`. <!-- ^[smartdocs-web-shared/code-15] --> A file that is excluded by name does not become a navigation entry whatever its front matter declares. <!-- ^[smartdocs-web/code-42] -->

## 🔗 Used by

`DynamicNavBuilder`, which scores each child of a level. <!-- ^[smartdocs-web/code-23] --> The search index leaves hidden articles out. <!-- ^[smartdocs-content/data-front-matter-publish-draft] -->

## 🔗 Related

- [Navigation rules](06-navigation-rules.md) — the exclusions and label rules applied around this
- [Folder metadata schema](04-folder-metadata-schema.md) — the equivalent for folders
- [Reading a document](../04.00-use-cases/01-reading-a-document.md) — where this block is parsed on a request
