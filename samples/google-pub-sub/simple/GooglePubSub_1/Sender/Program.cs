using Google.Api.Gax;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

Console.Title = "Sender";

#region config

var endpointConfiguration = new EndpointConfiguration("Samples.GooglePubSub.Simple.Sender");
endpointConfiguration.EnableInstallers();

var options = new GooglePubSubTransportOptions
{
    // The emulator accepts any project ID
    ProjectId = "nservicebus-samples",
    // Connect to the address in the PUBSUB_EMULATOR_HOST environment variable
    EmulatorDetection = EmulatorDetection.EmulatorOnly
};

var transport = new GooglePubSubTransport(options);
endpointConfiguration.UseTransport(transport);
endpointConfiguration.UseSerialization<SystemJsonSerializer>();

#endregion

Console.WriteLine("Starting...");

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddNServiceBusEndpoint(endpointConfiguration);

using var host = builder.Build();

await host.StartAsync();

var messageSession = host.Services.GetRequiredService<IMessageSession>();

Console.WriteLine("Press [Enter] to send a message");
Console.WriteLine("Type 'q' and press [Enter] to exit");

while (Console.ReadLine() is { } line && line != "q")
{
    #region send

    var placeOrder = new PlaceOrder
    {
        OrderId = Guid.NewGuid().ToString("N")[..8]
    };

    await messageSession.Send("Samples.GooglePubSub.Simple.Receiver", placeOrder);

    #endregion

    Console.WriteLine($"Sent PlaceOrder {placeOrder.OrderId}");
}

await host.StopAsync();
