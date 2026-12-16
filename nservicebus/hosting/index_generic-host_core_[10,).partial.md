### Microsoft Generic Host

---

NServiceBus makes it easy to add an endpoint to .NET applications utilizing [Microsoft Generic Host](https://learn.microsoft.com/en-us/dotnet/core/extensions/generic-host?tabs=appbuilder). Endpoints are registered on `IServiceCollection` using [`AddNServiceBusEndpoint`](/nservicebus/hosting/core-hosting.md).

Example:

```csharp
var builder = Host.CreateApplicationBuilder();

var endpointConfiguration = new EndpointConfiguration("Sales");
// configure transport, persistence, etc.

builder.Services.AddNServiceBusEndpoint(endpointConfiguration);

await builder.Build().RunAsync();
```

For existing applications, [NServiceBus.Extensions.Hosting](/nservicebus/hosting/extensions-hosting.md) and the `UseNServiceBus` integration remain supported.
