---
title: Error instance migration reference
summary: What the RavenDB to SQL migration of a ServiceControl Error instance copies, its commands and settings, and how to resolve problems
reviewed: 2026-12-10
component: ServiceControl
related:
  - servicecontrol/migrations/ravendb-to-sql/error-instances
---

This article is the reference for [migrating an Error instance from RavenDB to SQL storage](error-instances.md).

## What is copied

The migration copies the data in categories. Required categories are copied by `--start-data-migration` while the instance is stopped. Optional categories are copied in the background after the instance has started on SQL storage.

| Category | Kind | Notes |
| --- | --- | --- |
| Recent and retried failed messages, with bodies | Required | Every failed message that changed in the hour before the newest unresolved failure or later, in any status, every message with a retry in progress, and every message that holds a retry claim, whatever its age |
| Message redirects | Required | |
| Known endpoints | Required | Including whether each endpoint is monitored |
| Endpoint settings | Required | |
| Notification settings | Required | |
| License trial end date | Required | |
| Licensing endpoint records and throughput history | Required | |
| Retry operations | Required | Unacknowledged and historic retry operations |
| Licensing report masks | Required | |
| Uploaded licensed endpoint details file | Required | |
| Subscriptions | Required | |
| Integration events not yet sent | Required | Sent after the instance starts on SQL storage |
| Custom checks | Required | With their last status |
| Failed error imports, with bodies | Required | Messages taken off the error queue that could not be stored |
| Unresolved failed messages, with bodies | Optional | Every unresolved message not copied as required data, whatever its age |
| Group comments | Optional | Copied after the unresolved failed messages are Done or Abandoned |
| Event log | Optional | From one [event retention period](/servicecontrol/servicecontrol-instances/configuration.md#data-retention-servicecontroleventretentionperiod) back, or from the date chosen in ServicePulse |
| Archived and resolved failed messages, with bodies | Optional | From one [error retention period](/servicecontrol/servicecontrol-instances/configuration.md#data-retention-servicecontrolerrorretentionperiod) back, or from the date chosen in ServicePulse. Usually the largest category |

### Not copied

- RavenDB index definitions.
- Retry, archive, and unarchive operations in progress. The migration refuses to start while any exist.
- Heartbeat state, which is rebuilt in memory after the instance starts, as after any restart.
- Broker and audit service version details, which are collected again with the next throughput collection.
- Failed message edit locks. After the move, a message that was edited and failed again can be edited once more.
- The results of the custom checks that monitor the RavenDB database itself.

### Data that changes on the way

Most data is copied unchanged. The following changes are expected. Each changed or merged row is logged as a warning, and each category's summary counts them.

- **Failed message attempts:** SQL storage keeps the newest attempt and the number of attempts. Earlier attempts, with their headers and exceptions, are not copied.
- **Event log entries, historic retry operations, and pending integration events** get new IDs. Nothing refers to the old ones.
- **Message types longer than 450 characters** are cut to their last 450 characters, as during ingestion.
- **On SQL Server, keys that the database treats as equal are merged.** By default, SQL Server compares text without regard to case, so for example two message redirects whose source addresses differ only in case become one. This affects message redirects, subscriptions, endpoint settings, licensing endpoints, group comments, and failed error imports. PostgreSQL keeps both rows.
- **Archived and resolved messages** can get a different status change time if the [error retention period](/servicecontrol/servicecontrol-instances/configuration.md#data-retention-servicecontrolerrorretentionperiod) was changed since they were archived or resolved. They are still deleted when RavenDB would have deleted them.

### Data that can be lost

- An integration event not yet sent for an older archived, resolved, or not yet copied failed message is dropped. Let the instance send its pending events before the outage.
- After the migration, retention removes group comments on groups that have no failed message in SQL, for example because their messages were not copied.
- Unresolved failed messages stored by version 6.18 or earlier can expire in RavenDB during the copy, and are then not copied.

## Category states

| State | Meaning |
| --- | --- |
| Not started | The category has not started copying |
| Waiting | The category waits for another category to finish, or for the background copy to reach it. If it also shows an error, the error stopped the copy; correct the cause and resume it |
| Copying | The category is copying |
| Paused | An administrator paused the category in ServicePulse |
| Done | The category is copied |
| Failed | One or more rows could not be copied, or an error stopped the category. It must be retried or abandoned |
| Abandoned | The category was abandoned. The rows it copied stay in SQL, and the rest are not copied |

A category becomes Failed when:

- **It skipped one or more rows.** The category normally copies every other row first. If it skips too many rows, it stops early; the [halt threshold settings](#settings) control how many. Harmless skips, such as the results of the custom checks that monitor the RavenDB database, don't count.
- **An error stopped it, or it copied nothing for 30 minutes.** This applies only to required categories. The 30-minute limit cannot be changed.

An optional category that an error stops is not Failed. It shows as Waiting with the error, and continues from where it stopped when it is resumed.

Abandoning a category also abandons the categories that depend on its data. For example, abandoning known endpoints also abandons endpoint settings.

## Commands

| Command | What it does | Opens RavenDB |
| --- | --- | --- |
| `--start-data-migration` | Checks the configuration, copies the required data, and verifies it. Run it with the instance and every ingestion worker stopped | Yes |
| `--migration-status` | Shows the state, row counts, progress, and last error of every category, and the arguments that retry or abandon a Failed required category | No, so it can run at any time |

On Windows, run the commands from the instance's installation folder, for example `ServiceControl.exe --migration-status`. In containers, run them as a one-off container of the same image, with the environment file and options from [step 2](error-instances.md#step-2-prepare-the-sql-database-containers) of the migration guide:

```shell
docker run --rm -it {OPTIONS} --env-file servicecontrol-sql.env particular/servicecontrol:{TAG} --migration-status
```

On Kubernetes and Azure Container Apps, run them as a job with the same environment variables, as the [migration guide](error-instances.md#step-2-prepare-the-sql-database) shows for each.

The Data migration page in ServicePulse and the `GET /api/migration` API show the same information as `--migration-status`.

### Running without a console

`--start-data-migration` asks questions. To run it from a script, as a Kubernetes or Container Apps job, or in a container without `-it`, answer them with arguments:

| Argument | What it answers |
| --- | --- |
| `--non-interactive` | Answers yes to "Continue?", "Is this correct?", and "Start the copy?". Without a console and without this argument, the command fails at the first question |
| `--retry=<category>` | Retries a Failed required category, once per run. Can be given more than once |
| `--abandon=<category>` | Abandons a Failed required category. Can be given more than once |

The run still shows every step, every warning, and the answer it used. `--migration-status` shows the category name to use.

### Exit codes

| Exit code | Meaning |
| --- | --- |
| `0` | The required data is copied and verified. Start the instance |
| `1` | The answer was no or the run was stopped, a check failed, a required category is Failed or incomplete, or the run was cancelled. Correct the cause and run the command again |
| `2` | Nothing is outstanding, but verify found rows in RavenDB that the copy did not read, or RavenDB could not be opened to verify. Read the report. Keep RavenDB, because the rows that were not read exist only there |

Verify compares RavenDB with the rows the copy read. RavenDB can hold fewer rows than the copy read without anything being wrong, because RavenDB deletes expired data. Skipped and abandoned rows are listed but do not change the exit code.

### Logs

On Windows, each run of `--start-data-migration` logs to its own file, `migration-<yyyy-MM-dd-HHmmss>.txt`, in the instance's log folder. The log has a warning for every skipped, changed, and merged row. In containers, the log goes to the console. The background copy logs to the instance's usual log, and records actions, failures, and RavenDB outages in the event log, shown on the ServicePulse Events page.

## Settings

These settings control when a category stops early instead of copying the rest of its rows. It stops when, in one run, it skips more rows than [`ServiceControl/Migration/HaltThresholdMinimum`](/servicecontrol/servicecontrol-instances/configuration.md#sql-server-and-postgresql-storage-servicecontrolmigrationhaltthresholdminimum), `100` by default, and more than [`ServiceControl/Migration/HaltThresholdPercent`](/servicecontrol/servicecontrol-instances/configuration.md#sql-server-and-postgresql-storage-servicecontrolmigrationhaltthresholdpercent) of the rows it has dealt with, `5` percent by default. Raising them does not prevent a Failed category: a category that skipped any row is still [Failed](#category-states) at the end. The settings are read when the instance or the command starts.

## Troubleshooting

### A startup check fails

`--start-data-migration` shows `[FAIL]` next to the check and the reason, and stops before copying anything. Correct the cause and run the command again. Until the copy has started, answering `n` at "Start the copy?" tests the correction without copying.

### RavenDB holds unfinished operations

The command refuses to start while retry, archive, or unarchive operations are unfinished, and names them.

1. Start the instance on RavenDB, as described in [going back to RavenDB](error-instances.md#going-back-to-ravendb).
1. Let the operations finish. Retries resume by themselves. An archive or unarchive operation resumes only when the same group action is requested again in ServicePulse. If that is not possible, for example because the group has no failed messages left, contact [Particular support](https://particular.net/support). Do not delete the operation documents.
1. Stop the instance and run `--start-data-migration` again, as in [step 4](error-instances.md#step-4-copy-the-required-data).

### The SQL database already holds data

The migration refuses a database in which the instance has already run, because the copy would mix with that data. Failed messages that the instance took from the error queue during that time are stored only in that database, so retry them before replacing it:

1. With the instance running on that database, retry its failed messages in ServicePulse, and wait until the retries finish.
1. Stop the instance, and start again from [step 2](error-instances.md#step-2-prepare-the-sql-database) with a new, empty database.

A message that fails again while the instance still runs on the refused database is stored there again. Keep that database and its message bodies until none of its failed messages are needed.

### A category is Failed

The rows already copied stay in SQL. A restart does not change a Failed category.

1. Read the reason. `--start-data-migration` shows it, and lists the skipped rows when the copy ends. `--migration-status` and the Data migration page show the last error.
1. Correct the cause. It is usually outside the migration, for example a message body store that cannot be reached, an expired certificate, a database that is down, or a full disk.
1. Retry or abandon the category:
   - **Required category:** answer `r` to retry or `a` to abandon at the command's prompt, or pass `--retry=<category>` or `--abandon=<category>`. Abandoning asks to type `ABANDON` to confirm. Abandon a required category only if a retry cannot fix it.
   - **Optional category:** retry or abandon it on the Data migration page in ServicePulse. The event log cannot be retried.

Abandoning cannot be undone, and also abandons the categories that depend on the abandoned one.

### A background category stops with an index error

- `The RavenDB index ... is missing or was deployed by another version of ServiceControl`: the new version was not started on RavenDB before the migration, as [step 1](error-instances.md#step-1-upgrade-and-start-once-on-ravendb) requires. Abandon the category. Do not start the instance on RavenDB to fix it, because it has already written new data to SQL.
- `The RavenDB index ... holds ... of the ... documents in ...`: RavenDB could not index some documents. [RavenDB Studio](https://docs.ravendb.net/6.2/studio/database/indexes/indexes-list-view#indexes-list-view---errors) lists them. Fix them in RavenDB and resume the category, or abandon it.

### RavenDB cannot be reached

- **Before the instance has started on SQL storage:** `--start-data-migration` stops at the check that opens RavenDB. Restore RavenDB to continue, or [go back to RavenDB](error-instances.md#going-back-to-ravendb).
- **After the instance has started on SQL storage:** the instance keeps running and the background copy stops. When RavenDB is back, resume the category in ServicePulse. If RavenDB is not coming back, abandon the remaining categories or cancel the background copy.

### Errors from the RavenDB source

| Error | Cause and resolution |
| --- | --- |
| `has no database named ...` | The database name in the named setting is wrong. Correct the setting |
| `refused its client certificate access ...` | Give the certificate [Read access](https://docs.ravendb.net/6.2/server/security/authorization/security-clearance-and-permissions) to the database, or use a certificate that has it |
| `is secured but no client certificate is configured` | The connection string starts with `https://`. Configure the client certificate setting that the message names |
| `is valid from ... to ..., which does not include now` | The client certificate has expired or is not yet valid. Use a current certificate |
| `ServiceControl expects RavenDB Server version ... or higher` | The external RavenDB server is too old for this version of ServiceControl. Upgrade the RavenDB server |
| `could not start a server for the embedded database ...` | Usually a ServiceControl instance still has the database open. Stop it and try again. Other causes are a port in use and a missing RavenDB server |
| `did not finish loading within 5 minutes` | Another process has the embedded database open, or the database is damaged |
