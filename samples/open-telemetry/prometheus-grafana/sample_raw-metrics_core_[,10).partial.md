Prometheus stores the `service.name` resource attribute as the `job` label, and the `service.instance.id` resource attribute as the `instance` label. A query for the message counters in Prometheus returns these series:

```text
nservicebus_messaging_successes_total{execution_result="success", instance="2eb63058-7515-4935-bd3c-525eb85308da", job="Samples.OpenTelemetry.Metrics", nservicebus_message_handler_types="SomeMessageHandler", nservicebus_message_type="SomeMessage", nservicebus_queue="Samples.OpenTelemetry.Metrics"} 85
nservicebus_messaging_fetches_total{instance="2eb63058-7515-4935-bd3c-525eb85308da", job="Samples.OpenTelemetry.Metrics", nservicebus_message_type="SomeMessage", nservicebus_queue="Samples.OpenTelemetry.Metrics"} 523
nservicebus_messaging_failures_total{error_type="System.Exception", execution_result="failure", instance="2eb63058-7515-4935-bd3c-525eb85308da", job="Samples.OpenTelemetry.Metrics", nservicebus_message_handler_types="SomeMessageHandler", nservicebus_message_type="SomeMessage", nservicebus_queue="Samples.OpenTelemetry.Metrics"} 438
```

The `nservicebus_messaging_fetches_total` counter and the `nservicebus_messaging_failures_total` counter include each attempt to process a message. One message that fails gives many failed attempts, because NServiceBus retries the message.
