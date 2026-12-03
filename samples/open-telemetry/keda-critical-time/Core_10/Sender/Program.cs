using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Shared;

var builder = Host.CreateApplicationBuilder(args);

var endpointConfiguration = new EndpointConfiguration("Samples.KedaCriticalTime.Sender");
endpointConfiguration.SendOnly();

var connectionString = builder.Configuration.GetConnectionString("RabbitMQ")
    ?? throw new InvalidOperationException("Set the ConnectionStrings__RabbitMQ environment variable.");
var routing = endpointConfiguration.UseTransport(new RabbitMQTransport(RoutingTopology.Conventional(QueueType.Quorum), connectionString));
routing.RouteToEndpoint(typeof(ProcessOrder), "Samples.KedaCriticalTime.Receiver");

endpointConfiguration.UseSerialization<SystemJsonSerializer>();
endpointConfiguration.CustomDiagnosticsWriter((_, _) => Task.CompletedTask);

builder.Services.AddNServiceBusEndpoint(endpointConfiguration);
builder.Services.AddHostedService<LoadGenerator>();

await builder.Build().RunAsync();
