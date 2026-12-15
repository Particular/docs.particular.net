---
title: Aspire
summary: Describes how to orchestrate the Particular Platform via an Aspire AppHost
reviewed: 2026-12-11
component: AspireHostPlatform
related:
- samples/aspire/platform
- samples/aspire/platform-asb
- samples/aspire/platform-sqs
- samples/aspire/platform-rabbitmq
- samples/aspire/platform-sqlserver
---

The `Particular.Aspire.Hosting.ServicePlatform` package is an [Aspire](https://aspire.dev/) hosting integration that runs the Particular Service Platform (the ServiceControl instances, ServicePulse, the ServiceControl database, and message transport) as part of an Aspire AppHost. It is intended for developers and technical leads who run the platform locally during development and want the same AppHost to carry through to publish-mode deployments, without maintaining a separate set of infrastructure scripts.

## Overview

The `Particular.Aspire.Hosting.ServicePlatform` package extends an [Aspire](https://aspire.dev/) AppHost so it can run a complete Particular Platform alongside the rest of a distributed application.

A single `AddParticularPlatform(...)` call registers a platform resource that owns:

- [ServiceControl](/servicecontrol) error, audit, and monitoring instances
- [ServicePulse](/servicepulse)
- The ServiceControl database: a managed RavenDB container, or a RavenDB, SQL Server, or PostgreSQL database supplied by the AppHost
- The configured message [transport](#supported-components-transport)
- The platform license

Transport and licensing are configured only once on the platform resource and propagated to every component, so the containers start in the correct order. ServiceControl's database is configured on the same resource and shared by the Error and Audit instances that require it. [NServiceBus endpoints](/nservicebus/endpoints/) attach with `WithParticularPlatform(...)` and pick up the same transport connection string and license without additional wiring, and configure their own persistence separately.

snippet: aspire-apphost

## Supported components

The integration is being built out across the Particular Platform in stages. The tables below show what is currently wired through the AppHost.

If you are using the Particular Service Platform with Aspire today and would like to see more Aspire support, [reach out](https://github.com/Particular/NServiceBus/issues/6941).

### Transport

| Transport                                                 | Status                       |
| --------------------------------------------------------- | ---------------------------- |
| [Learning](/transports/learning/)                         | Supported (Development only) |
| [Non-Durable](/transports/non-durable/)                   | Not supported                |
| [Azure Service Bus](/transports/azure-service-bus/)       | Supported                    |
| [RabbitMQ](/transports/rabbitmq/)                         | Supported                    |
| [Amazon SQS](/transports/sqs/)                            | Supported                    |
| [Microsoft SQL Server](/transports/sql/)                  | Supported                    |
| [Azure Queue Storage](/transports/azure-storage-queues/) | Not yet supported            |
| [PostgreSQL](/transports/postgresql/)                     | Not yet supported            |
| [IBM MQ](/transports/ibmmq/)                              | Not yet supported            |
| [Google Pub/Sub](/transports/google-pub-sub/)             | Not yet supported            |

### ServiceControl database

This is the database that backs the ServiceControl instances. It is separate from the [persistence](/persistence/) an NServiceBus endpoint uses for sagas, outbox, and subscriptions, which the integration does not manage.

| Database                                          | Status                         |
| ------------------------------------------------- | ------------------------------ |
| [RavenDB](/servicecontrol/storage/ravendb/)       | Supported                      |
| [SQL Server](/servicecontrol/storage/sqlserver/)  | Supported in version 1.3 and later |
| [PostgreSQL](/servicecontrol/storage/postgresql/) | Supported in version 1.3 and later |

SQL Server and PostgreSQL storage require ServiceControl 7 or later.

## Prerequisites

- The [Aspire CLI](https://aspire.dev/get-started/install-cli/) version 17 or later and the .NET 10 SDK, used to build and run the AppHost project.
- A [container runtime](/servicecontrol/hosting.md#containers). The platform components are pulled from Docker Hub as `particular/servicecontrol`, `particular/servicecontrol-audit`, `particular/servicecontrol-monitoring`, `particular/servicecontrol-ravendb`, and `particular/servicepulse`.
- A Particular Platform license. See [Configuring the license](#configuring-the-license) for the license sources the integration accepts.

## Installation

If the solution does not yet have an Aspire AppHost project, follow the [Build your first Aspire app](https://aspire.dev/get-started/first-app/) quickstart to scaffold one.

Then add the integration packages to the AppHost project:

```sh
dotnet add package Particular.Aspire.Hosting.ServicePlatform
dotnet add package Aspire.Hosting.Dotnet
```

Only the AppHost project needs these references. `Aspire.Hosting.Dotnet` provides `AddDotnetProject`, which registers projects by their paths relative to the AppHost directory. NServiceBus endpoint projects pick up the platform license and transport connection string from environment variables injected by `WithParticularPlatform(...)`, so they do not need their own reference to these packages.

## Quick start

`AddDefaultComponents()` wires up a complete platform with pre-configured components suitable for local development:

- Learning transport (in-memory, development-only)
- ServiceControl error, audit, and monitoring instances
- ServicePulse web UI

The error and audit instances use the ServiceControl database registered on the platform. Register it before calling `AddDefaultComponents()`. The quick start uses a managed RavenDB container:

snippet: aspire-quick-start-platform

If no database is registered, `AddDefaultComponents()` adds a managed RavenDB container and logs a warning. A future major version will require the database to be registered. See [Configuring ServiceControl database](#configuring-servicecontrol-database) for the supported databases.

To attach an [NServiceBus endpoint](/nservicebus/endpoints/) to the platform, chain `WithParticularPlatform(platform)` on the endpoint's project resource. The endpoint will automatically receive the platform's license and transport connection string:

snippet: aspire-quick-start-endpoint

These defaults are intended for local development. For production deployments, configure an explicit transport, ServiceControl database, and license as described in [Configuring the transport](#configuring-the-transport), [Configuring ServiceControl database](#configuring-servicecontrol-database), and [Configuring the license](#configuring-the-license).

snippet: aspire-quick-start-explicit

`AddDefaultComponents()` can be combined with explicit configuration. Components you configure explicitly will use your settings; components you don't configure will use the defaults.

snippet: aspire-quick-start-explicit-with-defaults

## Viewing the platform in the Aspire dashboard

The platform appears in the [Aspire dashboard](https://aspire.dev/dashboard/) as a single `ParticularPlatform` parent resource. The components that the integration creates are nested as children, each surfacing the URL exposed by its primary endpoint:

- **ServicePulse**: the web UI
- **ServiceControl Error**: the error instance API
- **ServiceControl Audit**: the audit instance API
- **ServiceControl Monitoring**: the monitoring instance API
- **Management Studio**: the RavenDB management UI (when using the managed RavenDB instance)

Externally supplied resources are not nested under the platform. An Azure Service Bus or RabbitMQ broker passed in via `AddConnectionString("...")` (or any other `Add*` call), and an existing database attached via `WithStorageRavenDB`, `WithStorageSqlServer`, or `WithStoragePostgreSql`, appear as separate top-level resources in the dashboard. The platform does not own their lifecycle, so it does not group them under itself.

The platform node displays the health status of its child components. It shows `Starting` while they boot, `Running` once all are healthy, and `RuntimeUnhealthy` if any fails.

## Configuring the transport

The platform uses the transport that is configured via a `WithTransport` extension on the platform resource. The same transport connection string is then propagated to every ServiceControl instance and to any NServiceBus endpoint attached via `WithParticularPlatform(...)`. See [Supported components](#supported-components) for the transports currently wired through the integration.

### Learning transport

The [Learning transport](/transports/learning/) stores messages on the local file system. The default [storage directory](/transports/learning/#usage-storage-directory) is attached to the platform containers so that they share the transport with your endpoints.

snippet: aspire-transport-learning

In the Aspire dashboard, the Learning transport appears as a `learning-transport` resource nested under the platform. It displays the storage path where messages are stored.

> [!WARNING]
> The Learning transport is intended for local development only. Remove it or replace it with a production transport before publishing your application.

#### Options

| Option | Default |
| --- | --- |
| `storagePath` (`string?`) parameter on `WithTransportLearning` | `.learningtransport` (relative to the solution directory) |

### Azure Service Bus

The platform treats Azure Service Bus as an external resource, so the AppHost only needs a connection string to reach the namespace. Other ways to model the resource in the AppHost (such as `AddAzureServiceBus` with Aspire provisioning, or `AsExisting`) are described in [Set up Azure Service Bus in the AppHost](https://aspire.dev/integrations/cloud/azure/azure-service-bus/azure-service-bus-host/) in the Aspire documentation.

snippet: aspire-transport-asb

#### Options

| Option | Default |
| --- | --- |
| `azureServiceBus` (`IResourceBuilder<IResourceWithConnectionString>`) parameter on `WithTransportAzureServiceBus` | Required |

Azure Service Bus tuning such as topic name, partitioning, hierarchy namespace, and websocket mode is configured on the connection string itself. See [Azure Service Bus transport configuration](/servicecontrol/transports.md#azure-service-bus) for the full list of connection-string options.

### RabbitMQ

The platform treats RabbitMQ as an external resource, so the AppHost only needs a connection string to reach the broker. Other ways to model the resource in the AppHost (such as `AddRabbitMQ` with Aspire provisioning) are described in [Set up RabbitMQ in the AppHost](https://aspire.dev/integrations/messaging/rabbitmq/rabbitmq-host/) in the Aspire documentation.

Pass the resource to `WithTransportRabbitMQ` along with a [routing topology](/transports/rabbitmq/routing-topology.md).

snippet: aspire-transport-rabbitmq

### Amazon SQS

The platform requires a pre-configured access token to connect to AmazonSQS, and these values will be passed to endpoints [via Environment Variables](/transports/sqs/#configuration). It is recommended that parameter resources are used for this.

snippet: aspire-transport-sqs

#### Options

| Option                                                                                                 | Default  |
| ------------------------------------------------------------------------------------------------------ | -------- |
| `region`                   (`string`) parameter on `WithTransportAmazonSQS`                            | Required |
| `accessKey`                (`IExpressionValue`) parameter on `WithTransportAmazonSQS`                  | Required |
| `secretAccessKey`          (`IExpressionValue`) parameter on `WithTransportAmazonSQS`                  | Required |
| `configure`                (`Action<AmazonSQSTransportSettings`) parameter on `WithTransportAmazonSQS` | Optional |
| `QueueNamePrefix`          (`string?`) property on `AmazonSQSTransportSettings`                        | Optional |
| `TopicNamePrefix`          (`string?`) property on `AmazonSQSTransportSettings`                        | Optional |
| `S3BucketForLargeMessages` (`IExpressionValue?`) property on `AmazonSQSTransportSettings`              | Optional |

### SQL Server

The platform treats SQL Server as an external resource, so the AppHost only needs a connection string to reach the database. Other ways to model the resource in the AppHost (such as `AddSqlServer` with Aspire provisioning) are described in [Set up SQL Server in the AppHost](https://aspire.dev/integrations/databases/sql-server/sql-server-host/) in the Aspire documentation.

snippet: aspire-transport-sqlserver

#### Options

| Option                                                                                                 | Default  |
| ------------------------------------------------------------------------------------------------------ | -------- |
| `sqlServer` (`IResourceBuilder<IResourceWithConnectionString>`) parameter on `WithTransportSqlServer`  | Required |
| `queueSchema`              (`string?`) parameter on `WithTransportSqlServer`                           | Optional |
| `subscriptionsTable`       (`string?`) parameter on `WithTransportSqlServer`                           | Optional |

## Configuring ServiceControl database

ServiceControl uses a database to store error and audit data, retry state, and saga audit history. This is ServiceControl's own database; it is separate from any persistence your NServiceBus endpoints use for sagas, outbox, or subscriptions, which you configure in each endpoint as usual.

Register the database on the platform resource with an `AddStorage*` or `WithStorage*` extension, then pass the same resource to the ServiceControl Error and Audit instances that use it. `AddDefaultComponents()` passes it automatically. The Monitoring instance does not require a database.

The Error and Audit instances can store their data in RavenDB, SQL Server, or PostgreSQL. See [ServiceControl storage](/servicecontrol/storage/) to choose between them.

Changing the storage of an existing platform, for example from `AddStorageRavenDB` to `WithStorageSqlServer`, does not move the data, and the instances start with empty storage. See [Migrating from RavenDB to SQL storage](/servicecontrol/migrations/ravendb-to-sql/).

### RavenDB

RavenDB can be modeled as either a managed child of the platform (the integration provisions and starts the container) or as an external resource declared elsewhere in the AppHost. Follow the [managing database guidance](/servicecontrol/storage/ravendb/containers.md) when setting up for production use.

#### Managed RavenDB instance

`AddStorageRavenDB(name)` adds the [`particular/servicecontrol-ravendb` container](/servicecontrol/storage/ravendb/containers.md) as a child of the platform.

snippet: aspire-storage-ravendb-managed

#### External RavenDB instance

Use `WithStorageRavenDB(existing)` to attach a RavenDB resource declared elsewhere in the AppHost, for example via the [Aspire RavenDB integration](https://aspire.dev/integrations/databases/ravendb/ravendb-host/) or `AddConnectionString`.

snippet: aspire-storage-ravendb-external

External RavenDB instances are not nested under the platform in the dashboard, since the platform does not own their lifecycle. See [RavenDB licensing for ServiceControl](/servicecontrol/storage/ravendb/containers.md#licensing).

#### Options

| Option | Default |
| --- | --- |
| `name` (`string`) parameter on `AddStorageRavenDB` | Required |
| `storage` (`IResourceBuilder<IResourceWithConnectionString>`) parameter on `WithStorageRavenDB` | Required |

### SQL Server

_Available in version 1.3 and later_

`WithStorageSqlServer(database, messageBodyStorage)` attaches an existing SQL Server database, for example one supplied with `AddConnectionString` or `AddAzureSqlServer().AddDatabase()`. ServiceControl stores large and binary message bodies outside the database, so the second argument sets where they are stored. See [Message body storage](#configuring-servicecontrol-database-message-body-storage).

snippet: aspire-storage-sqlserver

The database must exist before the instances start, and the server must have Full-Text Search installed. Error and Audit instance setup fails without it. The `mcr.microsoft.com/mssql/server` images, which `AddSqlServer` uses, do not include Full-Text Search. To run SQL Server as a container in the AppHost, use an image with the `mssql-server-fts` package installed, for example by building one with `WithDockerfile`. See [SQL Server storage](/servicecontrol/storage/sqlserver/) for the supported versions, the database permissions, and how to prepare the database.

#### Options

| Option | Default |
| --- | --- |
| `storage` (`IResourceBuilder<IResourceWithConnectionString>`) parameter on `WithStorageSqlServer` | Required |
| `messageBodyStorage` (`MessageBodyStorageProvider`) parameter on `WithStorageSqlServer` | Required |

### PostgreSQL

_Available in version 1.3 and later_

`WithStoragePostgreSql(database, messageBodyStorage)` attaches an existing PostgreSQL database, for example one supplied with `AddPostgres().AddDatabase()`, `AddAzurePostgresFlexibleServer().AddDatabase()`, or `AddConnectionString`. ServiceControl stores large and binary message bodies outside the database, so the second argument sets where they are stored. See [Message body storage](#configuring-servicecontrol-database-message-body-storage).

For the following example, install `Aspire.Hosting.PostgreSQL` in the AppHost project to use `AddPostgres`.

snippet: aspire-storage-postgresql

For the Microsoft Entra ID example below, install `Aspire.Hosting.Azure.PostgreSQL` in the AppHost project to use `AddAzurePostgresFlexibleServer`.

See [PostgreSQL storage](/servicecontrol/storage/postgresql/) for the supported versions, the database permissions, and how to prepare the database.

#### Token authentication

PostgreSQL can authenticate with a token instead of a password. Set `TokenAuthentication` in the optional `configure` callback of `WithStoragePostgreSql`, and set `Username` to the database role the instances connect as, unless the connection string already contains it. Setting `Username` or `TokenScope` without `TokenAuthentication` throws an `ArgumentException`. ServiceControl gets the token itself; see [Token authentication](/servicecontrol/storage/postgresql/#authentication-token-authentication) for the credentials each method uses.

When a database resource exposes a `Password` connection property, the integration uses password authentication and ignores the token settings. A local database container, such as one from `RunAsContainer()`, exposes that property, so the same AppHost can run locally and publish with token authentication.

With `AddConnectionString`, a password in the connection string does not disable the token settings. Leave `TokenAuthentication` unset when using password authentication with this resource.

##### Microsoft Entra ID

Use `PostgreSqlTokenAuthentication.AzureEntraId` for Azure Database for PostgreSQL. On Azure Container Apps, Aspire gives each container app its own managed identity, which would make the Error and Audit instances connect as different database roles. Give them a shared user-assigned identity instead, and use its principal name as `Username`:

snippet: aspire-storage-postgresql-entra-id

ServiceControl works out the token scope from the server host name. For other host names, such as a custom DNS alias, set `TokenScope` to the server's Microsoft Entra scope. `TokenScope` applies only to `AzureEntraId`.

##### AWS IAM

Use `PostgreSqlTokenAuthentication.AwsRdsIam` for Amazon RDS for PostgreSQL and Aurora PostgreSQL. ServiceControl reads the AWS region from the `AWS_REGION` environment variable, which the integration does not set, so set it on each instance:

snippet: aspire-storage-postgresql-aws-iam

#### Options

| Option | Default |
| --- | --- |
| `storage` (`IResourceBuilder<IResourceWithConnectionString>`) parameter on `WithStoragePostgreSql` | Required |
| `messageBodyStorage` (`MessageBodyStorageProvider`) parameter on `WithStoragePostgreSql` | Required |
| `configure` (`Action<PostgreSqlStorageSettings>?`) parameter on `WithStoragePostgreSql` | `null` |
| `TokenAuthentication` (`PostgreSqlTokenAuthentication?`) property on `PostgreSqlStorageSettings` | `null` (password authentication) |
| `Username` (`IExpressionValue?`) property on `PostgreSqlStorageSettings` | `null` (the user in the connection string) |
| `TokenScope` (`string?`) property on `PostgreSqlStorageSettings` | `null` (derived from the host name) |

### Message body storage

_Applies only to SQL Server and PostgreSQL storage_

With SQL Server and PostgreSQL storage, ServiceControl stores small text message bodies in the database, and larger and binary bodies in an external store. See [External message body storage](/servicecontrol/storage/external-body/) for how ServiceControl uses it. `WithStorageSqlServer` and `WithStoragePostgreSql` require a message body storage provider, because no location works on every host. The instances that use the database store their message bodies there, unless an instance sets its own location.

#### File system

`MessageBodyStorageFileSystem` stores message bodies in a named volume. A volume works only where the containers that share a schema can share it, such as when running locally or with Docker Compose. On Azure Container Apps, each container app gets its own file share.

snippet: aspire-storage-body-filesystem

#### Azure Blob Storage

`MessageBodyStorageAzureBlob.FromServiceUri` connects to the storage account with Microsoft Entra credentials, such as a managed identity. Pass `managedIdentityClientId` to select a user-assigned managed identity.

snippet: aspire-storage-body-azure-blob-service-uri

`MessageBodyStorageAzureBlob.FromConnectionString` connects with a shared key or a shared access signature (SAS) in a connection string.

snippet: aspire-storage-body-azure-blob-connection-string

#### Amazon S3

`MessageBodyStorageS3` stores message bodies in an S3 bucket. Pass `serviceUrl` to use an S3-compatible service. Pass `accessKeyId` and `secretAccessKey` together to use static keys; otherwise ServiceControl uses the AWS default credential chain, such as an IAM role.

snippet: aspire-storage-body-s3

#### Storage locations

Instances that use the same database and schema share one location, so that the Error instance can show the bodies of messages any of them ingests. Instances in different schemas must not share a location, because retention deletes the bodies in a location by time period, whichever schema they belong to. The integration names the volume, blob container, or S3 key prefix after the database and schema, so each schema gets its own location. Schema names that differ only in case and punctuation get the same location. For the same reason, the provider passed to `WithStorageSqlServer` or `WithStoragePostgreSql` cannot set `volumeName`, `containerName`, or `keyPrefix`; registering the database throws an `ArgumentException` if it does.

To store an instance's message bodies in a different location, call `WithMessageBodyStorage` on the instance. A provider passed there can name its location.

snippet: aspire-storage-instance-body-storage

The AppHost logs a warning when instances that share a schema store their bodies in different locations, when instances in different schemas share a location, or when instances that share a schema use a volume on a host where volumes are not shared.

### Sharing a database between instances

_Applies only to SQL Server and PostgreSQL storage_

The Error and Audit instances can use the same database. Each instance uses its own schema. By default, the Error instance uses the default schema of the connection, usually `dbo` for SQL Server and `public` for PostgreSQL, and the Audit instance uses `sc_audit`. Set a different schema with `WithDatabaseSchema`:

snippet: aspire-storage-shared-database

The AppHost throws an `InvalidOperationException` when an Error and an Audit instance use the same database and schema, and when `WithDatabaseSchema` or `WithMessageBodyStorage` is called on an instance that uses RavenDB. See [Sharing a database](/servicecontrol/storage/#sharing-a-database) for the rules ServiceControl applies.

#### Scaling out audit ingestion

To [scale out audit ingestion](/servicecontrol/audit-instances/scaling-out-ingestion.md), add several Audit instances with the same database and schema. The integration registers only the first of them as a remote instance of the Error instance, so ServicePulse does not show each audit message more than once. The first instance runs setup; the others start after it in `Run` mode, unless their run mode is set with `WithRunMode`.

These instances share their message bodies, so they need a location they can all reach. Azure Blob Storage and Amazon S3 work on every host. A volume works only where the containers share it, such as with Docker Compose.

`AddDefaultComponents()` supports one Audit instance, so add the components individually:

snippet: aspire-storage-scaled-out-audit

## Configuring the license

`AddParticularPlatform` registers an Aspire parameter named `<platform-name>-license` (marked as a secret) to carry the Particular Platform license. The value is resolved as follows:

1. Any value supplied through the standard [Aspire parameter input mechanisms](https://aspire.dev/get-started/resources/) (user secrets, environment variables, command-line) takes precedence.
2. Otherwise the default set in code is used, which is either the built-in auto-discovery or whatever `WithLicenseFromFile` or `WithLicenseFromText` overrides it to.

### Default auto-discovery

If neither `WithLicenseFromFile` nor `WithLicenseFromText` is called, the integration searches the standard Particular Platform [license file locations](/nservicebus/licensing/#license-management) at AppHost startup in this order:

1. The machine-wide `%PROGRAMDATA%\ParticularSoftware\license.xml` file
2. The user-specific `%LOCALAPPDATA%\ParticularSoftware\license.xml` file
3. The `PARTICULARSOFTWARE_LICENSE` environment variable

This makes local development work without explicit configuration on machines where the license is already installed.

### From a file

Use `WithLicenseFromFile(file)` to read the license from a specific file path.

snippet: aspire-license-file

### From inline text

Use `WithLicenseFromText(licenseText)` to inline the license XML directly. This is useful in tests or when reading the license through `IConfiguration`.

snippet: aspire-license-text

### Options

| Option | Default |
| --- | --- |
| `file` (`string`) parameter on `WithLicenseFromFile` | Required |
| `licenseText` (`string`) parameter on `WithLicenseFromText` | Required |

## Adding platform components individually

`AddDefaultComponents()` is the easiest way to wire up the Error, Audit, Monitoring, and ServicePulse instances. When custom queue names, partial topologies (for example, an Error instance without an Audit), or multiple remote audit instances are required, the components can be added one at a time.

Each `Add*` method below is an extension on the platform resource builder. Every component automatically receives the platform license and transport configuration. Error and Audit additionally receive the ServiceControl database.

snippet: aspire-components-explicit

### ServiceControl Error instance

`AddServiceControlErrorInstance(name, persistence)` adds a [ServiceControl Error instance](/servicecontrol/servicecontrol-instances/), running the [`particular/servicecontrol`](https://hub.docker.com/r/particular/servicecontrol) image, as a child of the platform. The supplied database must have been registered on the platform via a `WithStorage*` or `AddStorage*` extension.

The error queue name defaults to `error`. Override it with `WithErrorQueueName(queueName)`. Use `WithThroughputQueue(queueName)` to override the queue on which throughput data is received from the monitoring instance. This is independent of throughput reporting, which separately configures broker-statistics querying.

snippet: aspire-components-error

#### Options

| Option | Default |
| --- | --- |
| `name` (`string`) parameter on `AddServiceControlErrorInstance` | Required |
| `persistence` (`IResourceBuilder<IResource>`) parameter on `AddServiceControlErrorInstance` | Required |
| `queueName` (`string`) parameter on `WithErrorQueueName` | `error` |
| `queueName` (`string`) parameter on `WithThroughputQueue` | `ServiceControl.ThroughputData` |
| `runMode` (`PlatformRunMode`) parameter on `WithRunMode` | `SetupAndRun` |
| `schema` (`string`) parameter on `WithDatabaseSchema` (SQL Server and PostgreSQL only) | The default schema of the connection |
| `provider` (`MessageBodyStorageProvider`) parameter on `WithMessageBodyStorage` (SQL Server and PostgreSQL only) | The provider passed to `WithStorageSqlServer` or `WithStoragePostgreSql` |

### ServiceControl Audit instance

`AddServiceControlAuditInstance(name, error, persistence)` adds a [ServiceControl Audit instance](/servicecontrol/audit-instances/), running the [`particular/servicecontrol-audit`](https://hub.docker.com/r/particular/servicecontrol-audit) image, as a child of the platform. The audit instance is automatically registered as a remote instance on the supplied error instance, so the error instance can query audit data through it. When several audit instances share a database and schema, only the first is registered; see [Scaling out audit ingestion](#configuring-servicecontrol-database-sharing-a-database-between-instances-scaling-out-audit-ingestion).

The audit queue name defaults to `audit`. Override it with `WithAuditQueueName(queueName)`.

snippet: aspire-components-audit

#### Options

| Option | Default |
| --- | --- |
| `name` (`string`) parameter on `AddServiceControlAuditInstance` | Required |
| `serviceControl` (`IResourceBuilder<ServiceControlErrorInstanceResource>`) parameter on `AddServiceControlAuditInstance` | Required |
| `persistence` (`IResourceBuilder<IResource>`) parameter on `AddServiceControlAuditInstance` | Required |
| `queueName` (`string`) parameter on `WithAuditQueueName` | `audit` |
| `runMode` (`PlatformRunMode`) parameter on `WithRunMode` | `SetupAndRun`, or `Run` for audit instances after the first that share a database and schema |
| `schema` (`string`) parameter on `WithDatabaseSchema` (SQL Server and PostgreSQL only) | `sc_audit` |
| `provider` (`MessageBodyStorageProvider`) parameter on `WithMessageBodyStorage` (SQL Server and PostgreSQL only) | The provider passed to `WithStorageSqlServer` or `WithStoragePostgreSql` |

### ServiceControl Monitoring instance

`AddServiceControlMonitoringInstance(name)` adds a [ServiceControl Monitoring instance](/servicecontrol/monitoring-instances/), running the [`particular/servicecontrol-monitoring`](https://hub.docker.com/r/particular/servicecontrol-monitoring) image, as a child of the platform. The monitoring instance does not require a database.

The monitoring queue name defaults to `Particular.Monitoring`. Override it with `WithMonitoringQueueName(queueName)`. Use `WithThroughputQueueFrom(error)` to copy the throughput queue name from the error instance and keep the two aligned without repeating the name; `WithThroughputQueue(queueName)` sets it explicitly when the queue address needs to differ from the error instance.

snippet: aspire-components-monitoring

#### Options

| Option | Default |
| --- | --- |
| `name` (`string`) parameter on `AddServiceControlMonitoringInstance` | Required |
| `queueName` (`string`) parameter on `WithMonitoringQueueName` | `Particular.Monitoring` |
| `errorInstance` (`IResourceBuilder<ServiceControlErrorInstanceResource>`) parameter on `WithThroughputQueueFrom` | Required (when called) |
| `queueName` (`string`) parameter on `WithThroughputQueue` | `ServiceControl.ThroughputData` |
| `runMode` (`PlatformRunMode`) parameter on `WithRunMode` | `SetupAndRun` |

### ServicePulse

`AddServicePulse(name, servicecontrol, monitoring?)` adds [ServicePulse](/servicepulse/), running the [`particular/servicepulse`](https://hub.docker.com/r/particular/servicepulse) image, as a child of the platform. The error instance is wired in as the ServiceControl API endpoint. The optional monitoring argument exposes real-time monitoring data in the UI; if omitted, the monitoring panel is unavailable.

snippet: aspire-components-servicepulse

#### Options

| Option | Default |
| --- | --- |
| `name` (`string`) parameter on `AddServicePulse` | Required |
| `serviceControl` (`IResourceBuilder<ServiceControlErrorInstanceResource>`) parameter on `AddServicePulse` | Required |
| `monitoring` (`IResourceBuilder<ServiceControlMonitoringInstanceResource>?`) parameter on `AddServicePulse` | `null` |

## Using standard Aspire extensions

Each container the integration adds (the ServiceControl Error, Audit, and Monitoring instances, ServicePulse, and the managed RavenDB instance) is a regular Aspire [container resource](https://aspire.dev/get-started/resources/), and `AddParticularPlatform` returns a standard resource builder. Any extension method that applies to those base types can be chained with the integration's own `Add*` and `With*` methods. Common examples include:

- `WithImageTag(tag)` to pin a specific image version
- `WithImageRegistry(registry)` to pull from a private registry mirror
- `WithEnvironment(name, value)` to pass through extra environment variables
- `WithVolume(...)` or `WithBindMount(...)` to map storage from the host
- `ExcludeFromManifest()` to keep a resource out of publish output
- `WaitFor(other)` and `WaitForCompletion(other)` to gate startup ordering

See the Aspire documentation on [resources](https://aspire.dev/get-started/resources/) for the full set of container-resource extensions.

## Connecting NServiceBus endpoints to the platform

`WithParticularPlatform(platform)` is an extension on any Aspire resource that exposes environment variables (typically a project resource added with `AddDotnetProject(...)`). It injects the platform license and the transport connection string into the resource's environment, so an [NServiceBus endpoint](/nservicebus/endpoints/) reading those values picks up the same license and transport that the platform components use, without further wiring in the AppHost.

snippet: aspire-endpoint-connect

The endpoint project still configures NServiceBus itself: choosing the transport package (`NServiceBus.Transport.AzureServiceBus`, `NServiceBus.Transport.RabbitMQ`, and so on), reading the connection string from `IConfiguration` or environment, and setting up routing, persistence, and serialization as usual. `WithParticularPlatform` only delivers the platform-side configuration; it does not replace NServiceBus configuration code in the endpoint.

### Environment variables injected

`WithParticularPlatform(platform)` adds two pieces of configuration to the endpoint resource:

| Variable                                | Source                                                                  |
| --------------------------------------- | ----------------------------------------------------------------------- |
| `PARTICULARSOFTWARE_LICENSE`            | The platform license parameter                                          |
| `ConnectionStrings__<transport-name>`   | The transport connection-string resource passed to a `WithTransport*` call |

NServiceBus picks up `PARTICULARSOFTWARE_LICENSE` automatically at endpoint startup, as described in [License management](/nservicebus/licensing/#license-management). For the transport, read the connection string from `IConfiguration.GetConnectionString("<transport-name>")` and pass it to the transport configuration in the usual way.

The `<transport-name>` portion of the connection-string variable matches the name passed to `AddConnectionString(...)` (or whichever resource was supplied to `WithTransport*`). For the Learning transport the integration creates an internal connection-string resource named `learning-transport`, so endpoints receive `ConnectionStrings__learning-transport`.

### Waiting for the platform

`WithParticularPlatform` does not add a startup-order dependency on the platform. To delay the endpoint's startup until the platform reports `Running`, chain `WaitFor(platform)`:

snippet: aspire-endpoint-waitfor

### Options

| Option | Default |
| --- | --- |
| `platform` (`IResourceBuilder<ParticularPlatformResource>` or `ParticularPlatformResource`) parameter on `WithParticularPlatform` | Required |

## Throughput reporting

Throughput reporting lets the ServiceControl Error instance query the broker's management API to collect queue throughput statistics for licensing. The credentials required to make those queries depend on the transport. See [Supported components](#supported-components) for the transports the integration currently supports for throughput reporting, and the upstream [Usage reporting](/servicecontrol/servicecontrol-instances/configuration.md#usage-reporting-when-using-servicecontrol) docs for what ServiceControl does with the values.

To enable it on the ServiceControl Error instance, chain `WithThroughputReporting(provider)` and pass a provider matching the configured transport. The provider throws at configuration time if it is paired with a different transport.

### Azure Service Bus

`ThroughputReportingAzureServiceBus` supplies Azure AD credentials so the Error instance can query Service Bus management APIs. Pass each value as an Aspire parameter; mark the client secret as a secret parameter.

snippet: aspire-throughput-asb

See [Usage reporting when using the Azure Service Bus transport](/servicecontrol/servicecontrol-instances/configuration.md#usage-reporting-when-using-the-azure-service-bus-transport) for what each value is used for in ServiceControl.

### RabbitMQ

RabbitMQ does not need a throughput reporting provider. ServiceControl 6.5 and later read queue statistics from the RabbitMQ management API of the transport, so the Error instance must be able to reach that API.

When the broker is modeled with `AddRabbitMQ`, call `WithManagementPlugin()` on the resource. ServiceControl derives the management API URL from the broker host (port 15672, or 15671 with TLS) and reuses the broker credentials.

snippet: aspire-throughput-rabbitmq

For a broker supplied with `AddConnectionString`, ServiceControl derives the management API URL the same way. To use a different URL or different credentials, add the `ManagementApiUrl`, `ManagementApiUserName`, and `ManagementApiPassword` options to a key/value connection string. ServiceControl ignores these options when the connection string is an `amqp://` URI. See [RabbitMQ transport configuration](/servicecontrol/transports.md#rabbitmq) for all connection string options.


### Amazon SQS

`ThroughputReportingAmazonSQS` supplies AmazonSQS overrides so the Error instance can query broker statistics. All parameters are optional; ServiceControl falls back to the values from the transport connection if they are not provided.

snippet: aspire-throughput-sqs

See [Usage reporting when using the Amazon SQS transport](/servicecontrol/servicecontrol-instances/configuration.md#usage-reporting-when-using-the-amazon-sqs-transport) for what each value is used for in ServiceControl.

### SQL Server

`ThroughputReportingSqlServer` supplies SQL Server overrides so the Error instance can query database statistics. All parameters are optional; ServiceControl falls back to the values from the transport connection if they are not provided.

snippet: aspire-throughput-sqlserver

See [Usage reporting when using the SQL Server transport](/servicecontrol/servicecontrol-instances/configuration.md#usage-reporting-when-using-the-sqlserver-transport) for what each value is used for in ServiceControl.

## Production considerations

The same AppHost code is intended to run locally and deploy to production. The notes below highlight what to review before promoting the AppHost to publish or deploy mode.

### Learning transport in publish mode

The Learning transport is blocked in publish mode by design. Calling `WithTransportLearning` from an AppHost run with `aspire publish` or `aspire deploy` throws at startup. Configure a production-grade transport for non-development deployments. See [Configuring the transport](#configuring-the-transport) for the supported options.

### Supplying the license in production

`AddParticularPlatform` registers the license as a secret Aspire parameter. The in-code defaults set by `WithLicenseFromFile`, `WithLicenseFromText`, and the built-in auto-discovery are evaluated when the manifest is generated and the resulting value is embedded into the published manifest. Embedding a production license in the manifest is rarely desirable.

For production deployments, supply the `<platform-name>-license` parameter through the standard Aspire parameter input mechanisms (user secrets, environment variables, command-line arguments, or a secret-store integration) so the value never lives in the published manifest. The in-code defaults remain useful for local development.

### Configuring host ports

Each managed container exposes an endpoint allowing Aspire to manage the exposed endpoint to avoid conflicts with ports already in use by other processes. As these ports are selected randomly by Aspire at startup you can refer to the dashboard for the url to access each component.

In some cases it may be desirable to have a fixed port exposed by these components to provide a stable url (for example `http://localhost:9090` for ServicePulse) without having to inspect the Aspire dashboard.

Override a port with the standard Aspire `WithEndpoint(endpointName, callback)` API:

snippet: aspire-host-ports

### Pinning container image versions

The integration uses the `latest` tag for every managed container image (`particular/servicecontrol`, `particular/servicecontrol-audit`, `particular/servicecontrol-monitoring`, `particular/servicecontrol-ravendb`, `particular/servicepulse`). Pin each component to a specific version for production so deployments are reproducible and ServiceControl picks up new major versions intentionally.

The ServiceControl Error, Audit, Monitoring, and RavenDB versions must align. See [Managing ServiceControl RavenDB instances via Containers](/servicecontrol/storage/ravendb/containers.md) for the version-pairing rules. SQL Server and PostgreSQL storage require ServiceControl 7 or later, so pin those instances to version 7 or later.

snippet: aspire-image-pinning

### Container run mode

By default, each ServiceControl instance container runs in `SetupAndRun` mode: on startup it performs setup, creating the queues and database structures it needs, and then runs the instance. This keeps the local development experience working without any manual preparation.

In production, setup is often performed as a separate, controlled step rather than on every container start, for example because the runtime account is not permitted to create queues, or to avoid setup running on each scaled-out replica. Use `WithRunMode(PlatformRunMode.Run)` to start an instance without performing setup, assuming the queues and database structures already exist:

snippet: aspire-run-mode

The available modes are:

- `PlatformRunMode.SetupAndRun` (default): perform setup, then run the instance.
- `PlatformRunMode.Run`: run the instance without performing setup.
- `PlatformRunMode.Setup`: perform setup only, then exit. This is useful for running setup as a dedicated step before starting the instances in `Run` mode.

`WithRunMode` is configured per ServiceControl instance, so the Error, Audit, and Monitoring instances can each use a different mode when required.

With SQL Server and PostgreSQL storage, setup applies the database migrations, and the instances do not apply them at startup. When instances run in `Run` mode, run setup after every ServiceControl upgrade. See [Run setup](/servicecontrol/storage/sqlserver/#run-setup) for SQL Server and [Run setup](/servicecontrol/storage/postgresql/#run-setup) for PostgreSQL.

## Publishing and deploying

The integration's components are standard Aspire resources, so they participate in `aspire publish` and `aspire deploy` like any other resource. The synthetic platform parent resource is excluded from the publish manifest, but every component it owns (the ServiceControl instances, ServicePulse, and the managed RavenDB instance) is included as a normal container resource in the published output. Externally supplied resources, such as an Azure Service Bus broker passed in via `AddConnectionString`, appear as they would in any other Aspire AppHost.

Aspire supports multiple deployment targets, including [Docker Compose](https://aspire.dev/deployment/docker-compose/), Kubernetes, and Azure Container Apps. See [Aspire pipelines](https://aspire.dev/deployment/pipelines/) for the deployment model and the supported targets.

Keep the following integration-specific points in mind for any publish target:

- The license parameter default is materialized into the manifest at publish time. Supply the license through Aspire parameter inputs in production so the value does not live in the published output. See [Supplying the license in production](#production-considerations-supplying-the-license-in-production).
- The Learning transport is blocked in publish mode.
- With SQL Server or PostgreSQL storage, message bodies stored in a volume are shared only where the target shares volumes between containers. On Azure Container Apps, use Azure Blob Storage or Amazon S3 for instances that share a database and schema. See [Message body storage](#configuring-servicecontrol-database-message-body-storage).

## Troubleshooting

### "No transport configured" exception at startup

`AddParticularPlatform` requires a transport to be configured via one of the `WithTransport*` extensions before any platform component can be wired. Call one of the extensions described in [Configuring the transport](#configuring-the-transport) on the platform builder. Alternatively, call `AddDefaultComponents()`, which falls back to the Learning transport when no transport has been set.

### Platform stays in `RuntimeUnhealthy` with no children

If `AddParticularPlatform` is called but no platform components are added, the integration marks the platform as `RuntimeUnhealthy` at startup and logs a warning that no child resources were added. Add components individually (see [Adding platform components individually](#adding-platform-components-individually)) or call `AddDefaultComponents()` to wire the standard topology.

### Error or Audit instance fails with a RavenDB error when using SQL Server or PostgreSQL storage

SQL Server and PostgreSQL storage require ServiceControl 7 or later. Earlier images ignore the storage settings and fall back to RavenDB, so setup fails with a RavenDB error. Docker reuses a `latest` image that is already on the machine, which can be an earlier version. Pull the current images with `docker pull particular/servicecontrol:latest` and `docker pull particular/servicecontrol-audit:latest`, or pin the images to version 7 or later as described in [Pinning container image versions](#production-considerations-pinning-container-image-versions).

### SQL Server setup fails because Full-Text Search is not installed

Error and Audit instance setup fails when the SQL Server has no Full-Text Search. Install it on the server, or use a container image with the `mssql-server-fts` package. See [SQL Server](#configuring-servicecontrol-database-sql-server).

### "No storage is registered for platform [name]" in Aspire host console

`AddDefaultComponents()` was called without a registered ServiceControl database, so it added a managed RavenDB container. Register the database before calling `AddDefaultComponents()`. To keep the same RavenDB container and its data, register it with `AddStorageRavenDB("<platform-name>-persistence")`.

### "More than one instance of ServiceControlAuditInstanceResource found" exception at startup

`AddDefaultComponents()` supports one instance of each component. When the AppHost adds several Audit instances, add the other components individually. See [Scaling out audit ingestion](#configuring-servicecontrol-database-sharing-a-database-between-instances-scaling-out-audit-ingestion).

### ServicePulse shows the monitoring panel as unavailable

`AddServicePulse` accepts an optional monitoring instance. When the monitoring argument is omitted, or `WithMonitoringInstance(null)` is called on the ServicePulse builder, ServicePulse runs without the monitoring panel. Pass an `IResourceBuilder<ServiceControlMonitoringInstanceResource>` to `AddServicePulse`, or call `WithMonitoringInstance(monitoring)` on the ServicePulse builder, to enable it. (`AddDefaultComponents()` always wires monitoring in automatically.)

### "Platform [name] has mismatched ServiceControl container image versions" in Aspire host console

This warning appears when the ServiceControl container images (error, audit, and monitoring instances) are configured with different version tags. For example:

snippet: aspire-components-version

All ServiceControl components (error, audit, and monitoring) should run the same [supported version](/servicecontrol/upgrades/supported-versions.md) to ensure compatibility. The warning lists each component with its configured image and tag so the mismatch is easy to identify.

To resolve the warning, ensure all ServiceControl instances use the same image tag, or remove explicit `.WithImage()` calls to use the default `latest` tag, which always refers to a compatible set of images.

 > [!NOTE]
 > This check only applies to ServiceControl instances. The ServicePulse image follows its own versioning and is not included in this validation.
