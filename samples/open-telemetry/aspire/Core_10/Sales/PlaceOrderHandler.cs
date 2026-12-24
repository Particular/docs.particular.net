using Microsoft.Extensions.Logging;
using Shared;

public class PlaceOrderHandler(ILogger<PlaceOrderHandler> logger) : IHandleMessages<PlaceOrder>
{
    public async Task Handle(PlaceOrder message, IMessageHandlerContext context)
    {
        await Task.Delay(50, context.CancellationToken);

        #region aspire-otel-simulated-failure
        if (Random.Shared.Next(10) == 0)
        {
            throw new Exception("Simulated failure");
        }
        #endregion

        #region aspire-otel-log-statement
        logger.LogInformation("Received the order {OrderId}", message.OrderId);
        #endregion

        await context.Reply(new OrderAccepted { OrderId = message.OrderId });
    }
}
