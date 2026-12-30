---
title: "Prepare Markdown content"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, getting-started]
description: "Write a new Markdown file with front matter and see it as a rendered article in your local site."
domain: "documentation authoring"
audience: "Author"
component_id: "smartdocs-content"
source_sets: [domain-model, settings-sources]
---

# Prepare Markdown content

This path is for authors who write pages. At the end a file you created appears in the menu of a local SmartDocs site and opens as a rendered article.

## 📚 Table of contents

- [🎯 Newcomer path](#newcomer-path)
- [📋 Prerequisites](#prerequisites)
- [▶️ Steps](#steps)
- [✅ Check the result](#check-the-result)
- [➡️ Next](#next)

## 🎯 Newcomer path

Each Markdown file in your content folder is an article. A short block at the top of the file, called *front matter*, gives it a title; the block itself isn't shown on the rendered page. <!-- ^[smartdocs-content/data-front-matter-title,smartdocs-content/data-front-matter-other-keys] -->

## 📋 Prerequisites

- A SmartDocs site running on your computer, as in [the previous page's steps](./02-run-smartdocs-locally.md#steps).
- A text editor.
- The content folder the site reads. By default it is `src/docs` in the repository. <!-- ^[smartdocs-web/environment-11,smartdocs-web/code-08] -->

## ▶️ Steps

1. **Choose a folder inside the content folder**, for example `working-together`. Don't start a folder or file name with `_` or `.`, because the menu leaves those out. <!-- ^[smartdocs-content/data-10] --> It also leaves out `bin`, `obj` and `node_modules` folders anywhere, and `src`, `deploy`, `docs`, `scripts`, `readme_files` and `99.00-temp` at the content folder's top level. <!-- ^[smartdocs-web/code-nav-infrastructure-names] --> Don't use `images`, `img`, `assets`, `asset`, `media`, `attachments` or `files` for articles; SmartDocs treats them as folders for attachments. <!-- ^[smartdocs-web/code-30,smartdocs-web-shared/code-16] -->

2. **Create a file ending in `.md`** there, for example `book-a-meeting-room.md`. Use `.md` rather than `.qmd`, which doesn't work everywhere. <!-- ^[smartdocs-content/data-05] -->

3. **Add front matter and text**, then save.

   ```markdown
   ---
   title: "Book a meeting room"
   date: "2026-12-30"
   ---

   Rooms are booked in the shared calendar.

   1. Open the calendar and choose a time.
   2. Add the room to your invitation.
   3. Cancel the booking if your plans change.

   Small talks of fewer than three people can use the open area instead.
   ```

   The block sits between two `---` lines at the very start of the file. <!-- ^[smartdocs-content/data-front-matter-parsing] --> These are the keys you are likely to use first:

   | Key | What it does | Example |
   |---|---|---|
   | `title` | Names the article in the menu and on the page. Without it, the first `#` heading or the file name is used. <!-- ^[smartdocs-content/data-front-matter-title] --> | `title: "Book a meeting room"` |
   | `date` | Optional date kept with the article's menu entry. <!-- ^[smartdocs-content/data-front-matter-author-date] --> | `date: "2026-12-30"` |
   | `draft` | `true` keeps the article out of the menu and search. <!-- ^[smartdocs-content/data-front-matter-publish-draft] --> | `draft: true` |

   Write `true` or `false` without quotes. A hidden article can still be opened by someone who has its address, so don't use `draft` to protect content. <!-- ^[smartdocs-content/data-front-matter-publish-draft] -->

4. **Link pictures and other pages with relative paths**, such as `./images/room.png` or `./weekly-rhythm.md`. SmartDocs resolves them from the article's folder. <!-- ^[smartdocs-web-shared/code-link-rewrite] -->

5. **Look at the site.** The menu picks up the saved file by itself; select the new entry. <!-- ^[smartdocs-web/environment-11,smartdocs-web/code-nav-file-watcher,smartdocs-web-client/code-hub-events] --> A folder that holds only one article appears as a single entry instead of a folder. <!-- ^[smartdocs-content/data-09] -->

If you were only trying this out in `src/docs`, delete the file afterwards. That folder is the repository's own documentation, and pushing changes under it to the `main` branch starts a publication. <!-- ^[smartdocs-content/data-01,smartdocs-web/devops-20] -->

## ✅ Check the result

**Expected**: the article opens with your title, and the menu lists it under its folder, or as a single entry if it's the folder's only article. <!-- ^[smartdocs-content/data-front-matter-title,smartdocs-content/data-09] -->

In the picture, taken on a local run over a small sample handbook, look at the title (1) and the new menu entry (2).

![A newly written article rendered with its title](./images/sl-authored-article.png)
<!-- capture: slot=sl-authored-article; asset=images/sl-authored-article.png; date=2026-12-30 -->

*A new article using [front matter](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Shared/Navigation/FrontMatter.cs) (as of 30/12/2026).*

**If it differs**:

- **The entry is missing.** Check that the file ends in `.md`, that no part of its path starts with `_` or `.`, and that the front matter has neither `publish: false` nor `draft: true`. <!-- ^[smartdocs-content/data-05,smartdocs-content/data-10,smartdocs-content/data-front-matter-publish-draft] -->
- **The menu didn't change.** Reload the page and check that the file is inside the folder the site reads.
- **The title is wrong.** Check that the opening `---` is the first line of the file. <!-- ^[smartdocs-content/data-front-matter-parsing] -->

## ➡️ Next

[Create a documentation space](./04-create-a-documentation-space.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.20-doc-getting-started-build-and-run.template.md@2.1.0"
  evidence:
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
