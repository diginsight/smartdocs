---
title: "Appendix"
author: "Dario Airoldi"
date: "2026-08-18"
description: "Look up terms, retired formats, dependencies, the sample component and documentation conventions."
source_sets:
  - domain-model
---

# Appendix

Come here to look something up: a term, how to convert an old metadata file, which packages SmartDocs uses, or how to read these documents.

## 🎯 Introduction

The Appendix holds short supporting records. The chapters before it explain how SmartDocs behaves.

## 🗺️ Pages in this section

| Page | Covers |
|---|---|
| [Glossary](01-glossary.md) | Terms and codes as this repository uses them <!-- ^[_discovery:component-registry] --> |
| [Converting retired metadata formats](02-legacy-metadata-conversion.md) | Turning old navigation, access and repository files into the current format <!-- ^[smartdocs-content/data-retired-metadata-forms] --> |
| [Third-party dependencies](03-dependencies.md) | Packages, versions, purposes and copied browser libraries <!-- ^[smartdocs-web/code-deps-web-packages] --> |
| [Sample role provider](04-sample-role-provider.md) | The one Peripheral component, an example role provider <!-- ^[_discovery:component-registry] --> |
| [Documentation conventions and public references](05-conventions-and-references.md) | How pages are named, illustrated and kept truthful, and public links <!-- ^[smartdocs-content/data-content-folder-conventions] --> |

## 🧾 Records not kept here

Some kinds of record have no page of their own, as reviewed on 30 December 2026.

| Record | State on 30 December 2026 |
|---|---|
| Published decisions | No architecture decision records or owner design documents declaring decisions were found in the sources reviewed; working notes under the work-item folder don't count. <!-- ^[_discovery:component-registry] --> |
| Migration from a predecessor product | No predecessor is declared for the documented components in the component registry. The conversion page above covers file formats only. <!-- ^[_discovery:component-registry] --> |
| Superseded material | There is no separate register. The retired metadata formats and their replacements are listed in the conversion page above. <!-- ^[smartdocs-content/data-retired-metadata-forms] --> |

## 🔗 Related

- [Diginsight SmartDocs](../index.md): the entry point to this documentation
- [Maintain the documentation](../10.00-devops/09-maintain-the-documentation.md): how these pages are kept current

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.40-doc-chapter-overview@2.4.1"
  evidence:
    - {dossier: "_evidence/_discovery.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
