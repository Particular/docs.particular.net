## Meters

NServiceBus endpoints can be configured to expose metrics related to message processing. To capture meter information, add the NServiceBus meter sources to the OpenTelemetry configuration. A wildcard subscribes to all of them:

> [!NOTE]
> The metric definitions published by NServiceBus are not yet finalized and could change in a minor release.

snippet: opentelemetry-enablemeters

Because all metrics from a meter source are emitted by default, use an OpenTelemetry view to drop any that are not needed:

snippet: opentelemetry-metrics-filter-view

#if-version [10,11)
### Meter name and version

The meter and its instruments depend on whether the endpoint uses the default behavior or the [version 11 behavior](/nservicebus/operations/opentelemetry.md#traces-version-11-behavior-opt-in). NServiceBus emits only one of the two meters. The wildcard subscription shown above matches both meter names, so it works for both behaviors.

#### Default behavior

NServiceBus emits its core metrics from the `NServiceBus.Core.Pipeline.Incoming` meter, version `0.3.0`. Before version 10.3, the meter version is `0.2.0`.

- `nservicebus.messaging.successes`, `nservicebus.messaging.failures`, and `nservicebus.messaging.fetches` count messages.
- `nservicebus.envelope.unwrapped` adds 0 when an envelope handler succeeds and 1 when it fails.
- Several instruments carry the [`execution.result` tag](#meters-execution-result-tag).
- The duration histograms do not specify [bucket boundaries](#meters-histogram-bucket-boundaries).
- The counters declare no unit.
- A counter reports its first value at the first measurement.

#### Version 11 behavior

NServiceBus emits its core metrics from the `NServiceBus.Core` meter, version `1.0.0`. The `NServiceBus.Core.Pipeline.Incoming` meter is not emitted.

- `nservicebus.messaging.processing_attempts` counts messages. It replaces `nservicebus.messaging.successes`, `nservicebus.messaging.failures`, and `nservicebus.messaging.fetches`. A failed attempt carries the `error.type` tag.
- `nservicebus.envelope.unwrap_attempts` replaces `nservicebus.envelope.unwrapped`. It adds 1 for every envelope handler invocation, with the `error.type` tag on failure.
- No instrument carries the [`execution.result` tag](#meters-execution-result-tag).
- The duration histograms specify [bucket boundaries](#meters-histogram-bucket-boundaries) for seconds.
- The counters declare a unit: `{message}`, `{retry}`, or `{attempt}`.
- Every counter records 0 once at endpoint start, with only the `nservicebus.queue` and `nservicebus.discriminator` tags.

> [!WARNING]
> A `MeterProvider` that subscribes to `NServiceBus.Core.Pipeline.Incoming` by name collects no NServiceBus core metrics with the version 11 behavior, and reports no error. Change the `AddMeter` call in the same deployment that sets the switch.

Dashboards, recording rules, and alerts that filter on the instrumentation scope, such as the `otel_scope_name` and `otel_scope_version` labels in Prometheus, must be updated as well. Dashboards and alerts that use the replaced instruments, or that compute percentiles from the histogram buckets, must also be updated. See the [upgrade guide](/nservicebus/upgrades/10to11/#opentelemetry-metrics) for details.

The other instrument names and tags are the same for both behaviors.

### execution.result tag

The `execution.result` tag has a value of `"success"` or `"failure"`. The tag increases metric cardinality and the associated ingestion cost.

- **Default behavior**: The tag is emitted on `nservicebus.messaging.successes`, `nservicebus.messaging.failures`, `nservicebus.messaging.processing_time`, `nservicebus.messaging.critical_time`, `nservicebus.messaging.handler_time`, `nservicebus.messaging.deserialize_time`, `nservicebus.messaging.serialize_time`, and `nservicebus.sagas.fetch_time`. To drop the tag, use an OpenTelemetry view.
- **Version 11 behavior**: The tag is not emitted, and there is no option to keep it. The outcome stays available without the tag: a failed operation carries the `error.type` tag. For message counts, use `nservicebus.messaging.processing_attempts`.
#end-if

### Histogram bucket boundaries

#if-version [10,11)
The bucket boundaries of the duration histograms depend on the behavior.

#### Default behavior

The duration histograms do not specify bucket boundaries, so the OpenTelemetry SDK uses its defaults (`0, 5, 10, 25, ... 10000`). These defaults are meant for milliseconds, but the histograms report seconds, so most measurements fall into the first bucket. Use an OpenTelemetry view to set boundaries for seconds.

#### Version 11 behavior

The duration histograms specify the bucket boundaries that the OpenTelemetry semantic conventions recommend for durations in seconds:
#end-if
#if-version [11,)
The duration histograms specify the bucket boundaries that the OpenTelemetry semantic conventions recommend for durations in seconds:
#end-if

- `nservicebus.messaging.handler_time`, `nservicebus.messaging.critical_time` and `nservicebus.messaging.processing_time`: `0.01, 0.02, 0.05, 0.1, 0.2, 0.5, 1, 2, 5, 10, 30, 60, 120, 300`
- `nservicebus.sagas.fetch_time`, `nservicebus.messaging.deserialize_time`, `nservicebus.messaging.serialize_time`, `nservicebus.outbox.fetch_time`, `nservicebus.outbox.store_time` and `nservicebus.persistence.commit_time`: `0.005, 0.01, 0.025, 0.05, 0.075, 0.1, 0.25, 0.5, 0.75, 1, 2.5, 5, 7.5, 10`

An OpenTelemetry view on the `MeterProvider` overrides these boundaries.

### Emitted meters

NServiceBus metrics do not include an endpoint name tag. The endpoint is identified by the `service.name` attribute of the OpenTelemetry resource, which the application sets when it configures the OpenTelemetry SDK. The resource applies to the whole process, so this identifies the endpoint only when the process hosts a single endpoint. The `nservicebus.queue` tag correlates measurements with the queue that the endpoint receives from. See the [Prometheus and Grafana sample](/samples/open-telemetry/prometheus-grafana/#code-walk-through-identifying-the-endpoint) for an example.

Where a metric carries an `error.type` tag, the value is the full name of the exception type, for example `System.InvalidOperationException`.

#if-version [10,11)
The `nservicebus.messaging.active_messages`, `nservicebus.messaging.deserialize_time`, `nservicebus.messaging.serialize_time`, `nservicebus.sagas.fetch_time`, `nservicebus.outbox.duplicates`, `nservicebus.outbox.fetch_time`, `nservicebus.outbox.store_time`, and `nservicebus.persistence.commit_time` instruments are available in version 10.3 and later.

Meter source `NServiceBus.Core.Pipeline.Incoming`, version `0.3.0`, with the default behavior, or `NServiceBus.Core`, version `1.0.0`, with the version 11 behavior.

Instruments that only the default behavior emits:

- [`nservicebus.messaging.successes`](/monitoring/metrics/definitions.md#metrics-captured-number-of-messages-successfully-processed) - Total number of messages processed successfully by the endpoint
- [`nservicebus.messaging.fetches`](/monitoring/metrics/definitions.md#metrics-captured-number-of-messages-pulled-from-queue) - Total number of messages fetched from the queue by the endpoint
- [`nservicebus.messaging.failures`](/monitoring/metrics/definitions.md#metrics-captured-number-of-message-processing-failures) - Total number of messages processed unsuccessfully by the endpoint
- [`nservicebus.envelope.unwrapped`](/monitoring/metrics/definitions.md#metrics-captured-envelope-handling-metrics) - Total number of times when an envelope handler failed to unwrap an incoming message. Emitted for every unwrapping attempt, starting with version 10.1.

Instruments that only the version 11 behavior emits:

- [`nservicebus.messaging.processing_attempts`](/monitoring/metrics/definitions.md#metrics-captured-processing-attempts) - Total number of message processing attempts by the endpoint. Tags: `nservicebus.queue`, `nservicebus.discriminator`, `nservicebus.message_type`, `nservicebus.message_handler_types`, `error.type`
- [`nservicebus.envelope.unwrap_attempts`](/monitoring/metrics/definitions.md#metrics-captured-envelope-handling-metrics) - Total number of envelope handler invocations, with `error.type` on the failed ones

Instruments that both behaviors emit:

#end-if
#if-version [11,)
The counters of the `NServiceBus.Core` meter declare a unit: `{message}`, `{retry}`, or `{attempt}`.

Meter source `NServiceBus.Core`, version `1.0.0`:

- [`nservicebus.messaging.processing_attempts`](/monitoring/metrics/definitions.md#metrics-captured-processing-attempts) - Total number of message processing attempts by the endpoint. Tags: `nservicebus.queue`, `nservicebus.discriminator`, `nservicebus.message_type`, `nservicebus.message_handler_types`, `error.type`
#end-if
- [`nservicebus.messaging.handler_time`](/monitoring/metrics/definitions.md#metrics-captured-handler-time) - The time the user handling code takes to handle a message
- [`nservicebus.messaging.processing_time`](/monitoring/metrics/definitions.md#metrics-captured-processing-time) - The time the endpoint takes to process a message
- [`nservicebus.messaging.critical_time`](/monitoring/metrics/definitions.md#metrics-captured-critical-time) - The time between when a message is sent and when it is fully processed
- [`nservicebus.messaging.active_messages`](/monitoring/metrics/definitions.md#metrics-captured-active-messages) (UpDownCounter) - Number of messages currently being processed by the endpoint. Tags: `nservicebus.queue`, `nservicebus.discriminator`, `nservicebus.enclosed_message_types`
- [`nservicebus.messaging.deserialize_time`](/monitoring/metrics/definitions.md#metrics-captured-deserialization-time) - The time in seconds for deserializing an incoming message. Tags: `nservicebus.queue`, `nservicebus.discriminator`, `nservicebus.enclosed_message_types`, `error.type`
- [`nservicebus.messaging.serialize_time`](/monitoring/metrics/definitions.md#metrics-captured-serialization-time) - The time in seconds for serializing an outgoing message. Tags: `nservicebus.queue`, `nservicebus.discriminator`, `nservicebus.message_type`, `error.type`
- [`nservicebus.recoverability.immediate`](/monitoring/metrics/definitions.md#metrics-captured-immediate-retries) - Total number of immediate retries requested
- [`nservicebus.recoverability.delayed`](/monitoring/metrics/definitions.md#metrics-captured-delayed-retries) - Total number of delayed retries requested
- [`nservicebus.recoverability.error`](/monitoring/metrics/definitions.md#metrics-captured-moved-to-error-queue) - Total number of messages sent to the error queue
- [`nservicebus.sagas.fetch_time`](/monitoring/metrics/definitions.md#metrics-captured-saga-fetch-time) - The time in seconds for loading saga data from the persister. Tags: `nservicebus.queue`, `nservicebus.discriminator`, `nservicebus.message_type`, `nservicebus.saga_type`, `error.type`
- [`nservicebus.outbox.duplicates`](/monitoring/metrics/definitions.md#metrics-captured-outbox-metrics) - Total number of messages deduplicated by the outbox. Tags: `nservicebus.queue`, `nservicebus.discriminator`, `nservicebus.message_type`
- [`nservicebus.outbox.fetch_time`](/monitoring/metrics/definitions.md#metrics-captured-outbox-metrics) - The time in seconds for querying the outbox storage for deduplication. Tags: `nservicebus.queue`, `nservicebus.discriminator`
- [`nservicebus.outbox.store_time`](/monitoring/metrics/definitions.md#metrics-captured-outbox-metrics) - The time in seconds for storing a message in the outbox storage. Tags: `nservicebus.queue`, `nservicebus.discriminator`
- [`nservicebus.persistence.commit_time`](/monitoring/metrics/definitions.md#metrics-captured-storage-session-commit-time) - The time in seconds for completing the synchronized storage session. Tags: `nservicebus.queue`, `nservicebus.discriminator`, `nservicebus.message_type`, `nservicebus.message_handler_types`
#if-version [11,)
- [`nservicebus.envelope.unwrap_attempts`](/monitoring/metrics/definitions.md#metrics-captured-envelope-handling-metrics) - Total number of envelope handler invocations, with `error.type` on the failed ones
#end-if

Meter source `NServiceBus.TransactionalSession`:

- [`nservicebus.transactional_session.commit.duration`](/monitoring/metrics/definitions.md#metrics-captured-transactional-session-metrics) - The time the endpoint takes to commit the session in the Transactional Session
- [`nservicebus.transactional_session.dispatch.duration`](/monitoring/metrics/definitions.md#metrics-captured-transactional-session-metrics) - The time the endpoint takes to dispatch the control message in the Transactional Session
- [`nservicebus.transactional_session.control_message.attempts`](/monitoring/metrics/definitions.md#metrics-captured-transactional-session-metrics) - Total number of attempts to process the control message in the Transactional Session
- [`nservicebus.transactional_session.control_message.transit_time`](/monitoring/metrics/definitions.md#metrics-captured-transactional-session-metrics) - The time between dispatching the control message and starting to process it in the Transactional Session

Meter source `NServiceBus.Envelope.CloudEvents`:

- [`nservicebus.envelope.cloud_events.received.unwrapping_attempt`](/monitoring/metrics/definitions.md#metrics-captured-envelope-handling-metrics-cloudevents-specific-metrics) - Total number of unwrapping attempts
- [`nservicebus.envelope.cloud_events.received.invalid_message`](/monitoring/metrics/definitions.md#metrics-captured-envelope-handling-metrics-cloudevents-specific-metrics) - Total number of received messages not conforming to the specification
- [`nservicebus.envelope.cloud_events.received.unexpected_version`](/monitoring/metrics/definitions.md#metrics-captured-envelope-handling-metrics-cloudevents-specific-metrics) - Total number of received messages with unexpected version field value

#if-version [11,)
#### Counters at startup

When a receiving endpoint starts, it records 0 once on each counter of the `NServiceBus.Core` meter: `nservicebus.messaging.processing_attempts`, `nservicebus.messaging.active_messages`, `nservicebus.recoverability.immediate`, `nservicebus.recoverability.delayed`, `nservicebus.recoverability.error`, `nservicebus.outbox.duplicates`, and `nservicebus.envelope.unwrap_attempts`. A counter then exists in a metrics backend before its first real measurement, so it can be found and used in dashboards and alerts, and a counter that rarely fires, such as `nservicebus.recoverability.error`, reports 0 instead of no data.

The recorded 0 carries only the `nservicebus.queue` and `nservicebus.discriminator` tags. Real measurements carry more tags and form their own series. Histograms are not seeded, because a 0 would be a real observation, and `error.type` is not seeded. Send-only endpoints record nothing at startup. A `MeterProvider` that subscribes after the endpoint has started does not see the recorded 0.
#end-if

### Exporting metrics

How a backend stores metrics affects which data survives the export. The following sections describe settings that avoid losing data and limit cost.

#### Temporality

The OpenTelemetry .NET SDK exports metrics with cumulative temporality by default: every export reports a running total, and the backend derives increments from consecutive points. The first point of a new series has no predecessor, so some backends treat it as a baseline and discard it. For example, the first failure with a new `error.type` value is lost with the Amazon CloudWatch EMF exporter and with Datadog in cumulative mode, and the Prometheus `increase()` function undercounts it.

With delta temporality, every point reports only what happened during the export interval, so no point needs a baseline and nothing is discarded.

- **Amazon CloudWatch (EMF exporter) and Datadog:** use delta temporality. Datadog recommends it, and the CloudWatch EMF exporter does not convert cumulative histograms, so their count and sum would be reported as totals since the process started.
- **Azure Monitor:** the Azure Monitor exporter always uses delta temporality. No configuration is needed.
- **Prometheus:** keep cumulative temporality. Prometheus is built around cumulative counters.

Delta temporality is configured on the exporter, for example by setting the `OTEL_EXPORTER_OTLP_METRICS_TEMPORALITY_PREFERENCE` environment variable to `delta`, or in code:

```csharp
Sdk.CreateMeterProviderBuilder()
    .AddMeter("NServiceBus.*")
    .AddOtlpExporter((exporterOptions, metricReaderOptions) =>
        metricReaderOptions.TemporalityPreference = MetricReaderTemporalityPreference.Delta)
    .Build();
```

#### Histogram buckets

See [histogram bucket boundaries](#meters-histogram-bucket-boundaries) for the bucket boundaries of the duration histograms.

Bucket boundaries only matter on backends that keep the buckets, such as Prometheus-compatible backends and Datadog, where they determine the accuracy of percentiles. The Azure Monitor exporter and the Amazon CloudWatch EMF exporter reduce a histogram to its count, sum, minimum, and maximum.

Values above the highest boundary are counted in an overflow bucket. Datadog reports them at the highest boundary, so with the boundaries that NServiceBus specifies a critical time above 300 seconds appears as 300 seconds in percentiles. To use different boundaries, configure a view:

```csharp
Sdk.CreateMeterProviderBuilder()
    .AddMeter("NServiceBus.*")
    .AddView("nservicebus.messaging.critical_time", new ExplicitBucketHistogramConfiguration
    {
        Boundaries = [0.01, 0.1, 1, 10, 60, 300, 900, 3600]
    })
    .Build();
```

Views and the base2 exponential histogram aggregation take precedence over the boundaries that NServiceBus specifies.

#### Tag cardinality

Every unique combination of tag values creates a separate time series, and most backends bill or limit the number of series. Datadog bills each combination as a custom metric, and a histogram counts as five. Amazon CloudWatch creates a billed metric for each dimension combination. Azure Monitor limits the number of dimension values when dimensions are enabled for custom metrics.

The tags `nservicebus.message_type`, `nservicebus.message_handler_types`, `nservicebus.message_handler_type`, `nservicebus.saga_type`, and `nservicebus.enclosed_message_types` have one value per message, handler, or saga type. On endpoints that handle many message types, they create many series. To keep only some tags, configure a view:

```csharp
Sdk.CreateMeterProviderBuilder()
    .AddMeter("NServiceBus.*")
    .AddView("nservicebus.recoverability.error", new MetricStreamConfiguration
    {
        TagKeys = ["nservicebus.queue", "nservicebus.discriminator", "error.type"]
    })
    .Build();
```

#### Error rates

#if-version [10,11)
`nservicebus.messaging.failures` does not count attempts canceled because the endpoint is stopping. With the version 11 behavior, `nservicebus.messaging.processing_attempts` records them with `error.type` set to the type of the cancellation exception, for example `System.OperationCanceledException` or `System.Threading.Tasks.TaskCanceledException`.
#end-if
#if-version [11,)
`nservicebus.messaging.processing_attempts` records attempts canceled because the endpoint is stopping with `error.type` set to the type of the cancellation exception, for example `System.OperationCanceledException` or `System.Threading.Tasks.TaskCanceledException`.
#end-if

Every deployment or restart therefore records some canceled attempts. Exclude these values from error-rate queries and alerts that should report processing failures only. For example, in PromQL with the default name translation:

```text
sum by (nservicebus_queue) (rate(nservicebus_messaging_processing_attempts_total{error_type!="", error_type!~"System.OperationCanceledException|System.Threading.Tasks.TaskCanceledException"}[5m]))
/
sum by (nservicebus_queue) (rate(nservicebus_messaging_processing_attempts_total{error_type!~"System.OperationCanceledException|System.Threading.Tasks.TaskCanceledException"}[5m]))
```

The `error.type` tag does not show why an operation was canceled. A failure with one of these exception types that has another cause, for example a timeout of an HTTP call, is excluded too.

See the [OpenTelemetry samples](/samples/open-telemetry/) for instructions on how to send metric information to different tools.
