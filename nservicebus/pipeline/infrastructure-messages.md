---
title: Infrastructure messages
summary: How NServiceBus marks and handles messages that Particular Platform components send to an endpoint, and how custom behaviors should treat them
reviewed: 2026-12-17
component: Core
versions: '[10.0,)'
related:
 - nservicebus/messaging/headers
 - nservicebus/pipeline/manipulate-with-behaviors
 - nservicebus/pipeline/message-mutators
---

Particular Platform components, such as ServiceControl, can send messages to an endpoint that NServiceBus processes itself. These _infrastructure messages_ are not business messages. They are not meant for message handlers, they do not belong to a business process, and the logic of a custom behavior that assumes a business message usually does not apply to them.

Infrastructure messages carry the `NServiceBus.InfrastructureMessage` header with the value `true`. In version 10.3 and later, NServiceBus exposes this header as `Headers.InfrastructureMessage` and provides the `IsInfrastructureMessage()` extension method to check for it.

> [!NOTE]
> Infrastructure messages are different from [control messages](/nservicebus/messaging/headers.md#messaging-interaction-headers-nservicebus-controlmessage). Control messages carry the `NServiceBus.ControlMessage` header and have no body, for example subscription requests. Infrastructure messages have a body and are processed by NServiceBus components.

## How NServiceBus treats infrastructure messages

- Infrastructure messages are accepted only on a queue that NServiceBus reserves for them. A message with the `NServiceBus.InfrastructureMessage` header that arrives on any other queue is rejected as an unrecoverable failure. It is moved to the error queue without immediate or delayed retries and is not processed. The same applies to a message without the header that arrives on the reserved queue. Because of this rule, user code can rely on the header: a business message cannot use it to avoid the pipeline logic that applies to business messages.
- [Message mutators](/nservicebus/pipeline/message-mutators.md), both incoming transport message mutators and incoming logical message mutators, do not run for infrastructure messages.
- Infrastructure messages are processed by NServiceBus components. Message handlers written by users, including handlers for `object` or other base types, do not receive them.
- [Custom behaviors](/nservicebus/pipeline/manipulate-with-behaviors.md) run for infrastructure messages, because behaviors can be registered at any stage of the pipeline.
- The tracing span of the message has the `nservicebus.infrastructure_message` tag.

## Checking for an infrastructure message in a custom behavior

A custom behavior that assumes a business message, for example one that rejects messages without a tenant header, must not fail infrastructure messages. Call `IsInfrastructureMessage()` on the context of an incoming physical message or incoming logical message behavior and skip the business logic:

snippet: InfrastructureMessageBehavior

The check only reads the message headers, so it also works in behaviors on the incoming physical message stage, which run before the message is deserialized. Behaviors on the transport receive stage have no such extension method. They can read the `Headers.InfrastructureMessage` header from `context.Message.Headers` instead.
