---
title: Particular Platform with SQL Server in Aspire
summary: Orchestrating the Particular Platform with SQL Server transport via Aspire
component: AspireHostPlatform
reviewed: 2026-12-11
---

[Aspire](https://aspire.dev/) is a stack for developing distributed applications provided by Microsoft.

This sample shows an Aspire AppHost project that orchestrates the Particular Platform, multiple NServiceBus endpoints, and wiring up the required infrastructure pieces when using the [SQL Server](/transports/sql/) transport.

If you're missing certain capabilities to use Aspire with NServiceBus, [share them and help shape the future of the platform](/shape-the-future/aspire.md).

## Prerequisites

- The [Aspire CLI and .NET SDK](/platform/aspire/#prerequisites)
- [Docker](https://www.docker.com/), to run the ServiceControl and ServicePulse containers
- A SQL Server instance with Full-Text Search installed. ServiceControl requires Full-Text Search for its storage; see [SQL Server storage](/servicecontrol/storage/sqlserver/#prepare-the-database) for how to install it, including in container images.
- Two databases on that instance: one for the transport and one for the ServiceControl data
- Connection strings for both databases in the AppHost configuration, for example in [user secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets):

  ```json
  {
    "ConnectionStrings": {
      "transport": "Server=host.docker.internal;Database=<transport-database>;...",
      "servicecontrol": "Server=host.docker.internal;Database=servicecontrol;..."
    }
  }
  ```

- SQL Server must accept TCP connections, and both connection strings must use a server name that the ServiceControl containers can resolve, because the containers cannot reach the host as `localhost`. With Docker Desktop, use `host.docker.internal`; otherwise, use the machine name or IP address. SQL Server Express LocalDB accepts only local connections and cannot be used.

## Running the sample

1. Run the AspireDemo.AppHost project
2. Open the Aspire dashboard
3. Review the metrics, traces, and structured log entries of each of the resources

> [!NOTE]
> Ensure the predefined container ports are free and available.

## Code walkthrough

### AspireDemo.AppHost

The [Aspire orchestration project](https://aspire.dev/get-started/app-host/?lang=csharp) defines multiple resources and the relationships between them:

- A SQL Server connection named `transport`
- A SQL Server connection named `servicecontrol` for the ServiceControl data
- Two projects, each of which is an NServiceBus endpoint. All of these projects reference the `transport` resource.
  - `clientui`
  - `sales`
- ServiceControl error, audit and monitoring instances
- ServicePulse

#### Platform configuration

`AddParticularPlatform` registers the Particular Platform as a resource named `particular`. The `WithTransportSqlServer` extension points the platform at the `transport` connection string resource defined earlier, so that the ServiceControl instances connect to the same SQL Server database as the endpoints.

snippet: platform-config

#### Transport

This sample assumes that a SQL Server instance has already been provisioned. It is referenced through a connection string resource named `transport`, which is then passed to `WithTransportSqlServer`:

snippet: transport

Alternatively, the transport database can be defined as a [SQL Server resource](https://aspire.dev/integrations/databases/sql-server/sql-server-host/) managed by Aspire (from the `Aspire.Hosting.SqlServer` package), which Aspire runs as a container. Because `WithTransportSqlServer` accepts any resource that exposes a connection string, the resulting resource can be passed in directly:

```csharp
var transport = builder.AddSqlServer("transport");

builder
    .AddParticularPlatform("particular")
    .WithTransportSqlServer(transport);
```

The container image that `AddSqlServer` uses does not include Full-Text Search, so a server started this way cannot also hold the ServiceControl database. To use it for both, run an image that has Full-Text Search installed; see [SQL Server storage](/servicecontrol/storage/sqlserver/#prepare-the-database).

#### ServiceControl database

The platform requires a database to store the data managed by its ServiceControl instances. This sample uses a second database on the same SQL Server instance as the transport, referenced through a connection string resource named `servicecontrol`. `WithStorageSqlServer` registers it as the platform's [SQL Server storage](/servicecontrol/storage/sqlserver/). The Error and Audit instances use separate schemas in that database.

ServiceControl stores large and binary message bodies outside the database. `MessageBodyStorageFileSystem` stores them in a container volume. See [Message body storage](/platform/aspire/#configuring-servicecontrol-database-message-body-storage) for the other options.

snippet: persistence

#### Default components

`AddDefaultComponents` registers the ServiceControl error, audit, and monitoring instances, and ServicePulse, using their default configuration. The error and audit instances use the `servicecontrol` database registered above.

snippet: default-components

#### Endpoints

Each NServiceBus endpoint is added as an Aspire project and linked to the platform with `WithParticularPlatform`. This wires the endpoint to the platform's transport connection string. The `ClientUI` endpoint additionally uses `WaitFor(sales)` so that the `Sales` endpoint exists before the client starts sending messages to it.

snippet: endpoints

### AspireDemo.ServiceDefaults

The [Aspire service defaults](https://aspire.dev/get-started/csharp-service-defaults/) project provides extension methods to configure application hosts and NServiceBus endpoints in a standardized way. This project is referenced by all of the NServiceBus endpoint projects.

The OpenTelemetry configuration has been updated to include NServiceBus metrics and traces.

snippet: add-nsb-otel

Each endpoint project retrieves the connection string for the SQL Server transport and configures NServiceBus to use it as a transport:

snippet: transport-config

Finally, each endpoint enables NServiceBus installers. Every time the application host is run, the transport is recreated and therefore will not contain the queues needed for the endpoints to run. Enabling installers allows NServiceBus to set up the assets that it needs at runtime.

snippet: enable-installers

### Endpoint projects

Each of the endpoint projects contain code to create an application host and apply the configuration from the ServiceDefaults project on the NServiceBus endpoint.

snippet: endpoint-config

To demonstrate the platform's error handling, the `Sales` endpoint's handler throws an exception for a random subset of the messages it receives:

snippet: random-error

Failed messages are moved to the error queue, where they can be inspected and retried from within ServicePulse.

