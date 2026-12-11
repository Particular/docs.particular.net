using NServiceBus;

public class OrderCancelled : IEvent
{
    public required string OrderId { get; init; }
}
