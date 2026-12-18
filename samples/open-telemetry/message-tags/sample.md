---
title: Capturing message properties as OpenTelemetry span tags
summary: Shows how to use pipeline behaviors to capture specific values from message body properties and headers as tags on OpenTelemetry spans
reviewed: 2026-12-18
component: Core
related:
- nservicebus/operations/opentelemetry
---

This sample shows how to use pipeline behaviors to capture specific values from message body properties and message headers as tags on OpenTelemetry spans.

## Running the project

The code has one endpoint that sends messages to itself. Press <kbd>S</kbd> to place an order. When the endpoint processes the message, the `OrderId`, `CustomerId`, and `Priority` values show as tags on the `process` span in the console output.

## Why use behaviors

By default, NServiceBus does not capture message body content as span tags. Message payloads can contain sensitive or encrypted data, and full payloads as tags have a high cost. With pipeline behaviors, the endpoint author selects the values to expose, at the applicable pipeline stage.

> [!NOTE]
> Always make sure that `Activity.Current` is not `null` before the code adds tags, or use the null-conditional operator (`?.`). When no trace listeners are registered, `Activity.Current` is `null`.

## Code walkthrough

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

The behavior casts the message instance to the expected type. If the cast is successful, the behavior adds specific properties as tags to the current span. The tags show on the `process` span in the trace.

### Capturing header values

Headers are available before deserialization, at the `IIncomingPhysicalMessageContext` stage. The behavior reads a specific header by its name.

snippet: capture-header-tags

The sender sets the header on the outgoing message:

snippet: set-custom-header
