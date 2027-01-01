---
title: Monitoring NServiceBus endpoints with Aspire
summary: How to show the OpenTelemetry traces, metrics, and logs of NServiceBus endpoints in the Aspire dashboard
reviewed: 2026-12-21
component: Core
related:
 - nservicebus/operations/opentelemetry
 - samples/open-telemetry/logging
 - samples/aspire/platform
---

[Aspire](https://aspire.dev/) is a stack to develop distributed applications. The [Aspire dashboard](https://aspire.dev/dashboard/) receives [OpenTelemetry Protocol (OTLP)](https://opentelemetry.io/docs/specs/otlp/) data and shows the traces, metrics, and logs of each resource.

This sample shows how to:

- Run two NServiceBus endpoints as projects of an Aspire AppHost
- Export the OpenTelemetry traces, metrics, and logs of the endpoints to the Aspire dashboard
- Follow a message, a failed processing attempt, its retry, and the reply in one trace

![Aspire dashboard with the trace of a message that has a failed processing attempt, an immediate retry, and a reply](aspire-trace.png)

## Prerequisites

The sample requires the [Aspire CLI](https://aspire.dev/get-started/install-cli/) version 17 or later and the .NET 10 SDK.

The endpoints use the [learning transport](/transports/learning/). The AppHost has no container resources.

## Running the sample

1. Run `aspire run` in the directory that contains the solution.
2. Open the dashboard URL that the command shows.
3. Make sure that the `ClientUI` resource and the `Sales` resource have the _Running_ state.

The `ClientUI` endpoint sends one `PlaceOrder` message per second to the `Sales` endpoint. The `Sales` endpoint replies with an `OrderAccepted` message.

### Traces

Select _Traces_. The page shows one trace for each `PlaceOrder` message. Select a trace to see its spans.

The image at the top of this page shows a trace with a failed processing attempt. The trace contains these spans:

| Span | Resource | Description |
|---|---|---|
| `send PlaceOrder to Sales` | `ClientUI` | The send operation |
| `process Sales` and `PlaceOrderHandler`, with an error | `Sales` | The processing attempt that fails |
| `immediate retry Sales` | `Sales` | The [immediate retry](/nservicebus/recoverability/#immediate-retries) of the message |
| `process Sales` and `PlaceOrderHandler` | `Sales` | The processing attempt that is successful |
| `reply OrderAccepted to ClientUI` | `Sales` | The reply operation |
| `process ClientUI` and `OrderAcceptedHandler` | `ClientUI` | The processing of the reply |

### Structured logs

Select _Structured logs_. The page shows the log entries of the two endpoints:

![Aspire dashboard with the structured logs of the two endpoints and a link to the trace of each log entry](aspire-structured-logs.png)

The _Trace_ column contains a link to the trace that was active when the endpoint wrote the log entry. The log entries of the two endpoints for the same order have the same trace. The same is true for the log entry that NServiceBus writes for an immediate retry.

### Metrics

Select _Metrics_, then select the `Sales` resource. The page shows the instruments of the NServiceBus [meters](/nservicebus/operations/opentelemetry.md#meters):

![Aspire dashboard with the NServiceBus instruments of the Sales endpoint](aspire-metrics.png)

Select an instrument to see its graph. The `nservicebus.recoverability.immediate` instrument counts the immediate retries.

## Code walk-through

### AppHost

The AppHost project adds the two endpoints as project resources:

snippet: aspire-otel-endpoints

Aspire sets these environment variables for each project resource:

- `OTEL_EXPORTER_OTLP_ENDPOINT`: the address where the dashboard receives OTLP data
- `OTEL_SERVICE_NAME`: the name of the resource

As a result, the dashboard shows the telemetry of each endpoint with the name of its resource. In this sample, each resource name is the same as the name of the endpoint.

### Service defaults

The [Aspire service defaults](https://aspire.dev/get-started/csharp-service-defaults/) project contains the OpenTelemetry configuration that the two endpoints share.

To capture the traces and the metrics of NServiceBus, the project adds the NServiceBus activity sources and meters:

snippet: aspire-otel-nservicebus

partial: enableotel

Next, the project sends the logs of the application through OpenTelemetry:

snippet: aspire-otel-logging

This configuration also [correlates the log entries](https://opentelemetry.io/docs/specs/otel/logs/#log-correlation) with the active trace.

Then the project adds the OTLP exporter for traces, metrics, and logs:

snippet: aspire-otel-exporter

The exporter reads its address from the `OTEL_EXPORTER_OTLP_ENDPOINT` environment variable. When the variable has no value, the endpoints do not export telemetry.

### Endpoints

Each endpoint applies the service defaults before it configures NServiceBus:

snippet: aspire-otel-endpoint

The message handler of the `Sales` endpoint contains this log statement:

snippet: aspire-otel-log-statement

To show failed processing attempts and retries in the telemetry, the handler throws an exception in approximately one of ten attempts:

snippet: aspire-otel-simulated-failure
