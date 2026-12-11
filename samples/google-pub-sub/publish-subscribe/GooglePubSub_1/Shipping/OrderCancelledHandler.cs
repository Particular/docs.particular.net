sealed class OrderCancelledHandler : IHandleMessages<OrderCancelled>
{
    public Task Handle(OrderCancelled message, IMessageHandlerContext context)
    {
        Console.WriteLine($"Shipping received OrderCancelled {message.OrderId}");
        return Task.CompletedTask;
    }
}
