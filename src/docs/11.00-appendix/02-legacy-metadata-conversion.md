---
title: "Converting retired metadata formats"
date: "2026-12-03"
description: "Recognize retired SmartDocs metadata and convert it without changing navigation or access policy."
---

# Converting retired metadata formats

## Current contract

The only live metadata carrier is the exact lowercase filename `metadata.yml`,
containing one UTF-8 YAML mapping with `schema: smartdocs-metadata/v1`.
See the [unified contract](../06.00-reference/08-unified-metadata-contract.md)
for all supported fields. There is no compatibility setting or runtime converter.
Retired names remain blocked from raw/head/branding delivery, not supported as inputs.

| Retired input | Replacement |
|---|---|
| Unversioned flat `metadata.yml`, including surrounding `---` fences | Versioned `metadata.yml` with strictly validated navigation fields |
| `access.metadata.yml` with numeric `schema: 1` | The content root's `metadata.yml`, with policy fields nested under `access` |
| `repository.metadata.yml` | The repository root's `metadata.yml`, with classification fields nested under `repository` |
| Casing/spelling aliases or trailing-dot/stream filename variants | Exact lowercase `metadata.yml`; aliases are not a migration mechanism |
| Scalar custom navigation keys or reserved policy-like fields in flat files | Explicitly classify outside navigation or map to a documented field; never silently convert them into a policy |

This retirement concerns directory/repository metadata, **not article Markdown
frontmatter**. Article title, author, date, draft/publish and other supported
article fields retain their existing contract.

## Flat folder navigation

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
  and never reach navigation. Preserve needed authoring information in the
  authoring configuration or prose, not arbitrary metadata keys.
- Remove closing `---` fences. A leading YAML document marker is legal, but a
  second document, even an empty one, is rejected.

Prefer the canonical field names: `label`, `short`, `icon`, `order`, `hidden`,
`topbar-hidden`, `topbar-align`, `article-count`, `latest-article`. The aliases
listed in the current schema remain valid **within versioned documents**; they
are not a second parser or a legacy format. Use only one spelling per field.

Compare label, compact label, icon, order, hidden flags, top-bar alignment, count
and date seeds before/after conversion. Navigation overrides remain local to the
folder; conversion must not introduce parent inheritance.

## Separate access files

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
grants case-insensitively. If both carriers exist and disagree, resolve the
policy deliberately; do not choose the less restrictive one.

The built-in `authenticated` may be required without being declared or granted.
An explicit `access: {}` is valid and satisfies `AccessFileRequired`; an absent
section does not. Site/space authentication floors remain additive.

Never move a nested access file into a folder-level `access` section: access is
whole-space only. A misplaced historical policy did not protect its directory.
Choose the intended whole-space policy or archive the example as inert text.

## Separate repository classification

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
tool-specific mappings. Map the repository identity to `repository.id`; preserve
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
| `repository.name` | `metadata.yml` / `repository.id` |
| Top-level `visibility`, `internal_peer`, `deliberately_public` | Corresponding fields inside `metadata.yml` / `repository` |
| A null `internal_peer` | Empty `internal_peer: {}` or an omitted mapping, not a null mapping |
| `repository.product`, `root`, `roots`, `guidance_paths` | Separate `authoring-config.yml` / `repository` |
| `agnosticism`, `visibility_confirmation`, `shared_ledgers` | Separate `authoring-config.yml` |

Retain authoring identity/binding fields in the authoring configuration when a
tool needs them, and derive classification exclusively from the versioned
canonical mapping. SmartDocs never reads `authoring-config.yml`: it is tool
configuration, not a renamed metadata fallback. Compare the original field
values against the reconstructed authoring binding and update/test every
consumer before deleting the retired carrier.

Classification is rooted at the **Git repository root**, which may differ from
the physical documentation root. Keep classification at the former and access
at the latter. Neither classification nor `hidden` grants runtime permissions.
Update prompts, templates, scripts and exact file links that read the retired
carrier. Do not retain fallback readers.

Historical fixtures below a content root must not become live root-only mappings.
Archive them using a noncarrier extension such as `.example.txt` and explain that
they are historical examples. This preserves evidence without shipping a second
metadata format.

## Validation and rollout

From the SmartDocs checkout, use the current parser, not a sibling checkout:

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- test-metadata
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- validate-tree '<content-root>'
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- validate-tree '<content-root>' --require-access
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- validate-file '<repository-root>\metadata.yml' --root
```

Validate a repository-root classification with `validate-file --root`, separately
from its nested physical content root. The tree validator treats only its specified root as eligible for
`repository` or `access`; it intentionally rejects nested policies.

Before removing original files:

1. Keep a version-control revision of the originals; do not overwrite unrelated work.
2. Compare effective navigation and policy, including optional-policy spaces.
3. Validate all roots and remove every retired carrier, including historical copies.
4. Update authoring and publication consumers, then build/test the matching host.
5. Publish through the coordinated publisher with pruning enabled to remove old
   remote carriers. Do not use upload-only publication to retain retired policies.
6. Deploy/restart the strict host and exercise anonymous, authenticated and
   role-mapped navigation. The `metadata-v5` namespace prevents reuse of snapshots
   built by older parsers; normal invalidation still applies.

The publisher validates metadata before cloud writes. Adopting existing Blob
content validates its metadata too; a ready publication marker by itself is not
proof that an old deployment has been migrated. Local conversions do not update
Azure Blob content automatically.

Rollback requires restoring the matching host, original content and authoring
configuration from version control. Reintroducing retired files while running
the strict host is not a supported rollback.

## Local migration record (2026-12-03)

| Content tree | Converted flat files | Existing versioned root policies preserved |
|---|---:|---:|
| The desktop-client space | 78 | 1 |
| The model-editor space | 115 | 1 |
| The plugin-delivery space | 151 | 1 |
| The device-API space | 0 | 1 |
| The event-adapter space | 0 | 1 |
| The telemetry-gateway space | 0 | 1 |
| The dispatcher space | 0 | 1 |
| This SmartDocs documentation | 11 | Not a configured space of the multi-space deployment overlay |

All 355 converted files retain their original navigation projections; all seven
existing root policies are byte-identical. All eight content trees pass the
current strict parser/tree validator, including the required-policy check for
the desktop-client, model-editor and plugin-delivery spaces. Historical metadata
examples were archived as inert text with their dependent links adjusted.

Three live repository-root classification carriers (those of the desktop-client,
model-editor and plugin-delivery spaces) were split into canonical metadata and
separate authoring configuration.
All original values reconstruct equivalently; directly dependent readers,
hooks, templates and guidance were updated. The seven repository-wide filename
scans found no retired carriers. Authoring regression suites passed 463 tests;
the SmartDocs metadata/publication checks and 110 provider tests also passed.

These are local working-tree changes across multiple repositories, not commits
or a publication to Azure.

## 📚 References

- `src/docs/11.00-appendix/02-legacy-metadata-conversion.internal.md` — the original text with the real space names and repository inventory.
