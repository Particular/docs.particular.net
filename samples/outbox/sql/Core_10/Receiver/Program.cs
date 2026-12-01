using System;
using System.IO;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Hosting;
using NServiceBus;
using NServiceBus.Transport.SqlServer;

Console.Title = "Receiver";
var builder = Host.CreateApplicationBuilder(args);

const string connectionString = @"Server=localhost,1433;Initial Catalog=NsbSamplesSqlOutbox;User Id=SA;******;Max Pool Size=100;Encrypt=false";

var endpointConfiguration = new EndpointConfiguration("Samples.SqlOutbox.Receiver");
endpointConfiguration.EnableInstallers();
endpointConfiguration.SendFailedMessagesTo("error");

#region ReceiverConfiguration

var transport = new SqlServerTransport(connectionString)
{
    DefaultSchema = "receiver",
    TransportTransactionMode = TransportTransactionMode.ReceiveOnly
};
transport.SchemaAndCatalog.UseSchemaForQueue("error", "dbo");
transport.SchemaAndCatalog.UseSchemaForQueue("audit", "dbo");

var routing = endpointConfiguration.UseTransport(transport);
routing.UseSchemaForEndpoint("Samples.SqlOutbox.Sender", "sender");

var persistence = endpointConfiguration.UsePersistence<SqlPersistence>();
persistence.ConnectionBuilder(
    connectionBuilder: () => new SqlConnection(connectionString)
);
var dialect = persistence.SqlDialect<SqlDialect.MsSqlServer>();
dialect.Schema("receiver");
persistence.TablePrefix("");

transport.Subscriptions.DisableCaching = true;
transport.Subscriptions.SubscriptionTableName = new SubscriptionTableName(
    table: "Subscriptions",
    schema: "dbo"
);

endpointConfiguration.EnableOutbox();

endpointConfiguration.UseSerialization<SystemJsonSerializer>();

#endregion

SqlHelper.CreateSchema(connectionString, "receiver");

SqlHelper.ExecuteSql(connectionString, File.ReadAllText("Startup.sql"));
builder.Services.AddNServiceBusEndpoint(endpointConfiguration);

using var host = builder.Build();

await host.RunAsync();
