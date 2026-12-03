using OpenTelemetry.Metrics;

class TransportMetrics
{
    void ConfigureMetrics(MeterProviderBuilder meterProviderBuilder)
    {
        #region sqlserver-transport-meter

        meterProviderBuilder.AddMeter("NServiceBus.Transport.SqlServer");

        #endregion
    }
}
