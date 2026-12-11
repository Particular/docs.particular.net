---
title: Sizing SQL Server and PostgreSQL storage
summary: Choose and size a SQL Server or PostgreSQL database for ServiceControl Error and Audit instances
component: ServiceControl
reviewed: 2026-12-08
---

With [SQL Server](/servicecontrol/storage/sqlserver/) or [PostgreSQL](/servicecontrol/storage/postgresql/) storage, the database runs on its own server or managed database service, not on the ServiceControl machine. This article covers how to choose between them and how to size the database for Audit and Error instances. For recommendations that apply to every ServiceControl machine, see [ServiceControl hardware considerations](/servicecontrol/servicecontrol-instances/hardware.md).

Audit and Error instances load the database differently:

- An Audit instance ingests a steady stream of messages, often at high rates, and deletes them when the retention period ends. Its database is usually much larger.
- An Error instance ingests failed messages, which tend to arrive in bursts, for example when a dependency is down. It keeps them until they are retried or archived, and bulk retries read and update many messages at once.

## Database location and operations

* Size, monitor, and back up the database server following the database vendor's guidance, or use a managed database service from the cloud provider.
* Keep the database close to the ServiceControl instance, in the same region or data center, as every ingested message is written to it.
* Plan capacity for the [external message body store](/servicecontrol/storage/external-body/) as well as the database.
* Use [separate databases](/servicecontrol/storage/#sharing-a-database) for Audit and Error instances in production, so that each can be sized for its own load.

## Choosing SQL Server or PostgreSQL

### Audit instances

PostgreSQL is recommended for Audit instances that ingest 100 messages per second or more for sustained periods. At these rates, removing expired audit data takes a large share of the database's I/O, and PostgreSQL does it far more cheaply than SQL Server:

- PostgreSQL stores audit data in daily partitions. The [retention sweep](/servicecontrol/how-purge-expired-data.md) removes expired data by dropping whole partitions, which takes about the same time however many messages a partition holds.
- SQL Server can't partition the audit tables, because a full-text index can't be aligned with a partition scheme. The retention sweep deletes expired rows in batches, and these deletes compete with ingestion and ServicePulse queries for I/O and transaction log throughput.

Particular Software tested both databases in Azure at a sustained 150 messages per second:

| | Azure Database for PostgreSQL flexible server | Azure SQL Database |
| --- | --- | --- |
| Compute | General Purpose, [Standard_D2ds_v5](https://learn.microsoft.com/en-us/azure/postgresql/compute-storage/concepts-compute): 2 vCores, 8 GiB of memory | [General Purpose, standard-series (Gen5), provisioned](https://learn.microsoft.com/en-us/azure/azure-sql/database/resource-limits-vcore-single-databases?view=azuresql#general-purpose---provisioned-compute---gen5): 4 vCores, 20.8 GB of memory |
| Storage | 500 GiB [Premium SSD v2](https://learn.microsoft.com/en-us/azure/postgresql/compute-storage/concepts-storage-premium-ssd-v2) | 400 GB data, 120 GB log |
| I/O limits | 3,750 IOPS and 85 MiB/s, set by the compute size. The disk alone allows 12,000 IOPS and 500 MB/s. | 1,280 data IOPS and 18 MiB/s of log throughput, set by the number of vCores |
| Ingestion | Kept up | Kept up |
| Retention sweep | Kept up | Fell behind; kept up after the database was moved to a larger tier |

Both databases can sustain this load. PostgreSQL did it at lower cost, on an instance with fewer vCores and less memory but a higher I/O limit. The tests ran on an early build of SQL storage and measured ingestion and retention, not ServicePulse query response times. Treat them as a starting point and validate the chosen size with a representative load.

### Error instances

Either database is suitable for Error instances. With both, the retention sweep deletes expired failed messages in batches, so PostgreSQL has no retention advantage here. Choose the database that the team already runs and monitors.

## Sizing an Audit instance database

The database requirements of an Audit instance depend on how many messages it ingests, how long it keeps them, and how they are queried:

- Ingestion rate determines write I/O and transaction log throughput. Each message adds a row, entries in several indexes, and an entry in the full-text index.
- Data size is approximately messages per day × [retention period](/servicecontrol/audit-instances/configuration.md#data-retention-servicecontrol-auditauditretentionperiod) in days × stored size per message. The stored size includes the headers, the body if it is stored inline, the indexes, and the full-text index. For example, messages with 3.5 KB of headers and a 1.5 KB inline body on average take about 11 KB each in SQL Server. At 50,000 messages per day and a 30-day retention period, that is about 16.5 GB.
- Endpoints that use the [SagaAudit plugin](/nservicebus/sagas/saga-audit.md) add a saga snapshot row for each saga change. Each row holds the saga data after the change, and details of the message that caused it and the messages it sent, but not their bodies. Saga snapshots expire with the same retention period as audit messages, so add them to the data size.
- Memory determines query response times. ServicePulse lists, counts, and searches audit messages across the whole retention period. When the indexes and frequently read data fit in memory, these queries are served from memory. When the database is much larger than the available memory, each query reads from storage, and its response time depends on the storage IOPS.

Retention adds load that differs by database:

- In SQL Server, the hourly retention sweep deletes the rows that expired in the past hour, in addition to the ingestion load. Leave I/O and transaction log headroom for it.
- In PostgreSQL, the retention sweep drops expired daily partitions, which adds little load.

Binary message bodies are stored in the [external message body store](/servicecontrol/storage/external-body/#inline-storage-and-compression), not in the database. Text bodies larger than [`MaxBodySizeToStore`](/servicecontrol/audit-instances/configuration.md#performance-tuning-servicecontrol-auditmaxbodysizetostore) are stored there too, but their first `MaxBodySizeToStore` bytes are also kept in the database so that full-text search can match them. Count that prefix in the stored size per message. Headers are always stored in the database.

## Sizing an Error instance database

Size an Error instance database for its peak load:

- Ingestion bursts determine write I/O and transaction log throughput. An outage in one dependency can send thousands of failed messages to the error queue within minutes. If the database can't keep up, the messages wait in the error queue until ingestion catches up. Each failed message adds a row, entries in several indexes and the full-text index, and a row for each failure group it belongs to.
- Bulk retries read each message in the retried group, together with its body from the database or the external message body store, and update its status. Retrying a group of thousands of messages adds this load on top of ingestion, which may still be running if the failures continue.
- Data size depends on how many failed messages are kept. Unresolved failed messages are never deleted automatically, so the database grows with the number of failures that nobody has retried or archived. Resolved and archived messages are deleted once the [error retention period](/servicecontrol/servicecontrol-instances/configuration.md#data-retention-servicecontrolerrorretentionperiod) has passed.
- Memory determines how quickly ServicePulse lists, groups, and searches failed messages, in the same way as for Audit instances.

The hourly retention sweep deletes expired resolved and archived messages in batches, along with their bodies in the external message body store. After a large retry or archive operation, the next sweeps have correspondingly more to delete once the retention period has passed.

## Cloud database services

Managed database services set I/O, memory, and log throughput limits by compute size. Check these limits for the chosen size as well as its storage size, and choose compute that keeps its performance under sustained load. Audit ingestion runs continuously, and an Error instance can stay busy through a long outage or a large bulk retry.

- In Azure SQL Database, use the [provisioned compute tier](https://learn.microsoft.com/en-us/azure/azure-sql/database/serverless-tier-overview?view=azuresql#scenarios), which suits steady usage. In the vCore purchasing model, [memory and IOPS limits rise with the number of vCores](https://learn.microsoft.com/en-us/azure/azure-sql/database/resource-limits-vcore-single-databases?view=azuresql), and so does log throughput, up to a maximum set by the service tier. In an elastic pool, the [per-database vCore limit](https://learn.microsoft.com/en-us/azure/azure-sql/database/resource-limits-vcore-elastic-pools?view=azuresql#database-properties-for-pooled-databases) also limits that database's memory and IOPS.
- In Azure Database for PostgreSQL flexible server, use the General Purpose or Memory Optimized tier. The [Burstable tier](https://learn.microsoft.com/en-us/azure/postgresql/compute-storage/concepts-compute) uses CPU credits, and Microsoft doesn't recommend it for production workloads. The IOPS available are the lower of the compute size's limit and the storage's limit. Larger compute sizes allow more IOPS, and storage IOPS depend on the disk type and size, or on provisioned IOPS.
- In Amazon RDS, [burstable T instance classes](https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/Concepts.DBInstanceClass.Types.html) run in Unlimited mode, so sustained load above their baseline CPU is billed as an extra charge. The IOPS available are the lower of the [instance class's limit and the storage's limit](https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/CHAP_Storage.html), and storage IOPS depend on the volume type and size, or on provisioned IOPS.

### Scaling up during upgrades

Some ServiceControl upgrades add or rebuild database indexes. The instance applies these changes during setup, before it starts ingesting again. On a large database, each index build reads the whole table, so on a tier with limited I/O the upgrade can take a long time. To shorten it:

1. Before upgrading, give the database more vCores and I/O within its current service tier.
2. Upgrade the instance.
3. When the upgrade has finished, scale the database back to its original size. With SQL Server, if the upgrade rebuilt the full-text index, wait until the index has been populated as well. SQL Server starts [populating the index](https://learn.microsoft.com/en-us/sql/relational-databases/search/populate-full-text-indexes?view=sql-server-ver17) as soon as setup creates it, and searches miss older messages until the population finishes.

To check the full-text population in SQL Server, run the following query against the instance's table. It returns `1` while the full population is still running. Once it has finished, `3` or `4` is expected while the instance is ingesting, because SQL Server is adding new messages to the index. For the other values, see [`TableFulltextPopulateStatus`](https://learn.microsoft.com/en-us/sql/t-sql/functions/objectpropertyex-transact-sql?view=sql-server-ver17#arguments). For an Audit instance, use `AuditMessages` in the instance's schema (`sc_audit` by default). For an Error instance, use `FailedMessages` in the instance's schema (the connection's default schema, usually `dbo`).

```sql
SELECT OBJECTPROPERTYEX(OBJECT_ID('sc_audit.AuditMessages'), 'TableFullTextPopulateStatus');
```

In Azure SQL Database, adding vCores within the same service tier typically takes less than five minutes, whatever the database size. Moving to a different service tier, such as from General Purpose to Business Critical, copies the data, which [typically takes up to 1 minute per GB](https://learn.microsoft.com/en-us/azure/azure-sql/database/single-database-scale?view=azuresql) in each direction.

Scaling the database can briefly disconnect it, and in Azure Database for PostgreSQL flexible server, changing the compute size [restarts the server](https://learn.microsoft.com/en-us/azure/postgresql/scale/concepts-scaling-resources). Scale it while the instance is stopped, or expect a short interruption.

## Signs that the database is under-sized

For both instance types:

- The [SQL storage retention health check](/servicecontrol/servicecontrol-instances/#notifications-health-monitoring-sql-storage-retention) fails: "ServiceControl Retention" for Error instances and "Audit retention" for Audit instances.
- The audit or error queue keeps growing because ingestion can't keep up. For an Error instance, a queue that grows during a burst and then drains is expected.
- Ingestion, retention, or retry commands fail with timeouts. See [`ServiceControl/Database/CommandTimeout`](/servicecontrol/servicecontrol-instances/configuration.md#sql-server-and-postgresql-storage-servicecontroldatabasecommandtimeout) for Error instances and [`ServiceControl.Audit/Database/CommandTimeout`](/servicecontrol/audit-instances/configuration.md#sql-server-and-postgresql-storage-servicecontrol-auditdatabasecommandtimeout) for Audit instances.
- In SQL Server, the database reaches its data I/O, log throughput, or memory limits, and Query Store wait statistics are dominated by buffer I/O or log rate waits.
- In PostgreSQL, the database reaches its IOPS or memory limits. Use `pg_stat_statements` to find the slowest queries, and the cloud provider's metrics for IOPS.

For Audit instances:

- The database keeps growing after the retention period has passed.
- ServicePulse is slow to show audit messages, or doesn't show all of them. When an Audit instance doesn't respond within the Error instance's [`ServiceControl/QueryTimeoutInSeconds`](/servicecontrol/servicecontrol-instances/configuration.md#performance-tuning-servicecontrolquerytimeoutinseconds), the Error instance logs a remote instance timeout and returns only the results it has, with the `X-Particular-Incomplete-Results` response header.

For Error instances:

- ServicePulse is slow to show failed messages or failure groups.
- Bulk retries take a long time to start or to finish.

ServicePulse queries are limited by [`ServiceControl/QueryTimeoutInSeconds`](/servicecontrol/servicecontrol-instances/configuration.md#performance-tuning-servicecontrolquerytimeoutinseconds) for Error instances and [`ServiceControl.Audit/QueryTimeoutInSeconds`](/servicecontrol/audit-instances/configuration.md#performance-tuning-servicecontrol-auditquerytimeoutinseconds) for Audit instances. Raising them lets slow queries finish, so results are complete, but pages stay just as slow. To make them faster, add memory or I/O capacity to the database.
