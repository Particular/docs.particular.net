using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shared;

var builder = Host.CreateApplicationBuilder(args);

#region aspire-otel-endpoint
builder.AddServiceDefaults();

var endpointConfiguration = new EndpointConfiguration("ClientUI");
endpointConfiguration.UseSerialization<SystemJsonSerializer>();

var routing = endpointConfiguration.UseTransport(new LearningTransport());
routing.RouteToEndpoint(typeof(PlaceOrder), "Sales");

builder.Services.AddNServiceBusEndpoint(endpointConfiguration);
#endregion

builder.Services.AddHostedService<OrderSender>();

await builder.Build().RunAsync();
