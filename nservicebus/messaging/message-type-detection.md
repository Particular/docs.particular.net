---
title: Message type detection
summary: Describes the rules for mapping a transport message to a message type
reviewed: 2026-12-17
component: Core
related:
- samples/consumer-driven-contracts
---

When sending, publishing, or replying, NServiceBus writes the assembly-qualified name of the message type to the [`NServiceBus.EnclosedMessageTypes` header](/nservicebus/messaging/headers.md#serialization-headers-nservicebus-enclosedmessagetypes). The header can also include the names of base classes and interfaces that qualify as message types.

It is possible to change the enclosed message type header for all emitted messages by using a [behavior](/nservicebus/pipeline/manipulate-with-behaviors.md). The [consumer-driven contracts sample](/samples/consumer-driven-contracts) shows how to manipulate the header for outgoing messages.

To invoke the correct message handlers for incoming messages, NServiceBus must be able to map the incoming transport message to a [message type](/nservicebus/messaging/messages-events-commands.md).

Disabling [assembly scanning](/nservicebus/hosting/assembly-scanning.md) does not by itself disable [dynamic type loading](/nservicebus/serialization/index.md#security-dynamic-type-loading). Scanning discovers message types at startup. Dynamic type loading lets NServiceBus resolve an unfamiliar type when a message arrives.

The mapping rules are as follows:

1. If the header is present, NServiceBus resolves each entry separately:
   - NServiceBus checks its cache first. Registering a message type adds its [assembly-qualified name](https://learn.microsoft.com/en-us/dotnet/api/system.type.assemblyqualifiedname) to the cache.
   - On a cache miss, NServiceBus asks .NET to load the type by name if dynamic type loading is allowed. If the type meets the endpoint's message conventions, NServiceBus registers it for subsequent messages.
   - If loading is disabled or .NET cannot find the type, NServiceBus compares the [full type name](https://learn.microsoft.com/en-us/dotnet/api/system.type.fullname) against registered message types, ignoring the assembly name and version. This fallback also applies when the entry contains only the full type name. It does not search every type in every loaded assembly.
1. If the header is missing, some serializers can optionally [infer the message type](/nservicebus/serialization/#security-message-type-inference) based on the message payload. Serializers that support message type inference:
   - [XML](/nservicebus/serialization/xml.md#inferring-message-type-from-root-node-name) via the root node name
   - [JSON.NET](/nservicebus/serialization/newtonsoft.md#inferring-message-type-from-type) via a custom `$type` property

> [!NOTE]
> Message type inference based on the message body content if the `NServiceBus.EnclosedMessageTypes` header is missing is only supported from NServiceBus version 7.4 or higher

## Custom type inference

A custom type inference behavior can be created when type inferences cannot be done using the incoming `NServiceBus.EnclosedMessageTypes` header and the serializer is not able to infer type information using the embedded message body.  The custom behavior needs to be executed in the `IncomingPhysicalMessageContext` stage. It can infer the message type by inspecting any message header of body data using custom logic and add the `NServiceBus.EnclosedMessageTypes` header with the custom resolved message type.
