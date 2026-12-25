---
title: "Full-text search support"
author: "Dario Airoldi"
date: "2026-12-06"
categories: [overview, search]
description: "Overview of the SmartDocs full-text search work: one publish-time index per space, queried on the server or lazily in the browser."
---

# Full-text search support

This work item adds full-text search to SmartDocs. It builds one static index per mounted space at publication time, independent of whether an article was ever opened, and queries it either on the host or, for small public spaces, in the browser. Authorization is enforced before any index bytes, snippets or counts are served. The analysis records the design choices and measurements; the plan tracks the implementation and the verification record.

## Pages

- [Full-text search: analysis](01-smartdocs-search.analysis.md)
- [Full-text search: implementation plan](01-smartdocs-search.plan.md)
