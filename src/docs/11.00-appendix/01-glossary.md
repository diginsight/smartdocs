---
title: "Glossary"
author: "Dario Airoldi"
date: "2026-08-18"
description: "The terms and codes a reader meets in this documentation, each with the page that explains it."
domain: "SmartDocs"
component_id: "glossary"
categories: [repository-documentation, appendix, glossary]
source_sets:
  - domain-model
  - settings-sources
  - authn-authz-surface
---

# Glossary

Look up a word or a code here, then follow the link to the page that explains it. The terms are grouped by where you meet them.

## 📚 Table of contents

- [📝 Content and menu terms](#content-and-menu-terms)
- [📖 Reading and search terms](#reading-and-search-terms)
- [🔐 Access terms](#access-terms)
- [🖥️ Desktop terms](#desktop-terms)
- [🚀 Running and publishing terms](#running-and-publishing-terms)
- [🔤 Abbreviations and codes](#abbreviations-and-codes)
- [🔗 Related](#related)

## 📝 Content and menu terms

These are the words for your files and the menu built from them.

| Term | Meaning | Explained in |
|---|---|---|
| **Article** | A Markdown file that the menu counts and links to: `.md` or `.qmd`, though only `.md` works with page addresses and search. <!-- ^[smartdocs-web-shared/code-16] --> | [Navigation rules](../06.00-reference/06-navigation-rules.md) |
| **Asset folder** | A folder such as `images` or `media` that holds attachments and is left out of the menu. <!-- ^[smartdocs-web/code-24] --> | [Navigation rules](../06.00-reference/06-navigation-rules.md) |
| **Collapsed leaf** | A folder that holds only one article, or only an index or readme, and shows as a single link. <!-- ^[smartdocs-web/code-25] --> | [Navigation rules](../06.00-reference/06-navigation-rules.md) |
| **Content source** | Where a space's files live: a folder (`FileSystem`) or Azure Blob Storage (`Blob`). <!-- ^[smartdocs-web/data-mounted-namespace] --> | [Content sources, storage and dependencies](../03.00-architecture/10-sources-and-storage.md) |
| **Coverage** | How much is known about a folder's article count: nothing yet, a minimum, or the complete number. <!-- ^[smartdocs-web-shared/code-11] --> | [Navigation hub contract](../06.00-reference/03-navigation-hub-contract.md) |
| **Front matter** | The block of settings at the top of an article, such as its title and author. <!-- ^[smartdocs-web-shared/code-18] --> | [Article front matter](../06.00-reference/05-article-front-matter.md) |
| **Metadata file** | The `metadata.yml` file that describes a folder, and at a space's root the space and its access rules. <!-- ^[smartdocs-content/data-metadata-document] --> | [Unified metadata contract](../06.00-reference/08-unified-metadata-contract.md) |
| **Route base** | The first part of the address under which a space appears on a site. <!-- ^[smartdocs-web/configuration-08] --> | [Spaces and site settings](../06.00-reference/10-spaces-and-site.md) |
| **Section** | A folder with subfolders or several articles, shown in the menu as a group you can expand. <!-- ^[smartdocs-web/code-25] --> | [Navigation rules](../06.00-reference/06-navigation-rules.md) |
| **Space** | One separately configured set of content, mounted on a site with its own address, title and source. <!-- ^[smartdocs-web-shared/code-22,smartdocs-web/data-mounted-namespace] --> | [Spaces and site settings](../06.00-reference/10-spaces-and-site.md) |

## 📖 Reading and search terms

These words describe how a page reaches your browser and how search finds it.

| Term | Meaning | Explained in |
|---|---|---|
| **Browser client** | The part of SmartDocs that runs in your browser and asks the host for pages. <!-- ^[smartdocs-web-client/code-02] --> | [The browser client](../03.00-architecture/03-browser-client.md) |
| **Cache invalidation** | Dropping saved content after a change, so the next request reads the new version. <!-- ^[smartdocs-web/code-nav-change-publication] --> | [Caching and invalidation](../03.00-architecture/05-caching-and-invalidation.md) |
| **Host** | The server program that serves a site, reads its content and renders its pages. <!-- ^[smartdocs-web/code-01] --> | [The host](../03.00-architecture/02-host-application.md) |
| **Manifest** | For search, the host's answer saying whether a space is searched in your browser or on the server. <!-- ^[smartdocs-web/code-search-route-manifest] --> | [Search](../03.00-architecture/07-search.md) |
| **Passage** | One section of an article, which search can find and open directly. <!-- ^[smartdocs-web-client/code-search-results] --> | [Search](../03.00-architecture/07-search.md) |
| **Rendering** | Turning a Markdown file into a web page. <!-- ^[smartdocs-web/code-render-on-demand] --> | [Rendering](../03.00-architecture/06-rendering.md) |
| **Search index** | The prepared list of passages that a search looks through. <!-- ^[smartdocs-web/code-search-corpus] --> | [Search](../03.00-architecture/07-search.md) |
| **Shared library** | The rules and types that the host and the browser client both use. <!-- ^[smartdocs-web-shared/code-01] --> | [The shared library](../03.00-architecture/04-shared-library.md) |
| **Stored rendering** | A rendered page saved for reuse, off unless you turn it on. <!-- ^[smartdocs-web/code-render-stored-read] --> | [Rendering](../03.00-architecture/06-rendering.md) |

## 🔐 Access terms

These words decide who can read what.

| Term | Meaning | Explained in |
|---|---|---|
| **Access policy** | The `access` section of a space's root `metadata.yml`, which says who may read the space. <!-- ^[smartdocs-content/security-access-carrier] --> | [Access policy schema](../06.00-reference/07-access-file-schema.md) |
| **Authenticated** | The built-in requirement that means any signed-in reader. <!-- ^[smartdocs-content/security-access-requires] --> | [Access policy schema](../06.00-reference/07-access-file-schema.md) |
| **Degraded session** | A short sign-in without roles, used when the role lookup fails. <!-- ^[smartdocs-authorization/code-provider-failure-degraded] --> | [Role provider extension contract](../06.00-reference/11-role-provider-contract.md) |
| **Floor** | A minimum requirement for a space, set by the deployment or raised by the `space` section of its root metadata, which the access policy can't remove. <!-- ^[smartdocs-web/code-47,smartdocs-web/security-storage-ownership] --> | [Authentication and access](../03.00-architecture/08-authentication-and-access.md) |
| **Permission** | A named right that a space can demand and a role can grant. <!-- ^[smartdocs-content/data-key-access] --> | [Access policy schema](../06.00-reference/07-access-file-schema.md) |
| **Role provider** | The separately built part that supplies a signed-in reader's roles. <!-- ^[smartdocs-authorization/code-provider-selection] --> | [Role provider extension contract](../06.00-reference/11-role-provider-contract.md) |

## 🖥️ Desktop terms

SmartDocs Desktop uses a few words of its own.

| Term | Meaning | Explained in |
|---|---|---|
| **Collection file** | A `.spaces` or `.smartdocs-spaces` file that lists several folders to open together. <!-- ^[smartdocs-web/configuration-precedence-desktop] --> | [Open local folders](../02.00-getting-started/06-open-local-folders.md) |
| **Preview** (of access) | In the viewer, a view of what a space's access policy would hide from a reader; it protects nothing. <!-- ^[smartdocs-web/code-desktop-reader-access] --> | [Desktop viewer](../03.00-architecture/09-desktop-viewer.md) |
| **SmartDocs Desktop** | The SmartDocs host run on your own Windows computer to read local folders, called "the viewer" for short. <!-- ^[smartdocs-web/code-01,smartdocs-web/code-desktop-window] --> | [Desktop viewer](../03.00-architecture/09-desktop-viewer.md) |

## 🚀 Running and publishing terms

These words appear when you host a site, publish to it or check it.

| Term | Meaning | Explained in |
|---|---|---|
| **Content publication** | Copying a space's content to storage and telling the host, without deploying the application. <!-- ^[smartdocs-web/devops-publication-kinds] --> | [Publish content pipeline](../10.00-devops/04-publish-content-pipeline.md) |
| **Downstream** | A private copy of this repository that is kept in step with the public one. <!-- ^[smartdocs-web/devops-sync-modes] --> | [Keeping a private downstream in step](../10.00-devops/05-downstream-sync.md) |
| **Environment name** | The name that selects a settings file: `contoso` selects `appsettings.contoso.json`. <!-- ^[smartdocs-web/environment-named-local-run] --> | [Host a site and publish to it](../02.00-getting-started/05-host-and-publish.md#step-2-render-it-locally-with-an-environment-name) |
| **Learning Hub** | The documentation site served by the `testmc` environment. <!-- ^[smartdocs-web/devops-05] --> | [testmc environment](../05.00-infrastructure/01-testmc-environment.md) |
| **Managed identity** | An identity that Azure manages for an app, so no stored password is needed. <!-- ^[smartdocs-web/environment-10] --> | [Physical architecture](../05.00-infrastructure/03-physical-architecture.md) |
| **Notification key** | The secret in `Site:InvalidateApiKey` that protects requests telling a host its content changed; set it for every hosted site. <!-- ^[smartdocs-web/security-06,smartdocs-web/devops-18] --> | [Host a site and publish to it](../02.00-getting-started/05-host-and-publish.md#steps-to-deploy-with-cicd) |
| **Publication marker** | A stored record that tells the host which published content is ready. <!-- ^[smartdocs-content/data-publication-markers] --> | [Caching and invalidation](../03.00-architecture/05-caching-and-invalidation.md) |
| **Settings overlay** | An environment's settings file, layered over the base settings and kept outside this repository for hosted sites. <!-- ^[smartdocs-web/configuration-overlay-files,smartdocs-web/configuration-26] --> | [Configuration settings](../06.00-reference/01-configuration-settings.md) |
| **Smoke check** | A request made after deployment to see that the site answers. <!-- ^[smartdocs-web/devops-19] --> | [Deployment smoke check](../08.00-validation/01-deployment-smoke-check.md) |
| **testmc** and **testmcdocs** | The names of the two reference deployment environments. <!-- ^[smartdocs-web/devops-05,smartdocs-web/devops-06] --> | [Infrastructure](../05.00-infrastructure/index.md) |

## 🔤 Abbreviations and codes

The last table spells out the short forms. Case identifiers name test cases in the Validation chapter, where `nn` is the case number, and priorities rank use-case goals.

| Code | Stands for | What it means here | Defined by |
|---|---|---|---|
| API | Application programming interface | What a program calls to use another program. <!-- ^[smartdocs-authorization/code-delegated-module-interface] --> | [Role provider extension contract](../06.00-reference/11-role-provider-contract.md) |
| BM25 | Best Match 25 | The relevance score that ranks search results. <!-- ^[smartdocs-web/code-search-ranking] --> | [Search](../03.00-architecture/07-search.md) |
| CLI | Command-line interface | A tool you type commands into, such as the Azure CLI. <!-- ^[smartdocs-content/devops-operator-prerequisites] --> | [Host a site and publish to it](../02.00-getting-started/05-host-and-publish.md) |
| DEP‑nn | Deployment case | Test cases for deployment. <!-- ^[smartdocs-web/devops-19] --> | [Case catalogue](../08.00-validation/06-case-catalogue.md) |
| HSTS | HTTP Strict Transport Security | The rule that makes browsers use encrypted web traffic. <!-- ^[smartdocs-web/code-38] --> | [The host](../03.00-architecture/02-host-application.md) |
| HTML | HyperText Markup Language | The format of the pages your browser shows. <!-- ^[smartdocs-web/code-render-on-demand] --> | [Rendering](../03.00-architecture/06-rendering.md) |
| HTTP | Hypertext Transfer Protocol | The protocol browsers use to ask the host for pages. <!-- ^[smartdocs-web-client/code-02] --> | [HTTP and hub endpoints](../06.00-reference/02-http-endpoints.md) |
| HTTPS | HTTP Secure | Encrypted web traffic. <!-- ^[smartdocs-web/code-38] --> | [The host](../03.00-architecture/02-host-application.md) |
| LRS | Locally redundant storage | Storage that keeps its copies in one location. <!-- ^[smartdocs-web/environment-difference-between-environments] --> | [Physical architecture](../05.00-infrastructure/03-physical-architecture.md) |
| MD‑nn | Metadata checker case | Test cases for the metadata checker. <!-- ^[metadata-checks/code-command-validate] --> | [Case catalogue](../08.00-validation/06-case-catalogue.md) |
| NV‑nn | Live refresh case | Test cases for pages updating by themselves. <!-- ^[metadata-checks/code-results-suites] --> | [Case catalogue](../08.00-validation/06-case-catalogue.md) |
| OIDC | OpenID Connect | A standard sign-in protocol, used by readers and by workflows. <!-- ^[smartdocs-web/configuration-28,smartdocs-web/devops-14] --> | [Supply chain, deployment and logging](../09.00-security/04-supply-chain-deployment-and-logging.md) |
| P0 | Priority 0 | A goal that defines the product. <!-- ^[smartdocs-web-client/code-09] --> | [Use cases](../04.00-use-cases/index.md) |
| P1 | Priority 1 | A frequent or supporting goal. <!-- ^[smartdocs-web-client/code-search-shortcut] --> | [Use cases](../04.00-use-cases/index.md) |
| P2 | Priority 2 | An occasional goal. <!-- ^[smartdocs-web/devops-07] --> | [Use cases](../04.00-use-cases/index.md) |
| PUB‑nn | Publication case | Test cases for publishing content. <!-- ^[smartdocs-web/devops-23] --> | [Case catalogue](../08.00-validation/06-case-catalogue.md) |
| RBAC | Role-based access control | Deciding what a reader sees from the reader's roles. <!-- ^[smartdocs-web/code-desktop-reader-access] --> | [Controlling who reads content](../04.00-use-cases/07-controlling-access.md) |
| RD‑nn | Reading and access case | Test cases for reading pages and files under access rules. <!-- ^[smartdocs-web/code-route-content-status] --> | [Case catalogue](../08.00-validation/06-case-catalogue.md) |
| SDK | Software development kit | The tools that build the application, here for .NET. <!-- ^[smartdocs-web-client/configuration-05] --> | [Run SmartDocs locally](../02.00-getting-started/02-run-smartdocs-locally.md) |
| SHA-256 | Secure Hash Algorithm 256 | A fingerprint used to check that a download hasn't changed. <!-- ^[desktop-installer/devops-toolchain-fetch] --> | [Desktop build and release](../10.00-devops/06-desktop-build-and-release.md) |
| SR‑nn | Search case | Test cases for search. <!-- ^[smartdocs-web/code-search-route-query] --> | [Case catalogue](../08.00-validation/06-case-catalogue.md) |
| YAML | YAML Ain't Markup Language | The text format of `metadata.yml` and front matter. <!-- ^[smartdocs-content/data-metadata-document] --> | [Unified metadata contract](../06.00-reference/08-unified-metadata-contract.md) |

## 🔗 Related

- [Reference](../06.00-reference/index.md): the exact settings, routes and schemas
- [System architecture](../03.00-architecture/01-system-architecture.md): how the parts fit together
- [Documentation conventions and public references](05-conventions-and-references.md): how these pages are written

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.30-doc-glossary.template.md@1.3.1"
  evidence:
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-client/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web-shared/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/data.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-content/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/desktop-installer/devops.md", observed: "2026-12-30"}
    - {dossier: "_evidence/metadata-checks/code.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
