---
title: "Access policy schema"
author: "Dario Airoldi"
date: "2026-10-28"
description: "Whole-space access policy in the canonical versioned metadata file and its failure behavior."
source_sets:
  - authn-authz-surface
  - domain-model
  - settings-sources
  - test-surface
  - composition-root
  - entry-points
---

<!--
verification_stamp:
  generated: "2026-12-30"
  traceability_migrated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.70-doc-reference-entry@1.3.0"
  evidence:
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->

# Access policy schema

Read this page when you need to limit who can see a space, or when a space has disappeared after a policy change. It lists every access key with an example; [authentication and access](../03.00-architecture/08-authentication-and-access.md) explains how a reader's access is decided.

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [📋 Members](#members)
- [🔑 Keys and constraints](#keys-and-constraints)
- [⚠️ Usage constraints](#usage-constraints)
- [🔗 Used by](#used-by)
- [🔗 Related](#related)

## 🎯 Purpose

The access policy is the `access` section of the `metadata.yml` at a space's physical content root; there is no separate access file, and the retired `access.metadata.yml` is rejected. <!-- ^[smartdocs-content/security-access-carrier] --> The policy governs the whole space; nested files don't establish folder-level permissions. <!-- ^[smartdocs-content/security-restriction-granularity] -->

- **Kind**: root access policy in the unified YAML schema.
- **Component**: `smartdocs-web`.
- **Declared in**: `Metadata/MetadataParser.cs` and `Authorization/AccessFile.cs`. <!-- ^[smartdocs-content/security-access-carrier] -->

## 📋 Members

| Key | Type and default | Contract | Example |
|---|---|---|---|
| `schema` | String, required | Use `smartdocs-metadata/v1` for the unified envelope. <!-- ^[smartdocs-web/code-71] --> | `schema: smartdocs-metadata/v1` <!-- ^[smartdocs-web/code-71] --> |
| `access` | Mapping; absent by default | Holds only `permissions`, `requires` and `roles`. <!-- ^[smartdocs-content/data-key-access] --> | `access: {}` <!-- ^[smartdocs-content/data-key-access] --> |
| `access.permissions` | Mapping of name to description; empty | Declares every permission the other two keys may name. <!-- ^[smartdocs-content/security-access-permissions] --> | `permissions: {Read: Read the documentation}` <!-- ^[smartdocs-content/security-access-permissions] --> |
| `access.requires` | List; empty | Permissions a reader needs, all of them. `authenticated` means any signed-in reader and needs no declaration. <!-- ^[smartdocs-content/security-access-requires] --> | `requires: [Read]` <!-- ^[smartdocs-content/data-key-access-requires] --> |
| `access.roles` | Mapping of role value to permission list; empty | What each role grants in this space only. <!-- ^[smartdocs-content/security-access-roles] --> | `roles: {Reader: [Read]}` <!-- ^[smartdocs-content/data-key-access-roles] --> |

This complete file is valid. <!-- ^[smartdocs-content/security-access-example,smartdocs-content/security-access-names] -->

```yaml
schema: smartdocs-metadata/v1
access:
  permissions:
    Read: Read the documentation
    Write: Contributor capability
  requires: [Read]
  roles:
    Reader: [Read]
    Contributor: [Read, Write]
```

In this example every reader must hold `Read`; role grants are combined within this space. <!-- ^[smartdocs-web/security-24,smartdocs-web/security-48] --> A reader who isn't signed in holds no permission. <!-- ^[smartdocs-content/security-access-roles] --> The smallest policy that only requires sign-in is `requires: [authenticated]`. <!-- ^[smartdocs-content/security-access-example] -->

In the picture, the space **Release notes** has that smallest policy (1). The reader isn't signed in (2), so only the other two spaces are shown (3). It was taken in SmartDocs Desktop with access rules turned on. <!-- ^[smartdocs-web/environment-access-sample] -->

![An access section that requires sign-in, beside the two spaces a signed-out reader sees](./images/sl-access-policy.png)
<!-- capture: slot=sl-access-policy; asset=images/sl-access-policy.png; date=2026-12-30 -->

*An access policy and its effect in the [desktop viewer](../03.00-architecture/09-desktop-viewer.md#previewing-reader-access) (as of 30/12/2026).*

The root file's `space` section has three related keys. They add to the policy above and can't grant a permission. <!-- ^[smartdocs-content/security-restriction-granularity] -->

| Key | Value | Effect | Example |
|---|---|---|---|
| `space.access` | empty or `authenticated` <!-- ^[smartdocs-content/security-space-access-keys] --> | A minimum requirement for the space <!-- ^[smartdocs-content/security-restriction-granularity] --> | `access: authenticated` <!-- ^[smartdocs-content/data-key-space-policy] --> |
| `space.access-file-required` | `true` or `false`; default `false` <!-- ^[smartdocs-content/data-key-space-policy] --> | Hides the space unless a valid `access` section exists <!-- ^[smartdocs-content/data-key-space-policy] --> | `access-file-required: true` <!-- ^[smartdocs-content/security-space-access-keys] --> |
| `space.role-scope` | text; none by default <!-- ^[smartdocs-content/data-key-space-policy] --> | Selects which scoped role assignments apply <!-- ^[smartdocs-content/security-space-access-keys] --> | `role-scope: product-guide` <!-- ^[smartdocs-content/security-space-access-keys] --> |

A value the deployment configures takes precedence, and access requirements only combine toward the stricter value. <!-- ^[smartdocs-content/data-space-composition] --> These keys are read once, at startup. <!-- ^[smartdocs-content/data-space-composition] -->

## 🔑 Keys and constraints

Permission and role names start with an ASCII letter, continue with ASCII letters, digits, `.`, `-` or `_`, and are matched without regard to case. <!-- ^[smartdocs-content/security-access-names] -->

| Rule | Invalid example |
|---|---|
| Names follow the pattern above. <!-- ^[smartdocs-content/security-access-names] --> | `permissions: {1Read: Read}` <!-- ^[smartdocs-content/security-access-names] --> |
| A name is declared once, ignoring case. <!-- ^[smartdocs-web/code-80] --> | declaring both `Read` and `read` <!-- ^[smartdocs-web/code-80] --> |
| Requirements and grants name declared permissions. <!-- ^[smartdocs-web/code-80] --> | `requires: [Raed]` when only `Read` is declared <!-- ^[smartdocs-web/code-80] --> |
| `authenticated` may be required but not declared or granted by a role. <!-- ^[smartdocs-web/security-46] --> | `roles: {Reader: [authenticated]}` <!-- ^[smartdocs-web/security-46] --> |
| `access` holds no other key. <!-- ^[smartdocs-authorization/security-access-file-validation] --> | `access: {unexpected: true}` <!-- ^[smartdocs-content/data-metadata-unknown-and-reserved] --> |
| `access` is a mapping, never empty text. <!-- ^[smartdocs-web/security-48] --> | `access: null` or a bare `access:` <!-- ^[smartdocs-web/security-48] --> |

`access: {}` is a valid explicit policy and satisfies `AccessFileRequired`. An absent section doesn't satisfy that setting. File requirements are additive to the site default and space floor, and all effective requirements must be satisfied. <!-- ^[smartdocs-web/security-48,smartdocs-web/security-24] -->

Unknown top-level keys are ignored, so a misspelled section name such as `acces:` adds no restriction. Set `space.access-file-required: true` to make a missing policy hide the space instead. <!-- ^[smartdocs-content/security-access-misspelled-section] -->

## ⚠️ Usage constraints

| Policy state | Outcome | Example |
|---|---|---|
| Missing, `AccessFileRequired: false` | Apply the site and space floors. <!-- ^[smartdocs-content/security-access-fail-closed] --> | a root file with only a `label` <!-- ^[smartdocs-content/security-access-fail-closed] --> |
| Missing, `AccessFileRequired: true` | Hide the space. <!-- ^[smartdocs-content/security-access-fail-closed] --> | the same file with the setting on <!-- ^[smartdocs-content/security-access-fail-closed] --> |
| Invalid or unreadable root metadata | Hide the space; unreadable outcomes aren't cached. <!-- ^[smartdocs-web/security-25] --> | `access: null` <!-- ^[smartdocs-web/security-48] --> |
| Valid policy | Evaluate its requirements against the reader's space-specific grants. <!-- ^[smartdocs-web/security-24] --> | the complete file above <!-- ^[smartdocs-web/security-24] --> |

A retired metadata filename without a canonical `metadata.yml` also hides the space. <!-- ^[smartdocs-authorization/security-access-missing-unreadable] --> Convert old files using the [appendix](../11.00-appendix/02-legacy-metadata-conversion.md).

The Desktop viewer's role filtering is off by default and shows all files in the chosen folders; when switched on it starts anonymous and applies the signed-in reader's roles. <!-- ^[smartdocs-web/security-desktop-sign-in] --> Either way it is a preview: anyone who can read the files can open them by other means. <!-- ^[smartdocs-web/security-desktop-sign-in] --> The [desktop guide](https://github.com/diginsight/smartdocs/blob/main/devops/client/README.md) describes the switch.

Root metadata snapshots default to a 31-day read tolerance; invalidation is authoritative. <!-- ^[smartdocs-authorization/security-policy-freshness] --> Missing, valid, and invalid outcomes can be cached; unreadable outcomes are retried. <!-- ^[smartdocs-web/code-84] --> The shared `metadata-v5` snapshot supplies policy and navigation facts, not effective reader permissions. <!-- ^[smartdocs-web/code-83,smartdocs-web/code-48] -->

Mounted raw and content-head delivery reject metadata files. Those host guards don't establish protection for copies independently exposed by a public repository or storage endpoint. <!-- ^[smartdocs-web/security-29] -->

## 🔗 Used by

| Consumer | Use |
|---|---|
| `ContentMetadataProvider` | Reads and caches the root metadata snapshot. <!-- ^[smartdocs-web/code-83] --> |
| `AccessFileProvider` | Adapts the shared snapshot for the authorization resolver. <!-- ^[smartdocs-web/code-48] --> |
| `AccessRequirementResolver` and `SpaceVisibilityEvaluator` | Combine requirements and evaluate mapped grants. <!-- ^[smartdocs-web/security-24,smartdocs-web/security-25] --> |
| Metadata checker (`test-metadata`) | Runs the strict parser, policy, tree and provider regressions. <!-- ^[metadata-checks/code-group-metadata] --> |

## 🔗 Related

- [Unified metadata contract](08-unified-metadata-contract.md) — complete schema and migration procedure.
- [Configuration settings](01-configuration-settings.md) — identity, floors, and freshness.
- [Security posture](../09.00-security/01-security-posture.md) — response and trust boundaries.
- [Controlling who reads content](../04.00-use-cases/07-controlling-access.md) — restricting a space and previewing the result.
