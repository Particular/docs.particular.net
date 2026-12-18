The scrape endpoint returns the raw metrics in this format:

```text
# TYPE nservicebus_messaging_processing_attempts_total counter
# HELP nservicebus_messaging_processing_attempts_total Total number of message processing attempts by the endpoint.
nservicebus_messaging_processing_attempts_total{nservicebus_queue="Samples.OpenTelemetry.Metrics",otel_scope_name="NServiceBus.Core",otel_scope_version="1.0.0"} 0
nservicebus_messaging_processing_attempts_total{nservicebus_message_handler_types="SomeMessageHandler",nservicebus_message_type="SomeMessage",nservicebus_queue="Samples.OpenTelemetry.Metrics",otel_scope_name="NServiceBus.Core",otel_scope_version="1.0.0"} 21
nservicebus_messaging_processing_attempts_total{error_type="System.Exception",nservicebus_message_handler_types="SomeMessageHandler",nservicebus_message_type="SomeMessage",nservicebus_queue="Samples.OpenTelemetry.Metrics",otel_scope_name="NServiceBus.Core",otel_scope_version="1.0.0"} 66
```

The `nservicebus_messaging_processing_attempts_total` counter has one series for each combination of labels:

- The series with only the queue label has the value 0. NServiceBus records this value when the endpoint starts. As a result, the counter exists before the endpoint processes the first message.
- The series without the `error_type` label counts the successfully processed messages.
- The series with the `error_type` label counts the failed processing attempts.
