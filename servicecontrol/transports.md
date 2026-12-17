---
title: Transport configuration
summary: ServiceControl can be configured to use one of the supported message transports, which are configured for each instance type
reviewed: 2026-12-08
component: ServiceControl
---

ServiceControl can be configured to use one of the supported [message transports](/transports/), which are configured for each instance type using the following settings:

* ServiceControl (Error) instance: [`ServiceControl/TransportType`](/servicecontrol/servicecontrol-instances/configuration.md#transport-servicecontroltransporttype)
* Audit instance: [`ServiceControl.Audit/TransportType`](/servicecontrol/audit-instances/configuration.md#transport-servicecontrol-audittransporttype)
* Monitoring instance: [`Monitoring/TransportType`](/servicecontrol/monitoring-instances/configuration.md#transport-monitoringtransporttype)

The value for the `TransportType` settings can be any of the following:

| Message Transport | `TransportType` values |
|-|-|
| [Azure Service Bus](#azure-service-bus) | `NetStandardAzureServiceBus` |
| [Azure Queue Storage](#azure-queue-storage) | `AzureStorageQueue` |
| [Amazon Simple Queue Service (SQS)](#amazon-sqs) | `AmazonSQS` |
| [RabbitMQ](#rabbitmq)<br/><i>See topology options below.</i> | `RabbitMQ.QuorumConventionalRouting`<br/>`RabbitMQ.ClassicConventionalRouting`<br/>`RabbitMQ.QuorumDirectRouting`<br/>`RabbitMQ.ClassicDirectRouting` |
| [SQL Server](#sql) | `SQLServer` |
| [PostgreSQL](#postgresql) | `PostgreSQL` |
| [IBM MQ](#ibm-mq) | `IBMMQ` |
| [Google Pub/Sub](#google-pubsub) | `GooglePubSub` |
| [Microsoft Message Queuing (MSMQ)](#msmq) | `MSMQ` |

## Azure Service Bus

### Topic-per-event topology for integration events

Starting with version 6.4.0, ServiceControl runs versions of the Azure Service Bus transport that, by default, use [topic-per-event topology](/transports/azure-service-bus/topology.md), as opposed to previously used [single-topic topology](/transports/azure-service-bus/topology.md?version=asbs_4). This breaking change affects the publishing of [integration events](/servicecontrol/contracts.md).

In order to continue using the single-topic topology, the topic name has to be specified explicitly using the `TopicName=<topic-bundle-name>` connection string option.

> [!WARNING]
> If any subscribers exist for these integration events, and these endpoints have not yet been upgraded to NServiceBus.Transport.AzureServiceBus 5.x, then ServiceControl must be configured to use `TopicName=bundle-<topic-bundle-name>`

The new topology uses the event type's full name as the topic name to which an event is published, e.g., `servicecontrol.contracts.messagefailed`. This mapping can be customized by providing the [topology description in JSON](/transports/azure-service-bus/configuration.md#entity-creation-topology-mapping-options) using `ServiceControl.Transport.ASBS/Topology` application setting or `ServiceControl_Transport_ASBS_Topology` environment variable.

Furthermore, in addition to the [connection string options of the transport](/transports/azure-service-bus/configuration.md#configuring-an-endpoint), the following ServiceControl-specific options are available:

* `TransportType=AmqpWebSockets` - Configures the transport to use [AMQP over websockets](/transports/azure-service-bus/configuration.md#connectivity).
* `TopicName=<topic-bundle-name>` - Specifies the [topic name](/transports/azure-service-bus/configuration.md#entity-creation) to be used by the instance. The default value is `bundle-1`.

The `QueueLengthQueryDelayInterval` option, which applies only to the Monitoring instance, is documented separately under [Queue length monitoring](#azure-service-bus-queue-length-monitoring).

### Enabling Managed Identity

The following options can be used to enable [Managed Identity](https://learn.microsoft.com/en-us/azure/active-directory/managed-identities-azure-resources/overview) authentication:

* Setting the connection string to a [fully-qualified namespace](https://learn.microsoft.com/en-us/dotnet/api/azure.messaging.servicebus.servicebusclient.fullyqualifiednamespace) (eg. `my-namespace.servicebus.windows.net`)
  * With this setting, a [`DefaultAzureCredential`](https://learn.microsoft.com/en-us/dotnet/api/azure.identity.defaultazurecredential) will be used.
  * No connection string options can be used when using a fully-qualified namespace.
* Specifying the connection string option `Authentication=Managed Identity`
  * The fully-qualified namespace will be parsed from the `Endpoint=sb://my-namespace.servicebus.windows.net/` connection string option
  * When specifying a managed identity for the connection string, a [`ManagedIdentityCredential`](https://learn.microsoft.com/en-us/dotnet/api/azure.identity.managedidentitycredential) will be used.
  * Set the `ClientId=some-client-id` connection string option to use a specific [user-assigned identity](https://learn.microsoft.com/en-us/azure/active-directory/managed-identities-azure-resources/overview#managed-identity-types)

#### Usage reporting with managed identity

With either option above, [usage reporting](/servicepulse/usage-reporting-setup.md#connection-setup-azure-service-bus) reuses the identity the transport connects with to read the namespace's metrics, so `LicensingComponent/ASB/TenantId`, `ClientId`, and `ClientSecret` are not needed. Assign that identity the [**Monitoring Reader**](https://learn.microsoft.com/en-us/azure/azure-monitor/fundamentals/roles-permissions-security#monitoring-reader) role on the namespace, in addition to its Service Bus role.

### Enabling Certificate Authentication

ServiceControl can authenticate to Azure Service Bus as an app registration's service principal that signs in with a [certificate](https://learn.microsoft.com/en-us/entra/identity-platform/certificate-credentials), instead of using a shared access signature. This uses `DefaultAzureCredential` with the Azure SDK's [certificate environment settings](https://learn.microsoft.com/en-us/dotnet/api/azure.identity.environmentcredential?view=azure-dotnet).

1. Create or select a Microsoft Entra app registration. In **Certificates & secrets > Certificates**, upload the public certificate. See [Register an application and upload a certificate](https://learn.microsoft.com/en-us/entra/identity-platform/howto-create-service-principal-portal#option-1-recommended-upload-a-trusted-certificate-issued-by-a-certificate-authority).
2. On the Azure Service Bus namespace, open **Access control (IAM)** and [assign](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-assignments-portal) the application's service principal the [**Azure Service Bus Data Owner**](https://learn.microsoft.com/en-us/azure/role-based-access-control/built-in-roles/integration#azure-service-bus-data-owner) role. This grants ServiceControl access to its queues and permission to manage transport entities.
3. Place the certificate and its private key on the ServiceControl host in a PEM or PFX file. Grant the account running the ServiceControl instance read access to the file.
4. Set the instance's transport connection string to only the fully-qualified namespace:

   ```text
   my-namespace.servicebus.windows.net
   ```

   Use the appropriate connection setting for the instance:

   | Instance | Environment variable | Configuration setting |
   | --- | --- | --- |
   | Error | `SERVICECONTROL_CONNECTIONSTRING` | [Error instance connection string](/servicecontrol/servicecontrol-instances/configuration.md#transport-nservicebustransport) |
   | Audit | `SERVICECONTROL_AUDIT_CONNECTIONSTRING` | [Audit instance connection string](/servicecontrol/audit-instances/configuration.md#transport-nservicebustransport) |
   | Monitoring | `MONITORING_CONNECTIONSTRING` | [Monitoring instance connection string](/servicecontrol/monitoring-instances/configuration.md#transport-nservicebustransport) |

   In an application configuration file, set `NServiceBus/Transport` in the `connectionStrings` section to the same namespace value. In the ServiceControl Management Utility (SCMU), set the transport connection string in the instance settings.

   Do not include `sb://`, a trailing slash, or additional connection string options. This means none of the connection string options on this page, such as `TopicName` or `EnablePartitioning`, can be used with certificate authentication. Do not use `Authentication=Managed Identity`: that selects `ManagedIdentityCredential`, which does not use the application certificate.

5. Make these environment variables available to the ServiceControl process:

   | Environment variable | Value |
   | --- | --- |
   | `AZURE_TENANT_ID` | The app registration's Directory (tenant) ID. |
   | `AZURE_CLIENT_ID` | The app registration's Application (client) ID. |
   | `AZURE_CLIENT_CERTIFICATE_PATH` | The absolute path to the PEM or PFX file containing the certificate and private key. |
   | `AZURE_CLIENT_CERTIFICATE_PASSWORD` | The password protecting a PFX file. Omit for a PEM file or a PFX file without a password; the Azure SDK supports passwords only for PFX files. |

   Leave `AZURE_CLIENT_SECRET` unset. If both a client secret and a certificate are configured, the Azure SDK selects the client secret.

   For an instance installed as a Windows service, set them as system environment variables in **System Properties > Advanced > Environment Variables > System variables**, then restart the computer. The [service control manager does not pass changed environment variables to services](https://learn.microsoft.com/en-us/windows/win32/services/service-startup), so restarting only the service is not enough. System environment variables are readable by every account on the machine, so rely on the certificate file's permissions from step 3, not only on its password.

6. Restart the ServiceControl instance after changing its connection or environment settings.

#### Usage reporting with a certificate

[Usage reporting](/servicepulse/usage-reporting-setup.md#connection-setup-azure-service-bus) reuses this identity to read the namespace's metrics, so `LicensingComponent/ASB/TenantId`, `ClientId`, and `ClientSecret` are not needed. Assign the application's service principal the [**Monitoring Reader**](https://learn.microsoft.com/en-us/azure/azure-monitor/fundamentals/roles-permissions-security#monitoring-reader) role on the namespace, in addition to its Service Bus role.

Usage reporting uses the certificate only when the transport connection string is the namespace alone, as in step 4. With a [shared access signature](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-sas) connection string, usage reporting still needs its own client secret, even if the certificate environment variables are set.

### Enabling Partitioned Entities

Support for partitioned entities can be enabled by adding the following connection string parameter:

* `EnablePartitioning=<True|False>` — Configures the transport to create entities that support partitioning. The default value is `false`.

### Enabling Hierarchical Entities

chip: Added in version 6.12.0

As of version 6.12.0 of ServiceControl, support for hierarchical entities can be enabled by adding the following connection string parameter:

* `HierarchyNamespace=<hierarchyNamespacePrefix>` — Configures the transport to use [a hierarchy namespace prefix](/transports/azure-service-bus/configuration.md#entity-creation-hierarchy-namespace). The default value is `null`, which means no hierarchy namespace is used.

This isolates the ServiceControl instance to the hierarchy, so an instance-per-hierarchy would be required to monitor multiple hierarchies.

#### Configuring a single ServiceControl instance for multiple hierarchies

Endpoints configured with a hierarchy namespace will use error, audit, and monitoring queues prefixed with the hierarchy namespace.  To monitor all hierarchies with a single ServiceControl installation:
1. Configure ServiceControl error, audit, and monitoring instances as you would without using a hierarchy namespace.
2. For each hierarchy-specific error, audit, and monitoring queue that you wish to monitor centrally, configure [auto-forwarding for their corresponding queues in Azure](https://learn.microsoft.com/en-us/azure/service-bus-messaging/enable-auto-forward#update-the-auto-forward-setting-for-an-existing-queue) to forward messages to the central error, audit, and monitoring queues.

#### Previous versions

Previous versions of ServiceControl can still be configured on a per-hierarchy basis. At a minimum, the error queue name needs the prefix prepended to it, separated by a `/`.  If monitoring or auditing is enabled, they also need to be modified.

For example, given a hierarchy namespace of `my-hierarchy` and error, audit, and monitoring queues named `error`, `audit`, and `monitoring`:
- The [error queue name](/servicecontrol/servicecontrol-instances/configuration.md#transport-servicebuserrorqueue) would need to be set to `my-hierarchy/error`.
- The [audit queue name](/servicecontrol/audit-instances/configuration.md#transport-servicebusauditqueue) would need to be set to `my-hierarchy/audit`.
- The [monitoring queue name](/servicecontrol/monitoring-instances/configuration.md#transport-monitoringerrorqueue) would need to be set to `my-hierarchy/monitoring`.

### Queue length monitoring

> [!NOTE]
> This setting applies only to the [Monitoring instance](/servicecontrol/monitoring-instances/), which is the only instance type that tracks queue lengths.

The Monitoring instance periodically queries the Azure Service Bus namespace to refresh the [queue length](/monitoring/metrics/definitions.md#metrics-captured-queue-length) metric shown in ServicePulse monitoring:

* `QueueLengthQueryDelayInterval=<value_in_milliseconds>` - The delay between successive queue length refresh queries. The default value is 500 ms. Increase this value if Azure Service Bus rate throttling is observed.

### Example connection string

> [!NOTE]
> When using the [Azure Service Bus emulator](https://learn.microsoft.com/en-us/azure/service-bus-messaging/overview-emulator), the default connection string points to `localhost` for the Endpoint value. That results in an error being logged during the startup of ServiceControl instances. The error can be safely ignored as it doesn't affect ServiceControl operations, instead it's related to the throughput and licensing portion of Servicecontrol, which will be anyway not available when using the Azure Service Bus emulator. It's possible to prevent the error from showing up in the logs by creating an alias for `localhost` containing a `.`, such as `servicebus-emulator.local`, or by specifying an IP address, such as `127.0.0.1`, for the Endpoint value.

```text
Endpoint=sb://[namespace].servicebus.windows.net; SharedSecretIssuer=<owner>;SharedSecretValue=<someSecret>;QueueLengthQueryDelayInterval=<IntervalInMilliseconds(Default=500ms)>;TopicName=<TopicBundleName(Default=bundle-1)>;EnablePartitioning=<true|false(Default=false)>;HierarchyNamespace=<hierarchyNamespacePrefix>
```

## Azure Queue Storage

ServiceControl does not add any connection settings beyond the Azure Storage connection string.

### Example connection string

```text
DefaultEndpointsProtocol=[http|https];AccountName=<MyAccountName>;AccountKey=<MyAccountKey>;Subscriptions Table=tablename
```

## RabbitMQ

RabbitMQ contains different `TransportType` options based on the topology and queue type used by the system:

| Queue Type | Topology | `TransportType` value |
| --- | --- | --- |
| [Quorum](https://www.rabbitmq.com/docs/quorum-queues) | [Conventional](/transports/rabbitmq/routing-topology.md#conventional-routing-topology) | `RabbitMQ.QuorumConventionalRouting` (Preferred) |
| [Quorum](https://www.rabbitmq.com/docs/quorum-queues) | [Direct](/transports/rabbitmq/routing-topology.md#direct-routing-topology) | `RabbitMQ.QuorumDirectRouting` |
| [Classic](https://www.rabbitmq.com/docs/classic-queues) | [Conventional](/transports/rabbitmq/routing-topology.md#conventional-routing-topology) | `RabbitMQ.ClassicConventionalRouting` |
| [Classic](https://www.rabbitmq.com/docs/classic-queues) | [Direct](/transports/rabbitmq/routing-topology.md#direct-routing-topology) | `RabbitMQ.ClassicDirectRouting` |

In addition to the [connection string options of the transport](/transports/rabbitmq/connection-settings.md), the following options are available:

* `UseExternalAuthMechanism=true|false(default)` - Specifies that an [external authentication mechanism should be used for client authentication](/transports/rabbitmq/connection-settings.md#transport-layer-security-support-certificate-authentication).
* `DisableRemoteCertificateValidation=true|false(default)` - Allows ServiceControl to connect to the broker [even if the remote server certificate is invalid](/transports/rabbitmq/connection-settings.md#transport-layer-security-support-remote-certificate-validation).

These options are available in version 6.5 and above:

* `ManagementApiUrl=<SCHEME://HOST:PORT>` - The URL of the RabbitMQ management API. If this option is not set, the transport will attempt to automatically generate the URL based on the broker connection string.
* `ManagementApiUserName=<USERNAME>` - The username used to connect to the RabbitMQ management API. If this option is not set, the credentials from the broker connection string will be used.
* `ManagementApiPassword=<PASSWORD>` - The password used to connect to the RabbitMQ management API. If this option is not set, the credentials from the broker connection string will be used.
* `ValidateDeliveryLimits=<true(default)|false>` - Controls the [delivery limit validation](/transports/rabbitmq/connection-settings.md#delivery-limit-validation) of the ServiceControl queues.

### Example connection string

```text
host=<HOSTNAME>;username=<USERNAME>;password=<PASSWORD>;DisableRemoteCertificateValidation=<true|false(default)>;UseExternalAuthMechanism=<true|false(default)>;ValidateDeliveryLimits=<true(default)|false>;ManagementApiUrl=<SCHEME://HOST:PORT>;ManagementApiUserName=<USERNAME>;ManagementApiPassword=<PASSWORD>
```

### Exchange and queue durability

ServiceControl requires durable exchanges and queues and does not support endpoints that use [non-durable exchanges and queues](/transports/rabbitmq/routing-topology.md#controlling-exchange-and-queue-durability). RabbitMQ cannot change the durability of an existing exchange or queue, so switching endpoints to durable ones means deleting and recreating them.

## SQL

**versions 4.4 and above:**

In addition to the [connection string options of the transport](/transports/sql/connection-settings.md#connection-configuration), the following ServiceControl-specific options are available:



* `Queue Schema=<schema_name>` - Specifies a custom schema for the ServiceControl input queue.
* `Subscriptions Table=<subscription_table_name>` - Specifies SQL subscription table name.
  * *Optional* `Subscriptions Table=<subscription_table_name>@<schema>` - to specify the schema.
  * *Optional* `Subscriptions Table=<subscription_table_name>@<schema>@<catalog>` - to specify the schema and catalog.


**version 6.18.0 and above:**

The following options tune queue length monitoring (the data behind the throughput graphs) and are available:

* `QueueLengthQueryDelayInterval=<value_in_milliseconds>` - The base interval between queue length refresh queries. The default value is 1000 ms, matching the finest monitoring resolution (one data point per second). This is the cadence used whenever any monitored queue has messages.
* `QueueLengthQueryMaxDelayInterval=<value_in_milliseconds>` - The upper bound for the adaptive back-off. While *every* monitored queue is empty, the interval ramps from `QueueLengthQueryDelayInterval` up to this value, reducing query load on an idle system; it returns to the base interval as soon as any queue has messages. The default value is 10000 ms. Set it equal to `QueueLengthQueryDelayInterval` to disable back-off and poll at a constant cadence.

### Example connection string

```text
Data Source=<SQLInstance>;Initial Catalog=nservicebus;Integrated Security=True;Queue Schema=myschema;Subscriptions Table=tablename@schema@catalog;QueueLengthQueryDelayInterval=1000;QueueLengthQueryMaxDelayInterval=10000
```

## PostgreSQL

In addition to the [connection string options of the transport](/transports/postgresql/connection-settings.md#connection-configuration), the following ServiceControl-specific options are available:

* `Queue Schema=<schema_name>` - Specifies a custom schema for the ServiceControl input queue.
* `Subscriptions Table=<subscription_table_name>` - Specifies PostgreSQL subscription table name.
  * *Optional* `Subscriptions Table=schema.tablename` - to specify the schema with a simple table name.
  * *Optional* `Subscriptions Table=schema.multi.table.name` - to specify the schema with a table name containing `.`.
  * *Optional* `Subscriptions Table==&quot;multi.table.name=&quot;` - to specify a table name containing `.` without a schema. In this case, `Queue Schema` will be used if specified, otherwise the default schema (`public`) will be used.
* `Token Authentication=<AzureEntraId|AwsRdsIam>` - Signs in with a Microsoft Entra ID or AWS IAM access token instead of a password. Requires `Username` and no `Password`. See [PostgreSQL token authentication](/servicecontrol/storage/postgresql/#authentication-token-authentication).
* `Token Scope=<scope>` - The Microsoft Entra scope of the server, for use with `Token Authentication=AzureEntraId` when ServiceControl cannot work it out from the host name.

### Example connection string

```text
Server=<ServerName>;Database=nservicebus;Port=5432;User Id=<Username>;Password=<Password>;Queue Schema=myschema;Subscriptions Table=schema.tablename
```

## Amazon SQS

The following ServiceControl connection string options are available:

* `AccessKeyId=<value>` - AssessKeyId value,
* `SecretAccessKey=<value>` - SecretAccessKey value,
* `Region=<value>` - Region transport [option](/transports/sqs/configuration-options.md#region),
* `QueueNamePrefix=<value>` - Queue name prefix transport [option](/transports/sqs/configuration-options.md#queue-name-prefix),
* `TopicNamePrefix=<value>` - Topic name prefix transport [option](/transports/sqs/configuration-options.md#topic-name-prefix)
* `S3BucketForLargeMessages=<value>` - S3 bucket for large messages [option](/transports/sqs/configuration-options.md#offload-large-messages-to-s3),
* `S3KeyPrefix=<value>` - S3 key prefix [option](/transports/sqs/configuration-options.md#offload-large-messages-to-s3-key-prefix).
* `DoNotWrapOutgoingMessages=true` - Do not wrap outgoing messages [option](/transports/sqs/configuration-options.md#do-not-wrap-message-payload-in-a-transport-envelope).
* `ReservedBytesInMessageSize=<value>` - Available from 7.3 - Reserve bytes in message size calculation [option](/transports/sqs/configuration-options.md#reserve-bytes-when-calculating-message-size).

> [!NOTE]
> When using SQS as the transport for local development, it is possible to configure ServiceControl to connect to a LocalStack instance.
> Refer to the [documentation](/nservicebus/aws/local-development.md) about how to configure the environment to use LocalStack.

### Example connection string

```text
Region=<REGION>;QueueNamePrefix=<prefix>;TopicNamePrefix=<prefix>;AccessKeyId=<ACCESSKEYID>;SecretAccessKey=<SECRETACCESSKEY>;S3BucketForLargeMessages=<BUCKETNAME>;S3KeyPrefix=<KEYPREFIX>
```

## IBM MQ

ServiceControl uses a URI-based connection string to configure the IBM MQ transport. The connection string format is:

```
mq://[user[:password]]@host[:port]/[QueueManagerName]?[options]
```

The following connection string options are available:

| Option | Description | Default |
|:---|---|---|
| `channel` | SVRCONN channel name | `DEV.ADMIN.SVRCONN` |
| `topicprefix` | Prefix for topic names and topic strings | `DEV` |
| `appname` | Application name shown in IBM MQ monitoring tools | _(assembly name)_ |
| `sslkeyrepo` | SSL key repository (`*SYSTEM`, `*USER`, or file path) | _(none)_ |
| `cipherspec` | SSL cipher specification (must match SVRCONN channel) | _(none)_ |
| `sslpeername` | Distinguished name pattern of the server certificate | _(none)_ |

If no port is specified, the default IBM MQ port `1414` is used. If no queue manager name is specified, `QM1` is used.

### Example connection string

```text
mq://admin:passw0rd@mq-server.example.com:1414/QM1?channel=APP.SVRCONN&topicprefix=PROD
```

### Example connection string with SSL

```text
mq://admin:passw0rd@mq-server.example.com:1414/QM1?channel=APP.SVRCONN&topicprefix=PROD&sslkeyrepo=*SYSTEM&cipherspec=TLS_RSA_WITH_AES_256_CBC_SHA256
```

See the [IBM MQ transport connection settings](/transports/ibmmq/connection-settings.md) for details on individual settings.

## Google Pub/Sub

### Connection string

The connection string accepts these keys, and all of them are optional:

| Key | Maps to |
|-|-|
| `ProjectId` | The transport's [`ProjectId`](/transports/google-pub-sub/configuration.md#project) |
| `ResourceNamePrefix` | The transport's [`ResourceNamePrefix`](/transports/google-pub-sub/configuration.md#resource-name-prefix) |
| `ServiceEndpoint` | The transport's [`ServiceEndpoint`](/transports/google-pub-sub/configuration.md#service-endpoint) |
| `EmulatorDetection` | The transport's [`EmulatorDetection`](/transports/google-pub-sub/configuration.md#emulator) |

Without `ProjectId`, the transport reads the `GOOGLE_CLOUD_PROJECT` or `GCLOUD_PROJECT` environment variable, then the Google Cloud metadata server. The metadata server only answers on a Google Cloud resource, so set `ProjectId`, or one of the environment variables, on an instance that does not run on Google Cloud.

### Credentials

ServiceControl uses [Application Default Credentials (ADC)](/transports/google-pub-sub/configuration.md#credentials) for every instance. Credentials cannot be placed in the connection string.

An instance that runs as a Windows service cannot use credentials created by `gcloud auth application-default login`, because they are stored in the profile of the signed-in user. Set `GOOGLE_APPLICATION_CREDENTIALS` as a system environment variable that holds the path to a credentials file. The account the service runs as needs read access to that file.

### Resource name prefix

Set the same `ResourceNamePrefix` on ServiceControl and on every endpoint. Endpoints and ServiceControl use the prefix to build the same topic names; with different prefixes, endpoints send failed and audited messages to topics ServiceControl does not read.

Endpoints that subscribe to [ServiceControl's integration events](/servicecontrol/contracts.md) must also use the same prefix.

### Permissions

[Setup](/servicecontrol/queues.md#queue-setup) creates the topics and subscriptions each instance needs. At run time, an instance lists the project's subscriptions, reads and consumes its own, and publishes to the topics of the queues it sends to. See the transport's [permissions](/transports/google-pub-sub/operations-scripting.md#permissions) for the roles each operation needs.

### Emulator

For local development, point an instance at the [Pub/Sub emulator](/transports/google-pub-sub/configuration.md#emulator) by setting the connection string to `EmulatorDetection=EmulatorOnly` and the `PUBSUB_EMULATOR_HOST` environment variable to the emulator's address. Do not use the emulator in production.

### Behavior and limitations

* ServiceControl uses `ReceiveOnly`, the strongest [transaction mode](/transports/google-pub-sub/transaction-support.md) the transport supports. The retry dequeuer requests `SendsAtomicWithReceive` and falls back to `ReceiveOnly`, so forwarding a retried message and acknowledging its staged copy are separate operations, and a retry can forward a message twice.
* After turning on [`EnableExternalIntegrationsPublishing`](/servicecontrol/servicecontrol-instances/configuration.md#host-settings-servicecontrolenableexternalintegrationspublishing), run setup again so it creates the topics of the integration events.
* The transport drops headers with an empty value, including a header a user empties while [editing a failed message](/servicepulse/intro-editing-messages.md).
* A subscription keeps messages for 7 days by default. A failed or audited message that waits in the error or audit queue longer than that, for example while an instance is down, is lost.
* The Monitoring instance reports no [queue length](/monitoring/metrics/definitions.md#metrics-captured-queue-length) for this transport.
* ServiceControl has no broker query for usage reporting on this transport. See [usage reporting setup](/servicepulse/usage-reporting-setup.md#connection-setup-google-pubsub).

### Example connection string

```text
ProjectId=<PROJECTID>;ResourceNamePrefix=<PREFIX>;ServiceEndpoint=<HOST:PORT>;EmulatorDetection=<ProductionOnly|EmulatorOnly|EmulatorOrProduction>
```

## MSMQ

To configure MSMQ as the transport, ensure the MSMQ service has been installed and configured as outlined in [MSMQ configuration](/transports/msmq/#msmq-configuration).

> [!NOTE]
> Any settings that specify a queue name for a queue that is not located on the same machine as the ServiceControl instance must use `queuename@machinename` addresses to refer to that queue.

> [!WARNING]
> MSMQ transport is not available when running ServiceControl on containers.
