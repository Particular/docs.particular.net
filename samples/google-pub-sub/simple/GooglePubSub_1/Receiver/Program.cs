using Google.Api.Gax;
using Microsoft.Extensions.Hosting;

Console.Title = "Receiver";

var endpointConfiguration = new EndpointConfiguration("Samples.GooglePubSub.Simple.Receiver");
endpointConfiguration.EnableInstallers();

var options = new GooglePubSubTransportOptions
{
    ProjectId = "nservicebus-samples",
    EmulatorDetection = EmulatorDetection.EmulatorOnly
};

var transport = new GooglePubSubTransport(options);
endpointConfiguration.UseTransport(transport);
endpointConfiguration.UseSerialization<SystemJsonSerializer>();

Console.WriteLine("Starting...");

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddNServiceBusEndpoint(endpointConfiguration);

using var host = builder.Build();

Console.WriteLine("Press [Ctrl+C] to exit");

await host.RunAsync();
