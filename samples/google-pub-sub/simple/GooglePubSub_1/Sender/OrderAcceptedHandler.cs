#region reply-handler

sealed class OrderAcceptedHandler : IHandleMessages<OrderAccepted>
{
    public Task Handle(OrderAccepted message, IMessageHandlerContext context)
    {
        Console.WriteLine($"Received OrderAccepted {message.OrderId}");
        return Task.CompletedTask;
    }
}

#endregion
