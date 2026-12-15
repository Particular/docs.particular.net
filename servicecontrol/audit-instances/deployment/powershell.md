---
title: Deploying ServiceControl Audit instances using PowerShell
reviewed: 2026-06-01
component: ServiceControl
redirects:
 - servicecontrol/audit-instances/installation-powershell
---
include: powershell-module-installation

## Audit instance Cmdlets and Aliases

The following cmdlets and aliases are provided by the ServiceControl Management PowerShell module for managing Audit instances.

| Alias                  | Cmdlet                                        |
| ---------------------- | --------------------------------------------- |
| audit-add              | New-ServiceControlAuditInstance               |
| audit-delete           | Remove-ServiceControlAuditInstance            |
| audit-instances        | Get-ServiceControlAuditInstances              |
| audit-startmaintenance | Start-ServiceControlAuditMaintenance          |
| audit-stopmaintenance  | Stop-ServiceControlAuditMaintenance           |
| audit-upgrade          | Invoke-ServiceControlAuditInstanceUpgrade     |

include: powershell-remote-cmdlets-and-aliases

include: powershell-general-cmdlets-and-aliases

include: powershell-help

### Deploying an Audit instance

Using PowerShell, deploy the [ServiceControl Error instance](/servicecontrol/servicecontrol-instances/deployment/powershell.md) first, then deploy the ServiceControl Audit instance using the `New-ServiceControlAuditInstance` cmdlet. The storage parameters depend on the storage type, and each storage type has its own example below.

include: powershell-new-configuration

include: powershell-skip-queue-creation

> [!NOTE]
> The address of a ServiceControl Error instance must be provided to send notifications to.

#### RavenDB storage

RavenDB storage requires `-DBPath` and `-DatabaseMaintenancePort`. From ServiceControl 7, `-StorageType RavenDB` is also required. Earlier versions do not have the `-StorageType` parameter, so leave it out.

snippet: ps-new-audit-instance-ravendb

#### SQL Server or PostgreSQL storage

chip: Added in version 7.0

Set `-StorageType` to `SQLServer` or `PostgreSQL` and pass `-DatabaseConnectionString`. See [SQL Server storage](/servicecontrol/storage/sqlserver/) or [PostgreSQL storage](/servicecontrol/storage/postgresql/) to prepare the database. The cmdlet does not accept `-DBPath`, `-DatabaseMaintenancePort`, or `-EnableFullTextSearchOnBodies` with these storage types.

The following example uses the same database as the Error instance; the Audit instance's tables go in the `sc_audit` schema by default. It stores message bodies on the file system, in the directory given by `-MessageBodyPath`.

snippet: ps-new-audit-instance-sqlserver

#### Message body storage

include: powershell-message-body-storage

#### Adding the Audit instance as a remote

Once a ServiceControl Audit instance is created, it must be added to the ServiceControl Error instance as a [remote](/servicecontrol/servicecontrol-instances/remotes.md) to be included in results returned to [ServicePulse](/servicepulse/). Use the `Add-ServiceControlRemote` cmdlet to add a remote to the Error instance:

snippet: ps-add-audit-remote

### Listing deployed instances

Use the `Get-ServiceControlAuditInstances` cmdlet to find a list of all of the ServiceControl Audit instances and their version numbers:

snippet: ps-get-audit-instances

### Removing an instance

Before removing a ServiceControl Audit instance, it should be removed from the ServiceControl Error instance's registered [remotes](/servicecontrol/servicecontrol-instances/remotes.md) using the `Remove-ServiceControlRemote` cmdlet:

snippet: ps-remove-audit-remote

Use the `Remove-ServiceControlAuditInstance` cmdlet to remove the instance. `-RemoveLogs` also deletes the logs directory. `-RemoveDB` also deletes the data that is stored on the machine, which depends on the storage type:

include: instance-data-removal

> [!WARNING]
> `-RemoveDB` deletes the whole message body directory. Do not use it while another Audit instance that [shares the database](/servicecontrol/audit-instances/scaling-out-ingestion.md#sql-storage-shared-database) still uses that directory, because the messages in the shared database lose their bodies.

snippet: ps-remove-audit-instance

### Maintenance mode

Use the `Start-ServiceControlAuditMaintenance` cmdlet to stop ingestion while keeping the database available. The cmdlet stops the Windows service, enables [maintenance mode](/servicecontrol/storage/ravendb/accessing-database.md#windows-deployment-maintenance-mode) in the configuration file, and starts the service again. The cmdlet only works for instances that use embedded RavenDB; for any other instance it writes a warning and changes nothing:

snippet: ps-start-audit-maintenance-mode

Use the `Stop-ServiceControlAuditMaintenance` cmdlet to stop the service and clear maintenance mode. The service stays stopped until it is started normally, for example with `Start-Service`. Maintenance mode stays enabled until this cmdlet runs:

snippet: ps-stop-audit-maintenance-mode

### Upgrading an instance

include: powershell-updatemodule

Once the PowerShell module is updated, use the `Invoke-ServiceControlAuditInstanceUpgrade` cmdlet to upgrade the Audit instance to the installed version:

snippet: ps-upgrade-audit-instance

include: powershell-instance-upgrade

include: powershell-importlicense

include: powershell-module-troubleshooting
