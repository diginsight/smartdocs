---
title: "Logging and telemetry settings"
author: "Dario Airoldi"
date: "2026-12-30"
categories: [repository-documentation, reference]
description: "Settings and signals for SmartDocs logs, traces and metrics, with defaults and safe examples."
source_sets:
  - settings-sources
  - composition-root
  - entry-points
---

<!--
verification_stamp:
  generated: "2026-12-30"
  verified: "2026-12-30"
  template: "20.70-doc-reference-entry@1.3.0"
  evidence:
    - {dossier: "_evidence/smartdocs-web/configuration.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/code.md", observed: "2026-12-30"}
    - {dossier: "_evidence/smartdocs-web/environment.md", observed: "2026-08-18"}
  gates: "pass-with-gaps"
  open_gaps: 1
-->

# Logging and telemetry settings

Read this page when you want to see what a SmartDocs host is doing, or to send its traces and metrics to a monitoring service. Use it also to quieten a noisy log; [the host architecture](../03.00-architecture/02-host-application.md) explains where logging starts. <!-- ^[code-02,code-04] -->

## 📚 Table of contents

- [🎯 Purpose](#purpose)
- [📋 Settings](#settings)
- [🔎 What a request looks like in the log](#what-a-request-looks-like-in-the-log)
- [📡 Signals](#signals)
- [🔗 Used by](#used-by)
- [🕳️ Open questions](#open-questions)
- [🔗 Related](#related)

## 🎯 Purpose

- **Kind**: configuration
- **Component**: `smartdocs-web`
- **Declared in**: `appsettings.json` sections `Logging`, `Observability`, `OpenTelemetry` and `Diginsight:Activities` <!-- ^[configuration-telemetry-keys,configuration-logging-keys] -->

The host creates its logging before the web application is built, so startup itself is logged. <!-- ^[code-02] --> Any [configuration source](01-configuration-settings.md#where-settings-come-from) can set these keys. SmartDocs Desktop turns off payload logging, the file log, traces and metrics. <!-- ^[configuration-precedence-desktop] -->

## 📋 Settings

### Choose where logs go and how much they say

Start with the log level of the category you care about. The base file sets most categories to `Warning` and `Microsoft.Hosting.Lifetime` to `Information`; the `Development` overlay raises the default and product levels. <!-- ^[configuration-16,configuration-logging-keys] --> On a local run in the `Development` environment, the tracked `appsettings.local.json` is applied over that overlay, so console and log4net logging are on and debug logging is off. <!-- ^[configuration-03,configuration-precedence-hosted] --> Where **Restart** says *Not established*, restart the host after changing the setting.

| Setting and safe example | Purpose | Type, base value and conditions |
|---|---|---|
| `Logging:LogLevel:<category>`<br>Example: `Information` | Minimum level for a category <!-- ^[configuration-logging-keys] --> | log level name; mostly `Warning`<br>Depends on: activity log level<br>Restart: [Not established](#open-questions) |
| `Observability:ConsoleEnabled`<br>Example: `true` | Writes logs to the console <!-- ^[configuration-telemetry-keys] --> | Boolean; `true`<br>Depends on: log levels<br>Restart: [Not established](#open-questions) |
| `Observability:DebugEnabled`<br>Example: `false` | Writes logs to the debugger <!-- ^[configuration-telemetry-keys] --> | Boolean; `false`<br>Depends on: log levels<br>Restart: [Not established](#open-questions) |
| `Observability:Log4NetEnabled`<br>Example: `true` | Writes logs to a file through log4net <!-- ^[configuration-telemetry-keys] --> | Boolean; `true`<br>Depends on: Desktop sets `false`<br>Restart: [Not established](#open-questions) |

The source code states that the file log goes to `%USERPROFILE%\LogFiles\Diginsight\Diginsight.SmartDocs.Web.<date>.log`. <!-- ^[environment-13] --> This complete example keeps the console and file logs and raises the product category:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Warning",
      "Diginsight.SmartDocs.Web": "Debug"
    }
  },
  "Observability": {
    "ConsoleEnabled": true,
    "DebugEnabled": false,
    "Log4NetEnabled": true
  }
}
```

Before configuration loads, early messages use filters fixed in code, so these keys don't change them. <!-- ^[configuration-logging-keys,code-obs-early-logging] -->

### Shape activity records

Activities are the timed operations that appear as start and end records. These keys are under `Diginsight:Activities`. <!-- ^[configuration-13] --> Restart the host after changing one.

| Setting and safe example | Purpose | Type, base value and conditions |
|---|---|---|
| `ActivitySources`<br>Example: `{"Diginsight.*": true}` | Turns sources on or off <!-- ^[configuration-13,configuration-telemetry-keys] --> | name-to-Boolean map; product, ASP.NET Core and HTTP sources on<br>Depends on: OpenTelemetry sources<br>Restart: [Not established](#open-questions) |
| `LogBehavior`, `LogLevel`, `LoggedActivityNames`<br>Example: `Show`, `Debug`, `{}` | How activities appear in the log; incoming and outgoing request activities are hidden <!-- ^[configuration-13] --> | strings and map; `Show`, `Debug`, two hidden<br>Depends on: log filters<br>Restart: [Not established](#open-questions) |
| `EnablePayloadLogging`<br>Example: `false` | Adds payload detail to activity logs <!-- ^[configuration-telemetry-keys] --> | Boolean; `true`<br>Depends on: Desktop sets `false`<br>Restart: [Not established](#open-questions) |
| `RecordSpanDuration`, `SpanDurationMeterName`, `SpanMeasuredActivityNames`<br>Example: `true`, `Example.Meter`, `{}` | Measures how long spans take <!-- ^[configuration-13,configuration-telemetry-keys] --> | Boolean, string, map; `true`, `Diginsight.SmartDocs.Web`, name patterns<br>Depends on: `OpenTelemetry:Meters`<br>Restart: [Not established](#open-questions) |
| `MetricSpecificSpanMeasuredActivityNames`, `MetricSpecificTags`, `MetricTags`<br>Example: `[]` | Selects activities and tags per metric <!-- ^[configuration-13,configuration-telemetry-keys] --> | lists; two metrics and a tag list<br>Depends on: metrics<br>Restart: [Not established](#open-questions) |

For example, this complete section turns payload detail off:

```json
{
  "Diginsight": {
    "Activities": {
      "ActivitySources": { "Diginsight.*": true, "System.Net.Http": false },
      "LogBehavior": "Show",
      "LogLevel": "Debug",
      "EnablePayloadLogging": false
    }
  }
}
```

### Send traces and metrics

Traces and metrics are on in the base file, and the Azure Monitor connection string is empty. <!-- ^[configuration-14] --> Treat that string as a secret. <!-- ^[configuration-secret-references] --> These keys are under `OpenTelemetry`. Where **Restart** says *Not established*, restart the host after changing the key.

| Setting and safe example | Purpose | Type, base value and conditions |
|---|---|---|
| `EnableTraces`<br>Example: `true` | Trace export <!-- ^[configuration-telemetry-keys] --> | Boolean; `true`<br>Depends on: required by document telemetry<br>Restart: Yes |
| `EnableMetrics`<br>Example: `true` | Metric export <!-- ^[configuration-telemetry-keys] --> | Boolean; `true`<br>Depends on: `Meters`<br>Restart: [Not established](#open-questions) |
| `ActivitySources`<br>Example: `["Diginsight.*"]` | Sources that are traced <!-- ^[configuration-14] --> | list; `Diginsight.*`, `Diginsight.SmartDocs.Web`, `Microsoft.AspNetCore`<br>Depends on: `Diginsight:Activities`<br>Restart: [Not established](#open-questions) |
| `Meters`<br>Example: `["Example.Meter"]` | Meters that are exported <!-- ^[configuration-14] --> | list; `Diginsight.SmartDocs.Web`<br>Depends on: span duration meter<br>Restart: [Not established](#open-questions) |
| `ExcludedHttpHosts`<br>Example: `[".example.com"]` | Outbound hosts left untraced <!-- ^[configuration-14] --> | list; `.applicationinsights.azure.com`, `.monitor.azure.com`<br>Depends on: HTTP instrumentation<br>Restart: [Not established](#open-questions) |
| `AzureMonitorConnectionString`<br>Example: `<secret-reference>` | Destination and credential for export <!-- ^[configuration-telemetry-keys] --> | secret; empty<br>Depends on: environment fallback with document telemetry<br>Restart: Yes |
| `TracingSamplingRatio`<br>Example: `0.1` | Share of traces kept, following the parent's decision <!-- ^[configuration-telemetry-keys] --> | number; library default<br>Depends on: document telemetry<br>Restart: [Not established](#open-questions) |

This complete section exports traces and metrics:

```json
{
  "OpenTelemetry": {
    "EnableTraces": true,
    "EnableMetrics": true,
    "ActivitySources": [
      "Diginsight.*", "Diginsight.SmartDocs.Web", "Microsoft.AspNetCore"
    ],
    "Meters": ["Diginsight.SmartDocs.Web"],
    "AzureMonitorConnectionString": "<secret-reference>"
  }
}
```

### Trace each article retrieval

Turn this on to get one span for every article a reader fetches. It is off by default, and startup fails if you turn it on while traces are off. <!-- ^[configuration-document-telemetry] -->

| Setting and safe example | Purpose | Type, default and conditions |
|---|---|---|
| `Observability:DocumentRetrievalEnabled`<br>Example: `true` | Records article retrievals <!-- ^[configuration-document-telemetry] --> | Boolean; `false`<br>Depends on: traces and a connection string<br>Restart: Yes |
| `APPLICATIONINSIGHTS_CONNECTION_STRING`<br>Example: `<secret-reference>`<br>Depends on: `OpenTelemetry:AzureMonitorConnectionString` | Fills a blank Azure Monitor connection string, only when retrieval records are on <!-- ^[configuration-document-telemetry] --> | secret environment variable; unset<br>Restart: Yes |

The host logs a warning if neither connection string is set. <!-- ^[configuration-document-telemetry] --> A complete example is:

```json
{
  "Observability": { "DocumentRetrievalEnabled": true },
  "OpenTelemetry": {
    "EnableTraces": true,
    "AzureMonitorConnectionString": "<secret-reference>"
  }
}
```

## 🔎 What a request looks like in the log

The lines below come from a local run with the default launch profile over a sample copy of the documentation, with log4net off. They are selected lines of one page request, picked by its trace identifier, with terminal colour codes removed. Each shows a time, the nesting depth and a method marked `START` or `END`. <!-- ^[code-obs-activity-sources] --> The tracked `appsettings.local.json` keeps console logging on for a local run, so you see such lines without setting anything. <!-- ^[configuration-03,configuration-precedence-hosted] -->

```powershell
dotnet run --project src/Diginsight.SmartDocs.Web -- --urls http://localhost:5412
```

```text
…
10:34:41.584 …  2 ….UsePageRouteGuard+<anon>() START
…
10:34:41.616 …  3 ….GetStatusCodeAsync(path:"/02.00-getting-started") START
…
10:34:41.634 …  4 ….RouteExistsAsync(path:"/02.00-getting-started") START
…
10:34:41.736 …  4 ….RouteExistsAsync END
…
10:34:41.755 …  4 ….ResolveRenderedAsync(routePath:"02.00-getting-started") START
…
10:34:41.783 …  6 ….GetRecordAsync(contentKey:"02.00-getting-started.md") START
…
10:34:41.878 … 10 ….GetAsync(contentKey:"02.00-getting-started.md") START
…
10:34:42.213 … 10 ….RenderAsync(contentKey:"02.00-getting-started/index.md") START
…
10:34:43.242 …  3 ….GetStatusCodeAsync END
…
10:34:45.472 …  2 ….UsePageRouteGuard+<anon> END
…
```

*[Page route guard](https://github.com/diginsight/smartdocs/blob/main/src/Diginsight.SmartDocs.Web/Endpoints/PageRouteGuard.cs) and content log lines for one page request; date, category, level, trace identifier, duration and class names are left out (as of 30/12/2026).*

## 📡 Signals

Use these names to find SmartDocs data in your monitoring tool.

| Signal | Name | What it carries |
|---|---|---|
| Method spans | a source named after the host assembly, `Diginsight.SmartDocs.Web` | host method activity <!-- ^[code-obs-activity-sources,configuration-13] --> |
| Retrieval span | `Smartdocs.Document.Retrieve`, source `Diginsight.SmartDocs.Documents` | content key, space, cache outcome and tier, stored-rendering outcome, result, and failure stage, code and description <!-- ^[code-obs-document-telemetry] --> |
| Span metrics | `diginsight.span_duration`, `diginsight.query_cost` | declared activity metrics <!-- ^[configuration-13] --> |
| Stored-rendering counters | `smartdocs.prerender.reads`, `smartdocs.prerender.writes`, meter `Diginsight.SmartDocs.Prerender` | tagged by outcome; the host code doesn't add this meter to an exporter <!-- ^[code-obs-prerender-meter] --> |

The retrieval span is always sampled, without forcing the spans under it to be kept. <!-- ^[code-obs-document-sampling] -->

## 🔗 Used by

| Consumer | How |
|---|---|
| Host startup | hands the settings to the Diginsight observability registrations <!-- ^[code-04,configuration-telemetry-keys] --> |

## 🕳️ Open questions

> **Not established**: library defaults for these keys, and whether a change marked *Not established* applies without a restart; the libraries that read them are outside this repository. Restart the host after changing them. <!-- ^[gap] -->

## 🔗 Related

- [Configuration settings](01-configuration-settings.md) — sources and which one wins
- [Operate, diagnose and recover](../10.00-devops/08-operate-diagnose-and-recover.md) — using these signals when something fails
- [The host](../03.00-architecture/02-host-application.md) — how the host is composed
