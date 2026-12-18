---
title: Migrating from the community Protocol Buffers serializer
summary: How to migrate from the community NServiceBus.ProtoBuf package to NServiceBus.Serializer.ProtoBufNet.
reviewed: 2026-12-14
component: ProtoBuf
related:
 - nservicebus/serialization/protobuf
isUpgradeGuide: true
---

The [NServiceBus.Serializer.ProtoBufNet](https://www.nuget.org/packages/NServiceBus.Serializer.ProtoBufNet) package replaces the community [NServiceBus.ProtoBuf](https://www.nuget.org/packages/NServiceBus.ProtoBuf) package. It is supported by Particular Software, and it is a separate package that starts at version 1.

## Conversion from community package

NServiceBus.Serializer.ProtoBufNet requires NServiceBus 10 and .NET 10. The last version of the community package, 4.0.0, targets NServiceBus 7. Replace the package as part of [upgrading the endpoint to NServiceBus 10](/nservicebus/upgrades/): remove the reference to NServiceBus.ProtoBuf and add a reference to NServiceBus.Serializer.ProtoBufNet.

The public types are in the `NServiceBus` namespace. Remove the `using NServiceBus.ProtoBuf;` statement, or, if full namespaces are used, replace:

```csharp
var serialization = endpointConfiguration.UseSerialization<NServiceBus.ProtoBuf.ProtoBufSerializer>();
```

with:

```csharp
var serialization = endpointConfiguration.UseSerialization<NServiceBus.ProtoBufSerializer>();
```

The `RuntimeTypeModel(...)` and `ContentTypeKey(...)` methods are unchanged.

## Message compatibility

Both packages write messages in the same format and use `protobuf` as the default content type. Endpoints can be migrated one at a time: migrated endpoints exchange messages with endpoints that use the community package, and messages already in queues remain readable.

To exchange messages with systems on other platforms, see [dates and times](/nservicebus/serialization/protobuf.md#exchanging-messages-with-other-platforms-dates-and-times) before changing the compatibility level of existing message contracts.
