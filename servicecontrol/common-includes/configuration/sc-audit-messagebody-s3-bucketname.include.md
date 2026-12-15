### ServiceControl.Audit/MessageBody/S3/BucketName

chip: Added in version 7.0

The Amazon S3 bucket used to store message bodies when `MessageBody/StorageType` is `S3`.

| Context | Name |
| --- | --- |
| **Environment variable** | `SERVICECONTROL_AUDIT_MESSAGEBODY_S3_BUCKETNAME` |
| **App config key** | `ServiceControl.Audit/MessageBody/S3/BucketName` |
| **SCMU field** | N/A |

| Type | Default value |
| --- | --- |
| string | None (required for S3 storage) |
