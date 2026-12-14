---
title: Usage Reporting Setup
summary: How to set up ServicePulse for usage reporting
component: ServicePulse
reviewed: 2026-12-14
related:
  - servicepulse/usage-reporting-with-servicepulse
redirects:
  - servicepulse/usage-config
---

This document describes the settings required for collecting usage data to generate a [usage report](usage-reporting-with-servicepulse.md) in ServicePulse.

> [!NOTE]
> The usage data collection functionality requires ServicePulse version 1.40 or later, and ServiceControl version 5.4 or later.

## Connection setup

In most scenarios, existing ServiceControl error instance connection settings will be used to establish a connection to the broker.

![usage-setup-connections](images/usage-setup-connection.png "width=600")

If there is a connection problem, specific usage settings can be provided as environment variables or directly in the [ServiceControl.exe.config](/servicecontrol/servicecontrol-instances/configuration.md) file.

The Usage Setup tab provides easy copy/paste functionality to obtain the required settings in the correct format, based on configuration type.

Refer to the [Diagnostics](#diagnostics) tab to diagnose connection issues.

### Azure Service Bus

ServiceControl reads the message counts for each queue from the namespace's [metrics in Azure Monitor](https://learn.microsoft.com/en-us/azure/service-bus-messaging/monitor-service-bus-reference). This requires a Microsoft Entra identity, either a [managed identity](https://learn.microsoft.com/en-us/entra/identity/managed-identities-azure-resources/overview) or a [service principal](https://learn.microsoft.com/en-us/entra/identity-platform/app-objects-and-service-principals), that has the [**Monitoring Reader**](https://learn.microsoft.com/en-us/azure/azure-monitor/fundamentals/roles-permissions-security#monitoring-reader) role on the namespace. For a minimal permission set, see [Minimum permissions](#connection-setup-azure-service-bus-minimum-permissions).

Azure Service Bus supports two methods to authenticate: [Microsoft Entra ID and shared access signatures (SAS)](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-authentication-and-authorization). The method that the transport connection string uses determines which identity ServiceControl uses to read the metrics:

| Transport connection string | Identity used to read the metrics | Settings required |
| --- | --- | --- |
| [Microsoft Entra ID authentication](/servicecontrol/transports.md#azure-service-bus-enabling-managed-identity): a fully qualified namespace, or `Authentication=Managed Identity` | The same identity the transport uses | None |
| [Shared access signature (SAS)](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-sas): `Endpoint=sb://…;SharedAccessKeyName=…;SharedAccessKey=…` | A separate service principal with a client secret | `TenantId`, `ClientId`, and `ClientSecret` |

In both cases, setting `SubscriptionId` to the [Azure subscription](https://learn.microsoft.com/en-us/azure/azure-portal/get-subscription-tenant-id#find-your-azure-subscription) that contains the namespace is recommended. If it is not set, ServiceControl will use the first subscription that the identity can access, and report that it cannot find the namespace if the namespace is not in that first subscription.

**When the transport uses Microsoft Entra ID authentication**, [assign the **Monitoring Reader** role](https://learn.microsoft.com/en-us/azure/role-based-access-control/role-assignments-portal) on the namespace to the managed identity or service principal that the transport uses. `TenantId`, `ClientId`, and `ClientSecret` are not needed, and ServiceControl ignores them if they are set. With a fully qualified namespace, ServiceControl uses [`DefaultAzureCredential`](https://learn.microsoft.com/en-us/dotnet/api/azure.identity.defaultazurecredential?view=azure-dotnet), so the identity can also be a service principal that authenticates with a [certificate credential](https://learn.microsoft.com/en-us/entra/identity-platform/certificate-credentials) or a [federated identity credential](https://learn.microsoft.com/en-us/entra/workload-id/workload-identity-federation), configured through [environment variables](https://learn.microsoft.com/en-us/dotnet/api/overview/azure/identity-readme?view=azure-dotnet#environment-variables). For step-by-step certificate instructions, see [Enabling Certificate Authentication](/servicecontrol/transports.md#azure-service-bus-enabling-certificate-authentication).

**When the transport uses a shared access signature (SAS)**, create a separate service principal for ServiceControl:

1. Create an app registration for ServiceControl, and note its **Application (client) ID** and **Directory (tenant) ID**.
2. Add a [client secret](https://learn.microsoft.com/en-us/entra/identity-platform/how-to-add-credentials?tabs=client-secret) to the app registration.
3. Assign the app registration's service principal the **Monitoring Reader** role on the namespace.
4. Configure `TenantId`, `ClientId`, and `ClientSecret` on the ServiceControl instance. See [Settings](#connection-setup-azure-service-bus-settings).

The setup can be done via the [portal](#connection-setup-azure-service-bus-using-azure-portal) or [CLI](#connection-setup-azure-service-bus-using-azure-cli).

#### Using Azure Portal

To use the Azure Portal:

1. Create the app registration (SAS only):
    - Navigate to: **Home > App registrations**
    - Select **➕ New registration**
    - On the **Overview** page, note the **Application (client) ID** and **Directory (tenant) ID**
2. Add a client secret (SAS only):
    - Navigate to: **{application name} > Certificates & secrets > Client secrets**
    - Select **➕ New client secret**, and note the secret's **Value**
3. Assign the **Monitoring Reader** role:
    - Navigate to: **Home > Service Bus > {service bus namespace} > Access control (IAM)**
    - Select: **➕ Add > Add role assignment**
    - Enter:
      - Role: `Monitoring Reader`
      - Assign access to: **User, group, or service principal** for the app registration, or **Managed identity** for a managed identity
      - Members: Select **➕ Select members > {application or managed identity name}**
    - Select: **Review + assign**

#### Using Azure CLI

To use the Azure CLI or scripting:

```ps1
# Set context first
az account set --subscription "YourAzureSubscriptionName"

# Create the app registration and its service principal (SAS only)
$applicationId = az ad app create --display-name ServiceControlUsageReporting --query appId --output tsv
az ad sp create --id $applicationId

# Add a client secret (SAS only). The output shows the ClientSecret (password) and TenantId (tenant)
az ad app credential reset --id $applicationId --append

# Store who gets the role: the app registration's ID, or the principal ID of the managed identity the transport uses
$assigneeId = $applicationId

# List subscription ID
az servicebus namespace list

# Store your Subscription ID
$subscriptionId = "<Your Subscription ID>"

# List resource group
az group list

# Store resource group and namespace names
$resourceGroupName = "<Your Resource Group Name>"
$namespaceName = "<Your Namespace Name>"

# Assign role to resource group
$scope = "/subscriptions/$subscriptionId/resourceGroups/$resourceGroupName"

# or to specific resource in resource group
$scope = "/subscriptions/$subscriptionId/resourceGroups/$resourceGroupName/providers/Microsoft.ServiceBus/namespaces/$namespaceName"
# end alternative

# Assign the Monitoring Reader role
az role assignment create --assignee $assigneeId --role "Monitoring Reader" --scope $scope
```

#### Settings

Refer to the [Usage Reporting when using the Azure Service Bus transport](/servicecontrol/servicecontrol-instances/configuration.md#usage-reporting-when-using-the-azure-service-bus-transport) section of the ServiceControl config file for an explanation of the Azure Service Bus-specific settings.

#### Minimum Permissions

The built-in role [`Monitoring Reader`](https://learn.microsoft.com/en-us/azure/azure-monitor/fundamentals/roles-permissions-security#monitoring-reader) is sufficient to access the required Azure Service Bus metrics.

To restrict permissions to the minimal required set, create a custom role with the following permissions:

```json
{
    "properties": {
        "roleName": "myrolename",
        "description": "",
        "assignableScopes": [
            "/subscriptions/xxxxxxxxxxxxxxxxxxxxx"
        ],
        "permissions": [
            {
                "actions": [
                    "Microsoft.ServiceBus/namespaces/read",
                    "Microsoft.ServiceBus/namespaces/providers/Microsoft.Insights/metricDefinitions/read",
                    "Microsoft.ServiceBus/namespaces/queues/read",
                    "Microsoft.ServiceBus/namespaces/disasterRecoveryConfigs/read",
                    "Microsoft.Resources/subscriptions/read",
                    "Microsoft.Resources/subscriptions/resources/read",
                    "Microsoft.Insights/Metrics/Read"
                ],
                "notActions": [],
                "dataActions": [],
                "notDataActions": []
            }
        ]
    }
}
```

The `Microsoft.ServiceBus` permissions are required to read queue names and metric data from Azure Monitor. The `Microsoft.Resources/subscriptions` permissions are required in order to locate the Service Bus namespace within the Azure subscription. The `Microsoft.Insights/Metrics/Read` permissions are required to find the available metrics.

When the transport connection string uses a [Geo-Recovery alias](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-geo-dr), ServiceControl reads the disaster recovery configuration of each namespace in the subscription to find the namespace that the alias points to. This requires the `Microsoft.ServiceBus/namespaces/disasterRecoveryConfigs/read` permission.

### Amazon SQS

#### Settings

Refer to the [Usage Reporting when using the Amazon SQS transport](/servicecontrol/servicecontrol-instances/configuration.md#usage-reporting-when-using-the-amazon-sqs-transport) section of the ServiceControl config file for an explanation of the Amazon SQS-specific settings.

#### Minimum Permissions

```json
{
    "Version": "2012-10-17",
    "Statement": [
        {
            "Sid": "VisualEditor0",
            "Effect": "Allow",
            "Action": "cloudwatch:GetMetricStatistics",
            "Resource": "*"
        },
        {
            "Sid": "VisualEditor1",
            "Effect": "Allow",
            "Action": "sqs:ListQueues",
            "Resource": "*"
        }
    ]
}
```

### SQL Server

#### Settings

Refer to the [Usage Reporting when using the SqlServer transport](/servicecontrol/servicecontrol-instances/configuration.md#usage-reporting-when-using-the-sqlserver-transport) section of the ServiceControl config file for an explanation of the SQL Server-specific settings.

#### Minimum Permissions

User with rights to query [INFORMATION_SCHEMA].[COLUMNS] table.

### PostgreSQL

#### Settings

Refer to the [Usage Reporting when using the PostgreSQL transport](/servicecontrol/servicecontrol-instances/configuration.md#usage-reporting-when-using-the-postgresql-transport) section of the ServiceControl config file for an explanation of the PostgreSQL Server-specific settings.

#### Minimum Permissions

User with rights to query [INFORMATION_SCHEMA].[COLUMNS] table.

### RabbitMQ

#### Settings

Refer to the [Usage Reporting when using the RabbitMQ transport](/servicecontrol/servicecontrol-instances/configuration.md#usage-reporting-when-using-the-rabbitmq-transport) section of the ServiceControl config file for an explanation of the RabbitMQ-specific settings.

Querying of metrics from RabbitMQ requires the [management plugin](https://www.rabbitmq.com/docs/management) to be enabled, access to the management API, and the broker version at least 3.10.0. Statistics collection must not be disabled on the broker (`management.disable_stats` and `management_agent.disable_metrics_collector` must not be set to `true`).

Access to the management API is configured using [connection string options](/servicecontrol/transports.md#rabbitmq).

#### Minimum permissions

ServiceControl only uses read-only management API calls to collect usage data. It reads the broker overview, the list of queues with their message statistics, and the bindings of each queue. It does not read the content of any message.

The user that ServiceControl uses to access the management API needs:

- The `monitoring` tag.
- A permission entry on the virtual host of the endpoints. The configure, write, and read patterns can be empty (`""`).

The `administrator` and `management` tags are not required.

Granting the user an empty `read` pattern also prevents it from retrieving messages through the management API. RabbitMQ requires `read` permission on a queue for the "Get messages" operation (`POST /api/queues/{vhost}/{queue}/get`) and refuses the request with `ACCESS_REFUSED` otherwise.

#### Using a separate user for usage reporting

By default, ServiceControl uses the credentials from the transport connection string for the management API. To restrict what the usage reporting credentials can do, create a dedicated user and configure it using the `ManagementApiUserName` and `ManagementApiPassword` connection string options. ServiceControl continues to use the credentials in the connection string for sending and receiving messages.

For example, to create a user that can query metrics but cannot read, write, or declare any queue:

```shell
rabbitmqctl add_user sc_usage '<PASSWORD>'
rabbitmqctl set_user_tags sc_usage monitoring
rabbitmqctl set_permissions -p <VHOST> sc_usage "" "" ""
```

Then reference the user in the ServiceControl connection string:

```text
host=<HOSTNAME>;virtualhost=<VHOST>;username=<TRANSPORT_USERNAME>;password=<TRANSPORT_PASSWORD>;ManagementApiUrl=<SCHEME://HOST:PORT>;ManagementApiUserName=sc_usage;ManagementApiPassword=<PASSWORD>
```

The transport uses the same management API credentials to [validate delivery limits](/transports/rabbitmq/connection-settings.md#delivery-limit-validation) on quorum queues at startup. If the transport needs to create a policy, a user with only the `monitoring` tag cannot do so, and ServiceControl fails to start with a `401 (Unauthorized)` error.

To keep validation enabled, have a broker administrator configure the required delivery limit policies before starting ServiceControl with the `monitoring` user. For example, start ServiceControl once with management API credentials that allow the transport to create the policies, then switch to the `monitoring` user. As long as the queues already meet the transport's requirements, the transport does not need to create policies.

If the policies cannot be configured, set `ValidateDeliveryLimits=false` in the connection string to skip validation.

> [!WARNING]
> With delivery limit validation disabled, the transport cannot ensure that messages are not lost after repeated retries. Review the [delivery limit validation](/transports/rabbitmq/connection-settings.md#delivery-limit-validation) documentation before disabling it.

To verify the permissions, use the credentials of the usage reporting user to call the management API. URL-encode the virtual host and queue names in the request paths. For example, replace `<VHOST>` with `%2F` for the default virtual host (`/`).

The first two requests must succeed and the last one must be refused:

```shell
curl -u sc_usage:<PASSWORD> http://<HOST>:15672/api/overview
curl -u sc_usage:<PASSWORD> "http://<HOST>:15672/api/queues/<VHOST>?page=1&page_size=10"
curl -u sc_usage:<PASSWORD> -X POST -H "content-type: application/json" \
  -d '{"count":1,"ackmode":"ack_requeue_true","encoding":"auto"}' \
  http://<HOST>:15672/api/queues/<VHOST>/<QUEUE>/get
```

#### Limiting the permissions of the transport user

When ServiceControl is installed only to collect usage data and [error message ingestion is disabled](/servicecontrol/servicecontrol-instances/configuration.md#recoverability-servicecontrolingesterrormessages), the user in the transport connection string only needs access to the queues and exchanges that ServiceControl itself creates:

| Name | Purpose |
|---|---|
| `Particular.ServiceControl` | Main queue of the instance (named after the instance) |
| `Particular.ServiceControl.staging` | Created by the instance |
| `Particular.ServiceControl.Errors` | Created by the instance |
| `ServiceControl.ThroughputData` | Receives usage data from the Monitoring instance (the name is configurable using the [`LicensingComponent/ServiceControlThroughputDataQueue`](/servicecontrol/servicecontrol-instances/configuration.md#usage-reporting-when-using-servicecontrol-licensingcomponentservicecontrolthroughputdataqueue) setting) |

Adjust the pattern to match the configured instance name and throughput data queue name. When error ingestion is disabled, the transport user does not need access to the `error` queue.

Grant `configure`, `write`, and `read` permissions on these names using a pattern, for example:

```shell
rabbitmqctl set_permissions -p <VHOST> sc_transport \
  '^(Particular\.ServiceControl(\.(staging|Errors))?|ServiceControl\.ThroughputData)$' \
  '^(Particular\.ServiceControl(\.(staging|Errors))?|ServiceControl\.ThroughputData)$' \
  '^(Particular\.ServiceControl(\.(staging|Errors))?|ServiceControl\.ThroughputData)$'
```

A user restricted this way cannot read from, write to, or declare queues that belong to endpoints. ServiceControl does not use the NServiceBus delayed delivery infrastructure (the `nsb.v2.delay-*` queues and exchanges), so no permissions are required for them.

> [!NOTE]
> These permissions are sufficient when error ingestion is disabled. They do not cover the features that require ServiceControl to send messages to endpoints, such as retrying failed messages.

#### Connection usage

Every ServiceControl instance keeps open connections to the broker, and each connection counts toward any connection limit configured on the virtual host or for the user. When a limit is reached, ServiceControl fails to start and logs an error similar to `NOT_ALLOWED - access to vhost '/' refused for user '<USER>': connection limit (<N>) is reached`.

The error instance uses the following connections:

| Connection | Number of connections |
|---|---|
| `Particular.ServiceControl` (main queue: message pump and publish) | 2 |
| `Particular.ServiceControl.staging` (publish) | 1 |
| `ServiceControl.ThroughputData` (usage data from the Monitoring instance: message pump and publish) | 2 |
| `error` (error ingestion: message pump and publish) | 2 |

Disabling [error message ingestion](/servicecontrol/servicecontrol-instances/configuration.md#recoverability-servicecontrolingesterrormessages) removes the two `error` connections, reducing the total from 7 to 5. Usage data is collected using the management API over HTTP, which does not use any additional broker connections. Each additional ServiceControl instance opens its own connections.

### MSMQ

MSMQ does not support native querying of metrics. Use [audit and monitoring data](#audit-and-monitoring-data) instead.

### IBM MQ

IBM MQ does not support native querying of metrics. Use [audit and monitoring data](#audit-and-monitoring-data) instead.

### Azure Queue Storage

Azure Queue Storage does not support native querying of metrics. Use [audit and monitoring data](#audit-and-monitoring-data) instead.

### Google Pub/Sub

ServiceControl does not collect usage data directly from Google Pub/Sub. Use [audit and monitoring data](#audit-and-monitoring-data) instead.

## Audit and monitoring data

For transports that do not support querying broker-side metrics, ServiceControl generates the usage report from data collected by the Audit and/or Monitoring instances. To enable this:

- Auditing
  - install the [Audit](./../servicecontrol/audit-instances) instance
  - configure [auditing](./../nservicebus/operations/auditing.md) on all NServiceBus endpoints
- Monitoring
  - install the [Monitoring](./../monitoring) instance
  - configure [metrics](./../monitoring/metrics) on all NServiceBus endpoints

## Diagnostics

The Diagnostics tab helps to diagnose any connection issues to the broker, as well as the audit and monitoring instances.

![usage-setup-diagnostics](images/usage-setup-diagnostics.png "width=600")

After making any setting changes, press the `Refresh Connection Test` button to verify whether the problem is resolved.
If unable to resolve the issue, open a [non-critical support case](https://particular.net/support) and include the diagnostic output.

## Report masks

Sensitive information can be anonymized in the usage report. Endpoint, queue, and machine names sometimes contain customer, project, or product names; any such word can be masked so that it is redacted (obfuscated) before the report is generated and never leaves the environment.

Specify the words to anonymize in the `Mask Report Data` tab, one word per line. Every occurrence of a listed word is replaced in the generated report.

![usage-setup-masks](images/usage-setup-masks.png "width=600")
