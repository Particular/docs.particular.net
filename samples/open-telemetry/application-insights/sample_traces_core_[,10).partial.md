This example shows a message that fails. Each attempt to process the message is a `process message` request. The request contains a `SomeMessageHandler` span and the exception.

NServiceBus starts a new trace for each attempt after a [delayed retry](/nservicebus/operations/opentelemetry.md#traces-delayed-messages). Application Insights shows these traces as `Link to process message` rows.

![Timeline view of a trace in Application Insights](trace-timeline.png)
