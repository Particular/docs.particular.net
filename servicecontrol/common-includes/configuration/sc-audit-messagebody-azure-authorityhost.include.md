### ServiceControl.Audit/MessageBody/Azure/AuthorityHost

chip: Added in version 7.0

The Microsoft Entra authority host URI used for managed identity authentication in sovereign clouds. When this setting is not specified, the Azure SDK uses the `AZURE_AUTHORITY_HOST` environment variable or its default authority host.

| Context | Name |
| --- | --- |
| **Environment variable** | `SERVICECONTROL_AUDIT_MESSAGEBODY_AZURE_AUTHORITYHOST` |
| **App config key** | `ServiceControl.Audit/MessageBody/Azure/AuthorityHost` |
| **SCMU field** | N/A |

| Type | Default value |
| --- | --- |
| string | None |
