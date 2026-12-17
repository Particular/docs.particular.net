NServiceBus pushes events for *success, failure, and fetched*. These events must be converted to rates by a query. For example, the `nservicebus_messaging_successes_total` metric can be queried as:

```
avg(rate(nservicebus_messaging_successes_total[5m]))
```

![Prometheus graphs based on query](example-prometheus-graph.png)
