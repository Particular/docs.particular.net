### ServiceControl/MessageBody/Azure/ServiceUri

chip: Added in version 7.0

The Azure Blob Storage service URI used with managed identity when `MessageBody/StorageType` is `AzureBlob`. Configure either this setting or `ServiceControl/MessageBody/Azure/ConnectionString`, but not both.

| Context | Name |
| --- | --- |
| **Environment variable** | `SERVICECONTROL_MESSAGEBODY_AZURE_SERVICEURI` |
| **App config key** | `ServiceControl/MessageBody/Azure/ServiceUri` |
| **SCMU field** | N/A |

| Type | Default value |
| --- | --- |
| string | None |
