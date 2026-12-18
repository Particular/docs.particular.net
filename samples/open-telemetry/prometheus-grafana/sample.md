---
title: Monitoring NServiceBus endpoints with Prometheus and Grafana
summary: How to configure NServiceBus to export OpenTelemetry metrics to Prometheus and Grafana
component: Core
isLearningPath: true
reviewed: 2026-12-18
previewImage: grafana.png
related:
- nservicebus/operations/opentelemetry
redirects:
- samples/logging/prometheus-grafana
---


[Prometheus](https://prometheus.io) is a monitoring system that stores time series data, such as metrics. [Grafana](https://grafana.com) shows the data from Prometheus and from other sources in graphs. This sample shows how to capture NServiceBus OpenTelemetry metrics, store them in Prometheus, and show them in a Grafana dashboard.

![Grafana graphs of the immediate retries and the delayed retries of an NServiceBus endpoint](grafana.png)

## Prerequisites

This sample requires Prometheus and Grafana. The sample uses Docker and a `docker-compose.yml` file to run this stack.
To start the Docker stack, run `docker compose up -d` in the directory that contains the `docker-compose.yml` file.

## Code overview

The `LoadSimulator` class simulates message load. About 5% of the messages fail, and about 10% of the messages need one immediate retry:

snippet: prometheus-load-simulator

## Reporting metric values

partial: enableotel

Select the meters to collect, by name or with a wildcard:

snippet: enable-opentelemetry-metrics

For the full list of available metrics, tags, and configuration options, see the [OpenTelemetry documentation](/nservicebus/operations/opentelemetry.md#meters).

partial: identify-endpoint

## Exporting metrics

The endpoint collects the metrics with OpenTelemetry and pushes them to Prometheus with the [OpenTelemetry Protocol (OTLP)](https://opentelemetry.io/docs/specs/otlp/). The `OpenTelemetry.Exporter.OpenTelemetryProtocol` NuGet package contains the exporter. In this sample, the exporter sends the metrics to the Prometheus service of the Docker stack every five seconds:

snippet: export-metrics-to-prometheus

Prometheus accepts OTLP metrics when its [OTLP receiver](https://prometheus.io/docs/guides/opentelemetry/) is enabled. The `docker-compose.yml` file enables the receiver:

snippet: prometheus-otlp-receiver

partial: raw-metrics

This diagram shows how the components interact:

```mermaid
graph LR
    A[NServiceBus endpoint] -->|Push metrics with OTLP| P[(Prometheus)]
    G[Grafana] -->|Query data| P
```

## Docker stack

In a production environment, enable the OTLP receiver of the Prometheus service, or send the metrics to an [OpenTelemetry Collector](https://opentelemetry.io/docs/collector/) that forwards them to Prometheus. Also configure Grafana to get the data from Prometheus and show it as graphs. In this sample, the [Docker stack](#prerequisites) contains both services.

### Show a graph

Open Prometheus at `http://localhost:9000`.

partial: graph-query

## Grafana

Open Grafana at `http://localhost:3000`. The [Docker stack](#prerequisites) makes Grafana available. Log in with the user name `admin` and the password `admin`.

In a production environment, install Grafana and configure it to show the data that Prometheus stores. For installation instructions, see the [Grafana installation guide](https://grafana.com/docs/grafana/latest/setup-grafana/installation/).

### Dashboard

partial: dashboard-export

To create a custom dashboard with Prometheus data, do these steps:

1. Create a new dashboard.
2. Add a panel.
3. Select Prometheus as the data source of the panel.
4. In the query, select one of the NServiceBus metrics. It is also possible to apply built-in functions, for example `rate`.

For more information, see the [dashboard instructions for new users](https://grafana.com/docs/grafana/latest/fundamentals/getting-started/first-dashboards/) in the Grafana documentation.
