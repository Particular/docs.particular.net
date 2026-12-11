using NServiceBus;
using Microsoft.Extensions.Logging;

#region MyHandler
public class MyHandler :
    IHandleMessages<MyMessage>
{
    private readonly ILogger<MyHandler> logger;

    public MyHandler(ILogger<MyHandler> logger)
    {
        this.logger = logger;
    }

    public Task Handle(MyMessage message, IMessageHandlerContext context)
    {
        logger.LogInformation($"Message received. Id: {message.Id}");
        //throw new System.ArgumentNullException("Uh oh - something went wrong....");
        //throw new System.DivideByZeroException("DivideByZeroException - something went wrong....");
        return Task.CompletedTask;
    }
}
#endregion
