---
title: Troubleshooting the Error instance migration
summary: How to resolve problems when migrating a ServiceControl Error instance from RavenDB to SQL storage
reviewed: 2026-12-15
component: ServiceControl
related:
  - servicecontrol/migrations/ravendb-to-sql/error-instances
  - servicecontrol/migrations/ravendb-to-sql/error-instances-reference
---

This article describes how to resolve problems when [migrating an Error instance from RavenDB to SQL storage](error-instances.md).

## A startup check fails

`--start-data-migration` shows `[FAIL]` next to the check and the reason, and stops before copying anything. Correct the cause and run the command again. Until the copy has started, answering `n` at "Start the copy?" tests the correction without copying.

## RavenDB holds unfinished operations

The command refuses to start while retry, archive, or unarchive operations are unfinished, and names them.

1. Start the instance on RavenDB, as described in [going back to RavenDB](error-instances.md#going-back-to-ravendb).
1. Let the operations finish. Retries resume by themselves. An archive or unarchive operation resumes only when the same group action is requested again in ServicePulse. If that is not possible, for example because the group has no failed messages left, contact [Particular support](https://particular.net/support). Do not delete the operation documents.
1. Stop the instance and run `--start-data-migration` again, as in [step 3](error-instances.md#step-3-copy-the-required-data).

## The SQL database already holds data

The migration refuses a database in which the instance has already run, because the copy would mix with that data. Failed messages that the instance took from the error queue during that time are stored only in that database, so retry them before replacing it:

1. With the instance running on that database, retry its failed messages in ServicePulse, and wait until the retries finish.
1. Stop the instance, and start again from [step 2](error-instances.md#step-2-prepare-the-sql-database) with a new, empty database.

A message that fails again while the instance still runs on the refused database is stored there again. Keep that database and its message bodies until none of its failed messages are needed.

## A category is Failed

The rows already copied stay in SQL. A restart does not change a Failed category.

1. Read the reason. `--start-data-migration` shows it, and lists the skipped rows when the copy ends. `--migration-status` and the Data migration page show the last error.
1. Correct the cause. It is usually outside the migration, for example a message body store that cannot be reached, an expired certificate, a database that is down, or a full disk.
1. Retry or abandon the category:
   - **Required category:** answer `r` to retry or `a` to abandon at the command's prompt, or pass `--retry=<category>` or `--abandon=<category>`. Abandoning asks to type `ABANDON` to confirm. Abandon a required category only if a retry cannot fix it.
   - **Optional category:** retry or abandon it on the Data migration page in ServicePulse. The event log cannot be retried.

Abandoning cannot be undone, and also abandons the categories that depend on the abandoned one.

## A background category stops with an index error

- `The RavenDB index ... is missing or was deployed by another version of ServiceControl`: the new version did not create its indexes in RavenDB before the migration, as [step 1](error-instances.md#step-1-upgrade-and-start-once-on-ravendb) requires. Stop the instance, set the storage type back to RavenDB, and run `ServiceControl.exe --setup --skip-queue-creation`, which creates the indexes without ingesting messages. Setup also turns on RavenDB document expiration, so [turn it off](error-instances.md#step-3-copy-the-required-data-turn-off-ravendb-document-expiration-recommended) again if needed. Then set the storage type back to SQL and start the instance, which resumes the category. Do not start the instance while it is set to RavenDB, because it has already written new data to SQL.
- `The RavenDB index ... holds ... of the ... documents in ...`: RavenDB could not index some documents, so the copy would miss them. The [index errors in RavenDB Studio](https://docs.ravendb.net/6.2/studio/database/indexes/indexes-list-view#indexes-list-view---errors) list those documents. Correct or delete them, then resume the category. If the documents cannot be fixed, abandon the category.
  - **External RavenDB server:** open Studio on that server, then resume the category in ServicePulse.
  - **Embedded database:** stop the instance, set the storage type back to RavenDB, and start it in [maintenance mode](/servicecontrol/storage/ravendb/accessing-database.md#windows-deployment-maintenance-mode) to open Studio. Then stop maintenance mode, set the storage type back to SQL, and start the instance, which resumes the category.

## RavenDB cannot be reached

- **Before the instance has started on SQL storage:** `--start-data-migration` stops at the check that opens RavenDB. Restore RavenDB to continue, or [go back to RavenDB](error-instances.md#going-back-to-ravendb).
- **After the instance has started on SQL storage:** the instance keeps running and the background copy stops. When RavenDB is back, resume the category in ServicePulse. If RavenDB is not coming back, abandon the remaining categories or cancel the background copy.

## Errors from the RavenDB source

| Error | Cause and resolution |
| --- | --- |
| `has no database named ...` | The database name in the named setting is wrong. Correct the setting |
| `refused its client certificate access ...` | Give the certificate [Read access](https://docs.ravendb.net/6.2/server/security/authorization/security-clearance-and-permissions) to the database, or use a certificate that has it |
| `is secured but no client certificate is configured` | The connection string starts with `https://`. Configure the client certificate setting that the message names |
| `is valid from ... to ..., which does not include now` | The client certificate has expired or is not yet valid. Use a current certificate |
| `ServiceControl expects RavenDB Server version ... or higher` | The external RavenDB server is too old for this version of ServiceControl. Upgrade the RavenDB server |
| `could not start a server for the embedded database ...` | Usually a ServiceControl instance still has the database open. Stop it and try again. Other causes are a port in use and a missing RavenDB server |
| `did not finish loading within 5 minutes` | Another process has the embedded database open, or the database is damaged |
