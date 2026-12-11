using NServiceBus;

public class OrderAccepted : IMessage
{
    public required string OrderId { get; init; }
}
