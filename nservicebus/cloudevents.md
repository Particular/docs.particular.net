---
title: CloudEvents
summary: Provides details about CloudEvents support in NServiceBus and the platform
component: CloudEvents
reviewed: 2026-12-21
versions: '[1,]'
related:
- nservicebus/messaging/envelope-handlers
- samples/aws/cloud-events
- samples/azure-service-bus-netstandard/cloud-events
---

This guideline explains how to configure NServiceBus endpoints to receive [CloudEvents](https://cloudevents.io/).

> [!NOTE]
> How are you using CloudEvents? [Share your feedback](https://survey.alchemer.com/s3/8658927/CloudEvents-Survey) about how CloudEvents fit into your development life cycle.

## Supported formats

This section describes [CloudEvents formats](https://github.com/cloudevents/spec/tree/v1.0.2/cloudevents/formats) supported by NServiceBus.

### JSON

NServiceBus supports the [JSON format](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/formats/json-format.md#3-envelope). The [JSON Batch format](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/formats/json-format.md#4-json-batch-format) is not supported.

## Supported bindings

This section describes [CloudEvents bindings](https://github.com/cloudevents/spec/tree/v1.0.2/cloudevents/bindings) supported by NServiceBus.

### Structured Content Mode for HTTP and AMQP

NServiceBus supports [HTTP Structured](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/http-protocol-binding.md#32-structured-content-mode) and [AMQP Structured](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/amqp-protocol-binding.md#32-structured-content-mode) content modes. For each content mode, two implementations are provided:

- Strict
- Permissive

> [!NOTE]
> Strict and Permissive are NServiceBus modes, not part of the CloudEvents specification. Strict mode follows the specification's rule that the content type identifies a structured CloudEvent. Permissive mode is for producers that cannot set that content type, for example on transports such as Amazon SQS, for which CloudEvents defines no binding.

#### Strict mode

In Strict mode, the `NServiceBus.ContentType` header must be equal to or contain `application/cloudevents+json`. The implementation will not attempt to deserialize the payload if the header does not meet the requirements. [Transports](#transports) describes how each transport sets this header.

Fields [`id`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#id), [`source`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#source-1), [`type`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#type), and at least one of `data` or `data_base64` must be present. The [`specversion`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#specversion) is not required to be present or to equal to `1.0`.

#### Permissive mode

In Permissive mode, the `NServiceBus.ContentType` header is not verified. Instead, the `NServiceBus.MessageIntent` header must be absent, and the CloudEvents message [`type`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#type) field must be present. In that case, a payload deserialization attempt is executed.

> [!WARNING]
> Permissive mode parses the body of every message the endpoint receives, including regular NServiceBus messages, saga timeouts, and delayed retries. A regular message whose JSON body has a top-level `type` property, such as a message class with a `Type` property, is unwrapped as a CloudEvent, and its message handlers might not run. This also applies to Binary Content Mode messages whose data has a top-level `type` property, because the Structured unwrapper runs before the Binary unwrappers. Use Permissive mode only on endpoints that receive no regular messages with such a property.

### Binary Content Mode for HTTP and AMQP

NServiceBus supports the [HTTP Binary](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/http-protocol-binding.md#31-binary-content-mode) and [AMQP Binary](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/amqp-protocol-binding.md#31-binary-content-mode) content modes.

To recognize the CloudEvents message, the fields [`id`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#id), [`source`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#source-1), and [`type`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#type) must be present. The [`specversion`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#specversion) field is not required to be present or to equal to `1.0`.

The implementation recognizes the binding by the header prefix, on every transport: `ce-` for HTTP Binary, for example `ce-id` for the `id` field, and `cloudEvents:` for AMQP Binary.

The implementation will not attempt to deserialize the payload if the headers do not meet the requirements.

The [HTTP Content-Type](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/http-protocol-binding.md#311-http-content-type) and [AMQP Content-Type](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/amqp-protocol-binding.md#321-amqp-content-type) headers are not validated. The deserializer is selected from the `NServiceBus.ContentType` header, which only some transports set from the native content type. See [Transports](#transports).

## Transports

The CloudEvents unwrappers read the headers that the transport creates from the native message. What a producer has to set depends on the transport.

The Binary unwrappers recognize an attribute prefix on every transport. The only combination that a CloudEvents binding defines is the `cloudEvents:` prefix on Azure Service Bus, through the AMQP binding. Every other combination is a convention between the producer and NServiceBus.

| Transport | Native metadata becomes headers | Content type for Strict mode and deserialization | Binary attribute prefixes |
|---|---|---|---|
| [Azure Service Bus](/transports/azure-service-bus/native-integration.md) | Each application property, with the same name | The transport sets `NServiceBus.ContentType` from the `ContentType` property | `ce-`, `cloudEvents:` |
| [RabbitMQ](/transports/rabbitmq/native-integration.md) | Each AMQP header, with the same name | The transport sets `NServiceBus.ContentType` from the content type property | `ce-`, `cloudEvents:` |
| [Amazon SQS](/transports/sqs/native-integration.md) | Each message attribute, with the same name | Set a message attribute named `NServiceBus.ContentType`. A `content-type` attribute is not used | `ce-` only. [Attribute names](https://docs.aws.amazon.com/AWSSimpleQueueService/latest/SQSDeveloperGuide/sqs-message-metadata.html) cannot contain `:`, and a message has at most 10 attributes |
| [Google Pub/Sub](/transports/google-pub-sub/transaction-support.md#message-headers) | Each message attribute, with the same name | Set an attribute named `NServiceBus.ContentType` | `ce-`, `cloudEvents:` |
| [SQL Server](/transports/sql/native-integration.md), [PostgreSQL](/transports/postgresql/design.md) | The JSON in the `Headers` column | Write `NServiceBus.ContentType` into the `Headers` JSON | `ce-`, `cloudEvents:` |
| [Azure Storage Queues](/transports/azure-storage-queues/native-integration.md) | The headers in the transport's message wrapper. Other message bodies are moved to the error queue, unless a custom message unwrapper handles them | Write `NServiceBus.ContentType` into the wrapper's headers | Only in the wrapper's headers |
| [MSMQ](/transports/msmq/native-integration.md) | The headers in an XML list in the message extension. The message body is unchanged | Write `NServiceBus.ContentType` into the XML header list | Only in the XML header list |
| [IBM MQ](/transports/ibmmq/native-integration.md) | Each message property, with the name decoded from the JMS encoding. The message ID, correlation ID, and reply queue also become headers | Set a property named `NServiceBus_x002EContentType` | `ce_x002Did` for `ce-id`, and `cloudEvents_x003Aid` for `cloudEvents:id` |
| [Learning](/transports/learning/) | Each header in the headers file, with the same name | Write `NServiceBus.ContentType` into the headers | `ce-`, `cloudEvents:` |
| [Non-durable](/transports/non-durable/) | Not applicable. The transport runs inside one process, so an outside producer cannot send to it | Not applicable | Not applicable |

On RabbitMQ:

- The producer must set the `message-id` property, or the endpoint must configure a [custom message ID strategy](/transports/rabbitmq/native-integration.md#custom-message-id-strategy).
- Send `ce-time` as a string. When it has the AMQP timestamp type, the message is not unwrapped, is processed as a regular message, and usually fails deserialization.

## Configuration

This section describes the configuration options.

### Enabling CloudEvents

To enable the CloudEvents support:

snippet: cloudevents-configuration

### Type mapping

`TypeMappings` maps the CloudEvent [`type`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#type) to the message types that the message handlers use. Keys are case-insensitive.

snippet: cloudevents-typemapping

The package writes the mapped types to the [`NServiceBus.EnclosedMessageTypes` header](/nservicebus/messaging/headers.md#serialization-headers-nservicebus-enclosedmessagetypes), or the `type` itself when it has no mapping, replacing any value the transport set from a native type property. NServiceBus resolves the header as described in [message type detection](/nservicebus/messaging/message-type-detection.md). When producers set `type` to the full name of the message type, with the same casing, such as `MyCompany.Orders.OrderPlaced`, no mapping is needed. A `type` that NServiceBus cannot resolve, such as `com.mycompany.order.placed`, needs an entry in `TypeMappings`.

### Enabled unwrappers

The `EnvelopeUnwrappers` property contains the list of enabled modes. By default, both Binary Content Mode and Structured Content Mode in Strict Mode are enabled.

To enable or disable unwrappers, modify the `EnvelopeUnwrappers` property by adding or removing unwrappers.

The following code snippet shows how to change the JSON Structured Content unwrapper from Strict to Permissive:

snippet: cloudevents-json-permissive

## Message identity

The CloudEvent [`id`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#id) becomes the [message identity](/nservicebus/messaging/message-identity.md) of the unwrapped message, in every content mode. Features that use the message identity, such as the [Outbox](/nservicebus/outbox/) and [auditing](/nservicebus/operations/auditing.md), see the CloudEvent `id`.

> [!WARNING]
> The CloudEvents specification requires only the combination of [`source`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#source-1) and `id` to be unique, so two producers can send different events with the same `id`, for example, when they use a counter or a business key as the `id`. NServiceBus expects message identities to be globally unique and uses the `id` as the message identity. Therefore, **the CloudEvent `id` must be globally unique**. If your system needs non-unique `id` values, [describe the use case on issue #189](https://github.com/Particular/NServiceBus.Envelope.CloudEvents/issues/189).

Messages that share an identity have these effects:

- With the Outbox enabled, an endpoint can receive an event whose CloudEvent `id` matches an already processed event from a different `source`. The second event's message handlers do not run, the transport acknowledges the second message, and the second message is not audited. The only log entry is `Outbox duplicate detected` at the Info level.
- With the Outbox disabled and auditing enabled, the same endpoint can process two different events with the same CloudEvent `id`. ServicePulse then shows only one of the two messages, and its details can show the body of the other message.
- An endpoint can receive two failing messages with the same native message identity. ServiceControl then shows only the second message.

## Metrics and logging

The package provides metrics and logs insights into every stage of receiving a message.

When selecting an unwrapper for the message:
- A warning message is logged when the unwrapper fails to unwrap the message.
- A metric is emitted for every unwrapping attempt. The metric's value indicates whether the unwrapping succeeded or crashed. Keep in mind that, if the unwrapper recognizes that it can't unwrap the message (e.g. because the message lacks required fields), then it's considered a successful unwrapping.

Structured Content Mode in Strict Mode produces the following signals:
- If the message has the correct content type header, a metric is emitted.
- If, and only if, the message has the correct content type header, a metric is emitted and a warning message is logged if the message's body cannot be deserialized, or if the message doesn't have at least one required field.
- If, and only if, the message has the correct content type header and all required fields, a metric is emitted and a warning message is logged if the version field contains an unexpected value, or if the version field is missing.

Structured Content Mode in Permissive Mode produces the following signals:
- A metric is emitted to indicate that the unwrapper attempts to unwrap the message (i.e. for every message).
- If, and only if, the message could be parsed, and the message contains the type field, a metric is emitted and a warning message is logged if the version field contains an unexpected value.

Binary Content Mode produces the following signals:
- A metric is emitted if at least one of the required headers is absent.
- A metric is emitted if the required headers are present.
- If, and only if, the message has required headers, a metric is emitted and a warning message is logged if the version header contains an unexpected value, or if the version header is missing

## Troubleshooting

To troubleshoot the mechanism, examine the metrics and logs to understand why messages are not unwrapped as CloudEvents. A non-exhaustive list of elements to check includes:

- Is the mechanism enabled?
- Are correct unwrappers registered?
- Is the mode for Structured Content Mode messages configured correctly?
- Is the JSON deserializer configured to handle lowercase/uppercase letters correctly?
- Do the incoming messages have all required headers and fields? Pay special attention to lowercase/uppercase letters.
- Is the type mapping configured correctly?
