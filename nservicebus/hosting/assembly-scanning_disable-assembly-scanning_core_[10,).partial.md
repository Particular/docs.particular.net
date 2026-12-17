## Disable assembly scanning

Disabling assembly scanning stops the endpoint from discovering message types in the assemblies it would otherwise scan. If a handler accepts a base class or interface, registering the handler does not register the derived classes or implementations. See [message type detection](/nservicebus/messaging/message-type-detection.md#message-types-without-assembly-scanning).

snippet: DisableAssemblyScanning

> [!WARNING]
> When assembly scanning is disabled, message handlers, sagas, features, and installers must be explicitly registered. Messages received without a registered handler or saga [will fail and be moved to the error queue](/nservicebus/handlers/?version=core_10#no-handler-for-a-message).
>
> See [Registering Handlers and Sagas](/nservicebus/handlers-and-sagas-registration.md) for details on explicit registration approaches.

> [!NOTE]
> Trimmed and Native AOT applications must disable assembly scanning. Starting in NServiceBus version 10.3, an endpoint in such an application fails at startup when assembly scanning is enabled. See [reflection-based features](/nservicebus/messaging/trimming-safe-messaging-overloads.md#reflection-based-features).

> [!NOTE]
> Manual registration APIs work alongside assembly scanning, enabling a hybrid approach. Use [assembly exclusion options](#assemblies-to-scan) to limit what gets scanned, then manually register specific components as needed.

When assembly scanning is disabled, register components with the following manual registration APIs.

### Manual handler registration

Use `AddHandler<THandler>()` to register message handlers:

snippet: RegisterHandlerManually

### Manual saga registration

Use `AddSaga<TSaga>()` to register sagas:

snippet: RegisterSagaManually

### Manual feature registration

Use `EnableFeature<TFeature>()` to enable features:

snippet: EnableFeatureManually

### Manual installer registration

Use `AddInstaller<TInstaller>()` to register installers:

snippet: RegisterInstallerManually

> [!NOTE]
> Some NServiceBus packages and extensions provide their own manual registration APIs beyond the core APIs listed above. For example, custom checks have their own registration methods. When using additional NServiceBus packages, consult their documentation for any manual registration requirements.
