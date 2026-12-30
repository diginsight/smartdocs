---
title: "Running against the private overlay"
author: "Dario Airoldi"
date: "2026-08-18"
description: "A developer runs the application locally with an environment's real settings."
source_sets:
  - settings-sources
  - composition-root
  - authn-authz-surface
  - test-surface
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "30.60-doc-use-case@3.0.0"
  evidence:
    - dossier: "_evidence/smartdocs-web/configuration.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/code.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web/security.md"
      observed: "2026-12-30"
    - dossier: "_evidence/smartdocs-web-shared/code.md"
      observed: "2026-12-30"
  gates: "pass-with-gaps"
  open_gaps: 1
-->

# Running against the private overlay

A developer can run SmartDocs locally with settings held outside this repository, to see a particular environment's configuration at work. This is optional: a local run doesn't need it, because the default `http` and `https` launch profiles use the `Development` settings kept in this repository. <!-- ^[smartdocs-web/configuration-launch-profile-roles] -->

## 📚 Table of contents

- [🎯 Goal](#goal)
- [✅ Preconditions](#preconditions)
- [🔬 Flow](#flow)
- [🏁 Expected outcome](#expected-outcome)
- [⚙️ Configuration notes](#configuration-notes)
- [📷 Visual walkthrough](#visual-walkthrough)
- [🔀 Alternate and failure paths](#alternate-and-failure-paths)
- [🧪 What proves it](#what-proves-it)
- [🕳️ Open questions](#open-questions)
- [🔗 Related](#related)

## 🎯 Goal

- **Actor**: a developer who has an external settings folder, such as the private companion repository
- **Goal**: run the application locally with an environment's settings instead of the development ones
- **Components involved**: the host (`smartdocs-web`) and the shared library (`smartdocs-web-shared`) <!-- ^[smartdocs-web-shared/code-01] -->

## ✅ Preconditions

- The external settings folder is at the relative path the chosen launch profile expects, beside this repository. <!-- ^[smartdocs-web/configuration-24] -->
- For content in cloud blob storage, the developer's own identity can read it; the host accepts no storage key or connection string. <!-- ^[smartdocs-web/security-08] -->

## 🔬 Flow

| Step | Action | Expected result | Command |
|---|---|---|---|
| 1 | In [launchSettings.json](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Properties/launchSettings.json), choose a profile with an external overlay, such as `https - devlearn`. <!-- ^[smartdocs-web/configuration-24] --> | The profile sets `AppsettingsEnvironmentName` and `ExternalConfigurationFolder`. <!-- ^[smartdocs-web/configuration-24] --> | Launch profile |
| 2 | From the repository root, start the host with the command below. <!-- ^[smartdocs-web/configuration-24] --> | The external files are layered with the repository's own settings. <!-- ^[smartdocs-web/configuration-precedence-hosted] --> | `dotnet run` |
| 3 | Wait for start-up. | Each space, a mounted set of content, is completed from its root `metadata.yml` and validated; an invalid setup stops the host. <!-- ^[smartdocs-web/code-space-compose-precedence,smartdocs-web/code-startup-configuration-failures,smartdocs-web-shared/code-23] --> | No new command |
| 4 | Open the local address. | The host serves the content of the configured spaces, from a folder or from blob storage. <!-- ^[smartdocs-web/code-08] --> | Browser |

The command for step 2, with your profile's name: <!-- ^[smartdocs-web/configuration-24] -->

```powershell
dotnet run --project src\Diginsight.SmartDocs.Web --launch-profile "https - devlearn"
```

If `dotnet run` prints that the launch profile "could not be applied", the host starts without the overlay. Stop it and choose another profile.

## 🏁 Expected outcome

The application runs on the developer's machine with the chosen overlay's settings, where those aren't overridden by a higher source. <!-- ^[smartdocs-web/configuration-precedence-hosted] -->

## ⚙️ Configuration notes

| Setting | Meaning | Example |
|---|---|---|
| `AppsettingsEnvironmentName` | Names the overlay; without it, `ASPNETCORE_ENVIRONMENT` is used. <!-- ^[smartdocs-web/configuration-precedence-hosted] --> | `Development` |
| `ExternalConfigurationFolder` | Root of the overlay held outside this repository. <!-- ^[smartdocs-web/configuration-precedence-hosted] --> | `<path-to-overlay-root>` |

An overlay's space entry must say where the content lives; identity, route and presentation settings it omits can come from the content's root `metadata.yml`, and a configured key wins. <!-- ^[smartdocs-web/configuration-07,smartdocs-web/configuration-space-composition] --> A space that still has no identifier isn't mounted. <!-- ^[smartdocs-web/configuration-space-composition] --> See the [unified metadata contract](../06.00-reference/08-unified-metadata-contract.md#space-identity-and-presentation).

### Reader-access fixture overlay

One launch profile is meant for trying reader access against a test access tree. The profile alone doesn't enable sign-in: the resolved `AzureAd:ClientId` must be nonblank. <!-- ^[smartdocs-web/configuration-39,smartdocs-web/configuration-28] --> Roles are fixed at sign-in, so sign in again after changing test memberships. <!-- ^[smartdocs-web/security-41] --> Use the [provisioning guide](../90.00-issues/202610/20261027.01-smartdocs-authentication/02-reader-access-provisioning.md) for identity and access-policy setup, and keep real identifiers and credentials in the private overlay.

## 📷 Visual walkthrough

The diagram shows where each setting comes from in a local `Development` run. Each arrow points to a source that wins over the one before it; within one level, a file in the external folder wins over the same kind of file in the project. <!-- ^[smartdocs-web/configuration-precedence-hosted] -->

```mermaid
flowchart TB
    Base["<i class='bi bi-gear'></i> appsettings.json"]
    Named["<i class='bi bi-gear'></i> Named overlay files"]
    Local["<i class='bi bi-gear'></i> Local files"]
    Secrets["<i class='bi bi-gear'></i> User secrets"]
    Variables["<i class='bi bi-gear'></i> Environment variables"]
    Command["<i class='bi bi-terminal'></i> Command line"]
    Base -->|"overridden by"| Named
    Named -->|"overridden by"| Local
    Local -->|"overridden by"| Secrets
    Secrets -->|"overridden by"| Variables
    Variables -->|"overridden by"| Command
```

*Where each setting comes from, from weakest to strongest.*

The [configuration reference](../06.00-reference/01-configuration-settings.md) gives the full order, including the conditions on some external files. This goal has no screen of its own: after start-up, the reading experience is the same as in [Reading a document](01-reading-a-document.md).

## 🔀 Alternate and failure paths

| Situation | What happens |
|---|---|
| `ExternalConfigurationFolder` isn't set | No external file is read. <!-- ^[smartdocs-web/configuration-precedence-hosted] --> |
| No `Site` section is found | The host stops at start-up. <!-- ^[smartdocs-web/code-startup-configuration-failures] --> |
| A route base has more than one segment, or two spaces share one | The host stops at start-up. <!-- ^[smartdocs-web-shared/code-23] --> |
| The developer's identity can't read the storage | The content can't be served; a key or connection string isn't an alternative. <!-- ^[smartdocs-web/security-08] --> |
| The overlay supplies both a Service Bus connection string and a topic name | The host also connects its cache to Service Bus, with a new subscription name for each process. <!-- ^[smartdocs-web/configuration-19] --> |

## 🧪 What proves it

Start-up validation rejects unsupported space and authorization settings. <!-- ^[smartdocs-web-shared/code-23,smartdocs-web/configuration-34,smartdocs-web/configuration-35,smartdocs-web/configuration-36] --> The source order shown above was observed on local runs on 2026-12-30. <!-- ^[smartdocs-web/configuration-precedence-hosted] --> None of this says what any particular external overlay contains.

## 🕳️ Open questions

> **Not established** (2026-12-30): where a Key Vault source would sit in the order of settings; the observed local runs don't include one. Don't rely on setting it until you've confirmed its effect; see [Configuration settings](../06.00-reference/01-configuration-settings.md). <!-- ^[gap] -->

## 🔗 Related

- [Run SmartDocs locally](../02.00-getting-started/02-run-smartdocs-locally.md) — run SmartDocs without an external overlay
- [Configuration settings](../06.00-reference/01-configuration-settings.md) — every key and source
- [testmc environment](../05.00-infrastructure/01-testmc-environment.md) and [testmcdocs environment](../05.00-infrastructure/02-testmcdocs-environment.md) — the deployed environments
- [Security posture](../09.00-security/01-security-posture.md) — how secrets are handled
