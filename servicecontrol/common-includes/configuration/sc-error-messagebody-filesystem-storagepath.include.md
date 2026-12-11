### ServiceControl/MessageBody/FileSystem/StoragePath

chip: Added in version 7.0

The directory where message bodies are stored when `MessageBody/StorageType` is `FileSystem`.

| Context | Name |
| --- | --- |
| **Environment variable** | `SERVICECONTROL_MESSAGEBODY_FILESYSTEM_STORAGEPATH` |
| **App config key** | `ServiceControl/MessageBody/FileSystem/StoragePath` |
| **SCMU field** | MESSAGE BODY PATH |

| Type | Default value |
| --- | --- |
| string | None (required for file system storage) |

The ServiceControl Management Utility suggests `%ProgramData%\Particular\ServiceControl\<instance name>\MessageBodies`. The PowerShell module sets this from `-MessageBodyPath`.

Exclude this directory from antivirus scans. See [anti-virus checks](/servicecontrol/servicecontrol-in-practice.md#anti-virus-checks-message-body-directories).
