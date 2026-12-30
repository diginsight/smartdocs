---
title: "Session 7 amendment E1"
description: "Retake of seven product images so that they show the finished documentation instead of the pages it replaced."
publish: false
---

# Session 7 amendment E1

Seven images show pages and menus that this run has since rewritten. Retake them from the finished documentation. The [brief](session-7.brief.md) still applies: same tools, same quality bar, same safety rules. Target: 12 minutes, no delegate run.

**Write set, extended for this amendment only:** the seven slots in `src/docs/_evidence/captures/session-7/`, and the seven published copies named below. Change no page text.

1. Copy and serve the documentation. `<state>` and `<tools>` mean the same as in the brief.

   ```powershell
   python <tools>/copy_docs.py recapture
   python <tools>/run_host.py --content <state>/sample/recapture --port 5391 --title "SmartDocs documentation" --stop-file <state>/locks/stop-5391
   ```

2. Capture each slot, make its derivative with `figure.py derive`, look at it at full size, then replace the published copy with `figure.py publish --slot <slot> --to <folder>`.

   | Slot | Show | Callouts | Published copy |
   |---|---|---|---|
   | `sl-home-reader` | Home at `/`, first screen | 1 navigation, 2 article, 3 search button | `src/docs/images` |
   | `sl-explore-site` | A nested article with several sections, such as `/03.00-architecture/07-search` | 1 tree, 2 search button, 3 contents list | `src/docs/02.00-getting-started/images` |
   | `sl-nav-tree` | The sidebar with *Getting started* and *Architecture* open | 1 folder label, 2 ordered pages | `src/docs/02.00-getting-started/images` |
   | `sl-article-toc` | The same kind of article, scrolled to its second section | 1 article, 2 contents pane | `src/docs/04.00-use-cases/images` |
   | `sl-nav-counts` | The sidebar with one folder open and the count in the footer | 1 article count in the footer | `src/docs/04.00-use-cases/images` |
   | `sl-search-overlay` | Search for `configuration` | 1 search box, 2 results | `src/docs/04.00-use-cases/images` |
   | `sl-mermaid-render` | The first diagram of `/03.00-architecture/07-search`, whole | - | `src/docs/03.00-architecture/images` |

3. Keep each image close to its current size, so the page around it still reads the same. Draw an outline as well as a number for each callout.
4. If an image would no longer match the sentence before it or its alt text on the page, log an `open-item` with the page and the wording it needs. Don't edit the page.

**Checks:** all seven slots have a new derivative and provenance dated today; each published copy equals its derivative; `python <tools>/checks.py disclosure` exits 0 on the capture folder and on the four image folders. Create the stop file when you finish, then log `done` for `capture-local-ui` and `end`.
