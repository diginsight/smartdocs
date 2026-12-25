---
title: "First-login experience for protected documentation"
author: "SmartDocs contributors"
date: "2026-11-30"
description: "Distinguish first sign-in, denied permission, and unavailable configuration, with an optional immediate Entra redirect for protected documentation."
diataxis: explanation
publish: false
---

# First-login experience for protected documentation

An anonymous visitor hasn't been denied permission yet: they need to sign in. Previously, when every space was restricted individually, the site root presented **403 - Access denied** and **You need access**. The first-login experience now separates authentication from authorization without changing permission grants.

## 📚 Table of contents

- [🎯 Entry behavior](#-entry-behavior)
- [⚙️ Configuration](#-configuration)
- [🏁 Conclusion](#-conclusion)
- [📚 References](#-references)

## 🎯 Entry behavior

These outcomes apply to document requests. Raw content remains concealed as 404; the rendered-page API returns entry statuses without protected content.

| Reader and destination | Response |
|---|---|
| Anonymous; no public spaces and at least one usable protected policy | 401 with **Sign in to continue** and **Sign in with Microsoft**. |
| Anonymous; public spaces exist | The normal public site and its existing sign-in menu. |
| Anonymous; protected deep link | The sign-in page, preserving the local destination and query. |
| Signed in; required permission missing | 403 with **You need access**, without automatic authentication. |
| Authentication required; sign-in not configured | 503 with **Sign-in isn't configured for this site.** |
| Access policy invalid, unreadable, or required but missing | 503 with **Documentation unavailable**, without a sign-in loop. |
| Missing route on a mixed/public site | The existing 404 page. |

A fully private site's `DefaultRequirement` still gates anonymous requests before route existence is checked. This keeps its response independent of whether the requested document exists.

The root offers sign-in only when a usable policy establishes a protected destination. A site with only unusable policies produces an unavailable response instead. Public spaces remain usable when another space's policy is broken.

## ⚙️ Configuration

The default presents SmartDocs branding and a Microsoft sign-in button. To redirect immediately instead, configure:

```json
{
  "Site": {
    "Authorization": {
      "AutoRedirectToSignIn": true
    }
  }
}
```

For an application setting, use `Site__Authorization__AutoRedirectToSignIn=true`. This controls presentation only; it doesn't enable authentication, make a public site private, or grant access.

**Compatibility change:** a fully private site's automatic redirect is now opt-in too. Set this option to `true` to retain that deployment's previous immediate-challenge behavior.

Both entry modes use the existing Entra authentication endpoint. Standard token roles and plugin-provided roles follow their existing authorization paths after authentication. DIMA role resolution isn't moved into the anonymous entry page, and a degraded authenticated session isn't challenged repeatedly.

Client-side navigation uses the rendered-page API's entry status to switch to the full-page experience. HEAD returns a status without redirecting to Entra; only document GET requests opt into automatic challenges. Raw-content and navigation filtering remains unchanged.

## 🏁 Conclusion

First sign-in is a normal entry step, not an access-denied error. Keep credentials on Entra, reserve 403 for authenticated denial, and validate both public and protected destinations when configuring a deployment.

## 📚 References

- **[Reader-access provisioning](../../202610/20261027.01-smartdocs-authentication/02-reader-access-provisioning.md)** 📘 [Repository documentation]. Explains registration, roles, and deployment settings.
- **[Page entry guard](../../../../Diginsight.SmartDocs.Web/Endpoints/PageRouteGuard.cs)** 📘 [Repository source]. Selects document entry responses without revealing protected content.
- **[Authorization options](../../../../Diginsight.SmartDocs.Web.Shared/Sites/SiteOptions.cs)** 📘 [Repository source]. Defines the opt-in redirect setting.

<!--
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
article_metadata:
  filename: "overview.md"
-->