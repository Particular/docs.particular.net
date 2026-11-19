# startcode ps-remove-error-instance
Remove-ServiceControlInstance `
  -Name Test.ServiceControl `
  -RemoveDB -RemoveLogs
# endcode

# startcode ps-upgrade-error-instance
Invoke-ServiceControlInstanceUpgrade -Name InstanceToUpgrade
# endcode

# startcode ps-get-error-instances
Get-ServiceControlInstances | Select Name, Version
# endcode

# startcode ps-enable-error-maintenance-mode
Enable-ServiceControlMaintenanceMode -Name Particular.ServiceControl
# endcode

# startcode ps-disable-error-maintenance-mode
Disable-ServiceControlMaintenanceMode -Name Particular.ServiceControl
# endcode

# startcode ps-list-audit-remotes
Get-ServiceControlRemotes -Name Particular.ServiceControl
# endcode