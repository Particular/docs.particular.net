---
title: Custom serializers
summary: How to create and register custom serializer for NServiceBus.
component: Core
versions: '[5,)'
reviewed: 2026-08-10
redirects:
- nservicebus/how-to-register-a-custom-serializer
---


### Create a custom serializer

A custom serializer needs to implement the `IMessageSerializer` interface:

snippet: CustomSerializer


### Messages with an empty body

Some formats, such as protobuf, write a message whose fields all have default values as zero bytes. By default, NServiceBus skips deserialization for a message with an empty body, so no handler will run.

In NServiceBus version 10.3 and above, a serializer that can deserialize an empty body implements the `SupportsZeroLengthMessages` property and returns `true`:

```csharp
public bool SupportsZeroLengthMessages => true;
```

NServiceBus then deserializes an empty body like any other body:

* The message type comes from the `NServiceBus.EnclosedMessageTypes` header.
* If the type can't be determined from the header and [message type inference](/nservicebus/messaging/message-type-detection.md) is disabled, deserialization fails with a `MessageDeserializationException` and the message moves to the error queue.
* If message type inference is enabled, the empty body is passed to the serializer without message types, and the serializer decides whether it can infer the type.

Control messages are still never deserialized. A message sent with [`SkipSerialization`](/nservicebus/pipeline/manipulate-with-behaviors.md#skip-serialization) has an empty body and no `NServiceBus.EnclosedMessageTypes` header, so the sender must also set the `NServiceBus.ControlMessage` header, or the message fails at a receiver whose serializer supports zero-length messages.

The setting applies to the serializer selected for each message. When the `NServiceBus.ContentType` header selects an [additional deserializer](/nservicebus/serialization/#specifying-additional-deserializers), that deserializer's setting applies.


### Register the serializer

To use the customer serializer, it must be registered as part of the endpoint configuration:

snippet: RegisterCustomSerializer

> [!NOTE]
> When using multiple deserializers, make sure that there's only one type registered per given `ContentType`.
