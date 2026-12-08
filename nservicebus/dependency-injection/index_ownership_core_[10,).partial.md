NServiceBus uses [Microsoft.Extensions.DependencyInjection (MS.DI)](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection) to register and invoke message handlers, sagas, and other user-provided extension points, and to resolve the services they depend on.

## Modes of operation

In version 10.2 and later, endpoints are hosted with the [.NET Generic Host](https://learn.microsoft.com/en-us/dotnet/core/extensions/generic-host) by registering them on the host's `IServiceCollection` using [`AddNServiceBusEndpoint`](/nservicebus/hosting/core-hosting.md). The host owns the container and its lifecycle, and the endpoint resolves its dependencies from the host's service provider.

> [!NOTE]
> The self-hosting APIs, `Endpoint.Create`, `Endpoint.Start`, `EndpointWithExternallyManagedContainer.Create`, and `EndpointConfiguration.RegisterComponents`, are obsolete in version 10.2. See the [upgrade guide](/nservicebus/upgrades/10to11/#self-hosted-endpoints-endpoint-specific-dependency-injection) for how to move registrations to the host.

### Externally managed mode

Register services on the host builder using the standard MS.DI API, then add the endpoint:

snippet: RegisterServicesOnHost

See [MS.DI lifetimes](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection#service-lifetimes) and [service registrations](#service-registrations) for more details.

When multiple endpoints are hosted in the same process, services that differ per endpoint are registered as keyed services. See [hosting multiple endpoints](/nservicebus/hosting/core-hosting.md#hosting-multiple-endpoints) for details.

> [!WARNING]
> Every NServiceBus endpoint requires its own registration with `AddNServiceBusEndpoint` and its own `EndpointConfiguration`. Reusing an `EndpointConfiguration` for more than one endpoint is not supported.

## Property injection

Property injection is **not supported** by default with MS.DI. Use constructor injection for all dependencies. If you require property injection, refer to your container's documentation.

## Using third-party containers

If features are needed that are not available in MS.DI, configure a third-party container that supports the MS.DI abstractions on the host builder, for example with `HostApplicationBuilder.ConfigureContainer(...)`. The endpoint uses the host's container. Refer to the container's documentation for details. When hosting multiple endpoints in one process, the container must support keyed services.

## Service registrations

Custom services are registered using the `IServiceCollection` API of the host builder.

#### Instance per call

A new instance will be returned for each call.

Represented by the enum value `ServiceLifetime.Transient`.

snippet: InstancePerCall

or using a delegate:

snippet: DelegateInstancePerCall

#### Instance per unit of work

The instance will be a singleton for the duration of the [unit of work](/nservicebus/pipeline/unit-of-work.md). In practice, this means the processing of a single transport message.

Represented by the enum value `ServiceLifetime.Scoped`.

snippet: InstancePerUnitOfWork

or using a delegate:

snippet: DelegateInstancePerUnitOfWork

#### Single instance

The same instance will be returned each time.

Represented by the enum value `ServiceLifetime.Singleton`.

> [!WARNING]
> `Singleton` components with dependencies that are scoped `Transient` or `Scoped` will still resolve. In effect, these dependencies, while not scoped as `Singleton`, will behave as if they are `Singleton` because the instances will exist inside the parent component.

snippet: SingleInstance

or using a delegate:

snippet: DelegateSingleInstance

## Injecting the message session

`AddNServiceBusEndpoint` registers `IMessageSession` on the host's `IServiceCollection`, so it can be injected into controllers, background services, or other components that send or publish from outside a message handler. When multiple endpoints are hosted in the same process, resolve the session for a specific endpoint as a keyed service. See [hosting with Microsoft.Extensions.Hosting](/nservicebus/hosting/core-hosting.md) for examples.

## Resolving dependencies

It is recommended to follow the [dependency injection guidelines](https://learn.microsoft.com/en-us/dotnet/core/extensions/dependency-injection-guidelines) for .NET. Be aware of the following special cases with NServiceBus:

- [Injecting dependencies into behaviors](/nservicebus/pipeline/manipulate-with-behaviors.md)
