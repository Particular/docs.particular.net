---
title: Use a shim to expose NServiceBus.Metrics via OpenTelemetry
summary: How to set up a shim to expose NServiceBus.Metrics via OpenTelemetry
reviewed: 2026-12-18
component: Core
related:
  - nservicebus/operations/opentelemetry
---

The Particular Service Platform has built-in support for [metrics](/monitoring/metrics). The NServiceBus.Metrics package captures these metrics. OpenTelemetry can expose them to an observability backend.

NServiceBus version 9.0.x and below has no native OpenTelemetry support for the following [metrics](/monitoring/metrics/definitions.md):

- Critical time
- Processing time
- Handler time
- Retries

> [!NOTE]
> NServiceBus version 9.1 and above exposes these metrics natively through OpenTelemetry.

A shim can expose these metrics through OpenTelemetry.

This sample shows how to set up a shim that exposes the NServiceBus.Metrics data in an OpenTelemetry format. The sample exports the data to Azure Application Insights.

## Prerequisites

This sample requires an Azure Application Insights connection string.

> [!NOTE]
> The sample uses Azure Application Insights, but the solution does not require an Azure message transport. This example uses the [Learning Transport](/transports/learning/). To use a different [transport](/transports/), change the transport configuration.

## Running the sample

1. Create an Application Insights resource in Azure.
2. Copy the connection string from the Azure portal dashboard into the sample.
3. Start the sample endpoint.
4. Press any key to send a message, or press <kbd>ESC</kbd> to stop the sample.

### Reviewing meters

To create graphs, go to _Monitoring_ → _Metrics_ on the Azure portal dashboard of the configured Application Insights instance.

> [!NOTE]
> The metrics data can take a few minutes to arrive in Azure. A metric shows on the dashboard only after it reports its first value.

## Code walk-through

partial: enableotel

The endpoint configures an OpenTelemetry meter provider to enable the metrics:

snippet: enable-meters

### The shim

The shim converts the NServiceBus.Metrics data to OpenTelemetry metrics.

snippet: metrics-shim

> [!NOTE]
> The shim passes `QueueName` as a custom dimension. This makes it possible to filter the graphs in Application Insights. Multi-dimensional metrics are not enabled by default. For instructions to enable this feature, see [the Azure Monitor documentation](https://learn.microsoft.com/azure/azure-monitor/app/get-metric#enable-multi-dimensional-metrics).
