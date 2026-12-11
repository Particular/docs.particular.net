---
title: ServiceControl Hardware Considerations
summary: Hardware recommendations for running ServiceControl instances
component: ServiceControl
reviewed: 2026-12-08
---

This article provides recommendations for the machines that run ServiceControl instances, whatever storage they use. The database requirements depend on the storage type; see [database requirements](#database-requirements).

## General recommendations

* Use a dedicated set of production servers, or container hosts, for ServiceControl instances (Error, Audit, and Monitoring).

> [!IMPORTANT]
> It's recommended to not install more than one instance of each [type](/servicecontrol/#servicecontrol-instance-types) (Error, Audit, and Monitoring) per server.

### Scaling ServiceControl

When possible, scale *up* a single machine to handle system load. When scaling up is not an option, ServiceControl may be scaled *out* by partitioning audit processing between multiple instances. See [Multiple ServiceControl Instances](remotes.md) for more details.

### Ongoing server performance monitoring

The requirements for a server hosting ServiceControl may change over time as the system evolves. It's important to continuously monitor the CPU, RAM, disk I/O, and network I/O for the server running ServiceControl to ensure adequate resources are available for overall system health.

Disk, CPU, RAM, and network performance may be monitored using the Windows Resource Monitor and/or Windows Performance counters.

### Hosting in the cloud

ServiceControl can be hosted in the cloud by:

- Using a virtual machine
- Using a container hosting service.

The database can also run in the cloud; see the [database requirements](#database-requirements) for the chosen storage type.

## Database requirements

Error and Audit instances store their data in a database. What the database needs depends on the [storage type](/servicecontrol/storage/):

- **Embedded RavenDB**, as deployed by the ServiceControl Management Utility and PowerShell, runs on the same machine as the instance, so that machine must be sized and provisioned as a database server. See [hardware for RavenDB storage](/servicecontrol/storage/ravendb/hardware.md).
- **The RavenDB container or an external RavenDB server** runs on its own machine or container host. Size that machine following the [hardware for RavenDB storage](/servicecontrol/storage/ravendb/hardware.md).
- **SQL Server and PostgreSQL** run on their own server or managed database service. See [sizing SQL Server and PostgreSQL storage](/servicecontrol/storage/sql-sizing.md).

Monitoring instances do not store data and do not need a database.

## Improving performance

These suggestions apply to every storage type. For RavenDB-specific tuning, see [improving RavenDB performance](/servicecontrol/storage/ravendb/hardware.md#improving-performance).

### Message size / MaxBodySizeToStore

In general, [the smaller the messages](https://particular.net/blog/putting-your-events-on-a-diet), the faster ServiceControl will process audit records. For larger message payloads, consider using the [data bus feature](/nservicebus/messaging/claimcheck/).

For audit messages, lower the [`ServiceControl.Audit/MaxBodySizeToStore`](/servicecontrol/audit-instances/configuration.md#performance-tuning-servicecontrol-auditmaxbodysizetostore) setting to reduce the size of the data stored in the database. This setting will only reduce load if non-binary [serialization](/nservicebus/serialization/) is used. What happens to larger bodies depends on the storage type:

- With RavenDB storage, larger bodies are not stored, and ServicePulse cannot show the message body for messages that exceed the limit.
- With SQL Server and PostgreSQL storage, larger bodies are stored in the [external message body store](/servicecontrol/storage/external-body/) and remain viewable. Their first `MaxBodySizeToStore` bytes are also kept in the database for full-text search. Audit instances without an external store [do not store large or binary bodies](/servicecontrol/storage/external-body/#storage-providers-servicecontrol-auditmessagebodystoragetype).

### Tune ingestion concurrency and writers

Ingestion throughput depends on the transport, storage, and message mix, so there is no universal setting that is guaranteed to be faster. Test changes with a representative load, and monitor CPU, RAM, disk, network, and index lag before and after each change.

The following example raises the concurrency level and the number of parallel writers. The parallel writer settings are available from ServiceControl 7. Error instances support concurrent writers only with SQL Server and PostgreSQL storage; RavenDB error instances always use one writer.

```bash
# Error instance (SQL Server or PostgreSQL storage only)
SERVICECONTROL_MAXIMUMCONCURRENCYLEVEL=100
SERVICECONTROL_ERRORINGESTIONMAXPARALLELWRITERS=4

# Audit instance
SERVICECONTROL_AUDIT_MAXIMUMCONCURRENCYLEVEL=100
SERVICECONTROL_AUDIT_AUDITINGESTIONMAXPARALLELWRITERS=4
```

The batch size is not set, so each writer uses a batch size of `25` (concurrency divided by writers), and the batch timeout keeps its default of 100 milliseconds. More concurrency and writers increase resource pressure on the server and storage. Custom message enrichers must be thread-safe when multiple writers are used. See the [Error instance performance settings](/servicecontrol/servicecontrol-instances/configuration.md#performance-tuning) and [Audit instance performance settings](/servicecontrol/audit-instances/configuration.md#performance-tuning) for details.
