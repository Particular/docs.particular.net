---
title: ServiceControl Troubleshooting
summary: Troubleshooting ServiceControl installation and common issues
component: ServiceControl
reviewed: 2026-12-01
---

> [!NOTE]
> Many issues can be resolved by upgrading to the [latest version of ServiceControl](https://particular.net/downloads) and by ensuring the host meets the [hardware considerations for ServiceControl](/servicecontrol/servicecontrol-instances/hardware.md).

## Check configuration

Review the instance configuration for each instance:

* Windows services store configuration in an `*.exe.config` file next to the executable, which can be found in ServiceControl Management by clicking on the Installation Path and opening the configuration file from Windows Explorer.
* Container instances load all configuration from environment variables.

## Service stops unexpectedly

ServiceControl instances are configured to stop when essential dependencies (such as the message transport) are unavailable for too long, so that administrators are notified of the problem.

ServiceControl Windows Services are configured for automatic restart via Windows Service recoverability policy. The services are restarted 1 minute after the unplanned shutdown.

## Service fails to start

There are various reasons that can cause the ServiceControl Windows Service to fail to start. Details can be found in the [ServiceControl logs](logging.md).

In Windows applications, a critical exception thrown at service startup is reported via an error message in the `Application` Windows Event Log.

## ServiceControl instance upgrade failure

During a ServiceControl instance upgrade, the ServiceControl Management Utility (SCMU) may fail to activate the new version and also fail to automatically restore the previous version. When this occurs, SCMU displays the following error:

> Error while making new version active and unsuccessful in restoring previous version. Manually restore `<InstallPath>.old` to `<InstallPath>` to repair instance.

> [!NOTE]
> This error is commonly caused by antivirus or anti-malware software scanning the installation folder which should be [excluded from such checks](servicecontrol-in-practice.md#anti-virus-checks).

The previous version's files are stored in a folder with an `.old` suffix. To restore the instance manually:

1. Stop the Windows service for the affected instance if it is still running
2. Delete or rename the current installation folder
3. Rename the `.old` folder back to the original name
4. Start the Windows service

The instance will run on the previous version. After confirming the instance is healthy, the upgrade can be retried via SCMU.

Contact [Particular support](https://particular.net/support) if the issue persists.

## The port is already in use (Windows)

When adding a ServiceControl instance the configured port number is checked to ensure it is available. This is not infallible though as another application or service that uses the same port may not be running at the time the service is added.

If the service fails to start, check if the configured port (typically port 33333) is available. To do this, open an elevated command prompt and issue the following command:

```bash
netstat -a -b
```
or install and use the provided [ServiceControl Management PowerShell module](https://www.powershellgallery.com/packages/Particular.ServiceControl.Management) cmdlet to check a specific port:

snippet: ps-testport

## Missing queue

The service expects to be able to connect to the error, audit and forwarding queues specified in the configuration. If the configuration has been manually changed ensure the specified queues exist.

## Cannot connect to the queues

Some transports have access controls built into them. Ensure the instance has sufficient rights to access the queues.

## Service won't start after changing service accounts (Windows)

 1. The service account has read access to the directory the service is installed
 1. The service account has read/write access to the database and logs directories specified in the configuration.
 1. The service account has the logon as a service privilege.
 1. Confirm that the service account has sufficient rights to manage the configured queues. See [Configuring a Non-Privileged Service Account](configure-non-privileged-service-account.md) for a breakdown of the queues to check.

## Service fails to start: SqlException certificate chain not trusted

If ServiceControl fails to start and the logs contain the following exception, then ServiceControl is not able to connect to the SQL Server instance. This applies to the SQL Server transport and, from ServiceControl 7, to SQL Server storage.

```
Microsoft.Data.SqlClient.SqlException
  HResult=0x80131904
  Message=A connection was successfully established with the server, but then an error occurred during the login process. (provider: SSL Provider, error: 0 - The certificate chain was issued by an authority that is not trusted.)
  Source=Core Microsoft SqlClient Data Provider
```

When encryption is enabled, SQL Server uses a certificate to encrypt communication between itself and ServiceControl. Version 4 of the `Microsoft.Data.SqlClient` package includes a [breaking change](https://github.com/dotnet/SqlClient/pull/1210) to set `Encrypt=true` by default (the previous default was `false`) which causes this exception.

To fix this error, [update the SQL Server installation with a valid certificate and update the ServiceControl machine to trust this certificate](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/enable-encrypted-connections-to-the-database-engine) or add `Encrypt=False` to the connection string if encryption is truly not necessary.

## Unable to connect to ServiceControl from ServicePulse

Attempt to connect to the ServiceControl instance's URL using a web browser. A valid response with JSON data should be returned. If not, verify that network configuration and/or firewall settings do not block access to the ServiceControl port specified in the URL.

> [!NOTE]
> Before changing firewall setting to expose ServiceControl read [Securing ServiceControl](securing-servicecontrol.md).

## Resolve messages that cannot be retried

If certain messages are not scheduled for retry and the logs show the following message then the database could be in an inconsistent state:

```txt
2020-10-16 13:31:58.9863|190|Info|ServiceControl.Recoverability.RetryProcessor|Retry batch RetryBatches/1c33af76-8177-494d-ae9a-af060cefae02 cancelled as all matching unresolved messages are already marked for retry as part of another batch.
2020-10-16 13:31:59.2826|173|Info|ServiceControl.Recoverability.InMemoryRetry|Retry operation bf05499a-9261-41ec-9b49-da40e22a6f20 completed. 1 messages skipped, 0 forwarded. Total 1.
```

The internal *FailedMessageRetries* collection must be purged in order to restore retries for such messages.

1. Upgrade to the [latest ServiceControl version](https://particular.net/downloads)
1. Ensure that currently there are no retry operations active
1. [Access the ServiceControl database](/servicecontrol/storage/ravendb/accessing-database.md)
1. Select the "FailedMessageRetries" collection in the left tree
1. Delete all documents in the collection

## SmartScreen blocks the installer (Windows)

The installer is [code signed](https://en.wikipedia.org/wiki/Code_signing), but [SmartScreen](https://en.wikipedia.org/wiki/Microsoft_SmartScreen) (called Windows SmartScreen, Windows Defender SmartScreen and SmartScreen Filter in different places) may classify the code signing certificate as "untrusted" and block the installer from running until permission is granted by the user.

Although the installer is code signed correctly with a certificate owned by "NServiceBus Ltd", SmartScreen will block it from running until Microsoft has built enough "trust" in the certificate. One of the main inputs to building that trust is when users grant permission to run the installer. To grant permission to run the installer, click "Run Anyway". This will no longer be required when Microsoft decides to trust the certificate.

When building ServiceControl, all build artifacts are virus scanned to ensure no viruses or malware are shipped with the installer packages.

## Stale indexes

Instances that use RavenDB storage keep their data in a RavenDB database. Indexes are used by RavenDB as way to query the documents. This indexing is done asynchronously in the background and is triggered whenever data is added or changed. The benefit of asynchronous indexing is that it allows the server to respond quickly even when large amounts of data has changed and avoids costly table scan operations.

A downside of this is that indexes are not updated immediately and can become stale. A healthy system has indexes updated in milliseconds, while a system under load can take up to several seconds to update the indexes. When indexes get very stale, the process of updating them can last for a long duration and can affect data presented and started tasks.

The `Error Database Index Lag` and `Audit Database Index Lag` custom checks look for index lag every 5 minutes. An index lags when it is stale and its last indexing run was more than 1 minute ago. When at least one index lags, the custom check fails with the following message:

> At least one index is significantly stale. If this custom check persists, pause ingestion so the index(es) can recover: start the instance in maintenance mode for an embedded database, or stop the instance for an external RavenDB server. See log file for more details. Visit `https://docs.particular.net/search?q=servicecontrol+troubleshooting` for more information.

ServiceControl 6 uses a different message for the same failure:

> At least one index significantly stale. Please run maintenance mode if this custom check persists to ensure index(es) can recover. See log file for more details. Visit `https://docs.particular.net/search?q=servicecontrol+troubleshooting` for more information.

ServiceControl logs an entry for each lagging index with the time since its last indexing run. The entry is a warning when that time is over 1 minute and an error when it is over 10 minutes:

```txt
Index [ExpiryKnownEndpointsIndex] IndexingLag 00:12:34.5678901 is above error threshold (00:10:00). Pause ingestion to let indexes catch up: use maintenance mode for an embedded database, or stop the instance for an external RavenDB server
```

This can be resolved by temporarily stopping message ingestion to let the indexes catch up:

* For Windows instances, launch the ServiceControl instance in [maintenance mode](/servicecontrol/storage/ravendb/accessing-database.md#windows-deployment-maintenance-mode), which runs the database but does not ingest new messages.
* For container instances, stop the ServiceControl container temporarily, but keep the connected database container running.

While message ingestion is disabled, the database engine still runs and messages will continue to queue. This ensures that any tasks related to index rebuilding or index scanning can run without interruption. This is useful to resolve situations where the storage isn't fast enough to do both message ingestion and index operations, such as when an unexpected spike in message processing occurred.

Consider upgrading the storage if these errors persist.

If index lag occurs frequently and the indexes use the Corax search engine, [migrate the indexes to Lucene](#indexes-using-the-corax-search-engine). Lucene indexes update faster and use less memory for the ServiceControl workload.

Contact [Particular support](https://particular.net/support) for assistance.

## Index errors

Index issues are usually automatically corrected at start-up time but sometimes index issues require manual intervention. When unrecoverable index issues occur the following custom check message is visible:

> Detected RavenDB index errors, please start maintenance mode and resolve the following issues:

Sometimes indexes get corrupted. Resolve these errors by [accessing the ServiceControl database](/servicecontrol/storage/ravendb/accessing-database.md) and inspecting the errors directly.

Contact [Particular support](https://particular.net/support) for assistance.

## High CPU utilization

> [!WARNING]
> Avoid forcibly terminating the ServiceControl process (e.g. through Task Manager) as this can cause index corruption and can trigger the index rebuilding process. In turn, this causes long and excessive resource utilization for large databases.

If a ServiceControl instance shows high CPU utilization, it's usually due to:

- Unclean process termination forcing ServiceControl internal database to validate indexes consistency at the next startup.
- Rebuilding of indexes which requires all database records to be read and indexed.
- Large messages ingestion due to a massive backlog of messages in the queue.

Usually this fixes itself over time as long as the process is not terminated. Again, do not forcibly terminate the process. Always use Windows Services, PowerShell, or the ServiceControl Management Utility to stop and start the service.

> [!NOTE]
> It is recommended to host ServiceControl instances on isolated (virtual) machines with dedicated (non-shared) resources not to affect any other process when ServiceControl requires a lot of system resources.

Resolution:

- Ensure all the latest performance enhancements are available by having the latest version of ServiceControl installed. The most recent version is available at <https://particular.net/downloads>
- Ensure storage disks are **at least** capable of 7,500 IOPS as stated in the [hardware recommendations for RavenDB storage](/servicecontrol/storage/ravendb/hardware.md#disk-recommendations). If the system continuously produces messages or generates many or substantial messages (several kilobytes or larger), ServiceControl requires even faster disks than specified by the **minimum** requirements.
- Ensure no custom checks shown in ServicePulse indicate index issues. The log file could indicate the type of index issues (See [stale indexes](#stale-indexes), and [index errors](#index-errors))
- Ensure the RavenDB indexes use the Lucene search engine. Indexes that still use Corax are reported by the `Error Database Search Engine` or `Audit Database Search Engine` custom check, see [indexes using the Corax search engine](#indexes-using-the-corax-search-engine)
- Consider disabling message bodies and headers *Full-Text search* as this causes most resource utilization for CPU and disk IO. This can be disabled in the latest version of ServiceControl by configuring each ServiceControl instance: open configuration (gear icon), scroll down to Advanced Configuration and set "Full-Text Search On Message Bodies" to Off, finally select Save, and then restart the instance.

> [!WARNING]
> Disabling *Full-Text Search* causes text search to be unavailable in ServicePulse.

## API is slow

If the ServiceControl API is slow, the cause is usually one of the following:

### Incorrect remotes configuration

An invalid value for the [`ServiceControl/RemoteInstances` configuration setting](/servicecontrol/servicecontrol-instances/remotes.md#configuration) can result in connectivity issues. Review this setting and check if the entry contains the correct host names.

This usually happens when the host name was changed. Changing the host name will not automatically update the `ServiceControl/RemoteInstances` setting.

1. Launch ServiceControl Management Utility (SCMU)
1. Scroll to the ServiceControl instance
1. Select the installation path Browse button
1. Open the file `ServiceControl.exe.config` in an editor with administrative privileges
1. Review the `ServiceControl/RemoteInstances` setting for invalid host names or obsolete instances

### Unreachable audit instance

Review if the listed hostname in the `ServiceControl/RemoteInstances` setting is reachable from the machine that hosts the ServiceControl instance. Common methods are:

- Pinging the host
- Opening the API url (`http://localhost:33333/api/`) in the browser with the same hostname as specified in the config file

### Stopped audit instance

Review if all listed audit instances are running.

## No destination specified for message

A missing `ServiceControlQueueAddress` in the configuration file for audit instances will cause the following error to be seen in the audit logs:

```txt
2023-06-20 13:38:45.4426|7|Warn|ServiceControl.Audit.Auditing.AuditPersister|Processing of message '7437b01e-32c1-4a29-9aed-f0c86ac64ebe' failed.
System.Exception: No destination specified for message: ServiceControl.Contracts.EndpointControl.RegisterNewEndpoint
   at NServiceBus.UnicastSendRouter.RouteUsingTable(IOutgoingSendContext context) in /_/src/NServiceBus.Core/Routing/UnicastSendRouter.cs:line 108
```

This error is caused if there is no setting for `ServiceControl.Audit/ServiceControlQueueAddress`. Check the audit instance config file in the audit installation path and add in the missing key value.

 ```xml
<add key="ServiceControl.Audit/ServiceControlQueueAddress" value="[QUEUENAMEGOESHERE]"/>
```

## Unable to connect to ServiceControl

By default, ServiceControl uses "localhost" as the hostname (for example, `http://localhost:33333/api/`) to connect as anyone who can access the ServiceControl URL has complete access to the message data stored within ServiceControl. Users who try to connect to ServiceControl either using the machine name or the IP address can get the following error in the browser if the hostname is not configured correctly.
For example, connect to `http://my-machine:33333/api/`:

```txt
Bad Request - Invalid Hostname
HTTP Error 400. The request hostname is invalid.
```

The hostname can be configured via the [config file 'ServiceControl/HostName' ](/servicecontrol/servicecontrol-instances/configuration.md#host-settings-servicecontrolhostname) or the [SCMU hostname](/servicecontrol/setting-custom-hostname.md) setting.

## VoronUnrecoverableErrorException

This indicates a severe issue with the RavenDB database. To recover the database:

1. Go to the [RavenDB download page](https://ravendb.net/download).
2. Click the `Tools` button to download the `Voron.recover.exe` tool.
3. Extract the archive.
4. Open an admin console with write permissions on protected paths and navigate to the tool folder.

### Audit instance

In SCMU, click the Audit instance's **DB Path** link to find `[DBFOLDERPATH]`.

1. Run:
   ```
   .\Voron.Recovery.exe recover "[DBFOLDERPATH]\Databases\audit" "C:\DBRecoverFolder"
   ```
2. Rename the original `audit` database folder to keep it as a backup, then restart the Audit instance Windows service. ServiceControl creates a new, empty database.
3. Open RavenDB Studio at `http://localhost:44445`, select the `audit` database, and use **Tasks** > **Import data** to import the recovered files from `C:\DBRecoverFolder`. For details, see the RavenDB [Import data](https://ravendb.net/docs/article-page/5.4/csharp/studio/database/tasks/import-data/import-data-file) documentation.

### Error instance

In SCMU, click the Error instance's **DB Path** link to find `[DBFOLDERPATH]`.

1. Run the command for each affected database, using a separate recovery folder for each. Omit the command for any unaffected database.
   ```
   .\Voron.Recovery.exe recover "[DBFOLDERPATH]\Databases\primary" "C:\DBRecoverFolder\primary"
   .\Voron.Recovery.exe recover "[DBFOLDERPATH]\Databases\throughput" "C:\DBRecoverFolder\throughput"
   ```
2. Rename the original folders for the affected databases to keep them as backups, then restart the Error instance Windows service. ServiceControl creates new, empty databases.
3. Open RavenDB Studio at `http://localhost:33334`. For each affected database (`primary` or `throughput`), select the database and use **Tasks** > **Import data** to import its recovered files from the matching folder. For details, see the RavenDB [Import data](https://ravendb.net/docs/article-page/5.4/csharp/studio/database/tasks/import-data/import-data-file) documentation.

Contact [Particular support](https://particular.net/support) for assistance.

## Low on storage space

ServiceControl will halt ingestion when low on storage. [Capacity planning](/servicecontrol/capacity-and-planning.md) must be done initially and reviewed at regular intervals to prevent this.

To mitigate growth or not having enough storage:

1. Mount a new disk that is larger, stop the ServiceControl instance, [move the database](/servicecontrol/storage/ravendb/configure-ravendb-location.md) to the new disk, adjust the drive letter or update the location in the ServiceControl configuration, and re-start instance

2. Enlarge the storage partition if the environment supports it:

   - Expand the partition if the drive has enough storage
   - Mount a new disk and join these with the existing disk ([JBOD](https://en.wikipedia.org/wiki/Non-RAID_drive_architectures#JBOD))

3. Lower retention and, optionally, compact database:

   - [ServiceControl - Error instance setting `ServiceControl/ErrorRetentionPeriod`](/servicecontrol/servicecontrol-instances/configuration.md#data-retention-servicecontrolerrorretentionperiod)
   - [ServiceControl - Error instance setting `ServiceControl/EventRetentionPeriod`](/servicecontrol/servicecontrol-instances/configuration.md#data-retention-servicecontroleventretentionperiod)
   - [ServiceControl - Audit instance setting `ServiceControl.Audit/AuditRetentionPeriod`](/servicecontrol/audit-instances/configuration.md#data-retention-servicecontrol-auditauditretentionperiod)
   - [ServiceControl - How to compact database](/servicecontrol/storage/ravendb/compaction.md)
   - [ServiceControl - How to purge expired data](/servicecontrol/how-purge-expired-data.md)

4. Disable auditing on endpoints that don't require it:

   - [NServiceBus - Message auditing](/nservicebus/operations/auditing.md#configuring-auditing)

5. Use an audit filter to filter the messages to be sent to the audit queue:

   - [NServiceBus.AuditFilter](https://github.com/NServiceBusCommunity/NServiceBus.AuditFilter)

6. Set up multiple audit instances with different retention periods if retention requirements can vary between endpoints:

   - [ServiceControl remote instances  Sharding audit messages with split audit queues](/servicecontrol/servicecontrol-instances/remotes.md#overview-sharding-audit-messages-with-split-audit-queues)

7. Scale out audit storage over multiple disks and/or machines:

   - [ServiceControl remote instances  Sharding audit messages with split audit queues](/servicecontrol/servicecontrol-instances/remotes.md#overview-sharding-audit-messages-with-split-audit-queues)

## Audit instances: Corrupted indexes or corrupted database after a service shutdown

When the following conditions are met:

- ServiceControl Audit instances are installed on Windows as a service
- The audit database size is above 100 GB
- There is a constant load on the database due to:
  - Continuously ingesting messages from the audit queue
  - Deletion of expired audit messages
- The database full-text indexes use the Corax indexing engine

There is a higher probability that the database engine cannot shut down gracefully because flushing index and journal data during a shutdown can take a considerably long time. That is due to regular operations, continuous ingestion of messages, and tombstone cleaning created by deleting expired messages.

> [!NOTE]
> Although no data will be lost, an ungraceful shutdown will delay a restart. The database engine will be required to run a lengthy recovery operation, resulting in a lot of storage I/O.

To mitigate this situation, migrate the full-text search indexes from Corax to the Lucene indexing engine. See [RavenDB search engine](/servicecontrol/storage/ravendb/search-engine.md) for the migration procedure.

It might be sufficient to migrate only the `MessagesViewIndex` (even though full-text search is enabled), which has the highest load.

> [!NOTE]
> New databases use Lucene by default and instances report indexes that still use Corax via a custom check and a start-up warning. Existing databases are not migrated automatically; migrating them is recommended, see [indexes using the Corax search engine](#indexes-using-the-corax-search-engine).

## Indexes using the Corax search engine

Error and audit instances report indexes that still use the Corax search engine with the following custom check message, from the `Error Database Search Engine` or `Audit Database Search Engine` custom check:

> The following RavenDB index(es) use the Corax search engine: `<database>/<index>`. Lucene indexes are smaller, use less memory and perform better for ServiceControl workloads, and are the default for new databases. Consider switching these indexes to Lucene. Note that switching triggers a full rebuild of the index: on very large databases this can take days depending on the available compute, and while the rebuild is running ingestion and indexing rates can be degraded. Plan the switch accordingly.

> [!NOTE]
> The same message is logged with a warning severity in the ServiceControl instance logs at every start-up.

Migrating the reported indexes to Lucene is recommended. Corax has shown performance and stability issues on large ServiceControl databases, which get worse as the database grows. Lucene indexes are smaller, use less memory, and perform better for the [ServiceControl workload](/servicecontrol/storage/ravendb/search-engine.md) of continuous message ingestion and deletion combined with occasional queries. Typical symptoms are frequent [stale indexes](#stale-indexes), [high CPU utilization](#high-cpu-utilization), high RAM utilization or [RavenDB dirty memory](#ravendb-dirty-memory) warnings, and [corrupted indexes after a service shutdown](#audit-instances-corrupted-indexes-or-corrupted-database-after-a-service-shutdown). Instances that show these symptoms should be migrated as soon as possible; other instances in the next planned maintenance window.

The migration requires a full index rebuild and should be planned separately for each environment. See [RavenDB search engine](/servicecontrol/storage/ravendb/search-engine.md) for guidance on planning the migration and for the migration procedure.

## RavenDB dirty memory

Instances that use RavenDB storage keep their data in a RavenDB database. RavenDB immediately writes data to the journal files and synchronizes writes to the data files in the background. The amount of data that needs to be flushed to disk is called "dirty memory."

Continuous dirty memory increase indicates too much pressure on the ServiceControl instance database. When that happens, the following custom check message is presented:

> There is a high level of RavenDB dirty memory ({dirtyMemoryKb}kb). See `https://docs.particular.net/servicecontrol/troubleshooting#ravendb-dirty-memory` for guidance on how to mitigate the issue.

> [!NOTE]
> The same message is logged with a warning severity in the ServiceControl instance logs.

Dirty memory issues can be mitigated using one or more of the following strategies:

- Consider adding faster storage to reduce I/O impact and allow the RavenDB instance to flush dirty memory faster
- Reduce the instance max concurrency level by reducing the `MaximumConcurrencyLevel` setting ([error instance documentation](servicecontrol-instances/configuration.md#performance-tuning-servicecontrolmaximumconcurrencylevel), [audit instance documentation](audit-instances/configuration.md#performance-tuning-servicecontrol-auditmaximumconcurrencylevel))
- If the indexes use the Corax search engine, [migrate them to Lucene](#indexes-using-the-corax-search-engine), which uses less memory for the ServiceControl workload
- If the issue affects an audit instance, consider [scaling it out using a sharding or a competing consumer approach](servicecontrol-instances/remotes.md).

## Benchmarking storage performance on Linux containers

Storage performance can be tested on containers by using [Flexible I/O tester (fio)](https://fio.readthedocs.io/en/latest/). Use a distro image like [`alpine:latest`](https://www.alpinelinux.org/) which is lightweight.

Replace `/path/to/test` with the mounted volume.

```sh
docker run --rm -v /path/to/test:/data \
  alpine:latest \
  sh -c "apk add --no-cache fio && fio --name=test --filename=/data/testfile --size=1G --rw=randrw --bs=4k --runtime=60 --fsync_on_close=1"
```

> [!NOTE]
> The `--fsync_on_close` argument ensures that data has been flushed; this is necessary to accurately determine write performance.

Example output:
```
test: (groupid=0, jobs=1): err= 0: pid=22: Fri Jan 23 15:10:56 2026
  read: IOPS=402k, BW=1570MiB/s (1646MB/s)(512MiB/326msec)
    clat (nsec): min=611, max=24306, avg=1020.08, stdev=215.50
     lat (nsec): min=622, max=24316, avg=1038.48, stdev=217.75
    clat percentiles (nsec):
     |  1.00th=[  732],  5.00th=[  852], 10.00th=[  884], 20.00th=[  924],
     | 30.00th=[  956], 40.00th=[  980], 50.00th=[  996], 60.00th=[ 1020],
     | 70.00th=[ 1048], 80.00th=[ 1096], 90.00th=[ 1176], 95.00th=[ 1240],
     | 99.00th=[ 1416], 99.50th=[ 1576], 99.90th=[ 3952], 99.95th=[ 5152],
     | 99.99th=[ 7136]
  write: IOPS=402k, BW=1571MiB/s (1647MB/s)(512MiB/326msec); 0 zone resets
    clat (nsec): min=681, max=37179, avg=1105.74, stdev=246.63
     lat (nsec): min=701, max=37209, avg=1128.39, stdev=247.98
    clat percentiles (nsec):
     |  1.00th=[  796],  5.00th=[  924], 10.00th=[  964], 20.00th=[ 1004],
     | 30.00th=[ 1048], 40.00th=[ 1064], 50.00th=[ 1080], 60.00th=[ 1112],
     | 70.00th=[ 1144], 80.00th=[ 1192], 90.00th=[ 1256], 95.00th=[ 1336],
     | 99.00th=[ 1496], 99.50th=[ 1688], 99.90th=[ 4576], 99.95th=[ 5280],
     | 99.99th=[ 6944]
  lat (nsec)   : 750=0.80%, 1000=33.75%
  lat (usec)   : 2=65.25%, 4=0.09%, 10=0.10%, 20=0.01%, 50=0.01%
  cpu          : usr=32.62%, sys=66.46%, ctx=8, majf=0, minf=11
  IO depths    : 1=100.0%, 2=0.0%, 4=0.0%, 8=0.0%, 16=0.0%, 32=0.0%, >=64=0.0%
     submit    : 0=0.0%, 4=100.0%, 8=0.0%, 16=0.0%, 32=0.0%, 64=0.0%, >=64=0.0%
     complete  : 0=0.0%, 4=100.0%, 8=0.0%, 16=0.0%, 32=0.0%, 64=0.0%, >=64=0.0%
     issued rwts: total=131040,131104,0,0 short=0,0,0,0 dropped=0,0,0,0
     latency   : target=0, window=0, percentile=100.00%, depth=1

Run status group 0 (all jobs):
   READ: bw=1570MiB/s (1646MB/s), 1570MiB/s-1570MiB/s (1646MB/s-1646MB/s), io=512MiB (537MB), run=326-326msec
  WRITE: bw=1571MiB/s (1647MB/s), 1571MiB/s-1571MiB/s (1647MB/s-1647MB/s), io=512MiB (537MB), run=326-326msec
```

The reported `write: IOPS=` value provides a reasonably accurate estimate on storage performance.

## Legacy: RavenDB 3.5

> [!WARNING]
> This section applies only to instances using the RavenDB 3.5 storage engine, which is no longer supported. In ServiceControl 4, Error instances use RavenDB 3.5, as do Audit instances created before ServiceControl 4.26. Audit instances created with ServiceControl 4.26 or later use RavenDB 5. This section is kept to help recognize and troubleshoot errors on legacy installations. All other sections of this page apply to supported versions.

### Corrupted indexes

Sometimes the following error may be observed:

```txt
Raven.Abstractions.Exceptions.IndexDisabledException: The index has been disabled due to errors
```

or

```txt
2021-03-23 09:27:50.0593|14|Warn|Raven.Database.DocumentDatabase|Could not create index batch
System.InvalidOperationException: Cannot modify indexes while indexing is in progress (already waited full minute). Try again later
```

This risk of these error occurring is mitigated by:

- [Excluding the database storage folder from virus scanning](servicecontrol-in-practice.md#anti-virus-checks)
- [Ensuring enough storage space is available](capacity-and-planning.md#storage-size)
- [Setting up server monitoring and proactively monitoring free storage space](servicecontrol-in-practice.md#server-monitoring)

#### Reset selected indexes

To resolve these errors, the affected indexes must be rebuilt:

- [Access the ServiceControl database](/servicecontrol/storage/ravendb/accessing-database.md)
- In RavenDB Management Studio, navigate to the Indexes view
- [Reset the relevant index(es)](https://ravendb.net/docs/article-page/5.4/csharp/indexes/index-administration)

### Logs contain EsentOutOfLongValueIDsException

If ServiceControl logs contain a `Microsoft.Isam.Esent.Interop.EsentOutOfLongValueIDsException: Long-value ID counter has reached maximum value. (perform offline defrag to reclaim free/unused LongValueIDs)` error similar to the following snippet, its [database must be compacted](storage/ravendb/compaction.md).

```txt
2022-03-25 18:46:50.6564|287|Warn|ServiceControl.Audit.Auditing.AuditIngestionComponent|OnCriticalError. 'Failed to execute recoverability policy for message with native ID: `4f6d43c9-5a78-4232-8daa-6065201edeac`'
Raven.Abstractions.Connection.ErrorResponseException: Url: "/bulk_docs"
Microsoft.Isam.Esent.Interop.EsentOutOfLongValueIDsException: Long-value ID counter has reached maximum value. (perform offline defrag to reclaim free/unused LongValueIDs)
```

### File/Folder used by another process

Sometimes the [RavenDB logs](/servicecontrol/logging.md#ravendb-logging) could have the following errors:

```txt
System.IO.IOException: Error during flush for FailedMessageFacetsIndex ---> System.IO.IOException: The process cannot access the file 'D:\ServiceControl-Share\Particular.Servicecontrol\DB\Indexes\10\_49l.cfs' because it is being used by another process.
```

 or

```txt
 2023-06-01 16:58:02.9925|8|Error|Raven.Database.DocumentDatabase|Could not initialize transactional storage, not creating database
System.InvalidOperationException: Could not write to location: C:\ProgramData\Particular\ServiceControl\Particular.servicecontrol.audit\DB\
Make sure there is  read/write permissions for this path.
Microsoft.Isam.Esent.Interop.EsentFileAccessDeniedException: Cannot access file, the file is locked or in use
   at Microsoft.Isam.Esent.Interop.Api.JetInit(JET_INSTANCE& instance)
```

Such errors indicate that the file or folder is being used by another process. A symptom of this could also be high CPU usage or errors when ServiceControl is starting.

Ensure that the ServiceControl and ServiceControl Audit database directories, sub-directories, and files are [excluded from any anti-virus](servicecontrol-in-practice.md#anti-virus-checks) and anti-malware real-time and scheduled scans. If there are no virus scans on the file or folder, then use [Process Explorer](https://learn.microsoft.com/en-us/sysinternals/downloads/process-explorer) or a similar tool to determine what other application may be opening or loading the file or folder.
