---
title: "Session 8 amendment C1"
description: "Follow-up corrections to the Architecture chapter after Session 0 read it: openings, links and gap notes."
publish: false
---

# Session 8 amendment C1

The chapter renders clean and reads well. These corrections make it ready for the independent review. The write set, checks and authority of the [brief](session-8.brief.md) stay the same. Target: 10 minutes, at most two delegate runs.

Reread the [writer guide](writer-guide.md) first: it has a new section, *Before you write "Not established"*. You may now search every dossier under `src/docs/_evidence` and the capture provenance under `src/docs/_evidence/captures`.

| # | Page | Change |
|---:|---|---|
| 1 | `01` to `05`, `index` | Add one or two opening sentences between the title and the contents list, saying what the thing is and what the reader gets. |
| 2 | `01` | Put a sentence between the two tables under *Structure*. |
| 3 | `02` | In the human-authored note, change only the two link targets to full GitHub addresses. The relative links are dead on the site. |
| 4 | `02` | Drop the gap about the invalidation key. In *Guard the change report*, say what the operator does: set a key on every hosted site, and the publisher sends the same value. Drop "it accepts any caller". |
| 5 | `03` | Drop the gap that says no browser was run. This run opened the layout, the search overlay and a live change. |
| 6 | `04` | Drop the gaps about the component inventory, executed tests and the Mermaid security level. |
| 7 | `05`, `10` | Storage retention, versioning and soft delete are observed: link `05.00-infrastructure/03-physical-architecture.md` instead of a gap. |
| 8 | `05`, `06`, `07`, `10` | Four pages repeat one gap, that the publisher for the current layout isn't in this repository. Keep it once, on `10`, and link to it where it matters. |
| 9 | `08` | Replace the gap about deployed behaviour with what is recorded: an anonymous check of a deployed site (`smartdocs-web/security-deployed-anonymous-run`) and a local run of sign-in, filtering, role change and session expiry (`smartdocs-web/security-34`). Drop the gap about the sign-in flow and credential. |
| 10 | `09` | Show a short version 1 collection file, copied from `devops/client/README.md`, and link `06.00-reference/10-spaces-and-site.md` for the full schema. Drop both gaps: this run started the viewer, opened a folder and a collection, and saw a saved change appear. |
| 11 | `10` | Drop the gaps about a live store and the Key Vault setting. |
| 12 | All | In *Related*, link the most specific page now planned in the page map. For example, `07` links `04.00-use-cases/06-searching-content.md`. |

**Example of an opening for `02`**

```markdown
# The host — Diginsight.SmartDocs.Web

The host is the server program behind every SmartDocs site. This page follows it from start-up to one answered request, and then shows where it runs.
```

Finish with both checks, one look at the changed pages in the product, a `done` event for `write-architecture` and an `end` event.
