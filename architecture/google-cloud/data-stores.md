---
title: Google Cloud data stores
summary: Gives an overview of the data storage options offered by Google Cloud and how to use them with the Particular Service Platform
reviewed: 2026-12-09
callsToAction: ['solution-architect', 'poc-help']
---

Google Cloud offers a number of [database services](https://cloud.google.com/products/databases). NServiceBus uses a data store for [persistence](/persistence/), which features such as sagas and the Outbox require.

## Cloud SQL

[Cloud SQL](https://docs.cloud.google.com/sql/docs/introduction) is a fully managed relational database service for MySQL, PostgreSQL, and SQL Server. It handles administration tasks such as backups, high availability, failover, and maintenance.

:heavy_plus_sign: Pros:

- Fully managed
- Supports MySQL, PostgreSQL, and SQL Server, which simplifies the migration of existing applications
- Stores [Outbox](/nservicebus/outbox/) records and business data in the same database, which keeps them consistent when using [Pub/Sub](/architecture/google-cloud/messaging.md#pubsub)
- Can also host the queues of the [SQL transports](/architecture/google-cloud/messaging.md#sql-transports)

:heavy_minus_sign: Cons:

- Can be more expensive than self-managed solutions for smaller applications
- One primary instance handles all writes, so write capacity scales only by resizing that instance

Use Cloud SQL with the [NServiceBus SQL persistence package](/persistence/sql/) and the dialect of the database engine:

| Cloud SQL database engine | SQL persistence dialect |
|:---|:---|
| SQL Server | [Microsoft SQL Server](/persistence/sql/dialect-mssql.md) |
| MySQL | [MySQL](/persistence/sql/dialect-mysql.md) |
| PostgreSQL | [PostgreSQL](/persistence/sql/dialect-postgresql.md) |

[**Try the NServiceBus SQL persistence sample →**](/samples/sql-persistence/simple/)

## Other data store options

NServiceBus has no persistence package for [Spanner](https://cloud.google.com/spanner), [Firestore](https://cloud.google.com/products/firestore), or [Bigtable](https://cloud.google.com/bigtable).

Other storage options that do not depend on a Google Cloud service are available and may be valid options depending on the specific requirements. [Explore all supported data stores](/persistence/#supported-persisters).

## Choosing a data store

The following factors should be considered when choosing a data store:

### Existing infrastructure

Using existing infrastructure and know-how can significantly speed up the development process and lower the risks associated with using unfamiliar data store technologies. They are a good default choice, unless the existing infrastructure and technologies do not meet the architectural requirements.

### Compatibility

When migrating or modernizing existing applications, data stores that are compatible with currently used protocols and languages significantly simplify the switch to cloud-based services. For example, a data store may understand PostgreSQL, MySQL, or MongoDB dialects which allow applications using any of these dialects to connect with minimal changes required.

### Transactions and consistency model

Transaction capabilities can vary considerably between different data stores. Some only provide transactional consistency within the same partition or have limited transaction isolation levels. It is important to consider whether [eventual consistency](https://en.wikipedia.org/wiki/Eventual_consistency) is acceptable or [ACID](https://en.wikipedia.org/wiki/ACID) guarantees are required.

### Storage model

Data stores may have different storage models, optimized for different use cases. Data access patterns, the type of information to be stored, and relations between data should be considered when choosing the most appropriate storage model.

### Scalability

It may be important to consider how easily a data store's capacity and performance can be scaled up when required. Scaling requirements may also depend on the expected access patterns (e.g. the number of reads vs writes) or availability goals.

### Legal and compliance

Sometimes, data may be subject to legal requirements (e.g. data privacy) that require additional consideration of how a data store operates to ensure compliance. See the [Google Cloud compliance offerings](https://cloud.google.com/compliance) for more detailed information on specific national, regional, and industry-specific regulations.

### Costs

Data stores can have significantly different pricing models. Charges may be based on a number of factors such as storage size, read/write operations, data transfer, or higher consistency guarantees. Some serverless pricing models may be optimized for when data is accessed infrequently or in bursts.

### Portability

Some data stores are only available in the cloud, with no on-premises equivalent. This may affect hosting, CI, testing and development. Some data stores support open standards or protocols, allowing for the use of on-premises or local data stores.

### Security

Data stores offer various approaches to securing data using authentication and authorization. This may be provided by the data store itself or the data store may integrate with third party security services such as [Google Cloud IAM](https://docs.cloud.google.com/iam/docs/overview).
