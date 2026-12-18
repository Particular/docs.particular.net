NServiceBus counts each attempt to process a message in the `nservicebus_messaging_processing_attempts_total` metric. A failed attempt has the `error_type` label. A query must convert the counter to a rate. For example, this query gives the rate of successfully processed messages:

```text
sum(rate(nservicebus_messaging_processing_attempts_total{error_type=""}[5m]))
```

This query gives the rate of failed processing attempts:

```text
sum(rate(nservicebus_messaging_processing_attempts_total{error_type!=""}[5m]))
```
