## Serialization for trimming and Native AOT

In SagaAudit version 6.1 and later, `AuditSagaStateChanges` has an overload that accepts `JsonSerializerOptions` for endpoints that need to serialize saga state without reflection. The overload is available with NServiceBus 10.2.10 and later. Running a trimmed or Native AOT endpoint requires the forthcoming NServiceBus 10.3 release. Endpoints that are not trimmed or published with Native AOT do not need this overload.

Similar to the [System.Text.Json serializer](/nservicebus/serialization/system-json.md#trimming-and-native-aot), instead of relying on reflection for serialization metadata, register every saga data type used by the endpoint in a source-generated `JsonSerializerContext`. For example, an endpoint with one saga data type can use this context:

snippet: SagaAuditNew_SagaStateJsonContext

Set that context as the `TypeInfoResolver` of new `JsonSerializerOptions` when configuring SagaAudit:

snippet: SagaAuditNew_ConfigureSerializerOptions

Set only the `TypeInfoResolver` and do not pass the context's `Options` property. Settings declared on the context with `[JsonSourceGenerationOptions]`, such as naming policies or converters, would otherwise change the saga state that ServicePulse displays.

SagaAudit does not fall back to reflection when a resolver is set. If SagaAudit cannot serialize a saga data type with the supplied options, the endpoint fails to start.

Combining several source-generated contexts with `JsonTypeInfoResolver.Combine` is supported, as long as every saga data type is covered. Do not combine them with `DefaultJsonTypeInfoResolver`. It brings back reflection, and SagaAudit can then no longer detect a saga data type that is missing from the contexts at startup.

These options affect only the saga state sent to ServiceControl, not how the saga persister stores saga data. Do not reuse the persister's options or context unless they produce JSON that ServicePulse can display.

Do not use naming policies that change the declared property names. ServicePulse uses those names to hide `Id`, `Originator`, and `OriginalMessageId` from the saga view. Avoid converters that write the entire saga state as a JSON string, boolean, or `null`, which some ServicePulse versions cannot display. The endpoint does not check JSON property names or shape at startup.
