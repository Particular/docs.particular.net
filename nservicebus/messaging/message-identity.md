---
title: Message Identity
reviewed: 2026-08-10
component: Core
---


Each message dispatched from an [Endpoint](/nservicebus/endpoints/) has a globally unique identity. NServiceBus generates and stores this value in the [`NServiceBus.MessageId` header](/nservicebus/messaging/headers.md#messaging-interaction-headers-nservicebus-messageid).

Many features take advantage of message identity. For example, the [Outbox](/nservicebus/outbox) uses message identity to deduplicate messages and [recoverability](/nservicebus/recoverability/) uses message identity to keep track of how many times the endpoint has tried to process a message.

> [!NOTE]
> The identity belongs to the dispatched message, so it is the same at every endpoint that processes the message. For example, the message identity of a published event will always be the same for all subscribers. In cases where an identity that is unique per processing endpoint is required, combine the message identity with the name of the [logical endpoint](/nservicebus/endpoints/#logical-endpoints) that handled the message. The [Outbox](/nservicebus/outbox/#message-identity) does this with the name of its own endpoint. ServiceControl does this for audited messages with the [`NServiceBus.ProcessingEndpoint` header](/nservicebus/messaging/headers.md#audit-headers-nservicebus-processingendpoint), which the handling endpoint sets.

## Specifying message identity

Message identity can be explicitly specified, overriding the default identity provided by NServiceBus.

> [!WARNING]
> It is important that the strategy used to generate message identities results in globally unique identifiers. If two messages ever have the same identity then some features will treat them as the same message. This will cause errors which are difficult to diagnose.

Specify message identity using the `SendOptions` class.

snippet: MessageId-SendOptions
