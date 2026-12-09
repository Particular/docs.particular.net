---
title: Google Cloud observability services
summary: An overview of the observability options offered by Google Cloud and how to use them with the Particular Service Platform
reviewed: 2026-12-09
related:
 - nservicebus/logging
 - monitoring/metrics
 - samples/open-telemetry
callsToAction: ['solution-architect', 'poc-help']
---

[Google Cloud Observability](https://docs.cloud.google.com/stackdriver/docs) is the main observability solution of Google Cloud, and it can be used with the Particular Service Platform. Its services cover the three main [observability signals](https://opentelemetry.io/docs/concepts/signals/):

| Signal | Service |
|:---|:---|
| Logs | [Cloud Logging](https://docs.cloud.google.com/logging/docs/overview) |
| Metrics | [Cloud Monitoring](https://docs.cloud.google.com/monitoring/docs/monitoring-overview) |
| Traces | [Cloud Trace](https://docs.cloud.google.com/trace/docs/overview) |

:heavy_plus_sign: Pros:

- Fully managed services
- Tightly integrated with other Google Cloud services, which report their own metrics and logs
- Accepts telemetry in the OpenTelemetry Protocol (OTLP) format
- Customizable dashboards and automated alerts

:heavy_minus_sign: Cons:

- [Costs](https://cloud.google.com/products/observability/pricing) can escalate with increased usage

## OpenTelemetry

NServiceBus supports [OpenTelemetry](/nservicebus/operations/opentelemetry.md) through [traces](/nservicebus/operations/opentelemetry.md#traces), [metrics](/nservicebus/operations/opentelemetry.md#meters), and [logging](/nservicebus/operations/opentelemetry.md#logging).

Google Cloud Observability receives OTLP data through its [Telemetry API](https://docs.cloud.google.com/stackdriver/docs/reference/telemetry/overview). Google recommends exporting telemetry from the application to an OpenTelemetry Collector, which forwards it to the Telemetry API.

See the [OpenTelemetry samples](/samples/open-telemetry/) for details on how to integrate with standard OpenTelemetry exporters.

## Pub/Sub metrics

Pub/Sub reports [metrics for each subscription](https://docs.cloud.google.com/pubsub/docs/monitoring) to Cloud Monitoring, such as the number of unacknowledged messages and the age of the oldest unacknowledged message. With the Google Pub/Sub transport, each queue is [a topic and a subscription](/transports/google-pub-sub/topology.md#queues), so these metrics show the backlog of each queue.

Messages that Pub/Sub forwards to a [dead-letter topic](/transports/google-pub-sub/topology.md#dead-letter-topics) do not appear in ServicePulse. Use these metrics to monitor the subscription of each dead-letter topic.
