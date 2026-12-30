---
title: "Host a site and publish to it"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, getting-started]
description: "For operators: put your Markdown files online from your computer in four steps, then let GitHub publish every change."
domain: "site operation"
audience: "Operator"
component_id: "smartdocs-web"
source_sets: [pipeline-definition, deployment-descriptor, settings-sources]
---

# Host a site and publish to it

This path is for operators, the people who put documentation online for others. You start with a folder of Markdown files on your computer, and end with a site on Azure that others can read. <!-- ^[smartdocs-web/devops-deploy-script] -->

## 📚 Table of contents

- [🎯 Newcomer path](#newcomer-path)
- [▶️ Steps to deploy manually](#steps-to-deploy-manually)
- [🔁 Steps to deploy with CI/CD](#steps-to-deploy-with-cicd)
- [🕳️ Open gaps](#open-gaps)
- [➡️ Next](#next)

## 🎯 Newcomer path

You can put a site online in two ways. **Start with the manual one**: you run one script from your computer, and see what each step does. Continue with CI/CD when several people change the content, or when every change has to go online by itself. *CI/CD* stands for continuous integration and continuous delivery: GitHub does the work each time you push a change.

| | Deploy manually | Deploy with CI/CD |
|---|---|---|
| Who does the work | You, with one script <!-- ^[smartdocs-web/devops-deploy-script] --> | GitHub, after each push <!-- ^[smartdocs-web/devops-20] --> |
| What you need | Your computer and an Azure App Service <!-- ^[smartdocs-web/devops-deploy-script,smartdocs-web/devops-deploy-script-content] --> | Also a storage account, a GitHub runner and a private repository for the settings <!-- ^[smartdocs-content/devops-operator-prerequisites] --> |
| Where the articles are kept | In the App Service, with the application <!-- ^[smartdocs-web/devops-deploy-script-content] --> | In Azure Blob Storage, apart from the application <!-- ^[smartdocs-web/devops-publication-kinds] --> |
| Search | Works at once <!-- ^[smartdocs-web/devops-deploy-script-package] --> | Needs an index that the public workflow doesn't publish; see [Search](../03.00-architecture/07-search.md) <!-- ^[smartdocs-web/code-search-blob-artifacts,prerender-tool/code-publication-public] --> |
| How you publish a change | Run the script again <!-- ^[smartdocs-web/devops-deploy-script-content] --> | Push the changed files <!-- ^[smartdocs-content/devops-operator-run] --> |

## ▶️ Steps to deploy manually

The example puts this repository's own documentation online under the name *Contoso*. Follow it once as it is, then use your own folder and names.

### What you need

- **A Windows computer** with [PowerShell](https://learn.microsoft.com/powershell/scripting/install/installing-powershell-on-windows) 7.2 or later, and the .NET software development kit (SDK) 10.0.400 or later (a 10.0 SDK). <!-- ^[smartdocs-web/devops-deploy-script,smartdocs-web/security-lock-files] -->
- **A copy of the [SmartDocs repository](https://github.com/diginsight/smartdocs)**, made with `git clone`. From a downloaded ZIP file, SmartDocs doesn't start on your computer. <!-- ^[smartdocs-web/environment-zip-copy] -->
- **An Azure account** that may create an App Service or change an existing one, and the [Azure command-line interface](https://learn.microsoft.com/cli/azure/install-azure-cli-windows) (Azure CLI). <!-- ^[smartdocs-web/devops-deploy-script] -->

### Step 1: Create the folder with your Markdown files

Put your articles in one folder. Each subfolder becomes a section of the menu. <!-- ^[smartdocs-web/environment-space-samples] --> The folder `src/docs` of this repository is a complete example, so you can use it for your first site.

The picture shows that folder (1), one of its articles (2) and the file `metadata.yml`, which gives the collection its name and address (3). <!-- ^[smartdocs-content/data-key-space-presentation] -->

![An editor with the docs folder open: articles in subfolders, and the metadata.yml file](./images/sl-deploy-folder.png)
<!-- capture: slot=sl-deploy-folder; asset=images/sl-deploy-folder.png; date=2026-12-30 -->

*This repository's [documentation folder](https://github.com/diginsight/smartdocs/tree/main/src/docs), ready to go online (as of 30/12/2026).*

Keep private files out of this folder. The script puts all of it online, even an article that the menu hides; it leaves out only hidden, temporary and build files, and [a few reserved names](https://github.com/diginsight/smartdocs/blob/main/devops/scripts/00.00-deploy-smartdocs.ps1) such as `_drafts` at the top. <!-- ^[smartdocs-web/devops-deploy-script-content] -->

To write your own articles, see [Prepare Markdown content](./03-prepare-markdown.md). To give them a title, an icon and a menu order, see [Create a documentation space](./04-create-a-documentation-space.md).

### Step 2: Render it locally with an environment name

An *environment name* tells SmartDocs which settings to use: the name `contoso` selects the file `appsettings.contoso.json`. <!-- ^[smartdocs-web/environment-named-local-run] --> You deploy with the same name later, so you see now what will go online.

1. **Create the settings file** `src/Diginsight.SmartDocs.Web/appsettings.contoso.json`:

   ```json
   {
     "Site": {
       "Title": "Contoso documentation",
       "Spaces": [
         {
           "RouteBase": "/",
           "Source": "FileSystem",
           "FileSystem": {
             "RootPath": "../docs",
             "WatchForChanges": true
           }
         }
       ]
     }
   }
   ```

   `RootPath` is your folder. Write a full path, or a path that starts from the folder of this file. <!-- ^[smartdocs-web/devops-deploy-script,smartdocs-web/configuration-space-keys] --> `RouteBase` puts the articles at the start address of the site. <!-- ^[smartdocs-web/environment-named-local-run] --> The file goes to Azure with the site, so don't write a password or a key in it. <!-- ^[smartdocs-web/devops-deploy-script-content] -->

2. **Start the site.** Open a new terminal in the top folder of your copy, and run:

   ```powershell
   $env:AppsettingsEnvironmentName = "contoso"
   $env:ASPNETCORE_ENVIRONMENT = "Development"
   $env:ASPNETCORE_URLS = "http://localhost:5412"
   dotnet run --project src/Diginsight.SmartDocs.Web --no-launch-profile
   ```

3. **Open `http://localhost:5412`** in your browser, and look at your pages. To stop the site, press Ctrl+C in the terminal.

In the picture, the name in the terminal and the name of the file match (1). The title in the file is the title of the site (2), and the folder in the file fills the menu (3). <!-- ^[smartdocs-web/environment-named-local-run] -->

![A settings file and the commands that start the site, and below them the site in a browser](./images/sl-deploy-local.png)
<!-- capture: slot=sl-deploy-local; asset=images/sl-deploy-local.png; date=2026-12-30 -->

*One environment name: its [settings file](../06.00-reference/01-configuration-settings.md), and the local site it gives (as of 30/12/2026).*

### Step 3: Configure the target App Service

An *App Service* is the Azure resource that runs the site. You create it once, then tell the script its name.

1. **Sign in to Azure** from the terminal. The script uses this sign-in, and never asks for a password. <!-- ^[smartdocs-web/devops-deploy-script] -->

   ```powershell
   az login
   ```

2. **Create the App Service**, if you don't have one. Replace the names with yours: the name after `az webapp create --name` becomes part of the address, so nobody else can be using it.

   ```powershell
   az group create --name contoso-docs-rg --location italynorth
   az appservice plan create --name contoso-docs-plan `
     --resource-group contoso-docs-rg --sku B1 --is-linux false
   az webapp create --name contoso-docs --plan contoso-docs-plan `
     --resource-group contoso-docs-rg --runtime "DOTNET:10"
   ```

   These are the commands of [Microsoft's quickstart](https://learn.microsoft.com/azure/app-service/quickstart-dotnetcore) for a Windows App Service. The site has to run on Windows. <!-- ^[smartdocs-web/devops-deploy-script] --> `B1` is a paid size, and the smallest one that fits: the [free and shared sizes](https://learn.microsoft.com/azure/azure-resource-manager/management/azure-subscription-service-limits#azure-app-service-limits) don't run 64-bit applications.

3. **Name the App Service in the settings file.** Add this section after `Site`, with a comma between the two:

   ```json
   "Deployment": {
     "WebAppName": "contoso-docs",
     "ResourceGroup": "contoso-docs-rg"
   }
   ```

4. **Check the target.** With `-PlanOnly`, the script only shows what it would do. <!-- ^[smartdocs-web/devops-deploy-script] -->

   ```powershell
   .\devops\scripts\00.00-deploy-smartdocs.ps1 -Environment contoso -PlanOnly
   ```

In the picture, the answer of the script matches the settings file: the folder (1), the App Service (2) and its resource group (3). <!-- ^[smartdocs-web/devops-deploy-script] -->

![The settings file with the target App Service, and below it the plan that the script prints](./images/sl-deploy-target.png)
<!-- capture: slot=sl-deploy-target; asset=images/sl-deploy-target.png; date=2026-12-30 -->

*The target in the settings file, and in the plan of the [deployment script](https://github.com/diginsight/smartdocs/blob/main/devops/scripts/00.00-deploy-smartdocs.ps1) (as of 30/12/2026).*

### Step 4: Publish it with 00.00-deploy-smartdocs.ps1

Everyone who has the address will be able to read the site. <!-- ^[smartdocs-authorization/security-access-missing-unreadable,smartdocs-authorization/security-outside-space-default] --> If they shouldn't, first read [Controlling who reads content](../04.00-use-cases/07-controlling-access.md).

Run the script without `-PlanOnly`, and confirm when it asks:

```powershell
.\devops\scripts\00.00-deploy-smartdocs.ps1 -Environment contoso
```

The script prints each of its four steps as it starts: <!-- ^[smartdocs-web/devops-deploy-script] -->

1. It builds SmartDocs.
2. It adds your folder and your settings file. That's why you need no storage account. <!-- ^[smartdocs-web/devops-deploy-script-content] -->
3. It sends everything to the App Service, and waits until it's in place.
4. It checks that the site answers. Its last line gives you the address.

Open that address in your browser. The picture shows this project's own site at its Azure address (1). Its menu (2) comes from the same folder as in step 1. <!-- ^[smartdocs-web/environment-docs-site-online] -->

![The SmartDocs documentation in a browser, at an azurewebsites.net address](./images/sl-deploy-online.png)
<!-- capture: slot=sl-deploy-online; asset=images/sl-deploy-online.png; date=2026-12-30 -->

*This project's [documentation site](https://docs-testmc-app-itn-01.azurewebsites.net/diginsight.smartdocs), online on an App Service (as of 30/12/2026).*

**To publish a change**, edit your files, look at them as in step 2, and run the script again. It sends the whole site each time. <!-- ^[smartdocs-web/devops-deploy-script-content] -->

### Check the result

**Expected**: the script ends with "SmartDocs is online" and the address, and your pages open there. <!-- ^[smartdocs-web/devops-deploy-script] -->

**Observed**: on 30 December 2026, steps 1 and 2 and the check in step 3 worked as shown. The script built the package for this example in less than three minutes, and the site in it showed pages, pictures and search on the same computer. <!-- ^[smartdocs-web/environment-named-local-run,smartdocs-web/devops-deploy-script-package] --> The Azure part was only tested with a simulated App Service. <!-- ^[smartdocs-web/devops-deploy-script-test] -->

**If it differs**:

- **The local site shows other pages, or another title.** It didn't get your environment name. Start it again in a new terminal, and keep `--no-launch-profile`: a launch profile sets a name of its own. <!-- ^[smartdocs-web/environment-named-local-run] -->
- **The script stops.** Its last message says what to correct. For example, it stops if the App Service doesn't run on Windows. <!-- ^[smartdocs-web/devops-deploy-script] -->
- **The site is in place but doesn't start.** Look at the log of the App Service in the Azure portal, then follow [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md).

## 🔁 Steps to deploy with CI/CD

Do the manual steps first. You reuse the folder, the settings and the App Service, and you know what the result looks like.

Then two GitHub workflows do the work, each when its own files change. One publishes the articles to storage. The other builds and deploys the application; in your copy, the script from the manual steps does this part. <!-- ^[smartdocs-web/devops-publication-kinds,smartdocs-web/devops-deploy-script-storage] -->

The site reads the articles from storage, so a changed article goes online without a new deployment. <!-- ^[smartdocs-web/devops-publication-kinds] -->

```mermaid
flowchart LR
    Articles["<i class='bi bi-file-earmark-text'></i> Changed articles"] -->|"push"| Publish["<i class='bi bi-github'></i> Workflow 03"]
    Publish -->|"publishes to"| Storage["<i class='bi bi-database'></i> Blob Storage"]
    Code["<i class='bi bi-code-slash'></i> Changed application"] -->|"push"| Deploy["<i class='bi bi-github'></i> Workflow 00"]
    Deploy -->|"deploys to"| Site["<i class='bi bi-server'></i> App Service"]
    Storage -->|"is read by"| Site
```

*How this project publishes: the articles reach the site through storage, and the application goes straight to it.*

### What you need in addition

You have the folder and the App Service from the manual steps. Add these:

| You need | What it's for |
|---|---|
| An Azure storage account | It keeps the articles. The first publication creates the container. <!-- ^[smartdocs-web/environment-08] --> |
| A private GitHub repository | It keeps your settings file, and the workflows read it there. <!-- ^[smartdocs-web/devops-13] --> |
| A self-hosted GitHub runner | It runs the workflows. It needs the .NET SDK, PowerShell 7, Git, the GitHub CLI and the Azure CLI. <!-- ^[smartdocs-content/devops-operator-prerequisites,smartdocs-web/devops-upstream-selection] --> |
| An Azure identity for the workflows | They sign in with it, without a password. <!-- ^[smartdocs-web/devops-secret-roles] --> It writes to the storage account (role *Storage Blob Data Contributor*) and changes the App Service (role *Website Contributor*). |
| A managed identity on the App Service | The site reads the storage account with it (role *Storage Blob Data Reader*). <!-- ^[smartdocs-web/environment-10] --> |

Microsoft describes each role in its [list of built-in roles](https://learn.microsoft.com/azure/role-based-access-control/built-in-roles). Give publishing rights only to people you trust, because SmartDocs shows the HTML in an article as it is. <!-- ^[smartdocs-web-shared/code-html-unsanitized] -->

### Set it up

1. **Move the space to storage.** In your private repository, create the settings file at the same path as in the manual steps. Only the space changes: it points to storage instead of a folder. <!-- ^[smartdocs-content/configuration-publish-destination,smartdocs-web/devops-16] -->

   ```json
   {
     "Site": {
       "Title": "Contoso documentation",
       "Spaces": [
         {
           "Id": "diginsight.smartdocs",
           "RouteBase": "/",
           "Source": "Blob",
           "Blob": {
             "AccountUri": "https://<storage-account>.blob.core.windows.net",
             "ContainerName": "<container-name>"
           }
         }
       ]
     },
     "Deployment": {
       "WebAppName": "contoso-docs",
       "ResourceGroup": "contoso-docs-rg"
     }
   }
   ```

   `Id` is the `id` in the `metadata.yml` file of your folder. <!-- ^[smartdocs-content/devops-destination-resolution] -->

2. **Give the workflows access.** Register the runner, and add these secrets to your copy of the SmartDocs repository on GitHub. <!-- ^[smartdocs-web/devops-secret-roles] -->

   | Secret | Value |
   |---|---|
   | `SMARTDOCS_INTERNAL_READ_TOKEN` | A token that can read your private repository <!-- ^[smartdocs-web/devops-secret-roles] --> |
   | `AZURE_CLIENT_ID`, `AZURE_TENANT_ID` | The identifiers of the workflows' identity <!-- ^[smartdocs-web/devops-secret-roles] --> |
   | `SMARTDOCS_INVALIDATE_KEY` | The *notification key*: a long random text of your choice. Only someone who has it can ask the site to refresh. <!-- ^[smartdocs-web/devops-18,smartdocs-web/devops-26] --> |

3. **Replace this project's names** in the workflow files:

   | In the files | Change it to |
   |---|---|
   | The address of the settings repository, and the GitHub environment names <!-- ^[smartdocs-web/devops-13,smartdocs-web/devops-21] --> | Yours |
   | The path of the settings file <!-- ^[smartdocs-web/devops-20] --> | Yours, ending in `appsettings.contoso.json` |
   | The space `diginsight.smartdocs`, the folder `src/docs` and the push filter `src/docs/**` <!-- ^[smartdocs-web/devops-20] --> | Yours, if they're different |

4. **Publish the articles.** On GitHub, open **Actions**, choose **03 · Publish docs content** and select **Run workflow**. <!-- ^[smartdocs-web/devops-20] --> It publishes more than the script does: a folder such as `_drafts` goes online too. <!-- ^[smartdocs-content/data-13] --> The last step of this first run can fail, because the site doesn't have your notification key yet. The articles are published all the same. <!-- ^[smartdocs-web/devops-26] -->

5. **Deploy the application.** Workflow 00 calls scripts that only this project's private repository has, so it can't finish in your copy. <!-- ^[smartdocs-web/devops-publication-verification-gate] --> Use the script from the manual steps instead. For a space in storage, it checks that the articles are published and sends only the application. <!-- ^[smartdocs-web/devops-deploy-script-storage] -->

   ```powershell
   .\devops\scripts\00.00-deploy-smartdocs.ps1 -Environment contoso `
     -ConfigurationFolder <private-repository>\src\Diginsight.SmartDocs.Web
   ```

   Then add the notification key from step 2 to the App Service, as an application setting named `Site__InvalidateApiKey`. <!-- ^[smartdocs-web/devops-18] -->

6. **Push a change** to an article. The workflow starts by itself, publishes the article and asks the site to refresh. <!-- ^[smartdocs-web/devops-20,smartdocs-web/devops-26] -->

### Check the run

On GitHub, open **Actions** (1) and select the latest run. In the picture, a push started it (2) and it succeeded (3).

![The page of a workflow run on GitHub, started by a push, with the status Success](./images/sl-cicd-run.png)
<!-- capture: slot=sl-cicd-run; asset=images/sl-cicd-run.png; date=2026-12-30 -->

*A [publication run](https://github.com/diginsight/smartdocs/actions/runs/52799268594) of this project (as of 30/12/2026).*

**Expected**: the run has the status **Success**, and the site shows the changed article. <!-- ^[smartdocs-web/devops-26] -->

**Observed**: this is how the project publishes its own site. <!-- ^[smartdocs-web/devops-run-publish-20261230] --> Setting it up in a new copy hasn't been tried.

**If it differs**:

- **The run can't find the space.** Check that its settings say `"Source": "Blob"`, and that the `Id` is right. <!-- ^[smartdocs-content/devops-destination-resolution] -->
- **The run stops at the metadata check.** Correct the file named in the log. Nothing was published yet. <!-- ^[smartdocs-web/devops-publish-gate-order] -->
- **The script says that the space has no publication.** Publish the articles first, then run the script again. <!-- ^[smartdocs-web/devops-deploy-script-storage] -->

The DevOps section describes both workflows in detail: [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md) and [Build and deploy pipeline](../10.00-devops/01-build-and-deploy-pipeline.md).

## 🕳️ Open gaps

> **Not established** (30 December 2026): a complete first deployment on Azure, by hand or with CI/CD, with the App Service and the roles listed here. The repository has no definition of the Azure resources. <!-- ^[gap] -->

## ➡️ Next

[Open local folders with SmartDocs Desktop](./06-open-local-folders.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.20-doc-getting-started-build-and-run.template.md@2.1.0"
  evidence:
    - {dossier: "_evidence/prerender-tool/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
  gates: "pass-with-gaps"
  open_gaps: 1
-->
