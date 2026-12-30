---
title: "Sample role provider"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, appendix]
description: "A small example of a role provider module, used by the repository's checks and never meant for a real site."
source_sets:
  - entry-points
  - composition-root
---

# Sample role provider

Read this to see the smallest shape of a role provider, the piece of code that tells SmartDocs which roles a signed-in reader has. It is an example and a test fixture, so never use it on a real site. <!-- ^[sample-role-provider/code-sample-module,sample-role-provider/security-sample-replaces-roles] -->

- **Priority**: ⚪ Peripheral <!-- ^[_discovery:component-registry] -->
- **Path**: `eng/sample-role-provider` <!-- ^[_discovery:component-registry] -->
- **Deployed**: built as a test assembly for the repository's checks; it isn't a project of the solution file <!-- ^[sample-role-provider/code-delivery] -->

## 🎯 Purpose

It gives the checks a real module to load, and gives you working code to read before you write your own. <!-- ^[sample-role-provider/code-delivery,_discovery:component-registry] -->

- **Derived from**: its source file, [`SampleModule.cs`](https://github.com/diginsight/smartdocs/blob/main/eng/sample-role-provider/SampleModule.cs), and the reference from the Metadata checker <!-- ^[_discovery:component-registry] -->

## ⚙️ What it does

The main provider ignores the signed-in user and gives everyone the role `Reader` in scope `repo-a`. <!-- ^[sample-role-provider/code-sample-module] --> A second module shows how a provider asks for a delegated access token; it accepts only a fixed test value, so it shows the shape and not real token handling. <!-- ^[sample-role-provider/code-delegated-module,sample-role-provider/security-sample-delegated-fixture] --> The same assembly also holds types that are broken on purpose, which the checks expect the host to reject. <!-- ^[sample-role-provider/code-invalid-modules] -->

The roles a provider returns replace the roles from sign-in, so loading this sample would give every signed-in reader its fixed role instead of their own. <!-- ^[sample-role-provider/security-sample-replaces-roles] --> It doesn't show how to read roles from a real source, handle errors or time out. <!-- ^[sample-role-provider/code-sample-module] -->

## ▶️ How it is used

The metadata checker's project builds the sample and copies it into the checker's own output, under `plugins/sample`. <!-- ^[sample-role-provider/code-delivery,sample-role-provider/security-sample-build-use] --> The `test` group loads it: it runs the metadata, access, search and prerender checks and the navigation regressions. To build the sample and run that group, use this from the repository root: <!-- ^[metadata-checks/code-group-test,metadata-checks/code-repository-root] -->

```powershell
dotnet run --project eng\metadata-checks\MetadataChecks.csproj -- test
```

To write your own provider, follow the [role provider extension contract](../06.00-reference/11-role-provider-contract.md), which shows the sample's code and the rules the host applies.

## 🔗 Dependencies

| Depends on |
|---|
| `Diginsight.SmartDocs.Authorization.Abstractions`, the role provider contracts <!-- ^[sample-role-provider/code-project-shape] --> |
| The ASP.NET Core shared framework <!-- ^[sample-role-provider/code-project-shape] --> |

## 🔗 Related

- [Role provider extension contract](../06.00-reference/11-role-provider-contract.md): interfaces, settings and host behaviour
- [Authentication and access](../03.00-architecture/08-authentication-and-access.md): where roles fit

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "10.50-doc-component-minor@1.3.0"
  evidence:
    - {dossier: "_evidence/_discovery.md", observed: "2026-12-30"}
    - {dossier: "_evidence/sample-role-provider/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/sample-role-provider/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
