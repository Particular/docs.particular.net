### Dynamic type loading

Incoming messages might refer to a message type that has not yet been loaded by the endpoint. In these cases, the endpoint will automatically try to load the specified message type at runtime. This behavior can be disabled:

snippet: disable-dynamic-type-loading

> [!NOTE]
> When disabling dynamic type loading, all expected message types must be known when the endpoint starts. Message types are typically detected by [assembly scanning](/nservicebus/hosting/assembly-scanning.md). When assembly scanning is disabled, message types can instead be registered explicitly: [source-generated or manual handler and saga registration](/nservicebus/handlers-and-sagas-registration.md) also registers the message types of the handlers and sagas it adds, and message types that are only sent, published, or replied to can be registered with `AddMessageType<T>()` (starting in NServiceBus version 10.3; see [registering message types](/nservicebus/messaging/trimming-safe-messaging-overloads.md#registering-message-types)). In trimmed or Native AOT deployments, assembly scanning cannot reliably discover message types, so registration must be explicit. Starting in NServiceBus version 10.3, these deployments also never load message types by name, regardless of this setting. See [reflection-based features](/nservicebus/messaging/trimming-safe-messaging-overloads.md#reflection-based-features).

### Message type inference

When an incoming message does not provide message type information via the `NServiceBus.EnclosedMessageTypes` header, the serializer can attempt to determine the message type based on the message's content (e.g., using Json.NET's `TypeNameHandling` setting). The exact capabilities and behavior depend heavily on the specific serializer. Message type inference might introduce unintended security vulnerabilities. The endpoint can be configured to fail message processing immediately when the `NServiceBus.EnclosedMessageTypes` header does not contain a valid message type without passing the message content to the serializer:

snippet: disable-message-type-inference
