---
title: Connecting OpenTelemetry traces and logs
summary: How to connect OpenTelemetry traces to logs in an NServiceBus endpoint
reviewed: 2026-04-28
component: Core
related:
 - nservicebus/operations/opentelemetry
 - nservicebus/logging
---

This sample shows how to configure an NServiceBus endpoint to link OpenTelemetry traces and logs together.

## Configuration

First, configure OpenTelemetry to capture NServiceBus traces:

snippet: otel-config

In this example, all telemetry is sent to a `ConsoleExporter`, but any OpenTelemetry-compliant exporter will work.

Next, connect the logs emitted by the application to the traces as follows:

snippet: otel-logging

This will apply the OpenTelemetry logging format to all the logs. More importantly, it will [correlate all logs](https://opentelemetry.io/docs/specs/otel/logs/#log-correlation) to the active traces.
This means that each log statement will include a `TraceId` and `SpanId` as part of the log entry.

partial: enableotel

## Running the sample

When running the sample, the following log statement from the message handler:

snippet: log-statement

will lead to the following output:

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

The console will also show information for the captured traces:

partial: trace-output
