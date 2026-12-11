### ServiceControl.Audit/MessageBody/Azure/ServiceUri

chip: Added in version 7.0

The Azure Blob Storage service URI used with managed identity when `MessageBody/StorageType` is `AzureBlob`. Configure either this setting or `ServiceControl.Audit/MessageBody/Azure/ConnectionString`, but not both.

| Context | Name |
| --- | --- |
| **Environment variable** | `SERVICECONTROL_AUDIT_MESSAGEBODY_AZURE_SERVICEURI` |
| **App config key** | `ServiceControl.Audit/MessageBody/Azure/ServiceUri` |
| **SCMU field** | N/A |

| Type | Default value |
| --- | --- |
| string | None |
