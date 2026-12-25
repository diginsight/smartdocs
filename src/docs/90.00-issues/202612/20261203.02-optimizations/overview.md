---
title: "Optimizations: navigation, prerendering and batching"
author: "Dario Airoldi"
date: "2026-12-06"
categories: [overview, performance]
description: "Overview of the three SmartDocs optimization workstreams: navigation metadata and article pipelines, persisted prerendered articles, and batched storage operations."
---

# Optimizations: navigation, prerendering and batching

This work item groups three independent performance workstreams for the SmartDocs host. Navigation retires obsolete metadata compatibility and keeps one shared metadata snapshot and one article cache. Prerendering persists rendered articles so a cold process or cache miss can skip Markdown rendering. Batching looks at how many storage requests an article or navigation operation costs. Each workstream has an analysis with the evidence and a plan with the phased tasks.

## Pages

- Navigation: [analysis](01-navigation-optimization.analysis.md) and [implementation plan](01-navigation-optimization.plan.md)
- Prerendering: [analysis](02-prerendering-optimization.analysis.md) and [implementation plan](02-prerendering-optimization.plan.md)
- Batching: [analysis](03-batching-optimization.analysis.md) and [implementation plan](03-batching-optimization.plan.md)
