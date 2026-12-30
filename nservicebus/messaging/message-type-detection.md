---
title: Message type detection
summary: Describes the rules for mapping a transport message to a message type
reviewed: 2026-12-08
component: Core
related:
- samples/consumer-driven-contracts
---

NServiceBus sets the [`NServiceBus.EnclosedMessageTypes` header](/nservicebus/messaging/headers.md#serialization-headers-nservicebus-enclosedmessagetypes) to the [AssemblyQualifiedName](https://learn.microsoft.com/en-us/dotnet/api/system.type.assemblyqualifiedname) of the emitted message type, followed by the assembly-qualified names of its base types and interfaces that are message types, when sending, publishing, or replying.

It is possible to change the enclosed message type header for all emitted messages by using a [behavior](/nservicebus/pipeline/manipulate-with-behaviors.md). The [consumer-driven contracts sample](/samples/consumer-driven-contracts) shows how to manipulate the header for outgoing messages.

To invoke the correct message handlers for incoming messages, NServiceBus must be able to map the incoming transport message to a [message type](/nservicebus/messaging/messages-events-commands.md).

The mapping rules are as follows:

1. If the message contains the [`NServiceBus.EnclosedMessageTypes` header](/nservicebus/messaging/headers.md#serialization-headers-nservicebus-enclosedmessagetypes), NServiceBus splits the header value on `;` and maps each type in it to a message type. Each type may be:
   - The [AssemblyQualifiedName](https://learn.microsoft.com/en-us/dotnet/api/system.type.assemblyqualifiedname) of the message type (with or without the public key token). If the name matches a registered message type, NServiceBus uses that type. Otherwise, when [dynamic type loading](/nservicebus/serialization/#security-dynamic-type-loading) is enabled, which is the default, NServiceBus loads the type with [`Type.GetType`](https://learn.microsoft.com/en-us/dotnet/api/system.type.gettype) and uses it if it matches the [message conventions](/nservicebus/messaging/conventions.md), even when nothing registered the type. When dynamic type loading is disabled, or the type cannot be loaded, NServiceBus compares the FullName part of the name with the registered message types and uses a registered type with the same FullName, even when that type is in a different assembly or assembly version.
   - The [FullName](https://learn.microsoft.com/en-us/dotnet/api/system.type.fullname) of the message type. NServiceBus maps it only to a registered message type with the same FullName, even when that type is in a different assembly.
1. If the header is missing, some serializers can optionally [infer the message type](/nservicebus/serialization/#security-message-type-inference) based on the message payload. Serializers that support message type inference:
   - [XML](/nservicebus/serialization/xml.md#inferring-message-type-from-root-node-name) via the root node name
   - [JSON.NET](/nservicebus/serialization/newtonsoft.md#inferring-message-type-from-type) via a custom `$type` property

partial: registered-types

> [!NOTE]
> Message type inference based on the message body content if the `NServiceBus.EnclosedMessageTypes` header is missing is only supported from NServiceBus version 7.4 or higher

## Custom type inference

A custom type inference behavior can be created when type inferences cannot be done using the incoming `NServiceBus.EnclosedMessageTypes` header and the serializer is not able to infer type information using the embedded message body.  The custom behavior needs to be executed in the `IncomingPhysicalMessageContext` stage. It can infer the message type by inspecting any message header of body data using custom logic and add the `NServiceBus.EnclosedMessageTypes` header with the custom resolved message type.
