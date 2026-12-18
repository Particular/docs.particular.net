Prometheus stores the `service.name` resource attribute as the `job` label, and the `service.instance.id` resource attribute as the `instance` label. A query for the `nservicebus_messaging_processing_attempts_total` metric in Prometheus returns these series:

```text
nservicebus_messaging_processing_attempts_total{instance="5d157a98-066d-4568-8d82-1de3f5344270", job="Samples.OpenTelemetry.Metrics", nservicebus_queue="Samples.OpenTelemetry.Metrics"} 0
nservicebus_messaging_processing_attempts_total{instance="5d157a98-066d-4568-8d82-1de3f5344270", job="Samples.OpenTelemetry.Metrics", nservicebus_message_handler_types="SomeMessageHandler", nservicebus_message_type="SomeMessage", nservicebus_queue="Samples.OpenTelemetry.Metrics"} 52
nservicebus_messaging_processing_attempts_total{error_type="System.Exception", instance="5d157a98-066d-4568-8d82-1de3f5344270", job="Samples.OpenTelemetry.Metrics", nservicebus_message_handler_types="SomeMessageHandler", nservicebus_message_type="SomeMessage", nservicebus_queue="Samples.OpenTelemetry.Metrics"} 253
```

The `nservicebus_messaging_processing_attempts_total` counter has one series for each combination of labels:

- The series without the message type label has the value 0. NServiceBus records this value when the endpoint starts. As a result, the counter exists before the endpoint processes the first message.
- The series without the `error_type` label counts the successfully processed messages.
- The series with the `error_type` label counts the failed processing attempts. One message that fails gives many failed attempts, because NServiceBus retries the message.
