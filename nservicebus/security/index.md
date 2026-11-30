---
title: Security
summary: Message encryption and security guidance for NServiceBus transports, persistence, and ServiceControl
reviewed: 2026-11-30
isLearningPath: true
redirects:
 - nservicebus/security/encryption
---

Use the security controls in your transport and persistence technologies to protect queues and data stores. Use message encryption to protect sensitive data within a message.

## Shared Security Concepts

- [Message property encryption](/nservicebus/security/property-encryption.md) ([property encryption sample](/samples/encryption/basic-encryption/))
- [Message body encryption](/nservicebus/security/body-encryption.md) ([transport mutator sample](/samples/encryption/message-body-encryption/))
- [Generating secure encryption keys](/nservicebus/security/generating-encryption-keys.md)

The body encryption examples show where to add encryption in the message pipeline. The example mutators do not encrypt data.

## Transports

### [Azure Queue Storage Transport](/transports/azure-storage-queues/)

- [Security recommendations for Azure Queue Storage](https://learn.microsoft.com/en-us/azure/storage/queues/security-recommendations)
- [Azure Storage encryption for data at rest](https://learn.microsoft.com/en-us/azure/storage/common/storage-service-encryption)

### [Azure Service Bus Transport](/transports/azure-service-bus/)

- [Azure Service Bus authentication and authorization](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-authentication-and-authorization)
- [Queue-scoped permissions for NServiceBus endpoints](/transports/azure-service-bus/queue-scoped-permissions.md)

### [SQL Server Transport](/transports/sql/)

- [Securing SQL Server](https://learn.microsoft.com/en-us/sql/relational-databases/security/securing-sql-server?view=sql-server-ver17)
- [SQL Server encryption](https://learn.microsoft.com/en-us/sql/relational-databases/security/encryption/sql-server-encryption?view=sql-server-ver17)

### [MSMQ Transport](/transports/msmq/)

- [Subscription authorization](/transports/msmq/subscription-authorisation.md)
- [MSMQ permissions](/transports/msmq/#permissions)

### [RabbitMQ Transport](/transports/rabbitmq/)

- [Transport Layer Security (TLS) support](/transports/rabbitmq/connection-settings.md#transport-layer-security-support)

### [Amazon SQS Transport](/transports/sqs/)

- [Identity and access management for Amazon SQS](https://docs.aws.amazon.com/AWSSimpleQueueService/latest/SQSDeveloperGuide/security-iam.html)
- [Encryption at rest in Amazon SQS](https://docs.aws.amazon.com/AWSSimpleQueueService/latest/SQSDeveloperGuide/sqs-server-side-encryption.html)

## Persistences

### [SQL Persistence](/persistence/sql/)

- [Securing SQL Server](https://learn.microsoft.com/en-us/sql/relational-databases/security/securing-sql-server?view=sql-server-ver17)
- [SQL Server encryption](https://learn.microsoft.com/en-us/sql/relational-databases/security/encryption/sql-server-encryption?view=sql-server-ver17)

### [Azure Table Persistence](/persistence/azure-table/)

- [Authorize access to Azure tables with Microsoft Entra ID](https://learn.microsoft.com/en-us/azure/storage/tables/authorize-access-azure-active-directory)
- [Azure Storage encryption for data at rest](https://learn.microsoft.com/en-us/azure/storage/common/storage-service-encryption)

### [RavenDB Persistence](/persistence/ravendb/)

- [RavenDB security overview](https://docs.ravendb.net/7.2/server/security/overview)
- [RavenDB encryption at rest](https://docs.ravendb.net/7.2/server/security/encryption/encryption-at-rest)

### [NHibernate Persistence](/persistence/nhibernate/)

- [Securing SQL Server](https://learn.microsoft.com/en-us/sql/relational-databases/security/securing-sql-server?view=sql-server-ver17)
- [SQL Server encryption](https://learn.microsoft.com/en-us/sql/relational-databases/security/encryption/sql-server-encryption?view=sql-server-ver17)

## [Service Control](/servicecontrol/)

- [Securing access to ServiceControl](/servicecontrol/securing-servicecontrol.md)
- [Configuring a non-privileged service account](/servicecontrol/configure-non-privileged-service-account.md)

## Security Advisories

See [published security advisories](/security-advisories/published-advisories/) for affected versions and fixes.
