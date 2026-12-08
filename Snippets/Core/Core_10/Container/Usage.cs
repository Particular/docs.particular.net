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

    void InstancePerCall(HostApplicationBuilder builder)
    {
        #region InstancePerCall

        builder.Services.AddTransient<MyService>();

        #endregion
    }

    void DelegateInstancePerCall(HostApplicationBuilder builder)
    {
        #region DelegateInstancePerCall

        builder.Services.AddTransient(serviceProvider => new MyService());

        #endregion
    }

    void InstancePerUnitOfWork(HostApplicationBuilder builder)
    {
        #region InstancePerUnitOfWork

        builder.Services.AddScoped<MyService>();

        #endregion
    }

    void DelegateInstancePerUnitOfWork(HostApplicationBuilder builder)
    {
        #region DelegateInstancePerUnitOfWork

        builder.Services.AddScoped(serviceProvider => new MyService());

        #endregion
    }

    void SingleInstance(HostApplicationBuilder builder)
    {
        #region SingleInstance

        builder.Services.AddSingleton<MyService>();

        #endregion
    }

    void DelegateSingleInstance(HostApplicationBuilder builder)
    {
        #region DelegateSingleInstance

        builder.Services.AddSingleton(serviceProvider => new MyService());

        #endregion
    }
}
