---
title: Migrating an Error instance from RavenDB to SQL storage
summary: How to move the data of a ServiceControl Error instance from RavenDB to SQL Server or PostgreSQL
reviewed: 2026-12-10
component: ServiceControl
related:
  - servicecontrol/migrations/ravendb-to-sql/error-instances-reference
  - servicecontrol/storage/sql-sizing
---

From ServiceControl 7.1, an Error instance can move its data from RavenDB to [SQL Server](/servicecontrol/storage/sqlserver/) or [PostgreSQL](/servicecontrol/storage/postgresql/) storage. The instance is switched in place: it keeps its name, queues, and configuration, and only its storage changes. ServiceControl copies the data itself, so no separate tool is needed.

The migration copies the data in two parts:

- **Required data** is copied while the instance is stopped. This is the outage. It includes the recent failed messages, every failed message that has a retry in progress, and the small amount of data the instance needs to start, such as endpoints, settings, subscriptions, custom checks, and throughput history.
- **Optional data** is copied in the background after the instance has started on SQL storage. It includes older unresolved failed messages, archived and resolved failed messages, the event log, and failure group comments. ServicePulse shows the progress on its Data migration page.

> [!IMPORTANT]
> The migration never writes to RavenDB. Until the instance first starts on SQL storage, switching back to RavenDB loses nothing. Once it has started on SQL storage, there is no way back to RavenDB.

Audit instances are not migrated. To move them to SQL storage, replace them with new instances; see [Migrating from RavenDB to SQL storage](/servicecontrol/migrations/ravendb-to-sql/#audit-instances). Monitoring instances do not store data.

For the list of what is copied, the commands, and troubleshooting, see the [Error instance migration reference](error-instances-reference.md).

## Overview

![Error instance migration overview: steps 1 to 3 run on RavenDB, step 4 is the outage, and steps 5 to 7 run on SQL storage with no way back](error-instance-migration-overview.svg)

## Before you start

### Supported setups

- **RavenDB source:** embedded RavenDB, as deployed by the ServiceControl Management Utility and PowerShell, the RavenDB container, another external RavenDB server, or RavenDB Cloud. The primary database and the throughput database must be on the same server or cluster.
- **SQL target:** a new, empty database on SQL Server with Full-Text Search installed, or on PostgreSQL. See [sizing SQL Server and PostgreSQL storage](/servicecontrol/storage/sql-sizing.md).
- **Message body store:** an [external message body store](/servicecontrol/storage/external-body/), which SQL-backed Error instances require.
- **Connectivity:** the machine or container that runs the instance must reach RavenDB, the SQL database, and the message body store at the same time. All data passes through it. When RavenDB and the SQL database are far apart, for example on-premises and in the cloud, each batch takes longer.
- **ServicePulse:** the Data migration page requires ServicePulse 2.15.0 or later. [Integrated ServicePulse](/servicecontrol/servicecontrol-instances/integrated-servicepulse.md) in ServiceControl 7.1 includes it. A standalone ServicePulse must be upgraded to 2.15.0 or later.

The data can be copied only by the instance. Backup and restore, RavenDB replication or ETL, and other copying tools are not supported.

### Prepare the data

- **Let retry, archive, and unarchive operations finish.** The migration refuses to start while any of them is unfinished, and stopping the instance does not finish them.
- **Import failed imports.** Run [`--import-failed-errors`](/servicecontrol/import-failed-messages.md) while the instance still uses RavenDB. The migration copies failed imports either way, but imported messages arrive as ordinary failed messages.
- **Keep the outage short.** The outage copies every failed message that changed in the hour before the newest unresolved failure, or later, whatever its status. A retry, archive, or resolve made after the newest failure is included too. Older messages are copied in the background.

### Keep the RavenDB settings

Leave the RavenDB connection settings in place, also after changing the storage type. The migration reads RavenDB through them and needs no new settings for it.

## Step 1: Upgrade and start once on RavenDB

1. Upgrade the Error instance to ServiceControl 7.1 or later, keeping it on RavenDB. See [Upgrade ServiceControl from version 7.0 to version 7.1](/servicecontrol/upgrades/7.0to7.1.md).
1. Start the upgraded instance on RavenDB and let RavenDB finish indexing. The background copy uses RavenDB indexes that only the new version creates, and the migration cannot create them, because it never writes to RavenDB.

The version that copies the data must be the version that last ran against RavenDB. Do not upgrade ServiceControl again until the migration is finished.

## Step 2: Prepare the SQL database

Keep the instance running on RavenDB until the outage. Its configuration changes to SQL storage only while it is stopped.

1. Create a new, empty database. See [SQL Server storage](/servicecontrol/storage/sqlserver/#prepare-the-database) or [PostgreSQL storage](/servicecontrol/storage/postgresql/#prepare-the-database) for the requirements and permissions.
1. Prepare the new settings: the [storage type](/servicecontrol/servicecontrol-instances/configuration.md#storage-servicecontrolstoragetype), set to SQL Server or PostgreSQL, the [database connection string](/servicecontrol/servicecontrol-instances/configuration.md#sql-server-and-postgresql-storage-servicecontroldatabaseconnectionstring), and the [message body store](/servicecontrol/storage/external-body/). Keep the RavenDB settings.

> [!WARNING]
> Do not start the instance on the new database before [step 5](#step-5-start-the-instance-on-sql-storage). A normal start writes data to the database, and the migration then refuses it. If that happens, start again with a new, empty database.

### Windows

The ServiceControl Management Utility and PowerShell cannot change the storage type of an existing instance. The changes go into the `ServiceControl.exe.config` file in the instance's installation folder, in steps 3 and 4. Do not change the file yet.

Before, an instance that uses embedded RavenDB:

```xml
<add key="ServiceControl/StorageType" value="RavenDB" />
<add key="ServiceControl/DbPath" value="C:\ProgramData\Particular\ServiceControl\Particular.ServiceControl\DB" />
```

After, for example with SQL Server and file system body storage. Use the storage type and message body store that suit the deployment; the [configuration reference](/servicecontrol/servicecontrol-instances/configuration.md#sql-server-and-postgresql-storage) lists the settings for each:

```xml
<add key="ServiceControl/StorageType" value="SQLServer" />
<add key="ServiceControl/DbPath" value="C:\ProgramData\Particular\ServiceControl\Particular.ServiceControl\DB" />
<add key="ServiceControl/Database/ConnectionString" value="Server=sqlserver;Database=ServiceControl;Integrated Security=true" />
<add key="ServiceControl/MessageBody/StorageType" value="FileSystem" />
<add key="ServiceControl/MessageBody/FileSystem/StoragePath" value="C:\ProgramData\Particular\ServiceControl\Particular.ServiceControl\MessageBodies" />
```

### Containers

Leave the Error container as it is. Create an environment file, for example `servicecontrol-sql.env`, with the Error container's environment variables and the changes below. The migration commands in steps 3 and 4 run as one-off containers with this file, and the Error container uses it from step 5.

Before, the storage environment variables of the Error container:

```text
STORAGETYPE=RavenDB
RAVENDB_CONNECTIONSTRING=http://servicecontrol-db:8080
```

After, in `servicecontrol-sql.env`, for example with PostgreSQL and Amazon S3 body storage. Use the storage type and message body store that suit the deployment; [required settings](/servicecontrol/servicecontrol-instances/deployment/containers.md#required-settings) lists the variables for each:

```text
STORAGETYPE=PostgreSQL
RAVENDB_CONNECTIONSTRING=http://servicecontrol-db:8080
DATABASE_CONNECTIONSTRING=Host=postgres;Database=servicecontrol;Username=sc;Password=...
MESSAGEBODY_STORAGETYPE=S3
MESSAGEBODY_S3_BUCKETNAME=servicecontrol-bodies
```

Then run [setup](/servicecontrol/servicecontrol-instances/deployment/containers.md#initial-setup) with the new file. Setup creates the SQL schema, including the table in which the migration records its progress. The Error container can keep running:

```shell
docker run --rm --env-file servicecontrol-sql.env particular/servicecontrol:{TAG} --setup
```

## Step 3: Estimate the outage

Run the migration command once without copying anything. It shows the configuration, runs the checks, and counts the rows of each required category, but writes no data to SQL. The only write is a test message body, which it deletes again, so the database can still be used afterwards. The instance is stopped only while the command runs.

### Windows

1. Stop the instance.
1. In `ServiceControl.exe.config`, make the changes from [step 2](#step-2-prepare-the-sql-database-windows).
1. Run setup from the installation folder. Setup creates the SQL schema, including the table in which the migration records its progress:

   ```shell
   ServiceControl.exe --setup
   ```

1. Run the migration command, and answer `n` at "Start the copy?":

   ```shell
   ServiceControl.exe --start-data-migration
   ```

1. Set `ServiceControl/StorageType` back to `RavenDB`, and start the instance.

### Containers

1. Stop the Error container.
1. Run the migration command as a one-off container, and answer `n` at "Start the copy?":

   ```shell
   docker run --rm -it --env-file servicecontrol-sql.env particular/servicecontrol:{TAG} --start-data-migration
   ```

1. Start the Error container again. Its own environment variables still use RavenDB.

Use the row counts to plan the outage. Before the outage, give the instance time to send the [integration events](/servicecontrol/contracts.md) it has not sent yet. Events for older messages that are not part of the required data are not copied.

### Turn off RavenDB document expiration (recommended)

RavenDB keeps deleting expired failed messages and event log entries while the data is copied. This can skip a message, or stop a category until it is retried. Turning off document expiration on the primary database makes the copy steadier. Starting the instance on RavenDB turns expiration on again, so do this after the instance has run on RavenDB for the last time, just before the outage:

1. Stop the instance.
1. With embedded RavenDB, start the instance in [maintenance mode](/servicecontrol/storage/ravendb/accessing-database.md#windows-deployment-maintenance-mode), with the storage type still set to RavenDB. Maintenance mode does not turn expiration on again. With an external RavenDB server, open RavenDB Studio on that server instead.
1. In RavenDB Studio, [turn off document expiration](https://docs.ravendb.net/6.2/studio/database/settings/document-expiration) for the primary database.
1. [Back up the RavenDB database](/servicecontrol/storage/ravendb/backup-sc-database.md).
1. Stop maintenance mode.

## Step 4: Copy the required data

This step is the outage. Messages that fail during it wait in the error queue and are ingested when the instance starts on SQL storage.

1. Stop the instance and every [ingestion worker](/servicecontrol/servicecontrol-instances/scaling-out-ingestion.md). With embedded RavenDB, only one process can open the database, so the instance must be stopped.
1. Run `--start-data-migration`:
   - On Windows, make the changes from [step 2](#step-2-prepare-the-sql-database-windows) in `ServiceControl.exe.config` again, then run the command from the installation folder:

     ```shell
     ServiceControl.exe --start-data-migration
     ```

   - In containers, run the command as a one-off container with the environment file from [step 2](#step-2-prepare-the-sql-database-containers):

     ```shell
     docker run --rm -it --env-file servicecontrol-sql.env particular/servicecontrol:{TAG} --start-data-migration
     ```

1. Answer the command's questions. It numbers its steps:
   1. It asks to confirm that the instance and every ingestion worker are stopped.
   1. **Configuration:** it shows the RavenDB and SQL settings the migration uses, with passwords masked, and asks "Is this correct?".
   1. **Checks:** it runs the startup checks and shows `[ok]`, `[FAIL]`, or `[skip]` for each. The first failed check stops the run.
   1. **Rows to copy:** it counts the rows of each required category.
   1. **Start the copy:** it asks "Start the copy?". Nothing is copied before the answer is yes.
   1. **Copying required data:** it copies each required category with its progress, then lists the rows it skipped.
   1. **Failed categories:** if a category failed, it asks whether to retry it, abandon it, or stop. See [a category is Failed](error-instances-reference.md#troubleshooting-a-category-is-failed).
   1. **Verify:** it counts the rows in RavenDB again and compares them with the rows it read. This adds to the outage.
1. Check the exit code. `0` means the required data is copied and verified; continue with step 5. Any other value means the run needs attention; see [exit codes](error-instances-reference.md#commands-exit-codes).

If the command fails or is stopped, correct the reported cause and run `--start-data-migration` again. It continues from where it stopped.

On Windows, each run logs to its own file, `migration-<yyyy-MM-dd-HHmmss>.txt`, in the instance's log folder. In containers, the log goes to the console, so keep the console output. To run the command from a script, see [running without a console](error-instances-reference.md#commands-running-without-a-console).

> [!NOTE]
> Until the instance starts on SQL storage, switching back to RavenDB loses nothing. See [going back to RavenDB](#going-back-to-ravendb).

## Step 5: Start the instance on SQL storage

After `--start-data-migration` exits with `0`, start the instance on SQL storage:

- **Windows:** start the instance. Its configuration file already uses SQL storage.
- **Containers:** replace the Error container with one that uses the environment file from [step 2](#step-2-prepare-the-sql-database-containers), and start it.

The instance ingests the messages that waited in the error queue, and starts copying the optional data in the background.

From this point there is no way back to RavenDB.

Start any [ingestion workers](/servicecontrol/servicecontrol-instances/scaling-out-ingestion.md) only after the instance has started. A worker that opens the SQL database also ends the way back to RavenDB.

## Step 6: Monitor the background copy

The instance works as usual while the optional data is copied. It copies one category at a time, and resumes after a restart:

| Category | What is copied |
| --- | --- |
| Unresolved failed messages | Every unresolved failed message not copied during the outage, whatever its age |
| Group comments | All failure group comments, after the unresolved failed messages are finished |
| Event log | Event log entries from one event retention period back |
| Archived and resolved failed messages | Archived and resolved failed messages from one error retention period back. This is usually the largest category. |

Until a failed message has been copied, it does not appear in ServicePulse, and a group retry or archive does not include it.

### The Data migration page

ServicePulse shows a banner on the Dashboard while the copy is in progress, and a **Data migration** page with the state, progress, and last error of each category. Users with the `error:migration:view` permission (roles `reader`, `writer`, and `admin`) can see the page. Users with the `error:migration:manage` permission (role `admin`) can also:

- **Pause** a category, and **resume** it later. Use this when the copy slows down production work. A pause survives a restart.
- **Retry** a Failed category. It is copied again from the start. The event log cannot be retried.
- **Abandon** a category that is not needed. The rows already copied stay in SQL, and the rest are not copied. This cannot be undone.
- **Change the date** from which the event log or the archived and resolved failed messages are copied. A later date stops the copy sooner. An earlier date continues the copy, back to one retention period at most.
- **Cancel** the background copy. Every category that is not Done is abandoned, and the migration is finished. This cannot be undone, and the instance stays on SQL storage.

The ServicePulse Events page lists every action taken on the copy, when a category fails, and when RavenDB cannot be reached. The `--migration-status` command shows the state of every category without opening RavenDB, so it can run at any time.

### While the background copy runs

- **Keep RavenDB running** until every category is Done or Abandoned. If RavenDB becomes unavailable, the instance keeps running, and the copy stops until RavenDB is back and the category is resumed.
- **Retention is paused.** The [retention sweep](/servicecontrol/how-purge-expired-data.md) deletes nothing until every category is Done or Abandoned, so the database grows past the retention period. The [SQL storage retention health check](/servicecontrol/servicecontrol-instances/#notifications-health-monitoring-sql-storage-retention) fails during this time. Resolve Failed and Paused categories promptly.
- **Do not upgrade ServiceControl** until the migration is finished.

## Step 7: Finish the migration

The migration is finished when every category is Done or Abandoned. In ServicePulse, an administrator can then acknowledge it on the Data migration page, which removes the page and the Dashboard banner. Retention resumes at the next hourly sweep.

To check the required data again, stop the instance and run `--start-data-migration`. Every required category is finished, so the command only runs the checks and verifies. If verify reports rows that were not read, keep RavenDB, because those rows exist only there. See [exit codes](error-instances-reference.md#commands-exit-codes).

Once the migration is finished, the instance no longer opens RavenDB. Keep a backup of the RavenDB database for as long as your policies require, then decommission it:

- **Embedded RavenDB:** delete the database directory set in `ServiceControl/DbPath`.
- **RavenDB container or external server:** remove the ServiceControl databases, or the container and its volume.

## Going back to RavenDB

Before the instance has started on SQL storage, switching back loses nothing:

- **Windows:** set `ServiceControl/StorageType` back to `RavenDB`, and start the instance.
- **Containers:** start the Error container. Its environment variables were not changed.

To try the migration again later, start from [step 2](#step-2-prepare-the-sql-database) with a new, empty SQL database. Do not reuse the earlier copy. The migration skips the categories it finished, and misses everything RavenDB received after them.

After the instance has started on SQL storage, going back is not possible. If a category cannot be copied, retry or abandon it.
