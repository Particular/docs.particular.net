### ServiceControl/Migration/HaltThresholdPercent

chip: Added in version 7.1

_Applies only to an Error instance [migrating from RavenDB to SQL storage](/servicecontrol/migrations/ravendb-to-sql/error-instances.md)_

The percentage of rows a migration data category can skip in one run before it stops early. A category stops early only when it has skipped more rows than this percentage of the rows it has dealt with in the run, and more rows than [`ServiceControl/Migration/HaltThresholdMinimum`](#sql-server-and-postgresql-storage-servicecontrolmigrationhaltthresholdminimum).

| Context | Name |
| --- | --- |
| **Environment variable** | `SERVICECONTROL_MIGRATION_HALTTHRESHOLDPERCENT` |
| **App config key** | `ServiceControl/Migration/HaltThresholdPercent` |
| **SCMU field** | N/A |

| Type | Default value |
| --- | --- |
| int | `5` |
