NServiceBus uses the dependency injection container of the application that hosts the endpoint. An endpoint is added to the host's `IServiceCollection` with [`AddNServiceBusEndpoint`](/nservicebus/hosting/core-hosting.md) and resolves its dependencies from the host's service provider. By default, that is [Microsoft.Extensions.DependencyInjection (MS.DI)](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/overview).

Message handlers, sagas, and other extension points receive their dependencies through constructor injection. NServiceBus creates handlers and sagas, so they do not need to be registered as services.

> [!NOTE]
> `AddNServiceBusEndpoint` is available in version 10.2 and later. In versions 10.0 and 10.1, services are registered as described for [version 9](/nservicebus/dependency-injection/?version=core_9). The APIs described there, such as `EndpointConfiguration.RegisterComponents` and `EndpointWithExternallyManagedContainer.Create`, are obsolete in version 10.2. See the [version 10 to 11 upgrade guide](/nservicebus/upgrades/10to11/#self-hosted-endpoints) for replacements.

## Service registrations

Register services on the host builder using the MS.DI API, then add the endpoint:

snippet: RegisterServicesOnHost

The endpoint shares these registrations with the rest of the application, such as controllers and background services. A message handler requests a service through its constructor:

snippet: InjectServiceIntoHandler

In version 10.2 and later, a [convention-based handler](/nservicebus/handlers/convention-based.md#handler-structure) can also request services as additional parameters of its `Handle` method. These parameters follow the same service lifetimes as constructor dependencies.

## Service lifetimes

NServiceBus creates a service scope for each incoming message and disposes the scope when the processing of that message completes. The [service lifetime](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/service-lifetimes) of a registration determines which instance a handler receives:

| Lifetime    | Instance used during message processing |
|-------------|------------------------------------------|
| `Transient` | A new instance each time the service is injected. |
| `Scoped`    | One instance per incoming message, shared by all handlers that process the message. Use it for resources that belong to the [unit of work](/nservicebus/pipeline/unit-of-work.md), such as a database session. |
| `Singleton` | One instance for the lifetime of the host, shared by all messages. Messages are processed concurrently, so the service must be thread-safe. |

snippet: ServiceLifetimes

Scoped and transient instances that implement `IDisposable` or `IAsyncDisposable` are disposed together with the scope.

> [!WARNING]
> A singleton that depends on a scoped or transient service keeps that instance for the lifetime of the host. This is known as a [captive dependency](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/guidelines#captive-dependency). In the `Development` environment, the .NET Generic Host [validates scopes](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/overview#scope-validation) and throws an exception when a scoped service is injected into a singleton.

## Injecting the message session

`AddNServiceBusEndpoint` registers `IMessageSession` on the host's `IServiceCollection`. Inject it into controllers, background services, and other components that send or publish messages outside a message handler. See [hosting a single endpoint](/nservicebus/hosting/core-hosting.md#hosting-a-single-endpoint) for examples.

Inside a message handler, use the handler context instead. See [sending inside the incoming message processing pipeline](/nservicebus/messaging/send-a-message.md#inside-the-incoming-message-processing-pipeline) for the reasons.

## Hosting multiple endpoints

Endpoints that are hosted in the same process share the host's container. Each endpoint requires its own `EndpointConfiguration` and its own call to `AddNServiceBusEndpoint` with an endpoint identifier.

Services that are registered without a key are shared by all endpoints. A service that differs per endpoint is registered as a [keyed service](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/overview#keyed-services) that uses the endpoint identifier as the key. NServiceBus registers the `IMessageSession` of each endpoint with the same key. See [hosting multiple endpoints](/nservicebus/hosting/core-hosting.md#hosting-multiple-endpoints) for details.

## Using third-party containers

MS.DI is the default container of the [.NET Generic Host](https://learn.microsoft.com/en-us/dotnet/core/extensions/generic-host) and is recommended for most scenarios. If features are needed that are not available in MS.DI, configure a third-party container that supports the MS.DI abstractions on the host builder, for example with `HostApplicationBuilder.ConfigureContainer`. The endpoint resolves its dependencies from that container, and no NServiceBus-specific adapter package is required. Refer to the container's documentation for details.

When hosting multiple endpoints in one process, the container must support keyed services.

## Property injection

MS.DI does not support property injection. Use constructor injection for all dependencies. A third-party container might support property injection; refer to the container's documentation.

## Resolving dependencies

It is recommended to follow the [dependency injection guidelines](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection/guidelines) for .NET.

Behaviors are a special case. A behavior is created once and reused for every message, so dependencies injected into its constructor act as singletons regardless of their registered lifetime. See [injecting dependencies into behaviors](/nservicebus/pipeline/manipulate-with-behaviors.md#injecting-dependencies-into-behaviors) for how to resolve scoped services in a behavior.
