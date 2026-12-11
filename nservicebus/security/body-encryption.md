---
title: Message Body Encryption
summary: Encrypt the message body with a transport message mutator, so messages are stored encrypted in the queuing infrastructure.
component: Core
reviewed: 2026-12-11
related:
- samples/encryption
- nservicebus/security
---

Message encryption leverages the pipeline to encrypt the entire serialized message body.

> [!NOTE]
> Data in the message headers is not encrypted.

One way of achieving this is by using a [transport message mutator](/nservicebus/pipeline/message-mutators.md#transport-message-mutators).

snippet: MessageBodyEncryptor

> [!WARNING]
> This example reverses the bytes of the message body to show where encryption takes place. It is not real encryption. In a production system, use a secure algorithm from the [.NET cryptography model](https://learn.microsoft.com/en-us/dotnet/standard/security/cryptography-model).

The encrypting mutator is registered with the endpoint configuration:

snippet: UsingMessageBodyEncryptor

For a runnable example, see the [message body encryption sample](/samples/encryption/message-body-encryption/). To encrypt only specific message properties instead of the entire body, see [property encryption](/nservicebus/security/property-encryption.md).
