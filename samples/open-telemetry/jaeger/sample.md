---
title: Monitoring NServiceBus endpoints with Jaeger
summary: How to configure NServiceBus to export OpenTelemetry traces to Jaeger
reviewed: 2026-12-18
component: Core
related:
 - nservicebus/operations/opentelemetry
---

[Jaeger](https://www.jaegertracing.io/) is a distributed tracing system. Use it to monitor and troubleshoot distributed systems.

This sample shows how to:

- Export the OpenTelemetry traces of NServiceBus endpoints to Jaeger
- Follow a published event and its reply between two endpoints in the Jaeger UI

partial: hero

## Prerequisites

The sample requires a Jaeger instance to receive, process, and show the OpenTelemetry traces. For development and tests, use the [all-in-one configuration of the Jaeger container image](https://www.jaegertracing.io/docs/latest/getting-started/#all-in-one). Run this Docker command:

```shell
docker run --rm --name jaeger \
  -p 16686:16686 \
  -p 4317:4317 \
  -p 4318:4318 \
  cr.jaegertracing.io/jaegertracing/jaeger:latest
```

With this configuration, the Jaeger UI is available at `http://localhost:16686`. Jaeger receives [OpenTelemetry Protocol (OTLP)](https://opentelemetry.io/docs/specs/otlp/) data on the default ports: 4317 (gRPC) and 4318 (HTTP).

## Running the sample

1. Start the `Publisher` endpoint and the `Subscriber` endpoint.
2. In the `Publisher` endpoint, press <kbd>1</kbd> one or more times to publish events.
3. Open the Jaeger UI at `http://localhost:16686`.
4. Select the `Samples.OpenTelemetry.Publisher` service and click _Find Traces_.

partial: traces

## Code walk-through

The sample contains two endpoints. The `Publisher` endpoint publishes events. The `Subscriber` endpoint subscribes to the events and sends replies. To enable tracing and export the traces to Jaeger, each endpoint configures its `TracerProvider` as follows:

snippet: jaeger-exporter-configuration

partial: enableotel

partial: publish-trace-mode
