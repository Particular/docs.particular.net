To monitor the rate of messages that the endpoint processes, use this metric:

- `nservicebus.messaging.processing_attempts`

The metric counts each attempt to process a message. A failed attempt has the `error.type` tag, which contains the type of the exception. An attempt without the `error.type` tag is a successfully processed message.

To show the failed attempts for each exception type, split the metric by the `error.type` dimension. A graph with this split shows only the attempts that have the `error.type` tag:

![Graph of the failed processing attempts for each exception type in Application Insights](metrics-processing-attempts.png)

> [!NOTE]
> Application Insights can split a custom metric only when the collection of custom metric dimensions is enabled for the resource. It is not enabled by default. See [Custom metrics dimensions and preaggregation](https://learn.microsoft.com/azure/azure-monitor/app/metrics-overview#custom-metrics-dimensions-and-preaggregation).
