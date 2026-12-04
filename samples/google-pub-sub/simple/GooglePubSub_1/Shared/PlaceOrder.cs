using NServiceBus;

public class PlaceOrder : ICommand
{
    public required string OrderId { get; init; }
}
