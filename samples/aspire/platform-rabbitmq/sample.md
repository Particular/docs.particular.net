---
title: Particular Platform with RabbitMQ in Aspire
summary: Orchestrating the Particular Platform with RabbitMQ transport via Aspire
component: AspireHostPlatform
reviewed: 2026-12-11
---

[Aspire](https://aspire.dev/) is a stack for developing distributed applications provided by Microsoft.

This sample shows an Aspire AppHost project that orchestrates multiple NServiceBus endpoints, wiring up the required infrastructure pieces including a RabbitMQ broker and PostgreSQL database.

If you're missing certain capabilities to use Aspire with NServiceBus, [share them and help shape the future of the platform](/shape-the-future/aspire.md).

## Running the sample

Install the [Aspire CLI and .NET SDK](/platform/aspire/#prerequisites) before building or running the sample.

1. Run the AspireDemo.AppHost project
2. Open the Aspire dashboard
3. Review the metrics, traces, and structured log entries of each of the resources

> [!NOTE]
> This sample requires [Docker](https://www.docker.com/) to run. Ensure the predefined container ports are free and available.

## Code walkthrough

### AspireDemo.AppHost

The [Aspire orchestration project](https://aspire.dev/get-started/app-host/?lang=csharp) defines multiple resources and the relationships between them:

- A RabbitMQ instance named `transport`
- A PostgreSQL server named `database`
  - A database named `shipping-db` for the Shipping endpoint
  - A database named `servicecontrol` for the ServiceControl data
  - An instance of [pgAdmin](https://www.pgadmin.org/) to access the databases
- Four projects, each of which is an NServiceBus endpoint. All of these projects reference the `transport` resource.
  - `clientui`
  - `billing`
  - `sales`
  - `shipping` - also has a reference to the `shipping-db` resource
- ServiceControl error, audit and monitoring instances
- ServicePulse

`WithStoragePostgreSql` stores the ServiceControl data in the `servicecontrol` database, on the same PostgreSQL server as the Shipping endpoint's database. The Error and Audit instances use separate schemas in that database. ServiceControl stores large and binary message bodies outside the database; `MessageBodyStorageFileSystem` stores them in a container volume. See [PostgreSQL storage](/platform/aspire/#configuring-servicecontrol-database-postgresql) for the other options.

snippet: app-host

### AspireDemo.ServiceDefaults

The [Aspire service defaults](https://aspire.dev/get-started/csharp-service-defaults/) project provides extension methods to configure application hosts in a standardized way. This project is referenced by all of the NServiceBus endpoint projects.

The OpenTelemetry configuration has been updated to include NServiceBus metrics and traces.

snippet: add-nsb-otel

### Endpoint projects

Each of the endpoint projects contain the same code to create an application host, apply the configuration from the ServiceDefaults project on the NServiceBus endpoint.

snippet: endpoint-config

The service defaults extension method retrieves the connection string for the RabbitMQ broker and configures NServiceBus to use it as a transport:

snippet: transport-config

The Shipping endpoint additionally retrieves the connection string for the PostgreSQL database and configures [SQL persistence](/persistence/sql/) to use it:

snippet: persistence-config

Additionally, the shared config enables NServiceBus installers. Every time the application host is run, the RabbitMQ broker and the PostgreSQL database are recreated and will not contain the queues and tables needed for the endpoints to run. Enabling installers allows NServiceBus to set up the assets that it needs at runtime.

snippet: enable-installers

If you're missing certain capabilities to use Aspire with NServiceBus, [share them and help shape the future of the platform](/shape-the-future/aspire.md).
