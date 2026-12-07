using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Shared;

#region load-generator

class LoadGenerator(IMessageSession messageSession, ILogger<LoadGenerator> logger) : BackgroundService
{
    const int MessagesPerSecond = 35;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Sending {MessagesPerSecond} messages per second", MessagesPerSecond);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            var sends = Enumerable.Range(0, MessagesPerSecond)
                .Select(_ => messageSession.Send(new ProcessOrder { OrderId = Guid.NewGuid() }, stoppingToken));

            await Task.WhenAll(sends);
        }
    }
}

#endregion
