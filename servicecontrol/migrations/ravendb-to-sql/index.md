---
title: Migrating from RavenDB to SQL storage
summary: How to move ServiceControl Error and Audit instances from RavenDB to SQL Server or PostgreSQL storage
isUpgradeGuide: true
reviewed: 2026-12-10
component: ServiceControl
---

SQL Server and PostgreSQL storage are available from ServiceControl 7. Upgrading an existing instance doesn't change its storage: it continues to use RavenDB with its existing data. How to move to SQL storage depends on the instance type:

| Instance | How to move to SQL storage |
| --- | --- |
| [Audit instance](#audit-instances) | Replace it with a new Audit instance that uses SQL storage. No data migration is needed. |
| [Error instance](#error-instances) | From version 7.1, switch the instance to SQL storage in place. The instance copies its data from RavenDB. |

> [!WARNING]
> Do not change `StorageType` on an existing instance and start it without following the migration procedure. The data is not moved, and the instance starts with empty storage.

## Audit instances

Audit data isn't migrated. Audit instances delete audit messages when the [audit retention period](/servicecontrol/audit-instances/configuration.md#data-retention-servicecontrol-auditauditretentionperiod) ends, so instead of moving the data, replace the RavenDB Audit instance with a new Audit instance that uses SQL storage, and let the data in the old instance expire:

1. Upgrade the Error instance and the existing Audit instances to ServiceControl 7. See [Upgrade ServiceControl from version 6 to version 7](/servicecontrol/upgrades/6to7.md).
1. Create a new Audit instance that uses [SQL Server](/servicecontrol/storage/sqlserver/) or [PostgreSQL](/servicecontrol/storage/postgresql/) storage, and add it to the [remote instances](/servicecontrol/servicecontrol-instances/remotes.md) of the Error instance.
1. Disable audit queue ingestion on the old Audit instance. The old instance stops storing new audit messages, stays available for queries, and continues to delete audit messages when the retention period ends.
1. When the old Audit instance is empty, after the audit retention period, decommission it.

Until the old instance is decommissioned, the Error instance queries both Audit instances, so ServicePulse shows audit messages from both.

[Replacing an Audit instance](/servicecontrol/migrations/replacing-audit-instances/) describes each step for ServiceControl Management, PowerShell, and containers, including how to check that the old instance is empty.

## Error instances

chip: From ServiceControl 7.1

An Error instance can move its data from RavenDB to SQL storage. The instance is switched in place and keeps its name, queues, and configuration. The data the instance needs to start is copied during a short outage, and the rest is copied in the background after the instance has started on SQL storage.

See [Migrating an Error instance from RavenDB to SQL storage](error-instances.md) for the procedure, the [Error instance migration reference](error-instances-reference.md) for what is copied and the options of the migration command, and [troubleshooting the Error instance migration](error-instances-troubleshooting.md) for how to resolve problems.

Error and Audit instances can be moved independently, in either order. An Error instance that uses RavenDB can use Audit instances that use SQL storage, and the other way around.
