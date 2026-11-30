MongoDB persistence creates indexes only when the [NServiceBus installers](/nservicebus/operations/installers.md) are enabled.

If you manage indexes separately, make sure the required indexes are in place before running the endpoint. To disable the MongoDB persistence installers while leaving other installers enabled:

snippet: MongoDBDisableInstaller