---
title: "Session 7 amendment 1: terminal slots become real command output"
description: "Replaces four terminal screenshots with text from real runs, and closes the reported write outside the repository."
publish: false
---

# Session 7 amendment 1

Issued 2026-12-30 by Session 0. Your 17 images stand. Not working around the terminal refusal was right.

**Reported write outside the write set:** accepted. The browser's own download folder was used briefly, nothing entered the repository, and you removed the files. Continue.

**The four terminal slots** (`sl-run-console`, `sl-host-log`, `sl-validate-tree`, `sl-prerender-run`) become text, which readers can copy. Don't take or simulate a terminal picture.

1. Run each real command with your ordinary shell tool, over the sample copy.
2. Save what it printed to `src/docs/_evidence/captures/session-7/<slot>.txt`: first the command as a reader would type it, then a blank line, then the output.
3. Keep only the lines a reader needs, at most 25. Mark a cut with a line that says `…`. Never change a kept line, except to replace a workstation path with a placeholder such as `<content-folder>`.
4. Write `<slot>.provenance.yml` beside it with `slot`, `source`, `environment: local`, `observed`, `surface: terminal-text`, `witnessed: agent`, `evidence: observed`, `classification: public`, and `sha256` of the text file.

**Example, `sl-validate-tree.txt`**

```text
dotnet MetadataChecks.dll validate-tree <content-folder>

Validated 45 pages and 12 metadata files.
0 problems found.
```

For `sl-validate-tree`, also save one run with a deliberate mistake in a second small sample, as `sl-validate-tree-error.txt`, so the page can show what a failure looks like.

Then run the disclosure check on your folder, stop everything you started, and append a new `end` event.
