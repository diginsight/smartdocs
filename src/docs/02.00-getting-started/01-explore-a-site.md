---
title: "Explore an existing site"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, getting-started]
description: "For readers of a SmartDocs site: move around it, search it, sign in and recognise restricted content."
domain: "documentation reading"
audience: "Reader"
component_id: "smartdocs-web-client"
source_sets: [entry-points, authn-authz-surface]
---

# Explore an existing site

This path is for anyone who reads a SmartDocs site in a browser. At the end you have found an article in the menu, found a passage with search, and know what to expect from content that needs sign-in.

## 📚 Table of contents

- [🎯 Newcomer path](#newcomer-path)
- [📋 Prerequisites](#prerequisites)
- [▶️ Steps](#steps)
- [✅ Check the result](#check-the-result)
- [➡️ Next](#next)

## 🎯 Newcomer path

A SmartDocs page puts a top bar above a row of section tabs, with the menu tree on the left, the article in the middle and its contents list on the right. <!-- ^[smartdocs-web-client/code-15,smartdocs-web-client/code-toc-pane] --> Start in the menu tree when you know roughly where something is, and with search when you only know a word.

## 📋 Prerequisites

- A web browser.
- The address of a SmartDocs site. The next page shows how to run one on your own computer.
- To sign in: an account that the site accepts. You don't need one for public content. <!-- ^[smartdocs-authorization/security-permission-evaluation,smartdocs-authorization/security-outside-space-default] -->

## ▶️ Steps

1. **Open the site's address.** The home link and section tabs sit under the top bar, and the menu tree is on the left. <!-- ^[smartdocs-web-client/code-top-menu,smartdocs-web-client/code-15] -->

2. **Select a folder in the menu.** It opens its first article or its own page. To only open or close the folder, select the arrow beside it. <!-- ^[smartdocs-web-client/code-tree-behaviour] -->

3. **Select an article.** The tree marks where you are by opening the folder of the current page. When the article has section headings, the contents list appears on the right; select an entry to jump to that section. <!-- ^[smartdocs-web-client/code-tree-behaviour,smartdocs-web-client/code-toc-pane,smartdocs-web-client/code-article-enhancement] -->

   In the picture, taken on a local run over a copy of this project's documentation, look at the menu tree (1), the **Search** button (2) and the contents list (3).

   ![An article with tree, search button and contents list](./images/sl-explore-site.png)
   <!-- capture: slot=sl-explore-site; asset=images/sl-explore-site.png; date=2026-12-30 -->

   *The [page layout](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/MainLayout.razor) with a nested article open (as of 30/12/2026).*

4. **Narrow the menu if it is long.** Type in **Filter menu…** to keep only the entries whose name or address matches. Press `Escape` to clear it. This filters the menu, not the text of the articles. <!-- ^[smartdocs-web-client/code-tree-filter] -->

5. **Search the text.** Select **Search** in the top bar and type at least two characters. Each result shows an article with its location and up to two passages; select one to open the article or the matching section. <!-- ^[smartdocs-web-client/code-search-shortcut,smartdocs-web-client/code-search-server,smartdocs-web-client/code-search-results] --> You can search all the spaces you can see or one of them, where a *space* is one documentation collection within the site. `Escape` closes the search overlay. <!-- ^[smartdocs-web-client/code-search-dialog] -->

6. **Sign in, if the site offers it.** Select **Sign in** in the top bar. You sign in with the site's identity provider and come back to the page you were on. <!-- ^[smartdocs-web-client/code-20,smartdocs-web-client/code-21] --> A site without sign-in shows no such link. <!-- ^[smartdocs-web-client/code-20] --> On a narrow window the link shows only its icon. <!-- ^[smartdocs-web-client/code-23] -->

   On a deployed site, the signed-out top bar shows the **Sign in** link (1) beside the search button.

   ![Sign-in link in the top bar of a deployed host](./images/sl-signin-menu.png)
   <!-- capture: slot=sl-signin-menu; asset=images/sl-signin-menu.png; date=2026-12-30 -->

   *The [sign-in entry](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web.Client/Layout/SignInMenu.razor) for a signed-out reader (as of 30/12/2026).*

   After you sign in, an account menu takes the place of the link, and you sign out from there. <!-- ^[smartdocs-web-client/code-20,smartdocs-web-client/code-22] -->

7. **Recognise restricted content.** The menus and search results show only the spaces you are allowed to see, so restricted material can be absent without any notice. <!-- ^[smartdocs-authorization/security-surface-filtering,smartdocs-web-client/code-access-boundary] --> If you open the address of a protected page directly, what you see tells you what to do:

   | What you see | What it means | What to do |
   |---|---|---|
   | A status page with a sign-in link, or the sign-in screen itself | The page needs sign-in. <!-- ^[smartdocs-web/security-sign-in-entry] --> | Sign in. |
   | A status page that offers sign-out although you are signed in | Your account doesn't have permission. <!-- ^[smartdocs-web/code-route-status-page] --> | Ask the site's owner for access. |

## ✅ Check the result

**Expected**: the article you chose is open, its folder is open in the menu, and a search for a word from that article lists it with a passage. <!-- ^[smartdocs-web-client/code-tree-behaviour,smartdocs-web-client/code-search-results] -->

**If it differs**:

- The **Search** button can't be selected: no space on this site has search turned on. Use the menu instead. <!-- ^[smartdocs-web-client/code-search-shortcut] -->
- An article you expected is missing: sign in, then look again. <!-- ^[smartdocs-authorization/security-surface-filtering] -->

## ➡️ Next

[Run SmartDocs locally](./02-run-smartdocs-locally.md)

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.20-doc-getting-started-build-and-run.template.md@2.1.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web-client/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/security.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-authorization/security.md", observed: "2026-12-30"}
  gates: "pass"
  open_gaps: 0
-->
