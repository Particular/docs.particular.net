---
title: Monitoring NServiceBus endpoints with Application Insights
summary: How to configure NServiceBus to export OpenTelemetry traces and meters to Application Insights
reviewed: 2026-12-18
component: Core
previewImage: trace-timeline.png
related:
  - nservicebus/operations/opentelemetry
redirects:
  - samples/logging/application-insights
  - samples/tracing
---

[Azure Application Insights](https://learn.microsoft.com/en-us/azure/azure-monitor/app/app-insights-overview) (App Insights) monitors applications and sends alerts. Use it to monitor the health of NServiceBus endpoints.

This sample shows how to:

- Export the OpenTelemetry traces and metrics of an NServiceBus endpoint to App Insights
- Examine a message and its retries in the transaction view of App Insights
- Show the NServiceBus metrics in graphs

partial: hero

## Prerequisites

This sample requires an App Insights connection string.

> [!NOTE]
> The sample uses Azure Application Insights, but the solution does not require an Azure message transport. This example uses the [Learning Transport](/transports/learning/). To use a different [transport](/transports/), change the transport configuration.

## Running the sample

1. Create an Application Insights resource in Azure.
2. Set the `APPLICATIONINSIGHTS_CONNECTION_STRING` environment variable to the connection string of the resource. The overview page of the resource in the Azure portal shows the connection string.
3. Start the sample endpoint. The endpoint simulates message load. About 5% of the messages fail, and about 10% of the messages need one immediate retry.
4. Press any key to send one more message, or press <kbd>ESC</kbd> to stop the sample.

### Reviewing traces

1. In the Azure portal, go to the new Application Insights resource and open the _Investigate_ → _Performance_ panel.
2. Under _Drill into_, click the _Samples_ button and select a sample.
3. Examine the custom properties.

partial: traces

### Reviewing metrics

To create graphs, go to _Monitoring_ → _Metrics_ on the Azure portal dashboard of the configured Application Insights instance.

> [!NOTE]
> The metrics data can take a few minutes to arrive in Azure. A metric shows on the dashboard only after it reports its first value.

#### Message processing counters

partial: counters

#### Recoverability

To monitor [recoverability](/nservicebus/recoverability/), use these metrics:

- `nservicebus.recoverability.immediate`
- `nservicebus.recoverability.delayed`
- `nservicebus.recoverability.error`

![Graph showing recoverability metrics in Application Insights](metrics-recoverability.png)

#### Handler time, critical time, and processing time

To monitor [handler time, processing time, and critical time](/monitoring/metrics/definitions.md#metrics-captured) for successfully processed messages, use these metrics. The unit of each metric is seconds.

- `nservicebus.messaging.handler_time`
- `nservicebus.messaging.processing_time`
- `nservicebus.messaging.critical_time`

![Graph showing processing time and critical time metrics in Application Insights](metrics-timing.png)

## Code walk-through

partial: enableotel

### Tracing

The endpoint configures an OpenTelemetry tracer provider. The provider includes all sources with a name that starts with `NServiceBus.Core`. It exports the collected traces to Azure Monitor. The connection string comes from the environment variable.

snippet: enable-tracing

### Meters

The endpoint configures an OpenTelemetry meter provider. The provider includes all meters with a name that starts with `NServiceBus.Core`. It exports the metric data to Azure Monitor.

snippet: enable-meters
