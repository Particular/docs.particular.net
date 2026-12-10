using Google.Api.Gax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

Console.Title = "Publisher";

var endpointConfiguration = new EndpointConfiguration("Samples.GooglePubSub.PubSub.Publisher");
endpointConfiguration.EnableInstallers();

#region config

var options = new GooglePubSubTransportOptions
{
    // The emulator accepts any project ID
    ProjectId = "nservicebus-samples",
    // Connect to the address in the PUBSUB_EMULATOR_HOST environment variable
    EmulatorDetection = EmulatorDetection.EmulatorOnly
};

var transport = new GooglePubSubTransport(options);

#endregion

#region publish-to

transport.Topology.PublishTo<OrderCancelled>("order-cancellations");

#endregion

endpointConfiguration.UseTransport(transport);
endpointConfiguration.UseSerialization<SystemJsonSerializer>();

Console.WriteLine("Starting...");

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddNServiceBusEndpoint(endpointConfiguration);

using var host = builder.Build();

await host.StartAsync();

var messageSession = host.Services.GetRequiredService<IMessageSession>();

Console.WriteLine("Type 'p' and press [Enter] to publish an OrderPlaced event");
Console.WriteLine("Type 'c' and press [Enter] to publish an OrderCancelled event");
Console.WriteLine("Type 'q' and press [Enter] to exit");

while (Console.ReadLine() is { } line && line != "q")
{
    var orderId = Guid.NewGuid().ToString("N")[..8];

    switch (line)
    {
        case "p":
            #region publish

            await messageSession.Publish(new OrderPlaced { OrderId = orderId });

            #endregion

            Console.WriteLine($"Published OrderPlaced {orderId}");
            break;
        case "c":
            await messageSession.Publish(new OrderCancelled { OrderId = orderId });
            Console.WriteLine($"Published OrderCancelled {orderId}");
            break;
    }
}

await host.StopAsync();
