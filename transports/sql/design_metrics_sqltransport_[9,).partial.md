## Transport metrics

Starting with SQL Server transport version 9.3.0, the `NServiceBus.Transport.SqlServer` meter (version `1.0.0`) reports receive and [native delayed delivery](/transports/sql/native-delayed-delivery.md) activity. To collect these metrics, add the transport meter to the `MeterProviderBuilder` in the [OpenTelemetry meter configuration](/nservicebus/operations/opentelemetry.md#meters), before calling `Build()`:

```csharp
.AddMeter("NServiceBus.Transport.SqlServer")
```

Set up the meter provider before starting the endpoint to capture the initial zero values for counters. The transport seeds sweep counters when anchoring is enabled and the moved-message counter when native delayed delivery is enabled.

### Instruments

All instruments have the `messaging.destination.name` tag. It contains the transport queue address, for example `Sales@[dbo]@[nservicebus]`. For delayed delivery metrics, it identifies the input queue the mover delivers to.

| Instrument | Type | Unit | Additional tags |
| --- | --- | --- | --- |
| `nservicebus.transport.sqlserver.receive.duration` | Histogram | `s` | `nservicebus.transport.sql.receive.anchor`: `highest_received`, `sweep`, or `none` when anchoring is disabled. `nservicebus.transport.sql.receive.result`: `message` or `empty`. |
| `nservicebus.transport.sqlserver.sweep.requests` | Counter | `{request}` | `nservicebus.transport.sql.sweep.trigger`: `rollback`, `peek`, or `head_sweep_interval`. |
| `nservicebus.transport.sqlserver.sweep.stranded_messages` | Counter | `{message}` | `nservicebus.transport.sql.sweep.trigger`: `rollback`, `peek`, or `head_sweep_interval`. |
| `nservicebus.transport.sqlserver.delayed_delivery.move.duration` | Histogram | `s` | `nservicebus.transport.sql.delayed_delivery.move.result`: `drained`, `batch_full`, or `lock_not_acquired`. On failure, `error.type` contains the full exception type name instead. |
| `nservicebus.transport.sqlserver.delayed_delivery.lag` | Histogram | `s` | None. |
| `nservicebus.transport.sqlserver.delayed_delivery.moved_messages` | Counter | `{message}` | None. |

### What does a delayed-message move record?

```mermaid
flowchart TB
    accTitle: Metrics recorded by delayed-message moves
    accDescr: A skipped move records duration with lock_not_acquired and no lag. A failed move records duration with error.type and no lag. A completed move records duration with drained or batch_full and records lag, even if zero. It counts messages if any moved.
    Attempt["Move attempt<br/>After the connection opens"]
    Attempt --> Locked["Lock held by another instance<br/>Duration: lock_not_acquired<br/>No lag recorded"]
    Attempt --> Failed["Move fails<br/>Duration: error.type<br/>No lag recorded"]
    Attempt --> Completed["Move completes<br/>Duration: drained or batch_full<br/>Lag, even if zero<br/>Count messages if any moved"]
```

Missing lag isn't the same as zero lag. Lag measures how long the earliest due row seen after the move had been due. Zero lag does not rule out due rows that the query skipped because they were locked.

The diagram starts after the connection opens. Move duration excludes connection-open time, and a failure to open the connection records no move metrics.

### Investigating receive and delayed delivery performance

- **Slow receives:** Compare `receive.duration` by queue, anchor, and result to isolate slow receive queries. It measures completed receive queries and row reads, not handler time. Failed and canceled receives do not record a value.
- **Sweeps that find rows:** Compare the increase in `sweep.stranded_messages` with the increase in `sweep.requests`, grouped by trigger. Requests can count even when they do not move the sweep position. A sweep can recover a row without increasing `sweep.stranded_messages`. The counter only increases if the instance that recovered the row had already moved past it. Repeated recoveries attributed to `head_sweep_interval` show that periodic sweeps are finding rows behind the anchor. Idle queues do not request periodic sweeps.
- **A delayed-message mover that isn't keeping up:** Look for persistently high `delayed_delivery.lag` and frequent `batch_full` results in `delayed_delivery.move.duration` when deciding whether to increase `DelayedDeliveryOptions.BatchSize`. Use the rate of `delayed_delivery.moved_messages` to see how fast the mover is delivering.

A `batch_full` move used the entire batch. A `drained` move moved fewer rows than the batch size, including zero.
