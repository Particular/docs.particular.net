---
title: Customizing OpenTelemetry tracing
summary: Shows how to add data to existing OpenTelemetry traces
reviewed: 2026-12-18
component: Core
related:
- nservicebus/operations/opentelemetry
---

This sample shows different ways to extend the OpenTelemetry activities of NServiceBus.

## Running the project

The code has one endpoint project. The endpoint sends messages to itself.

Press <kbd>O</kbd> to send a `CreateOrder` message with a random `OrderId`. The handler of this message sends two more messages: `BillOrder` and `ShipOrder`.

Press <kbd>F</kbd> to send a `CreateOrder` message that fails. The handler throws a custom business exception, and NServiceBus retries the message.

The sample exports trace data to the console when it sends and processes the messages. Some of the trace data comes from NServiceBus, and some comes from custom code in the sample.

## Code walkthrough

### Global configuration

partial: enableotel

The sample configures OpenTelemetry to export all traces to the console. The configuration includes the `NServiceBus.*` sources of NServiceBus and the custom activity source of the sample.

snippet: open-telemetry-config

### Custom activities

The sample includes a custom activity source.

snippet: custom-activity-source

The handler for `CreateOrder` starts a custom activity around the billing section.

snippet: custom-activity-in-handler

The custom activity automatically becomes a child of the invoke handler activity that NServiceBus creates. The custom activity stays active until the handler method returns. As a result, it is the parent of both NServiceBus send message activities.

```text
Send CreateOrder
  Process CreateOrder
    Invoke CreateOrderHandler
      Billing Order <-- Custom activity
        Send BillOrder
        Send ShipOrder
```

### Adding tags

> [!NOTE]
> `Activity.Current` can be `null` if no trace listeners are configured. Always make sure that the value is not `null` before a call to a method of an `Activity` instance, or use the null-conditional operator (`?.`).

The handler for `ShipOrder` adds tags to the ambient activity.

snippet: add-tags-from-handler

In the sample, the NServiceBus invoke handler activity gets these tags.

```text
Send ShipOrder
  Process ShipOrder
    Invoke ShipOrderHandler <-- Custom tag gets added here
```

A behavior in the outgoing pipeline adds the message size as a tag to all outgoing message activities.

snippet: add-tags-from-outgoing-behavior

partial: handler-behavior
