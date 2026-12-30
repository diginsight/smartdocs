---
title: "Session 2 amendment 1: finish the unconfirmed records and settle configuration precedence"
description: "Widens the readable source folders, asks for the records that could not be reconfirmed, and settles by observation which configuration source wins."
publish: false
---

# Session 2 amendment 1

Issued 2026-12-30 by Session 0. Your dossiers pass the check. Acceptance waits for two things that the first brief made impossible. Everything else in the brief stands, including the write set.

## 1. Reconfirm the records you couldn't

You may now also read the shared library, the browser client, `eng/` and `scripts/performance/`. Reconfirm, restate or retire these records in place:

- `smartdocs-web/code`: `code-07`, `code-21`, `code-22`, `code-28` to `code-30`, `code-32`, `code-57` to `code-60`, `code-63` to `code-70`, `code-75`, `code-93` to `code-104`
- `smartdocs-web/configuration`: `configuration-36`
- `smartdocs-web/data`: `data-07`, `data-09`, `data-15`

Records that describe a check harness under `eng/` belong to `metadata-checks`, which another session records. Retire them here with that reason unless a host page needs the fact.

**Example of a retired record:** keep the id and text, then add `- **retired**: 2026-12-30` and `- **retirement_reason**: describes the metadata checker, recorded under metadata-checks`.

## 2. Settle which configuration source wins

Readers will rely on this, so observe it on a local run instead of leaving two candidates. Set the same harmless key, such as `Site:Title`, to a different value in each source, start the host, and read the value back from the running site. Cover these sources: base file, environment-named file, external overlay, the overlay's `.local` file, environment variable, and command line if the host accepts one.

- `tools/run_host.py` in the state folder shows how to start the built host without any deployed overlay. Copy it to a probe script beside it, and point `ExternalConfigurationFolder` at a folder you create under the state folder's `sample/`. Never point it at the private peer.
- Compare two sources at a time, so each run proves one step of the order.
- Record the result as `live-observation` in the environment `local`, with the full order in one record. If two sources can't be compared, say which, and keep that part as a dated gap.

**Example of the record's assertion:** "On a local run on 2026-12-30, an environment variable overrode the external overlay, which overrode the environment-named file, which overrode the base file."

## Finish

Run `checks.py dossiers` and `checks.py disclosure` on your files again, stop every process you started, then append a new `end` event.
