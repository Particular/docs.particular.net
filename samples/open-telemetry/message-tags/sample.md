---
title: Capturing message properties as OpenTelemetry span tags
summary: Shows how to use pipeline behaviors to capture specific values from message body properties and headers as tags on OpenTelemetry spans
reviewed: 2026-12-18
component: Core
related:
- nservicebus/operations/opentelemetry
---

This sample shows how to use pipeline behaviors to:

- Add values from the message body as tags on the process span
- Add the value of a message header as a tag on the process span

```mermaid
graph LR
    M[Incoming message] --> P["Physical message stage<br/>(headers)"]
    P --> L["Logical message stage<br/>(deserialized message)"]
    L --> H[Message handler]
    P -.->|sample.order.priority| S([Process span])
    L -.->|sample.order.id<br/>sample.order.customer-id| S
```

## Running the sample

1. Start the endpoint. The endpoint sends messages to itself.
2. Press <kbd>S</kbd> to place an order.
3. Find the process span in the console output. Its tags include the `OrderId`, `CustomerId`, and `Priority` values of the order.

## Code walk-through

### Why use behaviors

By default, NServiceBus does not capture message body content as span tags. Message payloads can contain sensitive or encrypted data, and full payloads as tags have a high cost. With pipeline behaviors, the endpoint author selects the values to expose, at the applicable pipeline stage.

> [!NOTE]
> Always make sure that `Activity.Current` is not `null` before the code adds tags, or use the null-conditional operator (`?.`). When no trace listeners are registered, `Activity.Current` is `null`.

### Global configuration

partial: enableotel

The sample configures OpenTelemetry to export traces to the console.

snippet: open-telemetry-config

### Registering behaviors

The endpoint configuration registers both behaviors:

snippet: register-behaviors

### Capturing message body properties

Message body properties are available only after deserialization. The behavior runs at the `IIncomingLogicalMessageContext` stage. At this stage, `context.Message.Instance` gives access to the deserialized message instance.

snippet: capture-message-property-tags

The behavior casts the message instance to the expected type. If the cast is successful, the behavior adds specific properties as tags to the current span. The tags show on the process span in the trace.

### Capturing header values

Headers are available before deserialization, at the `IIncomingPhysicalMessageContext` stage. The behavior reads a specific header by its name.

snippet: capture-header-tags

The sender sets the header on the outgoing message:

snippet: set-custom-header
