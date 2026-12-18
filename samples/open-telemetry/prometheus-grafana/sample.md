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

![Grafana NServiceBus fetched, processed, and errored messages](grafana.png)

## Prerequisites

This sample requires Prometheus and Grafana. The sample uses Docker and a `docker-compose.yml` file to run this stack.
To start the Docker stack, run `docker-compose up -d` in the directory that contains the `docker-compose.yml` file.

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

The endpoint collects the metrics with OpenTelemetry. An external service must then retrieve and store them. A Prometheus HTTP listener exposes the data. The Prometheus service, which runs in Docker, retrieves and stores the data.

The `OpenTelemetry.Exporter.Prometheus.HttpListener` NuGet package contains the listener. In this sample, the listener exposes the data at `http://*:9464/metrics`. The Prometheus service in Docker reaches the listener at `host.docker.internal:9464`:

snippet: enable-prometheus-http-listener

partial: raw-metrics

This diagram shows how the components interact:

```mermaid
graph TD
    A[NServiceBus Endpoint] -->|Report Metrics| B(Prometheus Exporter)
    B -->|Expose| C{Metric Endpoint}
    C -->|No Metrics| D[Status 200]
    C -->|Has Metrics| E[Return Metrics]
    F[Prometheus Service] --> |Poll Metrics| E
    F --> |Store Metrics| F
    G[Grafana] --> |Query Data| F
```

## Docker stack

In a production environment, configure the Prometheus service to retrieve the metrics data from the endpoint. Also configure Grafana to get the data from Prometheus and show it as graphs. In this sample, the [Docker stack](#prerequisites) contains both services.

### Show a graph

Open Prometheus at `http://localhost:9000/graph`.

partial: graph-query

## Grafana

Open Grafana at `http://localhost:3000`. The [Docker stack](#prerequisites) makes Grafana available.

In a production environment, install Grafana and configure it to show the data that Prometheus scrapes and stores. For installation instructions, see the [Grafana installation guide](https://grafana.com/docs/grafana/latest/setup-grafana/installation/).

### Dashboard

partial: dashboard-export

To create a custom dashboard with Prometheus data, do these steps:

1. Add a new dashboard.
2. Add a graph.
3. Click the title of the graph to edit the graph.
4. In the Data source dropdown, select Prometheus.
5. For the query, open the Metrics dropdown and select one of the metrics. It is also possible to apply built-in functions, for example `rate`.

![Grafana dashboard with NServiceBus OpenTelemetry metrics](example-grafana-dashboard.png)
