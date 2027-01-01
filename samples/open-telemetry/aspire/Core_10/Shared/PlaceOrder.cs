namespace Shared;

using NServiceBus;

public class PlaceOrder : ICommand
{
    public Guid OrderId { get; set; }
}
