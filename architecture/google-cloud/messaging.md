---
title: Google Cloud messaging services
summary: Describes the Google Cloud messaging options available for the Particular Service Platform
reviewed: 2026-12-09
callsToAction: ['solution-architect', 'poc-help']
---

Google Cloud offers several messaging services. The Particular Service Platform offers messaging support within Google Cloud through [Pub/Sub](#pubsub) or the [SQL transports](#sql-transports).

## Pub/Sub

[Pub/Sub](https://docs.cloud.google.com/pubsub/docs/overview) is a scalable and fully managed messaging service provided by Google Cloud that decouples the services that produce messages from the services that process them. A publisher sends messages to a topic, and Pub/Sub delivers each message to every subscription of that topic.

:heavy_plus_sign: Pros:

- Fully managed, with automatic scaling
- Native publish/subscribe
- Up to 10 MB message size
- Access is controlled with [Google Cloud IAM](/transports/google-pub-sub/operations-scripting.md#permissions), and endpoints hosted on Google Cloud need no connection string or key file
- [Emulator](/transports/google-pub-sub/configuration.md#emulator) for local development and testing

:heavy_minus_sign: Cons:

- No [delayed delivery](/transports/google-pub-sub/transaction-support.md#delayed-delivery), which NServiceBus needs for delayed messages and saga timeouts
- No transactions that span receiving and sending messages
- Messages are discarded without an error in some situations, for example when a topic has no subscription
- A subscription keeps messages for at most 31 days

NServiceBus addresses some of these limitations:

- Pub/Sub has no queues. The Google Pub/Sub transport builds each queue from [a topic and a subscription](/transports/google-pub-sub/topology.md#queues).
- Without transactions, a message can be processed more than once. The [Outbox](/nservicebus/outbox/) deduplicates messages and keeps outgoing messages consistent with business data.
- NServiceBus provides customizable [immediate](/nservicebus/recoverability/configure-immediate-retries.md) and [delayed](/nservicebus/recoverability/configure-delayed-retries.md) retry policies. Pub/Sub limits each [delayed retry](/transports/google-pub-sub/transaction-support.md#retries-delayed-retries) to 600 seconds.
- The [claim check pattern](/nservicebus/messaging/claimcheck/) allows payloads larger than 10 MB. NServiceBus has no claim check implementation for Cloud Storage. In Cloud Run, the [file share implementation](/nservicebus/messaging/claimcheck/file-share.md) can store payloads in a bucket through a [Cloud Storage volume mount](https://docs.cloud.google.com/run/docs/configuring/workerpools/cloud-storage-volume-mounts). A [custom implementation](/nservicebus/messaging/claimcheck/custom.md) can use the Cloud Storage client library instead.

[**Try the Google Pub/Sub transport sample →**](/samples/google-pub-sub/simple/)

### When to use Pub/Sub

Pub/Sub should be considered the default messaging choice for Google Cloud. Consider an alternative when the system needs delayed delivery or saga timeouts, which the [Google Pub/Sub transport](/transports/google-pub-sub/) does not support.

## SQL transports

The [SQL Server transport](/transports/sql/) and the [PostgreSQL transport](/transports/postgresql/) are NServiceBus features that use relational database tables as feature-complete message queues. On Google Cloud, the database can be hosted on [Cloud SQL](/architecture/google-cloud/data-stores.md#cloud-sql).

:heavy_plus_sign: Pros:

- Runs on infrastructure which often already exists
- Supports delayed delivery and saga timeouts
- Strong transaction integration with business data operations
- Arbitrary message sizes
- Allows for [exactly-once processing](https://particular.net/blog/what-does-idempotent-mean) if business data and message data are in the same database
- Ease of backup and recovery as business data and messages are backed up in the same database

:heavy_minus_sign: Cons:

- More expensive and laborious to scale
- Impacts overall database performance
- Lower message throughput compared to specialized message queuing technologies

> [!NOTE]
> Cloud SQL for SQL Server [does not offer](https://docs.cloud.google.com/sql/docs/sqlserver/features) the Microsoft Distributed Transaction Coordinator. Use the same connection string for the SQL Server transport, the persistence, and business data, or select a [transaction mode](/transports/sql/transactions.md) that does not need distributed transactions.

[**Try the SQL Server transport sample →**](/samples/sqltransport/simple/)

[**Try the PostgreSQL transport sample →**](/samples/postgresqltransport/simple/)

### When to use the SQL transports

Consider a SQL transport when the system needs delayed delivery or saga timeouts. Also consider one when an existing application already uses a SQL Server or PostgreSQL database and only a limited amount of messaging is being introduced.

## Other services

Google Cloud offers other services focused on asynchronous communication. These services are not directly supported by the Particular Service Platform. They can be combined with a supported messaging service to handle [data distribution](/architecture/data-distribution.md) needs.

- [Eventarc](https://docs.cloud.google.com/eventarc/docs/overview) is a managed eventing service that routes events from Google Cloud services, custom applications, and third-party services to their destinations.
- [Managed Service for Apache Kafka](https://docs.cloud.google.com/managed-service-for-apache-kafka/docs/overview) runs Apache Kafka clusters for event streaming. Event streaming platforms differ significantly from message queuing systems and solve a different set of problems. [Read more about the differences between event streaming and message queues](https://particular.net/blog/lets-talk-about-kafka).

## Additional resources

- [Selecting a transport](/transports/selecting.md)
- [Pub/Sub quotas and limits](https://docs.cloud.google.com/pubsub/quotas)
- [Pub/Sub pricing](https://cloud.google.com/pubsub/pricing)
