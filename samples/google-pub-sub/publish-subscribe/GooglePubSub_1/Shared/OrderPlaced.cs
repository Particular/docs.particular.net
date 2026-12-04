using NServiceBus;

public class OrderPlaced : IEvent
{
    public required string OrderId { get; init; }
}
