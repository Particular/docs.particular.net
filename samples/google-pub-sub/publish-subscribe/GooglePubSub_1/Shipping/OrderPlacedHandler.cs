sealed class OrderPlacedHandler : IHandleMessages<OrderPlaced>
{
    public Task Handle(OrderPlaced message, IMessageHandlerContext context)
    {
        Console.WriteLine($"Shipping received OrderPlaced {message.OrderId}");
        return Task.CompletedTask;
    }
}
