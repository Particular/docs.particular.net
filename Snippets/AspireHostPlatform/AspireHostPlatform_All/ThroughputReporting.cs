using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Particular.Aspire.Hosting.ServicePlatform.ThroughputReporting;
using Particular.Aspire.Hosting.ServicePlatform.Transport;

public class ThroughputReporting
{
    public void AzureServiceBus(DistributedApplicationBuilder builder)
    {
        var platform = builder.AddParticularPlatform("particular");
        var serviceControlDb = platform.AddPersistenceRavenDb("ravendb");

        #region aspire-throughput-asb

        var tenantId = builder.AddParameter("asb-tenant-id");
        var subscriptionId = builder.AddParameter("asb-subscription-id");
        var clientId = builder.AddParameter("asb-client-id");
        var clientSecret = builder.AddParameter("asb-client-secret", secret: true);

        platform.AddServiceControlErrorInstance("servicecontrol", serviceControlDb)
            .WithThroughputReporting(new ThroughputReportingAzureServiceBus(
                tenantId: ReferenceExpression.Create($"{tenantId.Resource}"),
                subscriptionId: ReferenceExpression.Create($"{subscriptionId.Resource}"),
                clientId: ReferenceExpression.Create($"{clientId.Resource}"),
                clientSecret: ReferenceExpression.Create($"{clientSecret.Resource}")));

        #endregion
    }

    public void RabbitMQ(DistributedApplicationBuilder builder)
    {
        var platform = builder.AddParticularPlatform("particular");
        var serviceControlDb = platform.AddPersistenceRavenDb("ravendb");

        #region aspire-throughput-rabbitmq

        var rabbit = builder.AddRabbitMQ("rabbit")
            .WithManagementPlugin();

        platform
            .WithTransportRabbitMQ(RabbitMqRouting.QuorumConventionalRouting, rabbit)
            .AddServiceControlErrorInstance("servicecontrol", serviceControlDb);

        #endregion
    }

    public void AmazonSQS(DistributedApplicationBuilder builder)
    {
        var platform = builder.AddParticularPlatform("particular");
        var serviceControlDb = platform.AddPersistenceRavenDb("ravendb");

        #region aspire-throughput-sqs

        var accessKey = builder.AddParameter("access-key");
        var secretKey = builder.AddParameter("secret-key", secret: true);

        platform.AddServiceControlErrorInstance("servicecontrol", serviceControlDb)
            .WithThroughputReporting(new ThroughputReportingAmazonSqs(
                ReferenceExpression.Create($"{accessKey.Resource}"),
                ReferenceExpression.Create($"{secretKey.Resource}"),
                "profileName",
                "region",
                "prefix"));

        #endregion
    }

    public void SQLServer(DistributedApplicationBuilder builder)
    {
        var platform = builder.AddParticularPlatform("particular");
        var serviceControlDb = platform.AddPersistenceRavenDb("ravendb");

        #region aspire-throughput-sqlserver

        var connectionString = builder.AddParameter("usage-connectionstring", secret: true);

        platform.AddServiceControlErrorInstance("servicecontrol", serviceControlDb)
            .WithThroughputReporting(new ThroughputReportingSqlServer(
                ReferenceExpression.Create($"{connectionString.Resource}"),
                "additional-catalogs")
              );

        #endregion
    }
}