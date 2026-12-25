---
title: "Startup and first-access optimization"
author: "Dario Airoldi"
date: "2026-12-06"
categories: [overview, performance]
description: "Overview of the SmartDocs startup and first-access work: lean cold start, lazy menus, publication-time counts and the proposed shared navigation catalog."
---

# Startup and first-access optimization

This work item aims to make the initial SmartDocs workload proportional to what the reader can see: authorize the request, render the requested page and load the visible menu level plus the active branch, without a full tree walk. Exact deep counts move to publication time. A second iteration proposes an opt-in navigation catalog generated at publication, and analyzes how it behaves when articles become updatable.

## Pages

- [Startup and first access: analysis](01-startup-firstaccess-optimization.analysis.md)
- [Startup and first access: implementation plan](01-startup-firstaccess-optimization.plan.md)
- [Catalog updates, update frequency and write conflicts: v2 analysis](01-startup-firstaccess-optimization.v2.analysis.md)
- [Shared navigation catalog: v2 plan](01-startup-firstaccess-optimization.v2.plan.md)
