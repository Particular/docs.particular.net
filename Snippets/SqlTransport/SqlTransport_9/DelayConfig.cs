using System;
using NServiceBus;

class DelayConfig
{
    void ConfigurePeekDelay(EndpointConfiguration endpointConfiguration)
    {
        #region sqlserver-queue-peeker-config-delay

        var transport = new SqlServerTransport("connectionString")
        {
            QueuePeeker =
            {
                Delay = TimeSpan.FromSeconds(5)
            }
        };

        #endregion
    }

    void ConfigureHeadSweepInterval()
    {
        #region sqlserver-head-sweep-interval

        var transport = new SqlServerTransport("connectionString")
        {
            QueuePeeker =
            {
                HeadSweepInterval = TimeSpan.FromSeconds(10)
            }
        };

        #endregion
    }

    void DisableAnchoring()
    {
        #region sqlserver-disable-anchoring-switch

        AppContext.SetSwitch("NServiceBus.Transport.SqlServer.Receiving.DisableAnchoring", true);

        #endregion
    }
}