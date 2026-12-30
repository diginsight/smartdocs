---
title: "Host a site and publish to it"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, getting-started]
description: "For operators: what to set up, in what order, to publish a repository's documentation and serve it from a hosted site."
domain: "site operation"
audience: "Operator"
component_id: "smartdocs-web"
source_sets: [pipeline-definition, deployment-descriptor, settings-sources]
---

# Host a site and publish to it

This path is for operators who run SmartDocs for others. At the end a hosted site serves documentation published from a repository, and later content changes reach it without a new deployment. <!-- ^[smartdocs-web/devops-publication-kinds] -->

## 📚 Table of contents

- [🎯 Newcomer path](#newcomer-path)
- [📋 Prerequisites](#prerequisites)
- [▶️ Steps](#steps)
- [✅ Check the result](#check-the-result)
- [🕳️ Open gaps](#open-gaps)
- [➡️ Next](#next)

## 🎯 Newcomer path

Two separate deliveries make a site. *Application deployment* puts the SmartDocs host and one environment's settings on an Azure App Service. *Content publication* writes one space's files to an Azure Blob Storage container and tells the host what changed. <!-- ^[smartdocs-web/devops-publication-kinds] -->

Both are this project's own GitHub Actions workflows, and the only hosting path the repository shows. <!-- ^[smartdocs-web/devops-publication-kinds] --> In your own copy you can reuse the application and the content format. The workflows read settings from a private configuration repository, so you need one of your own. <!-- ^[smartdocs-web/devops-13] --> Deployment also calls publisher scripts kept there, which the public repository doesn't contain; without them you can't use the deployment workflow. <!-- ^[smartdocs-web/devops-publication-verification-gate] -->

The diagram shows the order: prepare resources and settings, publish content, then deploy the host and check the site. <!-- ^[smartdocs-content/devops-operator-prerequisites,smartdocs-content/devops-host-deploy-publication-check] -->

```mermaid
flowchart TB
    Cloud["<i class='bi bi-cloud'></i> Web app, storage and identity"] -->|"name them in"| Settings["<i class='bi bi-gear'></i> Private settings"]
    Settings -->|"then add secrets to"| Workflows["<i class='bi bi-github'></i> Repository and runner"]
    Workflows -->|"then prepare"| Folder["<i class='bi bi-folder2-open'></i> Content folder"]
    Folder -->|"publish"| Stored["<i class='bi bi-database'></i> Published content"]
    Stored -->|"then deploy"| Host["<i class='bi bi-server'></i> SmartDocs host"]
    Host -->|"then check"| Check["<i class='bi bi-patch-check'></i> Site answers"]
```

*Setup order for a new site, from cloud resources to a checked site.*

## 📋 Prerequisites

| You need | Details |
|---|---|
| Azure resources | A 64-bit Windows Azure App Service, and a storage account with a container. <!-- ^[smartdocs-web/environment-05,smartdocs-content/devops-operator-prerequisites] --> |
| A workload identity | A federated identity the workflows sign in with, allowed to write the container and to configure and deploy to the web app. <!-- ^[smartdocs-content/devops-operator-prerequisites,smartdocs-web/devops-17,smartdocs-web/devops-12] --> The running host reads storage with its own managed identity. <!-- ^[smartdocs-web/environment-10] --> |
| A private configuration repository | Yours, with your settings file and, for deployment, the publisher scripts the workflow calls. <!-- ^[smartdocs-web/devops-13,smartdocs-web/devops-publication-verification-gate] --> |
| A self-hosted GitHub runner | With the .NET software development kit (SDK) 10.0.400 or later (a 10.0 SDK), PowerShell 7, Git, the GitHub command line (`gh`) and the Azure command-line interface (Azure CLI). <!-- ^[smartdocs-content/devops-operator-prerequisites,smartdocs-web/security-lock-files,smartdocs-web/devops-upstream-selection] --> |
| Content you may share | Markdown files in the repository, with a `metadata.yml` at the top of the folder. <!-- ^[smartdocs-content/devops-operator-prerequisites] --> |
| A decision on who may read | With the example settings and no access policy, anyone who can reach the site can read it. <!-- ^[smartdocs-authorization/security-access-missing-unreadable,smartdocs-authorization/security-outside-space-default] --> To restrict it, see [Controlling who reads content](../04.00-use-cases/07-controlling-access.md) before you publish. |

SmartDocs trusts the content it publishes, so give publishing rights only to people you trust. <!-- ^[smartdocs-web-shared/code-html-unsanitized] -->

## ▶️ Steps

1. **Create the Azure resources and the identity** listed above. Note the storage account address, the container name and the web app name. If the container doesn't exist yet, the publication workflow creates it. <!-- ^[smartdocs-web/environment-08] -->

2. **Declare the space in your settings file.** In your private repository, create `src/Diginsight.SmartDocs.Web/appsettings.<environment-name>.json`, with the environment name your deployment will pass. The project's own settings paths follow this pattern. <!-- ^[smartdocs-web/devops-05] --> The example uses placeholders.

   ```json
   {
     "Site": {
       "Spaces": [
         {
           "Id": "example.docs",
           "Source": "Blob",
           "Blob": {
             "AccountUri": "<storage-account-uri>",
             "ContainerName": "<container-name>"
           }
         }
       ]
     },
     "Deployment": { "WebAppName": "<web-app-name>" }
   }
   ```

   Publication refuses a space whose source isn't `Blob`, <!-- ^[smartdocs-content/configuration-publish-destination] --> and deployment fails without `Site.Spaces` or `Deployment.WebAppName`. <!-- ^[smartdocs-web/devops-16] -->

3. **Add the repository secrets** and register the runner. The names are fixed by the workflows. <!-- ^[smartdocs-web/devops-secret-roles] -->

   | Secret | Holds |
   |---|---|
   | `SMARTDOCS_INTERNAL_READ_TOKEN` | Read access to the private configuration repository <!-- ^[smartdocs-web/devops-secret-roles] --> |
   | `AZURE_CLIENT_ID`, `AZURE_TENANT_ID` | The identifiers of the federated identity <!-- ^[smartdocs-web/devops-secret-roles] --> |
   | `SMARTDOCS_INVALIDATE_KEY` | The notification key <!-- ^[smartdocs-web/devops-18] --> |

   Set a notification key for every hosted site; requests to refresh its content must then present it. <!-- ^[smartdocs-web/configuration-site-shell-keys,smartdocs-web/devops-26] --> The workflows also carry this project's defaults, so change these in your copy:

   | Default | Change it to |
   |---|---|
   | Configuration repository address and GitHub environment names <!-- ^[smartdocs-web/devops-13,smartdocs-web/devops-21] --> | Yours |
   | Space ID `diginsight.smartdocs` <!-- ^[smartdocs-web/devops-20] --> | Your space ID |
   | Publication's settings path <!-- ^[smartdocs-web/devops-20] --> | Your settings file |
   | Source folder `src/docs` and push filter `src/docs/**` <!-- ^[smartdocs-web/devops-20] --> | Your content folder |

4. **Connect your existing repository content.** Publication takes a folder of the repository that holds the workflow. <!-- ^[smartdocs-content/configuration-publish-inputs] --> Put your Markdown files in that folder. To record where the sources live, add the repository address to the top-level `metadata.yml`. <!-- ^[smartdocs-content/data-key-space-presentation] -->

   ```yaml
   schema: smartdocs-metadata/v1
   space:
     id: example.docs
     title: Example docs
     repository-url: https://example.com/repo
   ```

   **Important:** Everything under the source folder is published, apart from a few build and reserved folders. A file that is only hidden from the menu is still published. <!-- ^[smartdocs-content/data-13] -->

5. **Publish the content first.** In the repository's **Actions** tab, start **03 · Publish docs content** by hand. <!-- ^[smartdocs-web/devops-20] --> Set these inputs for your site:

   | Input | Set it to |
   |---|---|
   | `space-id` | Your space identifier, such as `example.docs` <!-- ^[smartdocs-content/devops-operator-run] --> |
   | `space-index` | Only if your entry has no `Id`: its position in `Site.Spaces`, for a first publication into a container that doesn't declare the space <!-- ^[smartdocs-content/devops-operator-run,smartdocs-content/devops-destination-resolution] --> |
   | `source-path` | Your content folder <!-- ^[smartdocs-content/devops-operator-run] --> |
   | `internal-config-path` | Your settings file in the private repository <!-- ^[smartdocs-content/configuration-publish-inputs] --> |

   The source folder replaces the space's whole stored content, so name the matching space whenever you change the folder. <!-- ^[smartdocs-content/devops-current-publish-observed,smartdocs-content/data-14] --> The run checks your `metadata.yml` files before it writes anything to storage. <!-- ^[smartdocs-content/devops-metadata-gate] --> Its last step needs the host to answer. If no SmartDocs host is deployed yet, expect that step to fail although the content is already published. <!-- ^[smartdocs-web/devops-26] --> The [publish content pipeline](../10.00-devops/04-publish-content-pipeline.md) describes the stages.

6. **Deploy the host.** Deployment uses the shared workflow `00.BuildSmartDocsWeb.yml`, which takes the environment names as inputs. <!-- ^[smartdocs-web/devops-web-deploy-job,smartdocs-web/devops-18] --> The two callers in the repository serve the project's own sites, so add or adapt one for yours. It stops before changing the web app if a space's content can't be verified. <!-- ^[smartdocs-web/devops-publication-verification-gate] --> At commit `5f1ba91` this step only checks; on `main` as of 30 December 2026 (`935f970`), it also creates a missing publication marker when the content already in storage validates. <!-- ^[smartdocs-content/devops-host-deploy-publication-check,smartdocs-web/devops-publication-verification-gate] --> Follow the [build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md).

7. **Publish again.** Run step 5 once more if its last step failed. Later, a push to `main` that changes the filtered folder publishes your default space, as set in step 3, without redeploying the host. <!-- ^[smartdocs-content/devops-operator-run,smartdocs-web/devops-publication-kinds] -->

## ✅ Check the result

**Expected**: the publication run is green, the deployment's last check receives Hypertext Transfer Protocol (HTTP) status 200 from the site, and your site's address shows your pages. <!-- ^[smartdocs-web/devops-19,smartdocs-web/devops-26] -->

**Observed**: for this project's own sites, a deployment run on 29 December 2026 received status 200, <!-- ^[smartdocs-web/devops-run-deploy-20261229] --> and a publication run on 30 December 2026 uploaded and verified its files before telling the host what changed. <!-- ^[smartdocs-content/devops-current-publish-observed] --> Neither run set up a new site from nothing.

**If it differs**:

- **Publication can't find the space.** Check that the entry says `"Source": "Blob"`, and that `space-id` or `space-index` points to one entry only. <!-- ^[smartdocs-content/devops-destination-resolution] -->
- **Publication stops at the metadata check.** Fix the file named in the run log; nothing was written to storage. <!-- ^[smartdocs-web/devops-publish-gate-order] -->
- **Deployment stops at publication verification.** Publish that space's content and check its root `metadata.yml`, then run the deployment again. <!-- ^[smartdocs-web/devops-publication-verification-gate] -->
- **Something else fails, or the site stops behaving.** Follow [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md), which starts from what you see. To compare your resources with the project's own, see the [physical architecture](../05.00-infrastructure/03-physical-architecture.md).

## 🕳️ Open gaps

> **Not established** (30 December 2026): how to create the Azure resources, which role assignments the identity needs, and how to host a site without the private publisher scripts. The repository has no infrastructure definition and shows no other hosting path. <!-- ^[gap] -->

## ➡️ Next

[Open local folders with SmartDocs Desktop](./06-open-local-folders.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.20-doc-getting-started-build-and-run.template.md@2.1.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
  gates: "pass-with-gaps"
  open_gaps: 1
-->
