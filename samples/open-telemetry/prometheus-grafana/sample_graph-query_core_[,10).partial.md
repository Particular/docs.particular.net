NServiceBus reports counters for *success, failure, and fetched*. A query must convert these counters to rates. For example, this query gives the rate of the `nservicebus_messaging_successes_total` metric:

```text
avg(rate(nservicebus_messaging_successes_total[5m]))
```

![Prometheus graph of the rate of successfully processed messages](example-prometheus-graph.png)
