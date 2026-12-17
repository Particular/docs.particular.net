The raw metrics retrieved through the scraping endpoint look as follows:

```text
# HELP nservicebus_messaging_successes Total number of messages processed successfully by the endpoint.
# TYPE nservicebus_messaging_successes counter
nservicebus_messaging_successes{execution_result="success",nservicebus_discriminator="main",nservicebus_message_handler_types="SomeMessageHandler",nservicebus_message_type="SomeMessage, Endpoint, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null",nservicebus_queue="Samples.OpenTelemetry.Metrics"} 850 1657693075515

# HELP nservicebus_messaging_fetches Total number of messages fetched from the queue by the endpoint.
# TYPE nservicebus_messaging_fetches counter
nservicebus_messaging_fetches{nservicebus_discriminator="main",nservicebus_message_type="SomeMessage, Endpoint, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null",nservicebus_queue="Samples.OpenTelemetry.Metrics"} 1060 1657693075515

# HELP nservicebus_messaging_failures Total number of messages processed unsuccessfully by the endpoint.
# TYPE nservicebus_messaging_failures counter
nservicebus_messaging_failures{error_type="System.Exception",execution_result="failure",nservicebus_discriminator="main",nservicebus_message_handler_types="SomeMessageHandler",nservicebus_message_type="SomeMessage, Endpoint, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null",nservicebus_queue="Samples.OpenTelemetry.Metrics"} 210 1657693075515
```
