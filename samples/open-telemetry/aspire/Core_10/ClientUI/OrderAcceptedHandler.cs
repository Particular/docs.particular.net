using Microsoft.Extensions.Logging;
using Shared;

public class OrderAcceptedHandler(ILogger<OrderAcceptedHandler> logger) : IHandleMessages<OrderAccepted>
{
    public async Task Handle(OrderAccepted message, IMessageHandlerContext context)
    {
        await Task.Delay(25, context.CancellationToken);

        logger.LogInformation("Order {OrderId} is accepted", message.OrderId);
    }
}
