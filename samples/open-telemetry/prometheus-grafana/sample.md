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

[Prometheus](https://prometheus.io) is a monitoring system that stores time series data, such as metrics. [Grafana](https://grafana.com) shows the data from Prometheus and from other sources in graphs.

This sample shows how to:

- Collect the metrics of an NServiceBus endpoint with OpenTelemetry
- Push the metrics to Prometheus with the OpenTelemetry Protocol (OTLP)
- Show the metrics in a Grafana dashboard

![Grafana graphs of the immediate retries and the delayed retries of an NServiceBus endpoint](grafana.png)

## Prerequisites

This sample requires Docker to run Prometheus and Grafana.

## Running the sample

1. Run `docker compose up -d` in the directory that contains the `docker-compose.yml` file. This command starts Prometheus and Grafana.
2. Start the sample endpoint. The endpoint simulates message load. About 5% of the messages fail, and about 10% of the messages need one immediate retry.
3. Open Prometheus at `http://localhost:9000` and [show a graph](#running-the-sample-prometheus).
4. Open Grafana at `http://localhost:3000` and [import the dashboard](#running-the-sample-grafana).

### Prometheus

partial: graph-query

### Grafana

Log in with the user name `admin` and the password `admin`.

partial: dashboard-export

To create a custom dashboard with Prometheus data, do these steps:

1. Create a new dashboard.
2. Add a panel.
3. Select Prometheus as the data source of the panel.
4. In the query, select one of the NServiceBus metrics. It is also possible to apply built-in functions, for example `rate`.

For more information, see the [dashboard instructions for new users](https://grafana.com/docs/grafana/latest/fundamentals/getting-started/first-dashboards/) in the Grafana documentation.

## Code walk-through

This diagram shows how the components interact:

```mermaid
graph LR
    A[NServiceBus endpoint] -->|Push metrics with OTLP| P[(Prometheus)]
    G[Grafana] -->|Query data| P
```

### Load simulation

The `LoadSimulator` class simulates message load:

snippet: prometheus-load-simulator

### Collecting metrics

partial: enableotel

Select the meters to collect, by name or with a wildcard:

snippet: enable-opentelemetry-metrics

For the full list of available metrics, tags, and configuration options, see the [OpenTelemetry documentation](/nservicebus/operations/opentelemetry.md#meters).

partial: identify-endpoint

### Exporting metrics

The endpoint pushes the metrics to Prometheus with the [OpenTelemetry Protocol (OTLP)](https://opentelemetry.io/docs/specs/otlp/). The `OpenTelemetry.Exporter.OpenTelemetryProtocol` NuGet package contains the exporter. In this sample, the exporter sends the metrics to the Prometheus service of the Docker stack every five seconds:

snippet: export-metrics-to-prometheus

Prometheus accepts OTLP metrics when its [OTLP receiver](https://prometheus.io/docs/guides/opentelemetry/) is enabled. The `docker-compose.yml` file enables the receiver:

snippet: prometheus-otlp-receiver

partial: raw-metrics

### Production environments

The Docker stack of this sample is for development. In a production environment:

- Enable the OTLP receiver of Prometheus, or send the metrics to an [OpenTelemetry Collector](https://opentelemetry.io/docs/collector/) that forwards them to Prometheus.
- Install Grafana and configure it to show the data that Prometheus stores. See the [Grafana installation guide](https://grafana.com/docs/grafana/latest/setup-grafana/installation/).
