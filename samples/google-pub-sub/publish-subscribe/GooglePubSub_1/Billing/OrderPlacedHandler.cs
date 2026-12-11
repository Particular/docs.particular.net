#region handler

sealed class OrderPlacedHandler : IHandleMessages<OrderPlaced>
{
    public Task Handle(OrderPlaced message, IMessageHandlerContext context)
    {
        Console.WriteLine($"Billing received OrderPlaced {message.OrderId}");
        return Task.CompletedTask;
    }
}

#endregion
