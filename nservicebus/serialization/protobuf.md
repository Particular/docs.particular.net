---
title: Protocol Buffers serializer
summary: Serialize NServiceBus messages with Protocol Buffers using protobuf-net, and exchange messages with systems on other platforms.
reviewed: 2026-12-07
component: ProtoBuf
redirects:
 - nservicebus/serialization/protobufnet
related:
 - nservicebus/cloudevents
 - nservicebus/upgrades/community-protobuf
---

The Protocol Buffers serializer uses [protobuf-net](https://github.com/protobuf-net/protobuf-net) to serialize messages in the [Protocol Buffers](https://protobuf.dev/) binary format. Protocol Buffers produce smaller messages than JSON and are defined by schemas that systems on other platforms can share.

## Usage

snippet: ProtoBufSerialization

## Message contracts

protobuf-net needs to know how each message type maps to the Protocol Buffers format. Mark message types with `[ProtoContract]` and give each member a unique field number with `[ProtoMember]`:

snippet: ProtoBufMessageContract

Field numbers identify members on the wire. Changing the field number of an existing member breaks compatibility with messages that are already in flight.

To use inheritance between message types, mark the base type with `[ProtoContract]` and declare each derived type with `[ProtoInclude]`, using a field number that the base type's members do not use:

snippet: ProtoBufInheritance

Without `[ProtoInclude]`, members of the base type are not serialized, and receivers get default values without an error. protobuf-net reports a missing `[ProtoInclude]` with the [PBN0013](https://docs.protobuf-net.dev/rules/PBN0013) analyzer warning.

[Messages defined as interfaces](/nservicebus/messaging/messages-as-interfaces.md) are not supported. Use a class that implements the interface instead.

The Protocol Buffers format does not contain the message type. The serializer deserializes the body into the type from the [`NServiceBus.EnclosedMessageTypes` header](/nservicebus/messaging/headers.md#serialization-headers-nservicebus-enclosedmessagetypes), and messages without a resolvable type fail to deserialize. The receiver must be able to resolve a class from the header: a receiver that knows only an interface the message implements cannot deserialize it.

A message whose fields all have default values is written as an empty body. In NServiceBus version 10.3 and above, the serializer [deserializes an empty body](/nservicebus/serialization/custom-serializer.md#messages-with-an-empty-body), and the handler runs. In earlier versions, NServiceBus skips a message with an empty body, and no handler runs.

### Custom runtime type model

To describe message types without attributes, or to change protobuf-net settings, pass a custom `RuntimeTypeModel`:

snippet: ProtoBufRuntimeTypeModel

When no model is passed, the serializer uses `RuntimeTypeModel.Default`.

include: custom-contenttype-key

The default content type is `protobuf`.

snippet: ProtoBufContentTypeKey

## Exchanging messages with other platforms

Systems written in other languages can produce and consume the same messages, using a `.proto` schema that describes the same field numbers and types as the .NET contract.

### Dates and times

By default, protobuf-net writes `DateTime` and `TimeSpan` in its own format, which only protobuf-net can read. Other Protocol Buffers implementations use the well-known types `google.protobuf.Timestamp` and `google.protobuf.Duration`. Reading one format as the other does not always fail: depending on the value, a date can be read as a different date without an error.

To exchange dates and times with other platforms, set the protobuf-net compatibility level on the message contract to `Level240` or higher:

snippet: ProtoBufCompatibilityLevel

The compatibility level can also be set for all contracts in an assembly with `[assembly: CompatibilityLevel(CompatibilityLevel.Level300)]`.

| Compatibility level | `DateTime` and `TimeSpan` | `Guid` and `decimal` |
| --- | --- | --- |
| `Level200` (default) | protobuf-net format | protobuf-net format |
| `Level240` | `google.protobuf.Timestamp` and `google.protobuf.Duration` | protobuf-net format |
| `Level300` | `google.protobuf.Timestamp` and `google.protobuf.Duration` | `string` |

`Level300` is recommended for contracts shared with other platforms, because Protocol Buffers has no `Guid` or `decimal` type, and strings are the common representation.

* `google.protobuf.Timestamp` has no time zone. Use UTC values. Deserialized values have `DateTimeKind.Utc`.
* `google.protobuf.Timestamp` has nanosecond precision, and `DateTime` has 100-nanosecond precision. Values from other platforms are truncated to 100 nanoseconds.

> [!WARNING]
> Changing the compatibility level of an existing message type changes its format on the wire. Messages written with the previous level, including messages in queues, [delayed messages](/nservicebus/messaging/delayed-delivery.md), [saga timeouts](/nservicebus/sagas/timeouts.md), and messages in the error queue, fail to deserialize or are read with a different date. Process those messages before changing the level, or introduce the new level on a new message type.

### Receiving CloudEvents

Endpoints can receive Protocol Buffers payloads from other systems as [CloudEvents](/nservicebus/cloudevents.md). Use the Protocol Buffers serializer as the main serializer of the receiving endpoint, and map each CloudEvent type to a message contract:

snippet: ProtoBufCloudEvents

NServiceBus selects an [additional deserializer](/nservicebus/serialization/#specifying-additional-deserializers) only when the `NServiceBus.ContentType` header matches its content type. CloudEvents in binary content mode do not set that header, and transports such as Amazon SQS do not copy the native content type into it. Messages without a matching `NServiceBus.ContentType` header are deserialized by the main serializer.

On Amazon SQS, the message body must be text. Senders encode the Protocol Buffers payload as base64, and the transport decodes it before deserialization.
