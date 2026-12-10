using Aspire.Hosting;
using Aspire.Hosting.ApplicationModel;
using Aspire.Hosting.Azure;
using Particular.Aspire.Hosting.ServicePlatform.MessageBodyStorage;
using Particular.Aspire.Hosting.ServicePlatform.Storage;

public class Storage
{
    public void Managed(DistributedApplicationBuilder builder)
    {
        #region aspire-storage-ravendb-managed

        var platform = builder.AddParticularPlatform("particular");

        var serviceControlDb = platform.AddStorageRavenDB("ravendb");

        #endregion
    }

    public void External(DistributedApplicationBuilder builder)
    {
        #region aspire-storage-ravendb-external

        var ravenDb = builder.AddConnectionString("ravendb");

        builder
            .AddParticularPlatform("particular")
            .WithStorageRavenDB(ravenDb);

        #endregion
    }

    public void SqlServer(DistributedApplicationBuilder builder)
    {
        #region aspire-storage-sqlserver

        var serviceControlDb = builder.AddConnectionString("servicecontrol-db");

        builder
            .AddParticularPlatform("particular")
            .WithStorageSqlServer(serviceControlDb, new MessageBodyStorageFileSystem())
            .AddDefaultComponents();

        #endregion
    }

    public void PostgreSql(DistributedApplicationBuilder builder)
    {
        #region aspire-storage-postgresql

        var serviceControlDb = builder.AddPostgres("postgres")
            .AddDatabase("servicecontrol");

        builder
            .AddParticularPlatform("particular")
            .WithStoragePostgreSql(serviceControlDb, new MessageBodyStorageFileSystem())
            .AddDefaultComponents();

        #endregion
    }

    public void PostgreSqlEntraId(DistributedApplicationBuilder builder)
    {
        #region aspire-storage-postgresql-entra-id

        var identity = builder.AddAzureUserAssignedIdentity("servicecontrol-identity");
        var serviceControlDb = builder.AddAzurePostgresFlexibleServer("postgres")
            .AddDatabase("servicecontrol");
        var blobServiceUri = builder.AddParameter("blob-service-uri");

        var platform = builder
            .AddParticularPlatform("particular")
            .WithStoragePostgreSql(
                serviceControlDb,
                MessageBodyStorageAzureBlob.FromServiceUri(blobServiceUri.Resource),
                settings =>
                {
                    settings.TokenAuthentication = PostgreSqlTokenAuthentication.AzureEntraId;
                    settings.Username = identity.Resource.PrincipalName;
                });

        var error = platform.AddServiceControlErrorInstance("particular-error", serviceControlDb)
            .WithAzureUserAssignedIdentity(identity);

        platform.AddServiceControlAuditInstance("particular-audit", error, serviceControlDb)
            .WithAzureUserAssignedIdentity(identity);

        platform.AddDefaultComponents();

        #endregion
    }

    public void PostgreSqlAwsIam(DistributedApplicationBuilder builder)
    {
        #region aspire-storage-postgresql-aws-iam

        var region = "us-east-1";
        var serviceControlDb = builder.AddConnectionString("servicecontrol-db");
        var databaseUser = builder.AddParameter("servicecontrol-db-user");
        var bucketName = builder.AddParameter("message-bodies-bucket");

        var platform = builder
            .AddParticularPlatform("particular")
            .WithStoragePostgreSql(
                serviceControlDb,
                new MessageBodyStorageS3(bucketName.Resource, region: region),
                settings =>
                {
                    settings.TokenAuthentication = PostgreSqlTokenAuthentication.AwsRdsIam;
                    settings.Username = databaseUser.Resource;
                });

        var error = platform.AddServiceControlErrorInstance("particular-error", serviceControlDb)
            .WithEnvironment("AWS_REGION", region);

        platform.AddServiceControlAuditInstance("particular-audit", error, serviceControlDb)
            .WithEnvironment("AWS_REGION", region);

        platform.AddDefaultComponents();

        #endregion
    }

    public void BodyStorageProviders(DistributedApplicationBuilder builder)
    {
        var bucketName = builder.AddParameter("message-bodies-bucket");
        var blobServiceUri = builder.AddParameter("blob-service-uri");
        var blobConnectionString = builder.AddParameter("blob-connection-string", secret: true);

        #region aspire-storage-body-filesystem

        var fileSystem = new MessageBodyStorageFileSystem();

        #endregion

        #region aspire-storage-body-azure-blob-service-uri

        var blobWithIdentity = MessageBodyStorageAzureBlob.FromServiceUri(blobServiceUri.Resource);

        #endregion

        #region aspire-storage-body-azure-blob-connection-string

        var blobWithConnectionString = MessageBodyStorageAzureBlob.FromConnectionString(blobConnectionString.Resource);

        #endregion

        #region aspire-storage-body-s3

        var s3 = new MessageBodyStorageS3(bucketName.Resource, region: "us-east-1");

        #endregion
    }

    public void SharedDatabase(DistributedApplicationBuilder builder)
    {
        #region aspire-storage-shared-database

        var serviceControlDb = builder.AddConnectionString("servicecontrol-db");

        var platform = builder
            .AddParticularPlatform("particular")
            .WithStorageSqlServer(serviceControlDb, new MessageBodyStorageFileSystem());

        var error = platform.AddServiceControlErrorInstance("particular-error", serviceControlDb)
            .WithDatabaseSchema("sc_error");

        platform.AddServiceControlAuditInstance("particular-audit", error, serviceControlDb)
            .WithDatabaseSchema("sc_audit");

        platform.AddDefaultComponents();

        #endregion
    }

    public void ScaledOutAudit(DistributedApplicationBuilder builder)
    {
        #region aspire-storage-scaled-out-audit

        var serviceControlDb = builder.AddConnectionString("servicecontrol-db");
        var blobServiceUri = builder.AddParameter("blob-service-uri");

        var platform = builder
            .AddParticularPlatform("particular")
            .WithStoragePostgreSql(
                serviceControlDb,
                MessageBodyStorageAzureBlob.FromServiceUri(blobServiceUri.Resource));

        var error = platform.AddServiceControlErrorInstance("particular-error", serviceControlDb);

        // Both audit instances use the default sc_audit schema, so they share their data and message bodies
        platform.AddServiceControlAuditInstance("particular-audit-1", error, serviceControlDb);
        platform.AddServiceControlAuditInstance("particular-audit-2", error, serviceControlDb);

        var monitoring = platform.AddServiceControlMonitoringInstance("particular-monitoring");
        platform.AddServicePulse("particular-servicepulse", error, monitoring);

        #endregion
    }

    public void InstanceBodyStorage(DistributedApplicationBuilder builder)
    {
        #region aspire-storage-instance-body-storage

        var serviceControlDb = builder.AddConnectionString("servicecontrol-db");
        var bucketName = builder.AddParameter("audit-bodies-bucket");

        var platform = builder
            .AddParticularPlatform("particular")
            .WithStorageSqlServer(serviceControlDb, new MessageBodyStorageFileSystem());

        var error = platform.AddServiceControlErrorInstance("particular-error", serviceControlDb);

        platform.AddServiceControlAuditInstance("particular-audit", error, serviceControlDb)
            .WithMessageBodyStorage(new MessageBodyStorageS3(bucketName.Resource, region: "us-east-1"));

        platform.AddDefaultComponents();

        #endregion
    }
}
