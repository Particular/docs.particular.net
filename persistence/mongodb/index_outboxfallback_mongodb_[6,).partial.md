### Disable fallback reads

By default, the persistence looks up outbox records using a structured ID that includes the endpoint name and the message ID. If that lookup finds no record, the persistence also checks for records stored using only the message ID.

Disable fallback reads for new endpoints. For existing endpoints, keep fallback reads enabled until no records in the old format remain. Dispatching a record does not remove it; it remains until it expires. See the [upgrade guide](/persistence/upgrades/mongodb-5to6.md#outbox-record-storage-layout-changes) for how to check for old records.

snippet: MongoDBDisableReadFallback