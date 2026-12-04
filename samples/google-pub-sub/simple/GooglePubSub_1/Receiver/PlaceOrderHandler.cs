#region handler

sealed class PlaceOrderHandler : IHandleMessages<PlaceOrder>
{
    public Task Handle(PlaceOrder message, IMessageHandlerContext context)
    {
        Console.WriteLine($"Received PlaceOrder {message.OrderId}");

        var orderAccepted = new OrderAccepted
        {
            OrderId = message.OrderId
        };

        return context.Reply(orderAccepted);
    }
}

#endregion
