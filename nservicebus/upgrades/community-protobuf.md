---
title: Upgrading from the community Protocol Buffers serializer
summary: How to upgrade from the community-maintained NServiceBus.ProtoBuf package to the version supported by Particular Software.
reviewed: 2026-12-07
component: ProtoBuf
related:
 - nservicebus/serialization/protobuf
isUpgradeGuide: true
---

The [NServiceBus.ProtoBuf](https://www.nuget.org/packages/NServiceBus.ProtoBuf) package is now maintained and supported by Particular Software. Version 5 continues from community version 4 with the same package ID, namespace, and API.

## Upgrading

Version 5 requires NServiceBus 10 and .NET 10. Upgrade the endpoint to NServiceBus 10 first, then update the NServiceBus.ProtoBuf package reference to version 5.

No code changes are required. `UseSerialization<ProtoBufSerializer>()`, `RuntimeTypeModel(...)`, and `ContentTypeKey(...)` work as before.

## Message compatibility

Version 5 writes messages in the same format as version 4, and the default content type is still `protobuf`. Endpoints on version 4 and version 5 can exchange messages during the upgrade, and messages already in queues remain readable.

To exchange messages with systems on other platforms, see [dates and times](/nservicebus/serialization/protobuf.md#exchanging-messages-with-other-platforms-dates-and-times) before changing the compatibility level of existing message contracts.
