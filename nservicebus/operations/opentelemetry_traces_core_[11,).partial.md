### Trace sources

NServiceBus emits spans from three ActivitySources. Subscribe to the sources needed for the endpoint's observability requirements:

snippet: opentelemetry-enabletracing-all-sources

| Source | Spans |
|---|---|
| `NServiceBus.Core` | Pipeline spans (send, publish, process) |
| `NServiceBus.Core.Handler` | Handler invocation spans (one per handler per message) |
| `NServiceBus.Core.Recoverability` | Recoverability action spans (immediate retry, delayed retry, move to error, discard) |

The sources report version `1.0.0`.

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

The `SendTraceMode` option sets the default for all messages that the endpoint sends:

```csharp
var options = endpointConfiguration.Tracing();
options.SendTraceMode = TraceMode.StartNew;
```

The default value is `TraceMode.ContinueExisting`. Delayed messages have separate options, see [delayed messages](#traces-delayed-messages).

#### Publish operations

A span is emitted for each message published by an NServiceBus endpoint. When the message is processed by a subscriber, a process span is created as a child of the publish span.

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

The default trace behavior for publishes is to continue the existing trace: the process span of each subscriber is a child of the publish span. To override this for a specific event, use `PublishOptions`:

```csharp
var options = new PublishOptions();
options.StartNewTraceOnReceive();
await context.Publish(new MyEvent(), options);
```

This creates a new trace on each subscriber and links the publish and process spans:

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

The `PublishTraceMode` option sets the default for all events that the endpoint publishes:

```csharp
var options = endpointConfiguration.Tracing();
options.PublishTraceMode = TraceMode.StartNew;
```

The default value is `TraceMode.ContinueExisting`.

The per-message options `StartNewTraceOnReceive` and `ContinueExistingTraceOnReceive` take precedence over `SendTraceMode` and `PublishTraceMode`.

#### Transport SDK spans

Some transport SDKs, such as the Azure Service Bus, RabbitMQ, and Amazon SQS clients, emit their own spans for the native send and receive operations. When the endpoint subscribes to the SDK's ActivitySource, the SDK receive span is the ambient `Activity.Current` at the moment NServiceBus starts processing a message.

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

If no listener is subscribed to the SDK's ActivitySource, no SDK span exists. The process span is then created as described in the sections above.

See the [version 10 to 11 upgrade guide](/nservicebus/upgrades/10to11/#opentelemetry-process-span-parent-with-instrumented-transport-sdks) for the effect on each transport SDK and on sampling.

### Delayed messages

When a message is delayed - whether by explicit delay (`SendOptions.DelayDeliveryWith`), saga timeout, or delayed retry - a new linked trace is started at delivery time by default. This reflects that the receive operation happens at a different moment in time than the send or retry decision.

The trace behavior for each category of delayed message is configurable independently:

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

### Recoverability spans

When a message cannot be processed successfully, NServiceBus emits a recoverability span from the `NServiceBus.Core.Recoverability` ActivitySource. The span carries a `nservicebus.recoverability_action` tag indicating the outcome:

| Tag value | Meaning |
|---|---|
| `immediate_retry` | Message will be retried immediately |
| `delayed_retry` | Message will be retried after a delay |
| `move_to_error` | Message is moved to the error queue |
| `discard` | Message is discarded without further processing |

A recoverability span covers the recoverability decision and carrying out the action. It is created from the trace context of the incoming message, in the same way as the process span, so it is not a child of the process span. It links to the innermost span that failed. The exception is logged under the recoverability span, see [exception recording](#traces-exception-recording). To receive recoverability spans, subscribe to the `NServiceBus.Core.Recoverability` ActivitySource.

### Span names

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

### Context propagation

NServiceBus propagates the [W3C Trace Context](https://www.w3.org/TR/trace-context/) and [W3C Baggage](https://www.w3.org/TR/baggage/) headers between endpoints. It writes and reads the `traceparent`, `tracestate`, and `baggage` headers.

NServiceBus uses the built-in .NET `DistributedContextPropagator`:

- The `baggage` header has the W3C format with optional whitespace around the delimiters, for example `key1 = value1, key2 = value2`.
- Leading and trailing whitespace in a baggage value is not preserved.
- The `tracestate` value is validated against the W3C format, and content that does not conform is not propagated.

See the [version 10 to 11 upgrade guide](/nservicebus/upgrades/10to11/#opentelemetry-context-propagation) for the effect on systems that also have version 10 endpoints.

#### NServiceBus.TraceParent header

In addition to the W3C `traceparent` header, NServiceBus writes the context of the send or publish span to the `NServiceBus.TraceParent` header. Transport SDKs that emit their own spans overwrite `traceparent` on the message with the context of their native send span, and the NServiceBus-specific header keeps the NServiceBus send span reachable for the receiver. Receivers use `NServiceBus.TraceParent` when present and fall back to `traceparent`, so messages from endpoints that only write the W3C header continue the trace.

#### Which messages carry trace context

Only messages that flow through the outgoing pipeline - sends, publishes, replies, and delayed messages - receive the context of the current activity. Messages that NServiceBus forwards on behalf of a received message keep the trace headers of that message unchanged:

- Messages moved to the error queue
- Delayed retries
- Audit copies
- Messages forwarded with `IMessageProcessingContext.ForwardCurrentMessageTo`

This keeps the forwarded message correlated to its original sender instead of the span that happened to be active while it was forwarded. Control messages that NServiceBus sends outside the outgoing pipeline, such as message-driven subscribe and unsubscribe requests and ServiceControl retry acknowledgements, carry the current activity's context.

Custom `RecoverabilityAction` and `AuditAction` implementations that forward the received message get the same behavior: the headers are dispatched as they were received, so the trace stays intact without any additional work.

#### Trace state

The `tracestate` header carries vendor data about the trace, for example a sampling decision. NServiceBus sends the trace state of the current activity with a message and applies it to the process span on receive.

A message that starts a new trace, for example a delayed message, gets no trace state on the process span, because the value belongs to the trace that recorded it. The link to the span of the sender carries the trace state.

NServiceBus reads the trace state and the baggage of a message only when the message also carries NServiceBus trace context, that is a `NServiceBus.TraceParent` or a `traceparent` header.

#### Baggage

The `baggage` header carries key and value pairs of the application, for example a tenant identifier. NServiceBus sends the baggage of the current activity with a message and applies it to the process span on receive, on every transport. Baggage follows the message, so a message that starts a new trace keeps it.

Read baggage with `Activity.Current.GetBaggageItem` and set it with `Activity.Current.SetBaggage`. The `Baggage` API of the `OpenTelemetry.Api` package is a separate store that NServiceBus does not read or write.

> [!NOTE]
> Baggage travels with every message to every receiver, including subscribers, the audit queue and the error queue, and it is never removed along a conversation. Keep it to a few small values and do not put sensitive data in it. Other systems may drop baggage above the W3C limits of 64 members and 8,192 bytes.

### Span status

NServiceBus leaves the span status unset when an operation completes without an error, as the [OpenTelemetry trace API](https://opentelemetry.io/docs/specs/otel/trace/api/#set-status) asks instrumentation libraries to do. A status that a handler or a behavior sets on the span is kept.

NServiceBus sets the status of a failed span to `Error`.

### Failed spans and the error.type tag

When an operation fails, NServiceBus sets the status of every span the exception passes through to `Error`. For example, an exception thrown by a handler marks the handler span and the process span, and an exception from a send inside a handler also marks the send span.

NServiceBus also adds an `error.type` tag containing the fully qualified exception type name to each of these spans. The status and the tag are not exception details, so marking every span does not record the exception more than once.

### Exception recording

NServiceBus logs each exception. It does not record the exception details as an event on the failing span.

#### Logging

Every exception is logged once. When the log record is created and its severity depends on the scenario:

| Failure | Logged by | Log level |
|---|---|---|
| Processing an incoming message | The recoverability action that is carried out | `Info` for an immediate retry, `Warn` for a delayed retry, `Error` for a move to the error queue, `Info` for a discard |
| An operation on the message session, outside of message processing, such as a send or publish | The operation | `Warn` |
| Recoverability logic execution | The [critical error](/nservicebus/hosting/critical-errors.md) | `Fatal` |

A failure while processing a message is not logged where the exception is thrown because, at that point, it is not yet known whether the message will be retried or moved to the error queue.

Including trace information in the log entries enables correlating failing spans with exception details if a telemetry backend supports such functionality.

#### Exception details in the trace

NServiceBus does not add an `exception` event to a span. The failed spans have the `Error` status and the `error.type` tag only. The exception details - the type, message, and stack trace - are in the log record, as the [OpenTelemetry semantic conventions for exceptions](https://opentelemetry.io/docs/specs/semconv/exceptions/exceptions-logs/) define. The `OTEL_SEMCONV_EXCEPTION_SIGNAL_OPT_IN` environment variable has no effect.

### Startup diagnostics

NServiceBus writes the effective instrumentation options to the `OpenTelemetry` section of the [startup diagnostics](/nservicebus/hosting/startup-diagnostics.md) file. Use this section to verify the trace modes of an endpoint.

```json
"OpenTelemetry": {
  "SendTraceMode": "ContinueExisting",
  "PublishTraceMode": "ContinueExisting",
  "Recoverability": {
    "DelayedRetryTraceMode": "StartNew"
  },
  "DelayedDelivery": {
    "SendOperationTraceMode": "StartNew",
    "SagaTimeoutTraceMode": "StartNew"
  }
}
```

The example shows the default values.

See the [OpenTelemetry samples](/samples/open-telemetry/) for instructions on how to send trace information to different tools.
