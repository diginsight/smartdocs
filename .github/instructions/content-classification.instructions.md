---
description: Establish destination visibility before choosing content or storage for files and host text, and protect private companions.
applyTo: '**/*.md'
version: "1.4.0"
last_updated: "2026-12-29"
domain: "content-classification"
context_dependencies:
  - ".copilot/context/05.00-security/"
---

# Content classification instructions

## Purpose

Keep public outputs shareable and preserve permitted private detail for authorized readers.

## Scope and precedence

- The bootstrap carries these rules to **every file and host text**: drafts, analyses, plans, code, assets, intermediate folders, commit messages, branch and tag names, issues, pull requests, comments and release notes.
- `repository-docs.instructions.md` also applies to generated pages and dossiers. Page-shape audience splits remain independent.
- Portable guidance MUST be public-safe in every tree. Use roles and synthetic examples; skip peer resolution and all sensitivity-companion steps.

## Rule 0 — establish visibility before placement

1. **Identify each destination** before selecting facts, drafting or choosing storage. Resolve the receiving repository root or host target, not the working directory, workspace or source. Repeat for copies and changed targets. Stop writes to a mismatched or ambiguous target.
2. **Read policy** only from the receiving root's schema-valid `metadata.yml`: `repository.visibility`, `repository.internal_peer`, `repository.deliberately_public`. Neither nested metadata nor `authoring-config.yml` sets visibility.
3. **Check available evidence.** Reuse an established, uncontested private declaration without a live query or new record. To accept a new, changed, stale or disputed private claim, obtain current, independent confirmation for that exact repository from an authorized source: host metadata, explicit owner confirmation or an authoritative record. Document that decision (source, date, identity, result and gaps) only where permitted. No particular provider is required. Names, paths, missing access, empty searches and 404s never prove privacy.
4. **Decide effective visibility.** Only a confirmed `private` declaration without conflict permits private handling. Any credible indication of public exposure takes precedence. Public, absent, invalid, unknown, conflicting or unverified policy means **public-safe**, even with external claims of privacy. Report discrepancies. A fallback isn't proof of public visibility. Visibility grants no permission.
5. **Apply the result.** Effective `private` ends the sensitivity procedure: no split, alias, peer step or scan. Otherwise every output MUST be public-safe from the first draft. For non-portable documents in that case, run the [classification procedure](../prompt-snippets/content-classification-and-split.md), including the companion fetch, before drafting or editing.

**Peer gate:** Check authority before peer access. Before reading or storing companion content, aliases or private assets, verify the existing peer root and exact declared identity, then independently apply Rule 0 there. Unless effectively private, stop dependent work and report the gap. NEVER substitute another location.

## Rules — public documents

- NEVER put sensitive values in public outputs, even temporarily. Name resources by readable **role**, never opaque tokens.
- A value listed under `repository.deliberately_public` in `metadata.yml` MUST NOT be aliased.
- A public document MUST NEVER quote content from an internal companion.
- Describe what a companion adds only in terminal **References** or provenance. Until rendering enforces authorization, use a backticked path, never a link. NEVER put pointers in headings, contents or standalone sections. For multiple pages keep the table on the entry page only.
- The public document MUST stand alone. Allow at most one short body note if withholding affects interpretation; omit peer names, paths and lists.
- When in doubt, the fact MUST be classified sensitive.

## Rules — internal companions

- An internal companion MUST be named for its public sibling with `.internal.md` replacing `.md`.
- It MUST be written at the **same repository-relative path** in the internal peer declared by `metadata.yml`.
- It MUST carry `classification: internal` and `publish: false` in its metadata. Neither is an access control; both are declarations.
- It MUST be **complete**, not a list of redactions: real identifiers, the as-built diagrams, the commands as executed, and the date any state was verified.
- A correction to an earlier internal statement MUST be recorded **as a correction**, never applied silently.
- Non-Markdown internal assets MUST go in the verified private peer's `_internal/` folder.

## Rules — ordering and failure

- The internal companion MUST be written **before** its public sibling. A partial failure must never leave internal facts stranded in the public tree.
- Before modifying a document that may already have a companion, the artifact MUST fetch the existing companion from the internal peer.
- A failed fetch MUST abort the affected pair. NEVER treat it as "no companion exists" or write a replacement from scratch.
- Where local and remote companions diverge and neither is an ancestor of the other, the artifact MUST stop and surface the divergence rather than overwrite.

## Rules — captures and intermediate folders

- A screenshot or captured asset MUST be checked for sensitive material **in the image**, including browser address bars, window titles and terminal prompts.
- An image that cannot be made safe MUST be re-captured or cropped, or placed in `_internal/`. It MUST NEVER be published on the assumption that it will not be read.

## Quality checklist

- [ ] Each destination resolved before placement; any required peer independently verified private
- [ ] No sensitive value in any public file or host text, at any revision; resources named by role, readably
- [ ] Existing companion fetched first, or the task aborted; companion written first, path-parallel and complete
- [ ] Companion pointer is a backticked path **in References**, and the public document passes **reader independence**
- [ ] Captured images checked for in-image disclosure

## References

- **📖** `.copilot/context/05.00-security/10.10-classification-and-split-model.md` — the model and its reasoning
- **📖** `.github/prompt-snippets/content-classification-and-split.md` — the procedure to run
- **📖** `.github/instructions/repository-docs.instructions.md` — generated-page and dossier rules
