NServiceBus counts each attempt to process a message in the `nservicebus_messaging_processing_attempts_total` metric. A failed attempt has the `error_type` label. The counter must be converted to a rate by a query. For example, the rate of successfully processed messages can be queried as:

```text
sum(rate(nservicebus_messaging_processing_attempts_total{error_type=""}[5m]))
```

The rate of failed processing attempts can be queried as:

```text
sum(rate(nservicebus_messaging_processing_attempts_total{error_type!=""}[5m]))
```
