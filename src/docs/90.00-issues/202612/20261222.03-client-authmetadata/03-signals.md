---
title: "Signals — desktop navigation and reader validation"
author: "GitHub Copilot"
date: "2026-12-27"
categories: [signals, desktop]
description: "Standalone plan validation, desktop icon loading and stale article counts across desktop launches need separate follow-up."
publish: false
---

# Signals — desktop navigation and reader validation

The [desktop RBAC run](./_validation/20261227.01-validation-sequence.md) exposed a navigation issue outside the reader-access change. The [article refresh run](./_validation/20261228.01-validation-sequence.md) also exposed a standalone planning check and an external desktop stylesheet request. Neither belongs to the goal of preserving the reading passage while navigating or saving.

## 📡 Signals

The original snapshot finding retains its identifier. The new findings are independent of access filtering.

| Order | Id | Kind | Relevance | Actionability | Target | Existing landing | State |
|---|---|---|---|---|---|---|---|
| 1 | `SIG-2-standalone-brief` | artifact-defect | high | bounded | `diginsight/smartdocs` planning checks | None found | pending |
| 2 | `desktop-snapshot-isolation` | investigation-lead | medium | bounded | `diginsight/smartdocs` | None found | pending |
| 3 | `SIG-3-desktop-icons` | investigation-lead | medium | bounded | `diginsight/smartdocs` desktop assets | Commit `dd71017` | closed: icon font bundled |

### `SIG-2-standalone-brief` — standalone preflight requests a processing brief

- **Goal and scope:** Make standalone validation agree with the [standalone start template](../../../../../.github/templates/04.00-planning/10.10-plan-session-start-message.template.md#L21) while retaining processing briefs for coordinated runs.
- **Why it matters:** On December 28, `plan_run.py preflight --session 1` on the [reader plan](./03-pages-navigation-refresh-improvement.plan.md) reported `lint brief-start-message: error — session 1 start message must name asset/run/session-1.brief.md`. The [linter](../../../../../scripts/pe/plan_lint.py#L2654) requires one processing row for standalone, then [checks every processing row](../../../../../scripts/pe/plan_lint.py#L2720) for a brief even without a coordinator. A standalone executor follows the plan itself.
- **Actionability strategy:** The planning contract should distinguish valid standalone starts from coordinated launches missing their frozen input. Both examples can serve as acceptance cases.

### `desktop-snapshot-isolation` — stale counts can hide populated sections

- **Kind:** investigation-lead.
- **Goal:** Show counts for the selected desktop content, not a previous launch.
- **Scope:** Initial navigation counts for local folders and collections opened by one installation, including changed content at the same route.
- **Why it matters:** After adding a guide to each previously empty section, the sidebar initially showed only **Home** even with RBAC off. The next launch showed all three sections. A complete count of zero hides a section. Desktop doesn't set `Site:MetricsSnapshotPath`, so startup can publish counts from the shared `nav-metrics-snapshot.json` beside the executable before walking the live folders.
- **Target:** `diginsight/smartdocs`, desktop configuration and navigation warmup.
- **Existing landing:** None found for desktop launches across different selections.
- **State:** pending.
- **Relevance:** medium. Authors may mistake stale counts for denied access.
- **Actionability:** bounded. The choice between invalidating, isolating, or disabling the desktop snapshot remains open.
- **Actionability strategy:** Judge the design by first-load counts for reused route prefixes with different article totals, including a previously empty section. Keep hosted warmup independent.

### `SIG-3-desktop-icons` — the desktop shell requests a blocked stylesheet

- **Goal and scope:** Establish whether desktop icons need a local source or whether the desktop shell can omit the external request. Keep hosted behavior and desktop content restrictions intact.
- **Why it matters:** On December 28, the visible desktop Edge console rejected the [Bootstrap Icons stylesheet](../../../../Diginsight.SmartDocs.Web/Components/App.razor#L17) under the [desktop style policy](../../../../Diginsight.SmartDocs.Web/Desktop/DesktopViewer.cs#L267). The rejection recurred on the error page. The run didn't establish that a particular icon was missing.
- **Actionability strategy:** Compare icon-dependent controls in the reader and standalone pages offline. An acceptable outcome keeps the controls understandable without broadening desktop network access.
- **State:** closed on 2026-12-29. Icons were missing. Commit `dd71017` serves the icon font from the application and leaves the desktop policy unchanged.

## 📚 References

- 📘 [Navigation warmup](../../../../Diginsight.SmartDocs.Web/Navigation/NavigationWarmupService.cs) and [empty-section rules](../../../../Diginsight.SmartDocs.Web.Shared/Navigation/NavRules.cs) [Repository]. These control snapshot loading and menu visibility.
- 📘 [Signal capture](../../../../../.github/skills/signal-capture/SKILL.md) [Repository]. Defines the record and priority.

<!--
validations:
  grammar: {status: "not_run", last_run: null}
  readability: {status: "not_run", last_run: null}
article_metadata:
  filename: "03-signals.md"
  created: "2026-12-27"
  last_updated: "2026-12-29"
-->
