---
title: "Converting retired metadata formats"
author: "Dario Airoldi"
date: "2026-12-03"
categories: [repository-documentation, appendix]
description: "Recognize retired SmartDocs metadata and convert it without changing navigation or access policy."
source_sets:
  - domain-model
  - settings-sources
---

# Converting retired metadata formats

Use this page to recognize an old SmartDocs metadata file and rewrite it in the one format the current host reads, without changing menus or who can read a space. <!-- ^[smartdocs-content/data-retired-metadata-forms] -->

## 📚 Table of contents

- [🎯 Current contract](#current-contract)
- [🗂️ Flat folder navigation](#flat-folder-navigation)
- [🔐 Separate access files](#separate-access-files)
- [🏷️ Separate repository classification](#separate-repository-classification)
- [✅ Validation and rollout](#validation-and-rollout)
- [🔗 Related](#related)

## 🎯 Current contract

The only live metadata carrier is the exact lowercase filename `metadata.yml`,
containing one UTF-8 YAML mapping with `schema: smartdocs-metadata/v1`. <!-- ^[smartdocs-content/data-metadata-document] -->
See the [unified contract](../06.00-reference/08-unified-metadata-contract.md)
for all supported fields. There is no compatibility setting or runtime converter. <!-- ^[smartdocs-content/data-retired-metadata-forms] -->
Retired names remain blocked from raw, head and branding delivery, and aren't supported as inputs. <!-- ^[smartdocs-web/code-56,smartdocs-web/security-29] -->

| Retired input | Replacement |
|---|---|
| Unversioned flat `metadata.yml`, including surrounding `---` fences <!-- ^[smartdocs-content/data-retired-metadata-forms] --> | Versioned `metadata.yml` with strictly validated navigation fields <!-- ^[smartdocs-content/data-metadata-document] --> |
| `access.metadata.yml` with numeric `schema: 1` <!-- ^[smartdocs-content/security-access-carrier] --> | The content root's `metadata.yml`, with policy fields nested under `access` <!-- ^[smartdocs-content/security-access-carrier] --> |
| `repository.metadata.yml` <!-- ^[smartdocs-content/data-retired-metadata-forms] --> | The repository root's `metadata.yml`, with classification fields nested under `repository` <!-- ^[smartdocs-content/data-retired-metadata-forms] --> |
| Casing/spelling aliases or trailing-dot/stream filename variants <!-- ^[smartdocs-web/code-88] --> | Exact lowercase `metadata.yml`; aliases are not a migration mechanism <!-- ^[smartdocs-content/data-metadata-document] --> |
| Scalar custom navigation keys or reserved policy-like fields in flat files <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> | Explicitly classify outside navigation or map to a documented field; never silently convert them into a policy <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> |

This retirement concerns directory/repository metadata, **not article Markdown
frontmatter**. Article title, author, date, draft/publish and other supported
article fields retain their existing contract. <!-- ^[smartdocs-content/data-front-matter-parsing] -->

## 🗂️ Flat folder navigation

Old example (not a supported live file):

```yaml
---
label: Example # literal text
short: null
nav-icon: 'book'
order: 2
---
```

Equivalent current document:

```yaml
schema: smartdocs-metadata/v1
label: "Example # literal text"
short: "null"
icon: "book"
order: 2
```

> **Not established** (30 December 2026): how the retired flat parser read values. It is no longer part of the current source, so treat the notes below about its behaviour as a checklist and compare the effective values before and after. <!-- ^[gap] -->

Do not merely prepend a schema line. The old flat parser was a line parser, not
normal YAML scalar interpretation:

- It preserved inline `#` text, the text `null`, and backslash escapes literally.
  Quote those values so YAML produces the same string.
- It trimmed values and removed matching outer quotes without YAML-unescaping.
  For example, an old `"literal\nvalue"` represented a backslash followed by `n`;
  use `"literal\\nvalue"` in the current document.
- Duplicate keys and multiple aliases were processed in file order. Resolve
  their **effective projected value**, rather than preserving duplicates.
  Invalid numeric values could leave a previous valid value in effect.
- Old invalid numbers/Booleans/dates could fall back to defaults. Use an explicit
  valid value or omit the field to retain that default; do not retain invalid input.
- Unknown top-level fields, including former custom scalar fields, are ignored
  and never reach navigation. <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> Preserve needed authoring information in the
  authoring configuration or prose, not arbitrary metadata keys.
- Remove closing `---` fences. A leading YAML document marker is legal, but a
  second document, even an empty one, is rejected. <!-- ^[smartdocs-web/code-72] -->

Prefer the canonical field names: `label`, `short`, `icon`, `order`, `hidden`,
`topbar-hidden`, `topbar-align`, `article-count`, `latest-article`. The aliases
listed in the current schema remain valid **within versioned documents**; they
are not a second parser or a legacy format. <!-- ^[smartdocs-content/data-07] --> Use only one spelling per field. <!-- ^[smartdocs-content/data-metadata-document] -->

Compare label, compact label, icon, order, hidden flags, top-bar alignment, count
and date seeds before/after conversion. Navigation overrides remain local to the
folder; conversion must not introduce parent inheritance. <!-- ^[smartdocs-web/code-76] -->

## 🔐 Separate access files

Old content-root `access.metadata.yml`:

```yaml
schema: 1
permissions:
  Read: Read documentation
  Write: Contribute
requires: [Read]
roles:
  Reader: [Read]
  Contributor: [Read, Write]
```

Merge into that same content root's current `metadata.yml`, preserving its
navigation fields:

```yaml
schema: smartdocs-metadata/v1
label: Example documentation
access:
  permissions:
    Read: Read documentation
    Write: Contribute
  requires: [Read]
  roles:
    Reader: [Read]
    Contributor: [Read, Write]
```

Discard the old numeric schema, not its requirements, permission descriptions
or role mappings. Compare declarations, required permissions and each role's
grants case-insensitively. <!-- ^[smartdocs-content/security-access-names] --> If both carriers exist and disagree, resolve the
policy deliberately; do not choose the less restrictive one.

The built-in `authenticated` may be required without being declared or granted. <!-- ^[smartdocs-web/code-80] -->
An explicit `access: {}` is valid and satisfies `AccessFileRequired`; an absent
section does not. <!-- ^[smartdocs-web/code-81] --> Site/space authentication floors remain additive. <!-- ^[smartdocs-content/security-restriction-granularity] -->

Never move a nested access file into a folder-level `access` section: access is
whole-space only. A misplaced historical policy did not protect its directory. <!-- ^[smartdocs-content/security-restriction-granularity] -->
Choose the intended whole-space policy or archive the example as inert text.

## 🏷️ Separate repository classification

Old repository-root `repository.metadata.yml`:

```yaml
schema: 1
repository: example/docs
visibility: public
internal_peer:
  id: example/docs-internal
  path_env: EXAMPLE_INTERNAL_FOLDER
  default_relative_path: ../docs-internal
  mirror_strategy: path-parallel
  suffix: .internal.md
  on_missing: fail-closed
  alias_registry: docs/aliases.md
deliberately_public:
  - public-product-name
```

Current repository-root `metadata.yml`:

```yaml
schema: smartdocs-metadata/v1
repository:
  id: example/docs
  visibility: public
  internal_peer:
    id: example/docs-internal
    path_env: EXAMPLE_INTERNAL_FOLDER
    default_relative_path: ../docs-internal
    mirror_strategy: path-parallel
    suffix: .internal.md
    on_missing: fail-closed
    alias_registry: docs/aliases.md
  deliberately_public:
    - public-product-name
```

Inspect the actual old shape: some authoring carriers used `repo_id` or additional
tool-specific mappings. Map the repository identity to `repository.id`; <!-- ^[smartdocs-content/data-key-repository] --> preserve
peer resolution, missing-peer behavior and deliberate-public exceptions.
Unsupported tool-specific configuration belongs in a separately named authoring
configuration, with its consumers updated, not in unrecognized SmartDocs keys.

Some of the deployment's repositories also used an unversioned authoring-specific shape:

```yaml
repository:
  name: example/docs
  product: Example product
  root: "."
  roots:
    prompts: .github/prompts
visibility: private
internal_peer: null
deliberately_public: []
agnosticism:
  own_tokens: [example]
```

Convert its fields as follows:

| Old field | Current destination |
|---|---|
| `repository.name` <!-- ^[smartdocs-content/data-key-repository] --> | `metadata.yml` / `repository.id` <!-- ^[smartdocs-content/data-key-repository] --> |
| Top-level `visibility`, `internal_peer`, `deliberately_public` <!-- ^[smartdocs-content/data-key-repository] --> | Corresponding fields inside `metadata.yml` / `repository` <!-- ^[smartdocs-content/data-key-repository] --> |
| A null `internal_peer` <!-- ^[smartdocs-web/code-77] --> | Empty `internal_peer: {}` or an omitted mapping, not a null mapping <!-- ^[smartdocs-web/code-77] --> |
| `repository.product`, `root`, `roots`, `guidance_paths` <!-- ^[pe-artifacts/code-repository-classification] --> | Separate `authoring-config.yml` / `repository` <!-- ^[pe-artifacts/code-repository-classification] --> |
| `agnosticism`, `visibility_confirmation`, `shared_ledgers` <!-- ^[pe-artifacts/code-repository-classification] --> | Separate `authoring-config.yml` <!-- ^[pe-artifacts/code-repository-classification] --> |

Retain authoring identity/binding fields in the authoring configuration when a
tool needs them, and derive classification exclusively from the versioned
canonical mapping. SmartDocs never reads `authoring-config.yml`: it is tool
configuration, not a renamed metadata fallback. <!-- ^[smartdocs-content/data-metadata-document,pe-artifacts/code-repository-classification] --> Compare the original field
values against the reconstructed authoring binding and update/test every
consumer before deleting the retired carrier.

Classification is rooted at the **Git repository root**, which may differ from
the physical documentation root. Keep classification at the former and access
at the latter. <!-- ^[smartdocs-web/code-78,smartdocs-content/security-restriction-granularity] --> Neither classification nor `hidden` grants runtime permissions. <!-- ^[smartdocs-content/data-key-repository,smartdocs-content/security-publish-flag-not-access] -->
Update prompts, templates, scripts and exact file links that read the retired
carrier. Do not retain fallback readers.

Historical fixtures below a content root must not become live root-only mappings.
Archive them using a noncarrier extension such as `.example.txt` and explain that
they are historical examples. This preserves evidence without shipping a second
metadata format.

## ✅ Validation and rollout

You need the .NET 10 software development kit (SDK). A normal build restores the locked packages from the public gallery, where all of them were on 30 December 2026; run `eng\Download-Dependencies.cmd` only if a version hasn't reached the gallery yet. <!-- ^[smartdocs-web/devops-upstream-selection] -->

From the SmartDocs checkout, use the current parser, not a sibling checkout: <!-- ^[metadata-checks/code-command-line] -->

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- test-metadata
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- `
  validate-tree '<content-root>'
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- `
  validate-tree '<content-root>' --require-access
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- `
  validate-file '<repository-root>\metadata.yml' --root
```

Validate a repository-root classification with `validate-file --root`, separately
from its nested physical content root. <!-- ^[metadata-checks/code-command-validate] --> The tree validator treats only its specified root as eligible for
`repository` or `access`; it intentionally rejects nested policies. <!-- ^[metadata-checks/code-command-validate,smartdocs-content/security-restriction-granularity] -->

Before removing original files:

1. Keep a version-control revision of the originals; do not overwrite unrelated work.
2. Compare effective navigation and policy, including optional-policy spaces.
3. Validate all roots and remove every retired carrier, including historical copies.
4. Update authoring and publication consumers, then build/test the matching host.
5. Publish with the [publish content pipeline](../10.00-devops/04-publish-content-pipeline.md),
   which removes stored files that aren't in the source folder, so old remote
   carriers go too. Don't upload by a route that leaves them in place. <!-- ^[smartdocs-content/devops-legacy-publish-order,smartdocs-content/devops-current-publish-observed] -->
6. Deploy/restart the strict host and exercise anonymous, authenticated and
   role-mapped navigation. The `metadata-v5` namespace prevents reuse of snapshots
   built by older parsers; normal invalidation still applies. <!-- ^[smartdocs-web/code-83] -->

The publication workflow validates metadata before cloud writes. <!-- ^[smartdocs-content/devops-metadata-gate] --> Local conversions do not update
Azure Blob content until you publish them. <!-- ^[smartdocs-content/devops-publish-workflow] -->

For content already in storage, the deployment workflow's publication step only checks at commit `5f1ba91`. On `main` as of 30 December 2026 (commit `935f970`) it also creates a missing publication marker when that content validates. <!-- ^[smartdocs-web/devops-publication-verification-gate] --> Don't take a ready marker as proof that you have converted everything.

Rollback requires restoring the matching host, original content and authoring
configuration from version control. Reintroducing retired files while running
the strict host is not a supported rollback. <!-- ^[smartdocs-content/data-retired-metadata-forms] -->

## 🔗 Related

- [Unified metadata contract](../06.00-reference/08-unified-metadata-contract.md): every field the current format accepts
- [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md): publishing the converted content

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.31-doc-appendix-migration-map@1.0.0"
  evidence:
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/pe-artifacts/code.md", observed: "2026-12-30"}
  gates: "pass-with-gaps"
  open_gaps: 1
-->
