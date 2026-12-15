### ServiceControl.Audit/MessageBody/FileSystem/DataSpaceRemainingThreshold

chip: Added in version 7.0

The percentage of disk space that must remain available on the drive containing the message body storage directory. The value must be between `0` and `100`.

| Context | Name |
| --- | --- |
| **Environment variable** | `SERVICECONTROL_AUDIT_MESSAGEBODY_FILESYSTEM_DATASPACEREMAININGTHRESHOLD` |
| **App config key** | `ServiceControl.Audit/MessageBody/FileSystem/DataSpaceRemainingThreshold` |
| **SCMU field** | N/A |

| Type | Default value |
| --- | --- |
| int | `15` (percent) |
