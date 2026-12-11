The SQL Server transport alternates between peeking and receiving. A peek estimates the number of pending messages from the range of available `RowVersion` values in its search range. If the peek finds rows, the transport uses that estimate to start receive tasks.

The maximum number of concurrent receive tasks never exceeds the value set by `LimitMessageProcessingConcurrencyTo` (the number of tasks does not translate to the number of running threads which is controlled by the TPL scheduling mechanisms).

The transport peeks again after the receive queries finish. A peek does not reserve rows, so a receive can return no row if another receiver claims the available messages first. When that happens, the transport stops scheduling receives for that batch and peeks again.

The default peek interval, if there have been no messages in the queue, is 1 second. The recommended range for this setting is between 100 milliseconds to 10 seconds. If a value higher than the maximum recommended settings is used, a warning message will be logged. A value less than 100 milliseconds is rejected because it puts too much unnecessary stress on the database, while a value larger than 10 seconds should be used with caution as it may result in messages backing up in the queue. 

### Queue peek settings

#### Peek delay configuration

Use the following code:

snippet: sqlserver-queue-peeker-config-delay

Read more information about [tuning endpoint message processing](/nservicebus/operations/tuning.md).
