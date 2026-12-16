### Microsoft Generic Host

NServiceBus makes it easy to add an endpoint to .NET applications utilizing [Microsoft Generic Host](https://learn.microsoft.com/en-us/dotnet/core/extensions/generic-host?tabs=appbuilder) via [NServiceBus.Extensions.Hosting](/nservicebus/hosting/extensions-hosting.md).

Example:

```csharp
var host = Host.CreateDefaultBuilder()
    .UseNServiceBus(context =>
    {
        var endpointConfiguration = new EndpointConfiguration("Sales");
        // configure transport, persistence, etc.
        return endpointConfiguration;
    })
    .Build();

await host.RunAsync();
```
