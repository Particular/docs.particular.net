### Version 11 behavior opt-in

Version 11 changes what the OpenTelemetry instrumentation of NServiceBus emits. Version 10 has two behaviors:

- **Default behavior**: NServiceBus emits the span names, span tags, baggage format, and meter that monitoring configuration for earlier versions expects. No configuration is required.
- **Version 11 behavior**: NServiceBus emits what version 11 emits. It is available in version 10.3 and later, and an endpoint must opt in. This lets an endpoint adopt the version 11 telemetry before it upgrades.

Where the two behaviors differ, the sections on this page describe the default behavior first and the version 11 behavior second.

To opt in to the version 11 behavior, set the following AppContext switch before the endpoint starts:

snippet: opentelemetry-v11-behavior-switch

The switch can also be set without code, in the project file:

```xml
<ItemGroup>
  <RuntimeHostConfigurationOption Include="NServiceBus.Core.OpenTelemetry.UseV11Behavior" Value="true" />
</ItemGroup>
```

The switch is read once, before the endpoint starts, and applies to the whole process. Two endpoints in the same process cannot use different behaviors.

The switch changes all of the following together:

| | Default behavior | Version 11 behavior |
|---|---|---|
| Handler span source | `NServiceBus.Core` | `NServiceBus.Core.Handler` |
| ActivitySource version | `0.1.0` | `1.0.0` |
| Parent of the process span under an instrumented transport SDK | NServiceBus send span | SDK receive span, with a link to the send span |
| Span names | Generic, for example `process message` | Operation and target, for example `process orders` |
| Trace context and baggage propagation | Custom propagator | `System.Diagnostics.DistributedContextPropagator` |
| `Start dispatching` and `Finished dispatching` span events | Emitted | Not emitted |
| Span status on success | `Ok` | `Unset` |
| `otel.status_code` and `otel.status_description` span tags | Emitted on failures | Not emitted |
| `exception` span event | Emitted on failures, unless turned off | Not emitted |
| Outbox deduplication span tag | `nservicebus.outbox.deduplicate-message` | `nservicebus.outbox.deduplicated_message` |
| `nservicebus.event_types` and `nservicebus.enclosed_message_types` span tags | Delimited string | Array of type names |
| Meter name and version | `NServiceBus.Core.Pipeline.Incoming`, `0.4.0` | `NServiceBus.Core`, `1.0.0` |
| Metric instruments and tags | See [Meter name and version](#meters-meter-name-and-version) | See [Meter name and version](#meters-meter-name-and-version) |

> [!WARNING]
> The switch changes what an OpenTelemetry consumer sees. Dashboards, alerts, and queries that match on span names, on a span status of `Ok`, on the meter name, on the `execution.result` metric tag, or on the span tags above must be updated. A `MeterProvider` must subscribe to the meter name that matches the behavior, or use a wildcard, as described under [Meter name and version](#meters-meter-name-and-version). The baggage wire format changes as well, which affects endpoints that exchange baggage with endpoints that use the default behavior. Read the [version 10 to 11 upgrade guide](/nservicebus/upgrades/10to11/) before the switch is set.

In version 11, the version 11 behavior is the only behavior, and the switch is removed.

### Trace sources

NServiceBus emits spans from up to three ActivitySources. Subscribe to the sources needed for the endpoint's observability requirements. A subscription to all three sources works for both behaviors:

snippet: opentelemetry-enabletracing-all-sources

#### Default behavior

| Source | Spans |
|---|---|
| `NServiceBus.Core` | Pipeline spans (send, publish, process) and handler invocation spans (one per handler per message) |
| `NServiceBus.Core.Handler` | None |
| `NServiceBus.Core.Recoverability` | Recoverability action spans (immediate retry, delayed retry, move to error, discard). Available in version 10.3 and later. |

The sources report version `0.1.0`.

#### Version 11 behavior

| Source | Spans |
|---|---|
| `NServiceBus.Core` | Pipeline spans (send, publish, process) |
| `NServiceBus.Core.Handler` | Handler invocation spans (one per handler per message) |
| `NServiceBus.Core.Recoverability` | Recoverability action spans (immediate retry, delayed retry, move to error, discard) |

The sources report version `1.0.0`. Use the version to tell the two sets of span names and tags apart.

A tracer that subscribes to `NServiceBus.Core` without `NServiceBus.Core.Handler` receives no handler spans. `Activity.Current` inside a handler is then the process span. This gives a flattened trace view, where handler work appears directly on the process span.

A tracer that subscribes to `NServiceBus.Core.Handler` without `NServiceBus.Core` receives no spans, because NServiceBus starts a handler span only inside a process span.

### Span relationships

#### Send operations

A span is emitted for each message sent by an NServiceBus endpoint. When the message is received, a receive span is created as a child to the send span.

```mermaid
flowchart LR;
  subgraph SENDER
  direction TB
   NSBM1[NServiceBus Send span]
  end
  subgraph RECEIVER
  direction TB
  PRM1[NServiceBus Process span]

  end
  NSBM1--child--> PRM1
```

The default trace behavior for sends is to continue the existing trace: the receiver span is a child of the sender span. To override this for a specific message, use `SendOptions`:

snippet: opentelemetry-sendoptions-start-new-trace

This creates a new trace on the receiver and links the send and receive spans:

```mermaid
flowchart LR;
  subgraph SENDER
  direction TB
   NSBM1[NServiceBus Send span]
  end
  subgraph RECEIVER
  direction TB
  PRM1[NServiceBus Receive span]

  end
  NSBM1-. link .-PRM1;
```

In version 10.3 and later, the `SendTraceMode` option sets the default for all messages that the endpoint sends:

```csharp
var options = endpointConfiguration.Tracing();
options.SendTraceMode = TraceMode.StartNew;
```

The default value is `TraceMode.ContinueExisting`. Delayed messages have separate options, see [delayed messages](#traces-delayed-messages).

#### Publish operations

A span is emitted for each message published by an NServiceBus endpoint. When the message is processed by a subscriber, a process span is created in a new trace, which is linked to the publish span.


```mermaid
flowchart LR;
  subgraph PRODUCER
  direction TB
   NSBM1[NServiceBus Publish span]
  end
  subgraph CONSUMER
  direction TB
  PRM1[NServiceBus Process span]

  end
  NSBM1-. link .-PRM1;
```

The default trace behavior for publishes is to start a new linked trace on each subscriber. The version 11 behavior switch does not change this. To override this for a specific event, use `PublishOptions`:

snippet: opentelemetry-publishoptions-continue-trace

This continues the publisher's trace in the subscriber:

```mermaid
flowchart LR;
  subgraph PRODUCER
  direction TB
   NSBM1[NServiceBus Publish span]
  end
  subgraph CONSUMER
  direction TB
  PRM1[NServiceBus Process span]

  end
  NSBM1--child--> PRM1
```

In version 10.3 and later, the `PublishTraceMode` option sets the default for all events that the endpoint publishes:

```csharp
var options = endpointConfiguration.Tracing();
options.PublishTraceMode = TraceMode.ContinueExisting;
```

The default value is `TraceMode.StartNew`. Version 11 changes the default value to `TraceMode.ContinueExisting`, see the [version 10 to 11 upgrade guide](/nservicebus/upgrades/10to11/#opentelemetry-published-events-continue-the-trace).

The per-message options `StartNewTraceOnReceive` and `ContinueExistingTraceOnReceive` take precedence over `SendTraceMode` and `PublishTraceMode`. These options are the same for both behaviors.

#### Transport SDK spans

Some transport SDKs, such as the Azure Service Bus, RabbitMQ, and Amazon SQS clients, emit their own spans for the native send and receive operations. When the endpoint subscribes to the SDK's ActivitySource, the SDK receive span is the ambient `Activity.Current` at the moment NServiceBus starts processing a message.

If no listener is subscribed to the SDK's ActivitySource, no SDK span exists. The process span is then created as described in the sections above, for both behaviors.

##### Default behavior

The NServiceBus process span is a child of the NServiceBus send span. The SDK receive span is not the parent of the process span:

```mermaid
flowchart LR;
  subgraph SENDER
  direction TB
   NSBM1[NServiceBus Send span]
  end
  subgraph RECEIVER
  direction TB
  SDK1[Transport SDK Receive span]
  PRM1[NServiceBus Process span]
  end
  NSBM1--child--> PRM1
```

##### Version 11 behavior

The NServiceBus process span is a child of the SDK receive span, with a link back to the NServiceBus send span:

```mermaid
flowchart LR;
  subgraph SENDER
  direction TB
   NSBM1[NServiceBus Send span]
  end
  subgraph RECEIVER
  direction TB
  SDK1[Transport SDK Receive span]
  PRM1[NServiceBus Process span]
  end
  SDK1--child--> PRM1
  NSBM1-. link .-PRM1;
```

See the [version 10 to 11 upgrade guide](/nservicebus/upgrades/10to11/#opentelemetry-process-span-parent-with-instrumented-transport-sdks) for the effect on each transport SDK and on sampling.

### Delayed messages

When a message is delayed - whether by explicit delay (`SendOptions.DelayDeliveryWith`), saga timeout, or delayed retry - a new linked trace is started at delivery time by default. This reflects that the receive operation happens at a different moment in time than the send or retry decision.

In version 10.3 and later, the trace behavior for each category of delayed message is configurable independently:

```csharp
var options = endpointConfiguration.Tracing();
// Default for all three is StartNew (new linked trace at delivery time).
// Set to ContinueExisting to continue the originating trace instead.
options.DelayedDelivery.SendOperationTraceMode = TraceMode.ContinueExisting;
options.DelayedDelivery.SagaTimeoutTraceMode = TraceMode.ContinueExisting;
options.Recoverability.DelayedRetryTraceMode = TraceMode.ContinueExisting;
```

| Option | Default | Applies to |
|---|---|---|
| `DelayedDelivery.SendOperationTraceMode` | `StartNew` | `SendOptions.DelayDeliveryWith` / `DoNotDeliverBefore` |
| `DelayedDelivery.SagaTimeoutTraceMode` | `StartNew` | Saga timeouts (`Saga.RequestTimeout`) |
| `Recoverability.DelayedRetryTraceMode` | `StartNew` | Delayed retries driven by recoverability policy |

These options and their defaults are the same for both behaviors.

### Recoverability spans

In version 10.3 and later, when a message cannot be processed successfully, NServiceBus emits a recoverability span from the `NServiceBus.Core.Recoverability` ActivitySource. Both behaviors emit this span. The span carries a `nservicebus.recoverability_action` tag indicating the outcome:

| Tag value | Meaning |
|---|---|
| `immediate_retry` | Message will be retried immediately |
| `delayed_retry` | Message will be retried after a delay |
| `move_to_error` | Message is moved to the error queue |
| `discard` | Message is discarded without further processing |

A recoverability span covers the recoverability decision and carrying out the action. It is created from the trace context of the incoming message, in the same way as the process span, so it is not a child of the process span. It links to the innermost span that failed. The exception is logged under the recoverability span, see [exception recording](#traces-exception-recording). To receive recoverability spans, subscribe to the `NServiceBus.Core.Recoverability` ActivitySource.

### Span names

#### Default behavior

NServiceBus uses generic operation names for spans:

| Operation | Span name |
|---|---|
| Process | `process message` |
| Send | `send message` |
| Publish | `publish event` |
| Reply | `reply` |
| Subscribe | `subscribe event` |
| Unsubscribe | `unsubscribe event` |
| Immediate retry | `immediate retry` |
| Delayed retry | `delayed retry` |
| Move to error | `move to error` |
| Discard | `discard` |

#### Version 11 behavior

The span names follow the OpenTelemetry messaging semantic convention format `{operation} {target}`. The target is the queue for receive and recoverability spans, and the message type name for outgoing spans. Send and reply spans also name the destination queue:

| Operation | Span name |
|---|---|
| Process | `process {receiveAddress}` |
| Send | `send {MessageType} to {destination}` |
| Publish | `publish {EventType}` |
| Reply | `reply {MessageType} to {destination}` |
| Subscribe | `subscribe {EventType}` |
| Unsubscribe | `unsubscribe {EventType}` |
| Immediate retry | `immediate retry {receiveAddress}` |
| Delayed retry | `delayed retry {receiveAddress}` |
| Move to error | `move to {errorQueue}` |
| Discard | `discard` |

A subscribe span for several event types lists the type names separated by spaces. Message type names are short names, not full type names. A send or reply span name includes the destination only when the message is routed to exactly one destination. See the [version 10 to 11 upgrade guide](/nservicebus/upgrades/10to11/#opentelemetry-span-names) for details.

### Dispatching events

When outgoing messages are dispatched during message processing, the span events on the incoming pipeline span depend on the behavior:

- **Default behavior**: NServiceBus adds two span events to the incoming pipeline span. `"Start dispatching"` is emitted before dispatch and includes a `message-count` event tag. `"Finished dispatching"` is emitted after dispatch completes.
- **Version 11 behavior**: NServiceBus does not add these events. There is no option to keep them.

### Context propagation

NServiceBus propagates the [W3C Trace Context](https://www.w3.org/TR/trace-context/) and [W3C Baggage](https://www.w3.org/TR/baggage/) headers between endpoints. Both behaviors write and read the `traceparent`, `tracestate`, and `baggage` headers, so a trace continues between endpoints that use different behaviors.

#### Default behavior

NServiceBus uses a custom propagator:

- The `baggage` header has a compact format without optional whitespace, for example `key1=value1,key2=value2`.
- Leading and trailing whitespace in a baggage value is percent-encoded and preserved.
- The `tracestate` value is copied to outgoing messages without validation.

#### Version 11 behavior

NServiceBus uses the built-in .NET `DistributedContextPropagator`:

- The `baggage` header has the W3C format with optional whitespace around the delimiters, for example `key1 = value1, key2 = value2`.
- Leading and trailing whitespace in a baggage value is not preserved.
- The `tracestate` value is validated against the W3C format, and content that does not conform is not propagated.

> [!WARNING]
> An endpoint with the default behavior that receives baggage from an endpoint with the version 11 behavior reads every baggage value with a leading space. Set the switch on receivers before senders. See the [version 10 to 11 upgrade guide](/nservicebus/upgrades/10to11/#opentelemetry-context-propagation) for the serialization details.

#### NServiceBus.TraceParent header

In version 10.3 and later, in addition to the W3C `traceparent` header, NServiceBus writes the context of the send or publish span to the `NServiceBus.TraceParent` header. Both behaviors write and read this header. Transport SDKs that emit their own spans overwrite `traceparent` on the message with the context of their native send span, and the NServiceBus-specific header keeps the NServiceBus send span reachable for the receiver. Receivers use `NServiceBus.TraceParent` when present and fall back to `traceparent`, so messages from endpoints on versions that only write the W3C header continue the trace as before.

#### Which messages carry trace context

In version 10.3 and later, only messages that flow through the outgoing pipeline - sends, publishes, replies, and delayed messages - receive the context of the current activity. This applies to both behaviors. Messages that NServiceBus forwards on behalf of a received message keep the trace headers of that message unchanged:

- Messages moved to the error queue
- Delayed retries
- Audit copies
- Messages forwarded with `IMessageProcessingContext.ForwardCurrentMessageTo`

This keeps the forwarded message correlated to its original sender instead of the span that happened to be active while it was forwarded. Earlier versions can overwrite the trace headers of a forwarded message with the context of the activity that is current at that moment. Control messages that NServiceBus sends outside the outgoing pipeline, such as message-driven subscribe and unsubscribe requests and ServiceControl retry acknowledgements, carry the current activity's context.

Custom `RecoverabilityAction` and `AuditAction` implementations that forward the received message get the same behavior: the headers are dispatched as they were received, so the trace stays intact without any additional work.

#### Trace state

The `tracestate` header carries vendor data about the trace, for example a sampling decision. NServiceBus sends the trace state of the current activity with a message and applies it to the process span on receive.

In version 10.3 and later, a message that starts a new trace, for example a delayed message or a published event, gets no trace state on the process span, because the value belongs to the trace that recorded it. Earlier versions apply the trace state to the process span of a new trace too. With the version 11 behavior, the link to the span of the sender carries the trace state.

In version 10.3 and later, NServiceBus reads the trace state and the baggage of a message only when the message also carries NServiceBus trace context, that is a `NServiceBus.TraceParent` or a `traceparent` header. Earlier versions read them from every message.

#### Baggage

The `baggage` header carries key and value pairs of the application, for example a tenant identifier. NServiceBus sends the baggage of the current activity with a message and applies it to the process span on receive, on every transport. Baggage follows the message, so a message that starts a new trace keeps it.

Read baggage with `Activity.Current.GetBaggageItem` and set it with `Activity.Current.SetBaggage`. The `Baggage` API of the `OpenTelemetry.Api` package is a separate store that NServiceBus does not read or write.

> [!NOTE]
> Baggage travels with every message to every receiver, including subscribers, the audit queue and the error queue, and it is never removed along a conversation. Keep it to a few small values and do not put sensitive data in it. Other systems may drop baggage above the W3C limits of 64 members and 8,192 bytes.

### Span status

The status of a span for an operation that completes without an error depends on the behavior:

- **Default behavior**: NServiceBus sets the span status to `Ok`.
- **Version 11 behavior**: NServiceBus leaves the span status unset, as the [OpenTelemetry trace API](https://opentelemetry.io/docs/specs/otel/trace/api/#set-status) asks instrumentation libraries to do. A status that a handler or a behavior sets on the span is kept.

Both behaviors set the status of a failed span to `Error`.

### Failed spans and the error.type tag

When an operation fails, NServiceBus sets the status of every span the exception passes through to `Error`. For example, an exception thrown by a handler marks the handler span and the process span, and an exception from a send inside a handler also marks the send span.

In version 10.3 and later, NServiceBus also adds an `error.type` tag containing the fully qualified exception type name to each of these spans. Both behaviors add this tag. The status and the tag are not exception details, so marking every span does not record the exception more than once.

The other tags on a failed span depend on the behavior:

- **Default behavior**: NServiceBus also adds the `otel.status_code` tag with the value `ERROR` and the `otel.status_description` tag with the exception message.
- **Version 11 behavior**: NServiceBus does not add the `otel.status_code` and `otel.status_description` tags. The span status carries the same information.

### Exception recording

NServiceBus logs each exception. Whether it also records the exception details as an event on the failing span depends on the behavior.

#### Logging

Every exception is logged once. When the log record is created and its severity depends on the scenario:

| Failure | Logged by | Log level |
|---|---|---|
| Processing an incoming message | The recoverability action that is carried out | `Info` for an immediate retry, `Warn` for a delayed retry, `Error` for a move to the error queue, `Info` for a discard |
| An operation on the message session, outside of message processing, such as a send or publish | The operation, in version 10.3 and later | `Warn` |
| Recoverability logic execution | The [critical error](/nservicebus/hosting/critical-errors.md) | `Fatal` |

A failure while processing a message is not logged where the exception is thrown because, at that point, it is not yet known whether the message will be retried or moved to the error queue.

Including trace information in the log entries enables correlating failing spans with exception details if a telemetry backend supports such functionality. Logging is the same for both behaviors.

#### Exception details in the trace

> [!NOTE]
> The [OpenTelemetry semantic conventions for exceptions](https://opentelemetry.io/docs/specs/semconv/exceptions/exceptions-logs/) are moving exception details from span events to log records. NServiceBus follows this transition. In version 11, exception details are recorded only in the log. See the [version 10 to 11 upgrade guide](/nservicebus/upgrades/10to11/).

##### Default behavior

NServiceBus adds an `exception` event with the `exception.type`, `exception.message`, `exception.stacktrace`, and `exception.escaped` attributes to the failed span. In version 10.3 and later, the event is added once, on the innermost span the exception passed through. Earlier versions add the event to every span the exception passes through.

In version 10.3 and later, the [`OTEL_SEMCONV_EXCEPTION_SIGNAL_OPT_IN`](https://opentelemetry.io/docs/specs/semconv/exceptions/exceptions-logs/) environment variable sets the exception recording mode. The variable is part of the standard OpenTelemetry transition mechanism from span events to log records. There is no API to set the mode in code. Operators can change the mode per environment through deployment configuration, without a code change.

| Environment variable value | Mode | Exception details in the trace |
|---|---|---|
| Not set | `SpanAndLogs` | The `exception` event |
| `logs` | `Logs` | None. The failed spans have the `Error` status and the `error.type` tag only |
| `logs/dup` | `SpanAndLogs` | The `exception` event |

Any other value is ignored without a warning, and the `SpanAndLogs` mode is used.

`Logs` mode avoids storing the exception details twice. It is a good fit when log aggregation is the primary tool for investigating failures, or when span event storage is expensive or not supported by the observability backend. The mode does not affect logging.

##### Version 11 behavior

NServiceBus does not add an `exception` event. The mode is always `Logs`, and the environment variable has no effect. The failed spans have the `Error` status and the `error.type` tag only.

### Startup diagnostics

In version 10.3 and later, NServiceBus writes the effective instrumentation options to the `OpenTelemetry` section of the [startup diagnostics](/nservicebus/hosting/startup-diagnostics.md) file. Use this section to verify the trace modes, the exception recording mode, and the behavior of an endpoint.

```json
"OpenTelemetry": {
  "SendTraceMode": "ContinueExisting",
  "PublishTraceMode": "StartNew",
  "ExceptionRecordingMode": "SpanAndLogs",
  "Recoverability": {
    "DelayedRetryTraceMode": "StartNew"
  },
  "DelayedDelivery": {
    "SendOperationTraceMode": "StartNew",
    "SagaTimeoutTraceMode": "StartNew"
  },
  "UseV11Behavior": false
}
```

The example shows the default values. With the version 11 behavior, `UseV11Behavior` is `true` and `ExceptionRecordingMode` is `Logs`.

See the [OpenTelemetry samples](/samples/open-telemetry/) for instructions on how to send trace information to different tools.
