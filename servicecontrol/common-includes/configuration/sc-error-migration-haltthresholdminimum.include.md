### ServiceControl/Migration/HaltThresholdMinimum

chip: Added in version 7.1

_Applies only to an Error instance [migrating from RavenDB to SQL storage](/servicecontrol/migrations/ravendb-to-sql/error-instances.md)_

The number of rows a migration data category can skip in one run before [`ServiceControl/Migration/HaltThresholdPercent`](#sql-server-and-postgresql-storage-servicecontrolmigrationhaltthresholdpercent) applies. This lets a small category skip a few rows and still copy the rest. The category is Failed at the end if it skipped any row.

| Context | Name |
| --- | --- |
| **Environment variable** | `SERVICECONTROL_MIGRATION_HALTTHRESHOLDMINIMUM` |
| **App config key** | `ServiceControl/Migration/HaltThresholdMinimum` |
| **SCMU field** | N/A |

| Type | Default value |
| --- | --- |
| int | `100` |
