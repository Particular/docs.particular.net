---
title: Monitoring NServiceBus endpoints with Jaeger
summary: How to configure NServiceBus to export OpenTelemetry traces to Jaeger
reviewed: 2026-12-18
component: Core
related:
 - nservicebus/operations/opentelemetry
---

Jaeger is a distributed tracing system. Use it to monitor and troubleshoot distributed systems. This sample shows how to export OpenTelemetry traces from NServiceBus-based systems to Jaeger.

## Prerequisites

The sample requires a Jaeger instance to receive, process, and show the OpenTelemetry traces. For development and tests, use the [`All in one` Jaeger container image](https://www.jaegertracing.io/docs/1.53/getting-started/#all-in-one). Run this Docker command:

```shell
$ docker run --name jaeger \
  -e COLLECTOR_OTLP_ENABLED=true \
  -p 16686:16686 \
  -p 4317:4317 \
  -p 4318:4318 \
  jaegertracing/all-in-one:latest
```

With this default configuration, the Jaeger UI is available at `http://localhost:16686`. The [OTEL Collector](https://opentelemetry.io/docs/collector/) listens on the default ports: 4317 (gRPC) and 4318 (HTTP).

## Code overview

The sample contains two endpoints. The `Publisher` endpoint publishes events. The `Subscriber` endpoint subscribes to the events and sends replies. To enable tracing and export the traces to Jaeger, each endpoint configures its `TracerProvider` as follows:

snippet: jaeger-exporter-configuration

partial: enableotel

## Running the sample

1. Run the sample.
2. In the `Publisher` endpoint, press <kbd>1</kbd> one or more times to publish events.
3. Open the Jaeger UI at `http://localhost:16686` to examine the captured traces:

   ![jaeger search UI](jaeger-search-view.png)

4. Select a trace to see the conversation flow between the `Publisher` endpoint and the `Subscriber` endpoint:

   ![jaeger trace UI](jaeger-trace-view.png)
