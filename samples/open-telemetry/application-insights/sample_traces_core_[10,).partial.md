This example shows a message that fails. Each attempt to process the message is a `process Samples.OpenTelemetry.AppInsights` request, which contains a `SomeMessageHandler` span. Each retry is an `immediate retry` request or a `delayed retry` request.

NServiceBus starts a new trace for each attempt after a [delayed retry](/nservicebus/operations/opentelemetry.md#traces-delayed-messages). Application Insights shows the spans of these traces as `Link to` rows.

![Timeline view of a trace with retry spans in Application Insights](trace-timeline-version-11-behavior.png)
