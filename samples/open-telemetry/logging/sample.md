---
title: Connecting OpenTelemetry traces and logs
summary: How to connect OpenTelemetry traces to logs in an NServiceBus endpoint
reviewed: 2026-12-18
component: Core
related:
 - nservicebus/operations/opentelemetry
 - nservicebus/logging
---

This sample shows how to configure an NServiceBus endpoint to connect OpenTelemetry traces and logs.

## Configuration

First, configure OpenTelemetry to capture NServiceBus traces:

snippet: otel-config

In this example, a `ConsoleExporter` receives all telemetry. The configuration works with any exporter that complies with OpenTelemetry.

Next, connect the logs of the application to the traces:

snippet: otel-logging

This configuration applies the OpenTelemetry log format to all logs. It also [correlates all logs](https://opentelemetry.io/docs/specs/otel/logs/#log-correlation) with the active traces. As a result, each log entry includes a `TraceId` and a `SpanId`.

partial: enableotel

## Running the sample

The message handler contains this log statement:

snippet: log-statement

When the sample runs, the log statement gives this output:

```text
info: MyMessageHandler[0]
Received message #54
LogRecord.Timestamp:               2022-06-28T09:02:34.5342602Z
LogRecord.TraceId:                 964b320925ab08cd2134c02d0abe920d
LogRecord.SpanId:                  066fce94c5438add
LogRecord.TraceFlags:              Recorded
LogRecord.CategoryName:            MyMessageHandler
LogRecord.Severity:                Info
LogRecord.SeverityText:            Information
LogRecord.FormattedMessage:        Received message #54
LogRecord.Body:                    Received message #{Number}
LogRecord.Attributes (Key:Value):
    Number: 54
    OriginalFormat (a.k.a Body): Received message #{Number}
LogRecord.ScopeValues (Key:Value):
[Scope.0]:SpanId: 066fce94c5438add
[Scope.0]:TraceId: 964b320925ab08cd2134c02d0abe920d
[Scope.0]:ParentId: e595cc6a4d9b0768
```

The console also shows information about the captured traces:

partial: trace-output
