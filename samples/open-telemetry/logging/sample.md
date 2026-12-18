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

partial: log-output

The console also shows information about the captured traces. The handler span has the same `TraceId` and `SpanId` as the log record:

partial: trace-output
