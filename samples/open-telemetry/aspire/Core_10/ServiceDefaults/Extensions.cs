using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

namespace Microsoft.Extensions.Hosting;

public static class Extensions
{
    public static TBuilder AddServiceDefaults<TBuilder>(this TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        #region aspire-otel-logging
        builder.Logging.AddOpenTelemetry(logging =>
        {
            logging.IncludeFormattedMessage = true;
            logging.IncludeScopes = true;
        });
        #endregion

        #region aspire-otel-nservicebus
        builder.Services.AddOpenTelemetry()
            .WithMetrics(metrics => metrics.AddMeter("NServiceBus.*"))
            .WithTracing(tracing => tracing.AddSource("NServiceBus.*"));
        #endregion

        #region aspire-otel-exporter
        var useOtlpExporter = !string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]);

        if (useOtlpExporter)
        {
            builder.Services.AddOpenTelemetry().UseOtlpExporter();
        }
        #endregion

        return builder;
    }
}
