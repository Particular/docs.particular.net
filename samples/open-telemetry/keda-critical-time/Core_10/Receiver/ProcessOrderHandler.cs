using Microsoft.Extensions.Logging;
using Shared;

#region handler

public class ProcessOrderHandler(ILogger<ProcessOrderHandler> logger) : IHandleMessages<ProcessOrder>
{
    public async Task Handle(ProcessOrder message, IMessageHandlerContext context)
    {
        // Simulates waiting for a downstream service, which uses almost no CPU
        await Task.Delay(TimeSpan.FromMilliseconds(200), context.CancellationToken);

        logger.LogInformation("Processed order {OrderId}", message.OrderId);
    }
}

#endregion
