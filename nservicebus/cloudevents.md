---
title: CloudEvents
summary: Provides details about CloudEvents support in NServiceBus and the platform
component: CloudEvents
reviewed: 2026-12-30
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

NServiceBus supports [HTTP Structured](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/http-protocol-binding.md#32-structured-content-mode) and [AMQP Structured](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/amqp-protocol-binding.md#32-structured-content-mode) content modes. A single JSON structured unwrapper handles both bindings, because the payload carries the JSON event format in either case. The unwrapper works in one of two modes:

- Strict
- Permissive

The mode is a single setting on that unwrapper, so the same mode applies to HTTP and AMQP structured messages. It is not possible to run Strict mode for one binding and Permissive mode for the other.

The same unwrapper handles the [Google Cloud Pub/Sub structured content mode](https://github.com/googleapis/google-cloudevents/blob/main/docs/spec/pubsub.md#32-structured-content-mode), which sets the Pub/Sub `content-type` attribute to the event format media type, for example `application/cloudevents+json; charset=utf-8`, and puts the whole event envelope in the Pub/Sub message data. The message is recognized when the transport surfaces that attribute under one of the configured [`ContentTypeHeaders`](/nservicebus/cloudevents.md#configuration-content-type-headers) names.

#### Strict mode

In Strict mode, a header listed in [`ContentTypeHeaders`](/nservicebus/cloudevents.md#configuration-content-type-headers) must contain `application/cloudevents+json`. The unwrapper does not attempt to deserialize the payload when no configured header meets this requirement.

The [`id`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#id), [`source`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#source-1), and [`type`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#type) attributes must be present. A JSON `null` value counts as missing. The [`specversion`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#specversion) is not required to be present or to equal `1.0`.

The `data` attribute is optional, as the [CloudEvents specification](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#event-data) defines it. The unwrapper throws when the data content is invalid:

- Both `data` and a non-null `data_base64` are present.
- A non-null `data_base64` is not a valid Base64 string.
- A non-null `datacontenttype` is not a string.
- `data` is not a string, and a non-null `datacontenttype` is present but does not declare JSON.

A media type declares JSON when its subtype, with any parameters stripped, is `json` or ends with `+json`, such as `application/json; charset=utf-8` or `application/vnd.example+json`.

See [how envelope handlers behave](/nservicebus/messaging/envelope-handlers.md#how-it-works) for what happens next.

The unwrapped body comes from the decoded `data_base64` when it is non-null, and from `data` otherwise. When `datacontenttype` is absent, is JSON `null`, or declares JSON, the raw JSON of `data` is used. When it explicitly declares a non-JSON media type, the `data` string is written as UTF-8 text. An event with neither `data` nor a non-null `data_base64` produces an empty body.

A JSON `null` `data` produces the body `null`, which keeps it distinct from a missing `data`. NServiceBus deserializes an empty body only when the serializer it selects sets `IMessageSerializer.SupportsZeroLengthMessages`. Otherwise deserialization is skipped, so an event without data reaches no handler.

#### Permissive mode

In Permissive mode, the content type headers are not verified. Instead, the unwrapper runs the [`ShouldUnwrapInPermissiveMode`](/nservicebus/cloudevents.md#configuration-permissive-mode-predicate) predicate over the transport headers and, when the predicate accepts, attempts to parse the body. The message is unwrapped when the body parses as a JSON object that carries a non-null [`type`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#type) attribute and its data content is valid. When any of these checks fail, the unwrapper passes the message to the next envelope handler instead of throwing.

### Binary Content Mode for HTTP and AMQP

NServiceBus supports the [HTTP Binary](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/http-protocol-binding.md#31-binary-content-mode) and [AMQP Binary](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/amqp-protocol-binding.md#31-binary-content-mode) content modes.

The HTTP binary unwrapper also handles the [Google Cloud Pub/Sub binary content mode](https://github.com/googleapis/google-cloudevents/blob/main/docs/spec/pubsub.md#31-binary-content-mode), which maps each CloudEvents attribute to its own lower-case Pub/Sub attribute prefixed with `ce-`, for example `ce-type` and `ce-specversion`, and carries the event data as the Pub/Sub message data. The Pub/Sub `content-type` attribute maps to `datacontenttype`. The message is recognized when the transport surfaces those attributes as message headers.

To recognize a CloudEvent, the [`id`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#id), [`source`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#source-1), and [`type`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#type) fields must be present. The [`specversion`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#specversion) field is not required to be present or to equal `1.0`.

Field names must be encoded according to the binding specification: `ce-id` for the `id` field over HTTP, and `cloudEvents:id` or `cloudEvents_id` over AMQP. The AMQP unwrapper looks up each field under both prefixes and tries `cloudEvents:` first, so a message that mixes the two is still recognized, and the `cloudEvents:` value wins when the same field is present under both.

The HTTP unwrapper decodes every `ce-` header value after it recognizes the message and before it reads any field. It removes the quotes and backslash escapes of double-quoted strings, then percent-decodes the result. The unwrapped headers carry the decoded values, so `ce-subject: my%20file.jpg` arrives as `my file.jpg`. Headers other than `ce-` ones, including `Content-Type`, are not decoded, because the [binding](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/http-protocol-binding.md#3132-http-header-values) encodes only attribute headers. A `ce-` value that is not valid percent-encoded UTF-8 makes the unwrapper throw; see [how envelope handlers behave](/nservicebus/messaging/envelope-handlers.md#how-it-works) for what happens next.

The [HTTP Content-Type](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/http-protocol-binding.md#311-http-content-type) and [AMQP Content-Type](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/bindings/amqp-protocol-binding.md#321-amqp-content-type) headers are not validated for recognition. Both binary unwrappers copy a non-blank `Content-Type` to the [`NServiceBus.ContentType` header](/nservicebus/messaging/headers.md#serialization-headers-nservicebus-contenttype), which selects the serializer for the body.

## Configuration

This section describes the configuration options.

### Enabling CloudEvents

To enable CloudEvents support:

snippet: cloudevents-configuration

### Type mapping

`TypeMappings` maps the CloudEvent [`type`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#type) to the message types that the message handlers use. Keys are case-insensitive.

snippet: cloudevents-typemapping

The package writes the mapped types to the [`NServiceBus.EnclosedMessageTypes` header](/nservicebus/messaging/headers.md#serialization-headers-nservicebus-enclosedmessagetypes), or the `type` itself when it has no mapping, replacing any value the transport set from a native type property. NServiceBus resolves the header as described in [message type detection](/nservicebus/messaging/message-type-detection.md). When producers set `type` to the full name of the message type, with the same casing, such as `MyCompany.Orders.OrderPlaced`, no mapping is needed. A `type` that NServiceBus cannot resolve, such as `com.mycompany.order.placed`, needs an entry in `TypeMappings`.

### Message type from a configured attribute

Some producers cannot put a .NET type name in the CloudEvents [`type`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#type) attribute. `MessageTypeAttributes` names the attributes that carry the type instead. The configured attributes win over `TypeMappings`.

```csharp
cloudEventsConfiguration.MessageTypeAttributes.Add("ce-fullyqualifiedtype");
cloudEventsConfiguration.MessageTypeAttributes.Add("cloudEvents:fullyqualifiedtype");
```

The unwrapper tries the names in the order they were added and takes the first one the message carries with a value that is neither blank nor the literal `null`. When no name yields a value, the `type` attribute and `TypeMappings` decide. Recognition is unchanged: a message is taken as a CloudEvent by its content type and required attributes, not by the configured names.

The unwrapper matches each name as given and adds no prefix, so the attribute does not have to be a CloudEvents attribute. Include the prefix the producer uses when you want to read one:

| Content mode | The name is matched against |
| ---- | ---- |
| JSON structured | A top-level envelope property name, used when its value is a JSON string |
| HTTP binary | A header name, for example `ce-fullyqualifiedtype` |
| AMQP binary | An application property name, for example `cloudEvents:fullyqualifiedtype` |

A prefixed name reaches one binding's attributes only. To read the same attribute across bindings, list each variant.

Names are matched case-insensitively. The value is written to `NServiceBus.EnclosedMessageTypes` as the unwrapper holds it, so it must name types the endpoint can resolve. It uses the same `;`-separated assembly-qualified format as a `TypeMappings` result, but unlike `TypeMappings` it is not registered in the message metadata registry. With [dynamic type loading](/nservicebus/security/assembly-loading.md#dynamic-type-loading) disabled, every type the value names must already be registered, for example by its handlers.

`MessageTypeAttributes` is read when the endpoint starts, so later changes have no effect. A name that is null, empty, or whitespace throws `ArgumentException` at endpoint start, and so does a name that repeats an earlier one under case-insensitive matching. The default is an empty list, which disables the lookup.

### Enabled unwrappers

The `EnvelopeUnwrappers` property contains the list of enabled modes. By default, both Binary Content Mode and Structured Content Mode in Strict Mode are enabled.

To enable or disable unwrappers, modify the `EnvelopeUnwrappers` property by adding or removing unwrappers.

The following code snippet shows how to change the JSON Structured Content unwrapper from Strict to Permissive:

snippet: cloudevents-json-permissive

### Content type headers

Strict mode reads the content type from the headers listed in `ContentTypeHeaders` on the JSON structured unwrapper. The default list covers `NServiceBus.ContentType`, `Content-Type`, and `ContentType`. A header matches when its name equals one in the list and its value contains `application/cloudevents+json`, both compared case-insensitively. Replace or extend the list when the content type arrives under a name the defaults do not cover.

```csharp
var jsonStructured = cloudEventsConfiguration.EnvelopeUnwrappers
    .Find<CloudEventJsonStructuredEnvelopeUnwrapper>();

if (jsonStructured != null)
{
    jsonStructured.ContentTypeHeaders.Add("X-Content-Type");
}
```

Permissive mode does not inspect these headers. The list is read when the endpoint starts, so later changes have no effect.

### Permissive mode predicate

`ShouldUnwrapInPermissiveMode` decides whether Permissive mode parses the body. It receives a read-only view of the transport headers and returns `false` to pass the message to the next envelope handler.

The default predicate returns `false` when the headers contain `NServiceBus.MessageIntent`, which NServiceBus sets on messages that it sends. Without that check, a regular NServiceBus JSON message with a top-level `type` property is mistaken for a CloudEvent. To keep the default check and add one, read the current predicate before replacing it:

```csharp
var jsonStructured = cloudEventsConfiguration.EnvelopeUnwrappers
    .Find<CloudEventJsonStructuredEnvelopeUnwrapper>();

if (jsonStructured != null)
{
    var defaultPredicate = jsonStructured.ShouldUnwrapInPermissiveMode;

    jsonStructured.ShouldUnwrapInPermissiveMode = headers =>
        defaultPredicate(headers) && !headers.ContainsKey(Headers.EnclosedMessageTypes);
}
```

A predicate that always returns `true` makes the unwrapper parse every body, so the false matches the default predicate avoids come back. The predicate is read when the endpoint starts, so later changes have no effect.

## Message identity

The CloudEvent [`id`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#id) becomes the [message identity](/nservicebus/messaging/message-identity.md) of the unwrapped message, in every content mode. Features that use the message identity, such as the [Outbox](/nservicebus/outbox/) and [auditing](/nservicebus/operations/auditing.md), see the CloudEvent `id`.

The unwrapper writes the CloudEvent `id` to the [`NServiceBus.MessageId` header](/nservicebus/messaging/headers.md#messaging-interaction-headers-nservicebus-messageid), so every component that reads that header uses the CloudEvent `id`. Recoverability is the exception: it works on the message as the transport received it, and a CloudEvent carries no `NServiceBus.MessageId` header, so recoverability falls back to the native message ID.

| Component | ID used |
| ---- | ---- |
| Incoming pipeline, message handlers, and sagas | CloudEvent `id` |
| Outbox deduplication | CloudEvent `id` |
| Auditing | CloudEvent `id` |
| Delayed retries and the error queue | Native message ID |
| Recoverability log entries and notifications | Native message ID |

Because the two groups read different IDs, a recoverability log entry or notification for a failed CloudEvent does not carry the CloudEvent `id` that the message handlers saw. A delayed retry carries the original CloudEvent, so the message is unwrapped again on delivery and the pipeline sees the CloudEvent `id` again.

> [!WARNING]
> The CloudEvents specification requires only the combination of [`source`](https://github.com/cloudevents/spec/blob/v1.0.2/cloudevents/spec.md#source-1) and `id` to be unique, so two producers can send different events with the same `id`, for example, when they use a counter or a business key as the `id`. NServiceBus expects message identities to be globally unique and uses the `id` as the message identity. Therefore, **the CloudEvent `id` must be globally unique**. If your system needs non-unique `id` values, [describe the use case on issue #189](https://github.com/Particular/NServiceBus.Envelope.CloudEvents/issues/189).

Messages that share an identity have these effects:

- With the Outbox enabled, an endpoint can receive an event whose CloudEvent `id` matches an already processed event from a different `source`. The second event's message handlers do not run, the transport acknowledges the second message, and the second message is not audited. The only log entry is `Outbox duplicate detected` at the Info level.
- With the Outbox disabled and auditing enabled, the same endpoint can process two different events with the same CloudEvent `id`. ServicePulse then shows only one of the two messages, and its details can show the body of the other message.
- An endpoint can receive two failing messages with the same native message identity. ServiceControl then shows only the second message.

## Metrics and logging

The package emits metrics and logs that give insight into every stage of receiving a message. It records three counters, each tagged with the endpoint name and with the envelope type, which is one of `JSON_structured_strict`, `JSON_structured_permissive`, `HTTP_binary`, or `AMQP_binary`:

- `nservicebus.envelope.cloud_events.received.unwrapping_attempt` — the unwrapper took the message as a CloudEvent candidate.
- `nservicebus.envelope.cloud_events.received.invalid_message` — a message is missing required binary headers, has invalid HTTP binary attribute encoding, or fails Strict structured validation. Missing binary headers can also occur on non-CloudEvents messages.
- `nservicebus.envelope.cloud_events.received.unexpected_version` — the `specversion` attribute is not `1.0`, or is missing in Strict structured or binary mode. The unexpected value is carried in the `nservicebus.envelope.cloud_events.received.version` tag, or `missing` when the attribute is absent.

NServiceBus records its own `nservicebus.envelope.unwrapped` metric for every unwrapping attempt, as described in [How it works](/nservicebus/messaging/envelope-handlers.md#how-it-works).

Structured Content Mode in Strict Mode produces the following signals:

- A message whose content type headers do not match records nothing and is passed to the next unwrapper.
- A message that passes the content type gate records an unwrapping attempt.
- A message whose body cannot be parsed, that is missing a required attribute, or whose data content is invalid records an invalid message and logs a warning.
- A missing or unexpected `specversion` records an unexpected version and logs a warning. The version is checked last, so a message that fails an earlier check records an invalid message only.

Structured Content Mode in Permissive Mode produces the following signals:

- A message that the `ShouldUnwrapInPermissiveMode` predicate rejects records nothing.
- Every other message records an unwrapping attempt.
- A message that cannot be parsed, that has no non-null `type` attribute, or whose data content is invalid is passed to the next unwrapper and records no additional metric. These failures are logged at the Debug level, unlike the Strict failures above, so a declined message leaves no trace at the default log levels.
- An unexpected `specversion` records an unexpected version and logs a warning. A missing `specversion` is logged at the Debug level only.

Binary Content Mode produces the following signals:

- A message that is missing a required header records an invalid message.
- A message with all required headers records an unwrapping attempt.
- In HTTP binary content mode, a `ce-` header value that is not valid percent-encoded UTF-8 records an invalid message and logs a warning.
- A missing or unexpected `specversion` records an unexpected version and logs a warning.

## Troubleshooting

To troubleshoot the mechanism, examine the metrics and logs to understand why messages are not unwrapped as CloudEvents. A non-exhaustive list of elements to check includes:

- Is the mechanism enabled?
- Are the correct unwrappers registered?
- Is the mode for Structured Content Mode messages configured correctly?
- For Strict mode, does the content type arrive under one of the header names in `ContentTypeHeaders`?
- For Permissive mode, does the `ShouldUnwrapInPermissiveMode` predicate accept the message?
- For AMQP binary, does the producer use the `cloudEvents:` or the `cloudEvents_` prefix?
- For HTTP binary, are the `ce-` header values valid percent-encoded UTF-8?
- Is the JSON deserializer configured for the casing the producer sends?
- Do the incoming messages have all required headers and fields? Names are matched case-insensitively, but the `type` value must name a type the endpoint can resolve.
- Is the type mapping configured correctly? If `MessageTypeAttributes` is used, does each name include the prefix the producer sends?
