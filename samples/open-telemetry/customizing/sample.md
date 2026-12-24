---
title: Customizing OpenTelemetry tracing
summary: Shows how to add data to existing OpenTelemetry traces
reviewed: 2026-12-18
component: Core
related:
- nservicebus/operations/opentelemetry
---

This sample shows how to:

- Start a custom activity (span) in a message handler
- Add tags to the spans of NServiceBus from a message handler
- Add tags to the spans of NServiceBus from pipeline behaviors

```mermaid
graph LR
    A["Send<br/>CreateOrder<br/>(custom tag)"] --> B["Process<br/>CreateOrder"]
    B --> C["Invoke<br/>CreateOrderHandler"]
    C --> D["Billing Order<br/>(custom activity)"]
    D --> E["Send<br/>BillOrder<br/>(custom tag)"]
    D --> F["Send<br/>ShipOrder<br/>(custom tag)"]
    F --> G["Process<br/>ShipOrder"]
    G --> H["Invoke<br/>ShipOrderHandler<br/>(custom tag)"]
```

## Running the sample

1. Start the endpoint. The endpoint sends messages to itself.
2. Press <kbd>O</kbd> to send a `CreateOrder` message with a random `OrderId`. The handler of this message sends two more messages: `BillOrder` and `ShipOrder`.
3. Press <kbd>F</kbd> to send a `CreateOrder` message that fails. The handler throws a custom business exception, and NServiceBus retries the message.
4. Examine the trace data in the console. Some of the trace data comes from NServiceBus, and some comes from the custom code in the sample.

## Code walk-through

### Global configuration

partial: enableotel

The sample configures OpenTelemetry to export all traces to the console. The configuration includes the `NServiceBus.*` sources of NServiceBus and the custom activity source of the sample.

snippet: open-telemetry-config

### Custom activities

The sample includes a custom activity source.

snippet: custom-activity-source

The handler for `CreateOrder` starts a custom activity around the billing section.

snippet: custom-activity-in-handler

The custom activity automatically becomes a child of the invoke handler activity that NServiceBus creates. The custom activity stays active until the handler method returns. As a result, it is the parent of both NServiceBus send message activities, as the diagram at the top of this page shows.

### Adding tags

> [!NOTE]
> `Activity.Current` can be `null` if no trace listeners are configured. Always make sure that the value is not `null` before a call to a method of an `Activity` instance, or use the null-conditional operator (`?.`).

The handler for `ShipOrder` adds a tag to the ambient activity. In the sample, the ambient activity is the invoke handler activity of NServiceBus.

snippet: add-tags-from-handler

A behavior in the outgoing pipeline adds the message size as a tag to all outgoing message activities.

snippet: add-tags-from-outgoing-behavior

partial: handler-behavior
