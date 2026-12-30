---
title: "Writers' amendment M1"
description: "One vocabulary and one round of consistency repairs for every writing session, before the independent reviews."
publish: false
---

# Writers' amendment M1

Session 14 read all 85 pages as one set and logged what doesn't agree. Each writer repairs its own pages once, before the reviews. Your brief's write set, checks and authority stay the same. Target: 8 minutes, at most one delegate run.

## What to repair

1. **Your items from Session 14.** They are the `open-item` events in [session-14.beacon.jsonl](session-14.beacon.jsonl) whose note starts with `Owner session <your number>`. A note can also name another page and session in brackets, such as `AR 09:75 (S8)`: that one is yours too if the number is yours. `GS`, `AR`, `UC`, `RF`, `VAL` and similar are chapter short names, followed by page and line.
2. **The decisions below.** They settle the notes that could go either way.
3. **The words below**, on all your pages.

Line numbers may have moved by a few lines. If an item is already repaired, skip it.

## One name for one thing

| Write | Not | Meaning |
|---|---|---|
| role provider | role add-on, role provider add-on, plugin, role module | The separately built part that supplies reader roles. Use "module" only for the assembly and class named in settings. |
| notification key | invalidation key, content invalidation key | The value in `Site:InvalidateApiKey`, supplied to the workflows as `SMARTDOCS_INVALIDATE_KEY`. Never call it optional: set it for every hosted site. |
| access policy | access file | The `access` section of a space's root `metadata.yml`. |
| Learning Hub | Learn Hub, learning site, learn app service | The site served by `testmc`. Its host is "the Learning Hub app service". |
| SmartDocs Desktop, then "the viewer" | desktop app, local viewer | The host run on your own computer. |

The Reference page `07-access-file-schema.md` is now titled **Access policy schema**. Its file name stays. Change your link texts to it.

## Decisions on open notes

| Topic | Decision |
|---|---|
| `defaut.spaces` | The viewer also accepts this misspelling of `default.spaces`, and of `default.smartdocs-spaces`. The Reference page lists all four names. Other pages name the two correct ones and add "(the spelling `defaut` is accepted too)" where they warn about a file from someone else. |
| Removed files at publication | Publication removes stored files that are no longer in the source, on both storage layouts. Don't limit it to the older layout. |
| Publication check during deployment | At commit `5f1ba91` the step only checks. On `main` as of 30 December 2026 (`935f970`), it also creates a missing publication marker when the content already in storage validates. Say so wherever the check is described as check-only, and add the marker write to the access tables. |
| Role provider contracts as a package | The repository's automation publishes no package. State that and drop the gap: build your module against the source of the host you deploy. |
| Sample role provider names | `plugins/sample/SampleRoleProvider.dll` and `SampleRoleProvider.SampleModule`, checked in source. |
| `All files` badge | It is in the top bar, and also on the status page. |
| What `test` runs | The metadata, access and search checks and the navigation regression checks. The separate `test-navigation` and `test-login` groups run on their own. |
| Relative roots in a collection file | Both versions accept a root relative to the collection file's folder, or a full path on a local drive. |
| A folder's own page | Tell the two rules apart: which files make a menu entry for a folder, and which files answer a folder's address. |
| *Related* and *Next* links | Link the page the reader needs next, not a chapter overview, unless the overview is the point. |

## Finish

Run both checks on your chapters, look at the pages you changed most, then log `done` for your unit and a new `end` event. List anything you decided not to change, with the reason, as one `open-item`.
