### Health monitoring

ServiceControl includes some basic self-monitoring implemented as [custom checks](/monitoring/custom-checks/). These checks are reported in ServicePulse along with other custom checks.

#### MSMQ transactional dead letter queue

A machine running MSMQ has a single transactional dead letter queue. Messages that cannot be delivered to queues located on remote machines are eventually moved to the transactional dead letter queue. ServiceControl monitors the transactional dead letter queue on the machine it is installed on. The presence of messages in this queue may indicate problems delivering messages for retries.

#### Azure Service Bus staging dead letter queue

Every Azure Service Bus queue has an associated dead letter queue. When ServiceControl sends a message for retry, it uses a staging queue. ServiceControl monitors the dead letter queue associated with the staging queue. The presence of messages in the dead letter queue indicates problems delivering messages for retries.

#### Failed imports

When ServiceControl is unable to ingest an audit or error message, an error is logged and the message is stored separately. ServiceControl monitors these messages. For more information, see [re-importing failed messages](/servicecontrol/import-failed-messages.md).

#### Error message ingestion process

When ServiceControl has difficulty connecting to the configured transport, the error message ingestion process is shut down for sixty seconds. These shutdowns are monitored. The time to wait before restarting the error ingestion process is controlled by the [ServiceControl/TimeToRestartErrorIngestionAfterFailure](/servicecontrol/servicecontrol-instances/configuration.md#recoverability-servicecontroltimetorestarterroringestionafterfailure) setting.

#### Message database storage space

> [!NOTE]
> This check applies only to RavenDB storage.

When using RavenDB storage with an embedded database, ServiceControl stores messages in that database. If the drive containing the database runs out of storage space, message ingestion fails and the ServiceControl instance stops. This may cause instability in the database, even after storage space is increased. The remaining storage space on the drive is monitored. The check reports a failure if the drive has less than 20% remaining of its total capacity. This threshold is controlled by the [ServiceControl/DataSpaceRemainingThreshold](/servicecontrol/servicecontrol-instances/configuration.md#ravendb-storage-servicecontroldataspaceremainingthreshold) setting.

#### Critical message database storage space

> [!NOTE]
> This check applies only to RavenDB storage.

This check is similar to the [Message database storage space check](#notifications-health-monitoring-message-database-storage-space). However, in this case, if the drive containing the database has less than 5% remaining of its total capacity, message ingestion on the ServiceControl instance is stopped to prevent data loss, and a failure is reported. This threshold is controlled by the [ServiceControl/MinimumStorageLeftRequiredForIngestion](/servicecontrol/servicecontrol-instances/configuration.md#ravendb-storage-servicecontrolminimumstorageleftrequiredforingestion) (for the error instance) and [ServiceControl.Audit/MinimumStorageLeftRequiredForIngestion](/servicecontrol/audit-instances/configuration.md#ravendb-storage-servicecontrol-auditminimumstorageleftrequiredforingestion) (for the audit instance) settings.

#### SQL storage retention

SQL Server and PostgreSQL storage use periodic retention sweeps to delete expired data. If three consecutive sweeps fail, a failure is reported. The check clears when a sweep succeeds. Check the instance logs for the cause of the failures.

While an Error instance is [migrating its data from RavenDB](/servicecontrol/migrations/ravendb-to-sql/error-instances.md), retention is paused and the ServiceControl Retention check fails until every migration data category is Done or Abandoned.

- **ServiceControl Retention**: Reported by error instances using SQL storage.
- **Audit retention**: Reported by audit instances using SQL storage. A sweep also counts as failed if it leaves expired rows because the tables are too busy.

#### Audit partition provisioning

Audit instances using PostgreSQL storage store audit data in time-based partitions. The **Audit partition provisioning** check reports a failure if partitions are not provisioned at least 12 hours ahead. Check the instance logs for the cause, and run setup if required.

#### Message body storage space

Error and Audit instances using SQL storage and file system message body storage monitor the remaining space on the drive containing the body storage path. The **ServiceControl body storage** check reports a failure if the drive has 15% or less of its total capacity remaining. The threshold is controlled by the [ServiceControl/MessageBody/FileSystem/DataSpaceRemainingThreshold](/servicecontrol/storage/external-body/file.md#optional-settings-servicecontrolmessagebodyfilesystemdataspaceremainingthreshold) (for the error instance) and [ServiceControl.Audit/MessageBody/FileSystem/DataSpaceRemainingThreshold](/servicecontrol/storage/external-body/file.md#optional-settings-servicecontrol-auditmessagebodyfilesystemdataspaceremainingthreshold) (for the audit instance) settings. This check does not apply to other message body storage types.
