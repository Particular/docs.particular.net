---
title: Envelope Handlers
summary: Implement IEnvelopeHandler to unwrap incoming messages from custom envelope formats before they enter the NServiceBus pipeline.
component: Core
reviewed: 2026-10-05
versions: '[10.1,)'
related:
- nservicebus/cloudevents
- nservicebus/messaging/native-integration
- nservicebus/messaging/headers
- nservicebus/operations/opentelemetry
---

When receiving messages from external systems or transports that wrap payloads in a custom envelope format, NServiceBus needs to extract the actual message body and headers before processing the message. The `IEnvelopeHandler` interface allows implementing this extraction step.

## How it works

When a message arrives from the transport, NServiceBus passes it through all registered envelope handlers in registration order.

- If a handler returns a non-null headers dictionary, that handler's extracted headers and body are used as the incoming message for the pipeline. No further handlers are tried.
- If a handler returns `null` or throws an exception, the next handler is tried. Exceptions are logged as warnings; they do not fail the message.
- If no handler successfully unwraps the message, NServiceBus treats it as a standard NServiceBus-formatted message.

Unwrapping replaces only the transport-level envelope format. The unwrapped message then continues through the pipeline like any incoming message: NServiceBus deserializes its body using the configured deserializer. The deserializer is selected from the `NServiceBus.ContentType` header in the message headers (the headers returned by the handler, or the transport headers when no handler matched). If that header is missing or does not match a registered deserializer, NServiceBus uses the default serializer. For more information on deserializer selection, see [message serialization](/nservicebus/serialization/).

The returned headers also enable [message type mapping](/nservicebus/messaging/message-type-detection.md). Include the [`NServiceBus.EnclosedMessageTypes` header](/nservicebus/messaging/headers.md#serialization-headers-nservicebus-enclosedmessagetypes) or use a serializer that can infer the message type from the body.

Each unwrapping attempt is tracked via the `nservicebus.envelope.unwrapped` [OpenTelemetry metric](/nservicebus/operations/opentelemetry.md).

## Implementing IEnvelopeHandler

Implement the `IEnvelopeHandler` interface and its single method `UnwrapEnvelope`:

```csharp
public class MyEnvelopeHandler : IEnvelopeHandler
{
    public Dictionary<string, string>? UnwrapEnvelope(
        string nativeMessageId,
        IDictionary<string, string> incomingHeaders,
        ReadOnlySpan<byte> incomingBody,
        ContextBag extensions,
        IBufferWriter<byte> bodyWriter)
    {
        // Return null if this handler cannot process the message format.
        if (!CanHandle(incomingHeaders, incomingBody))
        {
            return null;
        }

        // Parse the envelope to extract the inner body and headers.
        var (extractedHeaders, extractedBody) = ParseEnvelope(incomingBody);

        // Write the unwrapped body into the provided writer.
        bodyWriter.Write(extractedBody);

        // Return the extracted headers to be passed to the pipeline.
        return extractedHeaders;
    }
}
```

### UnwrapEnvelope parameters

| Parameter | Description |
|---|---|
| `nativeMessageId` | The native message ID assigned by the transport. Treat as read-only - for diagnostics only. |
| `incomingHeaders` | Headers as provided by the transport. |
| `incomingBody` | The raw body bytes received from the transport. |
| `extensions` | Extension values provided by the transport via `ContextBag`. |
| `bodyWriter` | Write the unwrapped message body here using `IBufferWriter<byte>`. |

**Return value:** Return a `Dictionary<string, string>` of NServiceBus headers if the message was successfully unwrapped, or `null` if this handler does not apply to the message.

> [!NOTE]
> The `bodyWriter` is automatically reset between handler attempts. Data written to it by a failing or non-matching handler will not affect subsequent handlers.

## Registering an envelope handler

Envelope handlers are registered from within a [feature](/nservicebus/pipeline/features.md) via `FeatureConfigurationContext`:

```csharp
public class MyFeature : Feature
{
    protected override void Setup(FeatureConfigurationContext context)
    {
        context.AddEnvelopeHandler<MyEnvelopeHandler>();
    }
}
```

Handlers are instantiated once at endpoint startup and kept alive for the lifetime of the endpoint. Constructor dependencies are resolved from the endpoint's dependency injection container.

## Recognizing messages that NServiceBus sent

An envelope handler that recognizes its format from the message body alone also sees the messages from NServiceBus that the endpoint receives: messages from other endpoints, its own `SendLocal` messages, replies, events, saga timeouts, and delayed retries. Use the [`NServiceBus.MessageIntent` header](/nservicebus/messaging/headers.md#messaging-interaction-headers-nservicebus-messageintent) to tell them apart:

- NServiceBus sets it on every message that it sends, publishes, or replies with, including delayed messages such as saga timeouts, and on subscribe and unsubscribe messages.
- Delayed retries and error queue copies keep the headers of the message they copy and do not add the header. A message from a [native producer](/nservicebus/messaging/native-integration.md) therefore has no intent even after NServiceBus retries it.
- Treat a message that has the header as an NServiceBus message, and return `null` for it. The [CloudEvents](/nservicebus/cloudevents.md) permissive mode does this.

Do not use `NServiceBus.Version` or `NServiceBus.EnclosedMessageTypes`<sup>1</sup>. NServiceBus adds `NServiceBus.Version`, when it is missing, to delayed retries and error queue copies, so a message from a native producer has it after its first retry.

A native producer can still set `NServiceBus.MessageIntent`, for example when it forwards the headers of a message it received from NServiceBus. Azure Queue Storage sets it on every message in the transport's envelope format, to `0` when the envelope has no intent. Treat such messages as NServiceBus messages.<sup>2</sup>

## Use cases

- **Third-party system integration** - messages from systems that wrap payloads in proprietary formats.
- **CloudEvents** - receiving messages conforming to the [CloudEvents specification](/nservicebus/cloudevents.md).
- **Legacy format migration** - supporting older message envelope formats alongside current ones during a migration period.
- **Custom transport framing** - transports that add custom metadata or framing outside of NServiceBus headers.

## Related

For a production-ready implementation that handles the [CloudEvents](https://cloudevents.io/) specification, see the [NServiceBus.Envelope.CloudEvents](/nservicebus/cloudevents.md) package.

<sup>1</sup> Native producers set `NServiceBus.EnclosedMessageTypes`, and RabbitMQ and Amazon SQS set it from native properties, so it is present on messages from native producers too.

<sup>2</sup> MSMQ also sets `NServiceBus.MessageIntent`, from the native `AppSpecific` property when that property is between 1 and 5. A native producer that uses `AppSpecific` for its own values can make its messages look like NServiceBus messages.
