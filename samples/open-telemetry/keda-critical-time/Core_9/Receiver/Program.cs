using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;

const string endpointName = "Samples.KedaCriticalTime.Receiver";

var builder = Host.CreateApplicationBuilder(args);

#region critical-time-metrics

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(
        serviceName: endpointName,
        // In Kubernetes, the machine name is the pod name
        serviceInstanceId: Environment.MachineName))
    .WithMetrics(metrics => metrics
        .AddMeter("NServiceBus.Core.Pipeline.Incoming")
        .AddView("nservicebus.messaging.critical_time", new ExplicitBucketHistogramConfiguration
        {
            // In seconds
            Boundaries = [0.1, 0.25, 0.5, 1, 2.5, 5, 10, 20, 30, 60, 120, 300]
        })
        .AddOtlpExporter());

#endregion

var endpointConfiguration = new EndpointConfiguration(endpointName);

#region enable-opentelemetry

endpointConfiguration.EnableOpenTelemetry();

#endregion

#region limit-concurrency

endpointConfiguration.LimitMessageProcessingConcurrencyTo(2);

#endregion

var connectionString = builder.Configuration.GetConnectionString("RabbitMQ")
    ?? throw new InvalidOperationException("Set the ConnectionStrings__RabbitMQ environment variable.");
endpointConfiguration.UseTransport(new RabbitMQTransport(RoutingTopology.Conventional(QueueType.Quorum), connectionString));
endpointConfiguration.UseSerialization<SystemJsonSerializer>();
endpointConfiguration.CustomDiagnosticsWriter((_, _) => Task.CompletedTask);
endpointConfiguration.EnableInstallers();

builder.UseNServiceBus(endpointConfiguration);

await builder.Build().RunAsync();
