using Microsoft.Extensions.Hosting;
using Shared;

class OrderSender(IMessageSession messageSession) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await messageSession.Send(new PlaceOrder { OrderId = Guid.NewGuid() }, stoppingToken);
        }
    }
}
