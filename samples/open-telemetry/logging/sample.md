---
title: Connecting OpenTelemetry traces and logs
summary: How to connect OpenTelemetry traces to logs in an NServiceBus endpoint
reviewed: 2026-12-18
component: Core
related:
 - nservicebus/operations/opentelemetry
 - nservicebus/logging
---

This sample shows how to:

- Export the traces of an NServiceBus endpoint with OpenTelemetry
- Send the logs of the application through OpenTelemetry
- Correlate each log entry with the trace and the span that are active

```mermaid
graph LR
    H[Message handler] -->|Log statement| L["Log record<br/>TraceId, SpanId"]
    N[NServiceBus] -->|Activity| S["Handler span<br/>TraceId, SpanId"]
    L -.-|Same TraceId and SpanId| S
```

## Running the sample

1. Start the endpoint. The endpoint sends a message to itself one time per second.
2. Examine the console output.
3. Press <kbd>Ctrl</kbd>+<kbd>C</kbd> to stop the sample.

Each time the handler processes a message, its log statement gives this output:

partial: log-output

The console also shows information about the captured traces. The handler span has the same `TraceId` and `SpanId` as the log record:

partial: trace-output

## Code walk-through

First, the sample configures OpenTelemetry to capture NServiceBus traces:

snippet: otel-config

In this example, a `ConsoleExporter` receives all telemetry. The configuration works with any exporter that complies with OpenTelemetry.

Next, the sample connects the logs of the application to the traces:

snippet: otel-logging

This configuration applies the OpenTelemetry log format to all logs. It also [correlates all logs](https://opentelemetry.io/docs/specs/otel/logs/#log-correlation) with the active traces. As a result, each log entry includes a `TraceId` and a `SpanId`.

partial: enableotel

The message handler contains this log statement:

snippet: log-statement
