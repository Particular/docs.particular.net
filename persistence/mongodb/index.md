---
title: MongoDB Persistence
summary: Configure MongoDB persistence for NServiceBus sagas, Outbox records, and subscriptions, including when to use shared transactions and installers.
component: mongodb
versions: '[3,)'
related:
- samples/mongodb
- samples/outbox/mongodb
redirects:
- persistence/mongodb-tekmaven
- nservicebus/messaging/databus/mongodb-tekmaven
reviewed: 2026-11-30
---

MongoDB persistence uses the [MongoDB document database](https://www.mongodb.com/) for storage.

Use a MongoDB server version that is compatible with the version of `MongoDB.Driver` your endpoint uses. See the [MongoDB driver compatibility tables](https://www.mongodb.com/docs/drivers/compatibility/#std-label-csharp-compatibility-tables).

## Persistence at a glance

For a description of each feature, see the [persistence at a glance legend](/persistence/#persistence-at-a-glance).

|Feature                    |   |
|:---                       |---
|Supported storage types    |Sagas, Outbox, Subscriptions
|Transactions               |Enabled and required by default
|Concurrency control        |Pessimistic locking for saga updates and deletes when transactions are enabled
|Scripted deployment        |Not supported
|Installers                 |[Index creation depends on the persistence version](#installer)


## Usage

Add a NuGet package reference to `NServiceBus.Storage.MongoDB`. Configure the endpoint to use the persistence through the following configuration API:

snippet: MongoDBUsage

### Customizing the connection

By default, a `MongoClient` is created that connects to `mongodb://localhost:27017` and uses the endpoint name as its database name.

To customize the connection, pass a `MongoClient` configured with your connection string in place of `SharedMongoUrl`:

snippet: MongoDBClient

Specify the database to use for NServiceBus documents using the following configuration API:

snippet: MongoDBDatabaseName

partial: provider

## Transactions

MongoDB persistence enables and requires [transactions](https://www.mongodb.com/docs/manual/core/transactions/) by default. Transactions let the persistence use pessimistic locking and commit updates to multiple saga instances atomically during message processing.

> [!WARNING]
> MongoDB transactions require a replica set or sharded cluster. See the [MongoDB transaction requirements](https://www.mongodb.com/docs/manual/core/transactions-production-consideration/#feature-compatibility) for the minimum feature compatibility version for each configuration.

### Disabling transactions

The following configuration API is available for compatibility with MongoDB server configurations that don't support transactions:

snippet: MongoDBDisableTransactions

Note that this disables the ability to use pessimistic locking for sagas, which might result in higher contention in the database.

### Shared transactions

NServiceBus supports sharing MongoDB sessions between Saga persistence, Outbox storage, and business data. The shared session can be used to persist multiple document updates atomically.

> [!WARNING]
> Pass the MongoDB session to each collection API call that needs to participate in the shared transaction.

To access the shared session in a message handler:

snippet: MongoDBHandlerSharedTransaction

To access the session through dependency injection, use `IMongoSynchronizedStorageSession`:

snippet: MongoDBSharedTransactionDI

> [!NOTE]
> The `IMongoSynchronizedStorageSession` lifetime is scoped to the message processing pipeline. Do not resolve the shared session into dependencies with a _Singleton_ lifetime.

#### Testing

The `TestableMongoSynchronizedStorageSession` class in the `NServiceBus.Testing` namespace has been provided to facilitate [testing a handler](/nservicebus/testing/) that utilizes the shared transaction feature.

## Outbox

## Storage format

Outbox record documents are stored in a collection called `outboxrecord`.

partial: outboxstorage

### Outbox cleanup

When the outbox is enabled, the deduplication data is kept for seven days by default. To customize this time frame, use the following API:

snippet: MongoDBOutboxCleanup

partial: outboxfallback

## Saga concurrency

Concurrent message handling can cause conflicts. See [Saga concurrency](/nservicebus/sagas/concurrency.md) for how NServiceBus handles these conflicts and for guidance on high-load scenarios.

### Starting a saga

Example exception:

```text
MongoDB.Driver.MongoCommandException: Command insert failed: WriteConflict.
```

### Updating or deleting saga data

When transactions are enabled, MongoDB persistence uses [exclusive locks](https://www.mongodb.com/docs/manual/faq/concurrency/) for saga updates and deletes. It tries to acquire a lock for up to 60 seconds. If it cannot acquire one in that time, it throws a `TimeoutException` and the regular message retry policies apply.

Example exception:

```text
System.TimeoutException: Unable to acquire exclusive write lock for saga on collection 'collectionName'
```

include: saga-concurrency

## Installer

partial: installer