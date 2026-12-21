---
title: Native integration
summary: What NServiceBus expects from messages that non-NServiceBus systems send to an endpoint, and what those systems receive from NServiceBus
component: Core
reviewed: 2026-12-21
redirects:
- nservicebus/messaging/third-party-integration
related:
- nservicebus/messaging/message-type-detection
- nservicebus/messaging/headers
- nservicebus/messaging/envelope-handlers
- nservicebus/cloudevents
- transports/azure-service-bus/native-integration
- transports/azure-storage-queues/native-integration
- transports/sqs/native-integration
- transports/rabbitmq/native-integration
- transports/sql/native-integration
- transports/ibmmq/native-integration
- transports/msmq/native-integration
---

Native integration means exchanging messages with systems that do not use NServiceBus, such as BizTalk, TIBCO, or an application that uses the queuing system's own SDK. Those systems put messages directly on an endpoint's queue or topic, and they read the messages that NServiceBus sends to them.

This page covers what applies to every transport. Each transport's native integration page describes how that transport stores headers and which native properties it reads; see the [transport table](#how-transports-map-native-metadata).

When the producer wraps the payload in its own envelope format, for example [CloudEvents](/nservicebus/cloudevents.md), unwrap it with an [envelope handler](/nservicebus/messaging/envelope-handlers.md) in NServiceBus version 10.1 and later. The envelope handler takes the headers and body out of the envelope, so those headers must provide the information that the rest of this page describes, such as the message type and a unique message ID.

## What a native message must provide

NServiceBus processes a message from its headers and body. A native producer must supply the following information, either as headers or as native properties that the transport turns into headers.

### Message type

NServiceBus needs the message type to deserialize the body and to find the message handlers. It reads the type from the [`NServiceBus.EnclosedMessageTypes` header](/nservicebus/messaging/headers.md#serialization-headers-nservicebus-enclosedmessagetypes) or, for some serializers, infers it from the body. See [message type detection](/nservicebus/messaging/message-type-detection.md) for the rules.

Some transports set `NServiceBus.EnclosedMessageTypes` from a native property; see the [transport table](#how-transports-map-native-metadata).

### Content type

NServiceBus selects the deserializer from the [`NServiceBus.ContentType` header](/nservicebus/messaging/headers.md#serialization-headers-nservicebus-contenttype). When the header is missing, or does not match a configured deserializer, NServiceBus uses the endpoint's default [serializer](/nservicebus/serialization/).

A native producer can either send the body in the format of the endpoint's default serializer, or set `NServiceBus.ContentType` to match an [additional deserializer](/nservicebus/serialization/#specifying-additional-deserializers) of the endpoint. Only some transports set the header from the native content type.

### A unique message ID

When a message has no [`NServiceBus.MessageId` header](/nservicebus/messaging/headers.md#messaging-interaction-headers-nservicebus-messageid), NServiceBus uses the native message ID as the [message identity](/nservicebus/messaging/message-identity.md). Message handlers, the [Outbox](/nservicebus/outbox/), and [auditing](/nservicebus/operations/auditing.md) all use that ID.

Give every message a unique ID, and reuse an ID only when sending the same message again. The Outbox treats messages with the same ID as one message, so it drops a later message that reuses an ID as a duplicate.

### Optional headers

A native producer can set these headers to use more NServiceBus features:

- [`NServiceBus.ReplyToAddress`](/nservicebus/messaging/headers.md#messaging-interaction-headers-nservicebus-replytoaddress): the queue that receives the replies a message handler sends with `Reply`.
- [`NServiceBus.CorrelationId`](/nservicebus/messaging/headers.md#messaging-interaction-headers-nservicebus-correlationid): the value that NServiceBus copies to replies, so that the producer can match a reply to its request.
- [`NServiceBus.ConversationId`](/nservicebus/messaging/headers.md#messaging-interaction-headers-nservicebus-conversationid): used by ServicePulse to show related messages in the flow diagram and the sequence diagram. Without it, the native message is not part of the conversation it starts, but NServiceBus generates a conversation ID for the messages that the handlers send.
- [`NServiceBus.OriginatingEndpoint`](/nservicebus/messaging/headers.md#diagnostic-and-informational-headers-nservicebus-originatingendpoint): used in all ServicePulse views to show which logical endpoint sent the message. Set it to a name for the native sender, for example _BizTalk.ProcessOrder_.

## How transports map native metadata

Each transport stores NServiceBus headers in a native form: application properties, message attributes, a database column, or an envelope around the body. A native producer can set headers in that form. Some transports also turn native message properties, such as a message type or content type property, into headers, so that the producer does not need to know the header names.

| Transport | Native source of the message type | Native content type mapped to `NServiceBus.ContentType` | Limits for native producers |
|---|---|---|---|
| [Azure Service Bus](/transports/azure-service-bus/native-integration.md) | None; set the `NServiceBus.EnclosedMessageTypes` application property | Yes, from `ContentType` | None specific to native integration |
| [Azure Queue Storage](/transports/azure-storage-queues/native-integration.md) | None; a message that is not in the transport's envelope format needs a custom envelope unwrapper | No | A message that the transport cannot unwrap moves to the error queue before it reaches the endpoint; 64 KB per message |
| [Amazon SQS](/transports/sqs/native-integration.md) | `MessageTypeFullName` message attribute | No | At most 10 message attributes per message |
| [RabbitMQ](/transports/rabbitmq/native-integration.md) | AMQP `type` property | Yes, from the AMQP content type | The AMQP `message-id` property is required unless a custom message ID strategy is configured |
| [SQL Server](/transports/sql/native-integration.md) | None; set `NServiceBus.EnclosedMessageTypes` in the `Headers` column | No | The `Headers` column holds a JSON object and cannot be null |
| [PostgreSQL](/transports/postgresql/) | None; set `NServiceBus.EnclosedMessageTypes` in the `Headers` column | No | The `Headers` column holds a JSON object and cannot be null; the `Id` column is the primary key |
| [IBM MQ](/transports/ibmmq/native-integration.md) | None; set the `NServiceBus_x002EEnclosedMessageTypes` message property | No | Header names are escaped in property names |
| [Google Cloud Pub/Sub](/transports/google-pub-sub/transaction-support.md#message-headers) | None; set the `NServiceBus.EnclosedMessageTypes` attribute | No | At most 100 attributes, names up to 256 bytes, and values up to 1,024 bytes; attributes with empty values are not delivered |
| [MSMQ](/transports/msmq/native-integration.md) | None; set `NServiceBus.EnclosedMessageTypes` in the headers stored in the `Extension` property | No | Native senders need `System.Messaging`, which is available only on .NET Framework |

## Accessing the native incoming message

Some transports add the native message to the message processing context, so that [pipeline behaviors](/nservicebus/pipeline/manipulate-with-behaviors.md) and message handlers can read native properties that the transport does not turn into headers:

- [Azure Service Bus](/transports/azure-service-bus/native-message-access.md#access-to-the-native-azure-service-bus-incoming-message)
- [Amazon SQS](/transports/sqs/native-integration.md#accessing-the-native-amazon-sqs-message)
- [RabbitMQ](/transports/rabbitmq/native-integration.md#access-to-the-received-native-rabbitmq-message-details)

## Telling NServiceBus messages from native messages

An endpoint that receives native messages also receives messages from NServiceBus: messages from other endpoints, its own `SendLocal` messages, replies, events, saga timeouts, and delayed retries. Code that handles native messages differently, such as an envelope handler that recognizes its format from the body alone or a custom [pipeline behavior](/nservicebus/pipeline/manipulate-with-behaviors.md), must tell them apart.

Use the [`NServiceBus.MessageIntent` header](/nservicebus/messaging/headers.md#messaging-interaction-headers-nservicebus-messageintent):

- NServiceBus sets it on every message that it sends, publishes, or replies with, including delayed messages such as saga timeouts, and on subscribe and unsubscribe messages.
- Delayed retries and error queue copies keep the headers of the message they copy and do not add the header. A native message therefore has no intent even after NServiceBus retries it.
- Treat a message that has the header as an NServiceBus message. An envelope handler should return `null` for it. The CloudEvents permissive mode does this in version 1.0.3 and later.

Do not use `NServiceBus.Version` or `NServiceBus.EnclosedMessageTypes`<sup>1</sup>. NServiceBus adds `NServiceBus.Version`, when it is missing, to delayed retries and error queue copies, so a native message has it after its first retry.

A native producer can still set `NServiceBus.MessageIntent`, for example when it forwards the headers of a message it received from NServiceBus. Azure Queue Storage sets it on every message in the transport's envelope format, to `0` when the envelope has no intent. Treat such messages as NServiceBus messages.<sup>2</sup>

<sup>1</sup> Native producers set `NServiceBus.EnclosedMessageTypes`, and RabbitMQ and Amazon SQS set it from native properties, so it is present on native messages too.

<sup>2</sup> MSMQ also sets `NServiceBus.MessageIntent`, from the native `AppSpecific` property when that property is between 1 and 5. A native producer that uses `AppSpecific` for its own values can make its messages look like NServiceBus messages.

## When a native message fails

[Recoverability](/nservicebus/recoverability/) works on the message as the transport received it, before any envelope handler unwraps it. Delayed retries and the error queue copy carry the native message's headers and body, with the recoverability headers added. When a message is retried from ServicePulse, NServiceBus sends those headers and that body back to the endpoint, which processes the message as it did the first time.

A retry from ServicePulse sends headers and a body, not native properties. A native property is available on the retried message only when the transport turned it into a header when it first received the message. For example, Amazon SQS does not restore native message attributes on a retried message. Version 7 and later of the transport turns the attributes into headers on receive, so the retried message has their values as headers; see [retrying failed messages](/transports/sqs/native-integration.md#retrying-failed-messages).

A message that NServiceBus cannot deserialize, for example because its type cannot be determined, fails with a `MessageDeserializationException`. That exception is [unrecoverable by default](/nservicebus/recoverability/#unrecoverable-exceptions), so the message moves to the error queue without retries.

## Sending to native consumers

A native consumer receives the body serialized with the endpoint's serializer, and all NServiceBus headers in the transport's native form. The headers include `NServiceBus.EnclosedMessageTypes`, `NServiceBus.ContentType`, `NServiceBus.MessageId`, and `NServiceBus.MessageIntent`. See [message headers](/nservicebus/messaging/headers.md) for the full list.

How a native consumer reads the headers, and how to change the outgoing native message, depends on the transport:

- Azure Service Bus: headers are application properties. [Customize the outgoing native message](/transports/azure-service-bus/native-message-access.md#access-to-the-native-azure-service-bus-outgoing-message).
- Azure Queue Storage: messages are wrapped in the transport's envelope format, which contains the headers and the body.
- Amazon SQS: [do not wrap the message payload in a transport envelope](/transports/sqs/configuration-options.md#do-not-wrap-message-payload-in-a-transport-envelope), so that the body is the serialized message and the headers are in the `NServiceBus.AmazonSQS.Headers` message attribute.
- RabbitMQ: headers are AMQP headers. In version 9 and later, [customize the outgoing native message](/transports/rabbitmq/native-integration.md#access-to-the-native-rabbitmq-message-details-prior-to-sending).
- SQL Server and PostgreSQL: headers are a JSON object in the `Headers` column of the queue table.
- IBM MQ: [read NServiceBus headers from message properties](/transports/ibmmq/native-integration.md#receiving-messages-in-native-applications).
- Google Cloud Pub/Sub: [read messages without NServiceBus](/transports/google-pub-sub/transaction-support.md#message-headers-reading-messages-without-nservicebus). Headers that do not fit in attributes travel in the message body.
- MSMQ: headers are serialized as XML in the `Extension` property.
