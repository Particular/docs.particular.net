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

## Message types without assembly scanning

When [assembly scanning](/nservicebus/hosting/assembly-scanning.md) is disabled, registering a handler for `IOrderShipped` registers that interface. It does not register every class that implements it. This applies to both manual and source-generated handler registration.

Suppose a publisher sends `OrderShipped` from version 1.1 of a contracts assembly. The subscriber has version 1.0, which contains the same class. If .NET cannot load the requested version and only `IOrderShipped` is registered, the full name fallback cannot find `OrderShipped`. The serializer may receive only the interface or several unrelated interfaces instead of the concrete class.

An earlier message from version 1.0 can mask the problem. If NServiceBus loads and registers `OrderShipped` from that message, the fallback can find it when a message from version 1.1 arrives. Restarting the subscriber clears this registration.

For best compatibility, [keep the assembly version stable](/nservicebus/messaging/sharing-contracts.md#versioning) even when the NuGet package version changes. In NServiceBus 10.3 and later, the subscriber can also call `endpointConfiguration.AddMessageType<OrderShipped>()` to register the concrete type without adding another handler. The full name fallback can then match `OrderShipped` across assembly versions.

## Custom type inference

A custom type inference behavior can be created when type inferences cannot be done using the incoming `NServiceBus.EnclosedMessageTypes` header and the serializer is not able to infer type information using the embedded message body.  The custom behavior needs to be executed in the `IncomingPhysicalMessageContext` stage. It can infer the message type by inspecting any message header of body data using custom logic and add the `NServiceBus.EnclosedMessageTypes` header with the custom resolved message type.
