namespace Core.Container;

using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NServiceBus;

class Usage
{
    async Task RegisterServicesOnHost()
    {
        #region RegisterServicesOnHost

        var builder = Host.CreateApplicationBuilder();

        builder.Services.AddSingleton<MyService>();

        var endpointConfiguration = new EndpointConfiguration("Sales");
        // configure transport, persistence, etc.

        builder.Services.AddNServiceBusEndpoint(endpointConfiguration);

        await builder.Build().RunAsync();

        #endregion
    }

    void ServiceLifetimes(HostApplicationBuilder builder)
    {
        #region ServiceLifetimes

        builder.Services.AddTransient<MyTransientService>();
        builder.Services.AddScoped<MyScopedService>();
        builder.Services.AddSingleton<MySingletonService>();

        #endregion
    }
}

#region InjectServiceIntoHandler

class MyHandler(MyService service) : IHandleMessages<MyMessage>
{
    public Task Handle(MyMessage message, IMessageHandlerContext context)
    {
        return service.Process(message, context.CancellationToken);
    }
}

#endregion
