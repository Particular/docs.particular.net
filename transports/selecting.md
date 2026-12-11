---
title: Selecting a transport
summary: A guide for selecting the right NServicebus transport
reviewed: 2026-07-31
isLearningPath: true
---

This document provides guidance on deciding which [transport](/transports) best suits a specific scenario.

This guide does not provide definitive answers for all scenarios. Every decision has trade-offs, some of which are described in the documentation for each transport. If it is unclear which is the best choice, or if there are very specific constraints, contact [Particular Software](https://particular.net/contactus).


## Broker versus federated

The queueing technologies behind most transports typically use a central message broker to handle physical message routing. The transports which use these queueing technologies rely on the broker to send and receive messages. It is important that the broker be highly available. If it cannot be reached, the system will be unable to send or receive messages. Note that, although a broker is involved, this is still a "bus" architecture and not a "broker" architecture. See [bus versus broker architecture](/architecture/messaging.md#bus-versus-broker-architectural-styles) for a discussion on the distinction.

Other queueing technologies are "federated" and deployed on every machine that sends or receives messages. The only supported transport using federated queueing technology is [MSMQ](msmq). The MSMQ transport uses a "store and forward" delivery strategy. When a message is sent, it is stored locally and delivered to the remote machine only when it becomes reachable. That means messages can be sent even if the remote machine is unreachable, though they won’t be delivered until it becomes reachable.

## Supported transports

Each of the following sections describes the advantages and disadvantages of each supported transport and some reasons for choosing that transport.

* [Azure Service Bus](#azure-service-bus)
* [Azure Queue Storage](#azure-queue-storage)
* [Amazon SQS](#amazon-sqs)
* [Google Pub/Sub](#google-pubsub)
* [RabbitMQ](#rabbitmq)
* [IBM MQ](#ibm-mq)
* [SQL Server](#sql-server)
* [PostgreSQL](#postgresql)
* [MSMQ](#msmq)
* [Learning Transport](#learning)
* [Non-Durable Transport](#non-durable-transport)

For transports that use a cloud-hosted queueing technology, the quality of the network connection between the applications and the cloud provider is important. If the connection is problematic, it may not be possible to send messages. For example, this may result in problems capturing data from a user interface. If applications are running in the same data center as the queueing technology, this risk is mitigated.

This is a basic flowchart for selecting a supported transport. Where more than one transport is listed, refer to the sections below. They describe the advantages and disadvantages of each transport in more detail.

```mermaid
graph TD
S((Start))-->Q{<center>Targeting<br/>the cloud?</center>}
Q-->|Yes|Y{<center>Preferred<br/>cloud provider?</center>}
Q-->|No|N{<center>Is interop<br/>with existing<br/>systems needed?</center>}
Y-->|Azure/no preferences|Y1[<center>Azure Service Bus/<br/>Azure Queue Storage</center>]
Y-->|Amazon|Y2[Amazon SQS]
Y-->|Google|Y3[Google Pub/Sub]
N-->|Yes|NY{<center>Do those systems<br/>use SQL Server?</center>}
N-->|No|P{<center>Is this only a PoC,<br/>spike, or learning<br/>exercise?</center>}
P-->|Yes|L[Learning Transport]
P-->|No|SP{<center>Can all endpoints<br/>run in one process<br/>and tolerate message loss<br/>on process termination?</center>}
SP-->|Yes|NDT[Non-Durable Transport]
SP-->|No|NN{<center>Is high message<br/>throughput, e.g.<br/>500 msg/s,<br/>expected?</center>}
NY-->|Yes|NYY[SQL Server]
NY-->|No|NYN[<center>RabbitMQ/<br/>SQL Server</center>]
NN-->|Yes|NNY[<center>RabbitMQ</center>]
NN-->|No|NNN{<center>Is business<br/>data stored<br/>in SQL Server?</center>}
NNN-->|Yes|NNNY[SQL Server]
NNN-->|No|NNNN[<center>RabbitMQ/<br/>SQL Server</center>]
```


## Learning

The learning transport should not be used in production.

This transport is intended for learning how to work with NServiceBus. It does not require installing queueing technology and works "out of the box". This is done by storing sent and received messages as files on disk.

## Non-Durable Transport

The Non-Durable Transport exchanges messages in memory without requiring external infrastructure. It is intended for endpoints that run in the same process and can accept message loss when the process ends.

### Advantages

- Extremely fast because messages are exchanged in memory without I/O overhead
- No external infrastructure or broker to install and maintain
- Suitable for automated testing and local development
- Supports inline execution for mediator-like behavior and gradual adoption of asynchronous messaging
- Supports atomic message handling with [Non-Durable Persistence](/persistence/non-durable) when using `SendsAtomicWithReceive`

### Disadvantages

- All messages are lost when the process ends
- All endpoints must run in the same process
- Message size and queue capacity are limited by available process memory
- Does not provide native integration with external systems; use the [NServiceBus Messaging Bridge](/nservicebus/bridge) to connect to endpoints using a durable transport

### When to select this transport

- When endpoints run in the same process and losing messages on process termination is acceptable
- When high throughput is required without the overhead of a persistent queueing system
- For automated testing, local development, or scenarios that benefit from inline execution
- When integrating with webhooks by acknowledging the HTTP request and dispatching work to a local, non-durable queue

## Azure Service Bus

Azure provides multiple messaging technologies. One of the most advanced and reliable is Azure Service Bus.

### Advantages

- Fully managed, turn-key infrastructure
- Ease of scaling
- Ease of feature selection
- Supports message transactions (other Azure queueing technologies do not)
- Up to 100MB message size on the Premium tier (see [Large messages support](https://learn.microsoft.com/en-us/azure/service-bus-messaging/service-bus-premium-messaging#large-messages-support) for more information)
- More native capabilities (including delayed message delivery, which requires an [outbox](/nservicebus/outbox) when using some other transports)
- Local development supported using the [Azure Service Bus Emulator](https://learn.microsoft.com/en-us/azure/service-bus-messaging/overview-emulator)

### Disadvantages

- Requires careful monitoring of costs (although the transport does provide features for throttling throughput)
- Atomic message receive and data manipulation requires an [outbox](/nservicebus/outbox)
- Message processing time is limited to 5 minutes
- Relies on TCP, which may require opening additional ports in a firewall

### When to select this transport

- When the application is running on Microsoft Azure
- For enterprise messaging features, such as [additional reliability](https://learn.microsoft.com/en-us/azure/reliability/reliability-service-bus)
- When messages are too large for Azure Queue Storage
- When elastic scaling is required

## Azure Queue Storage

Azure Queue Storage has fewer features than Azure Service Bus, but can be more cost-effective.

### Advantages

- Fully managed, turn-key infrastructure
- Can store a very large number of messages (up to the 200 TB limit of the related Azure Storage account), although this should not be required in most scenarios
- Low price per message
- High level of availability

### Disadvantages

- The size of a single message is limited to 64 KB, including headers and body. NServiceBus uses headers for metadata, which could consume a lot of the message's overall size.
- Atomic message receive and data manipulation requires an [outbox](/nservicebus/outbox).
- Does not offer a native publish-subscribe mechanism. A database is required for storing event subscriptions (via [NServiceBus persistence](/persistence)). [Explicit routing for publish/subscribe](/nservicebus/messaging/routing.md#event-routing-message-driven) must also be specified.
- Significant latency when receiving messages, due to polling over HTTP for new messages.

### When to select this transport

- When the application is running on Microsoft Azure, and the additional features of Azure Service Bus are not worth the cost
- When high throughput is not required
- When scale-out is not required (scaling out requires Azure Service Bus)

## SQL Server

The SQL Server transport uses relational database tables for queues. Each row of a queue table holds one message with an ID, headers, and body, plus additional columns for backward compatibility.

### Advantages

- SQL Server is already present in many organizations. This could result in lower licensing and training costs, as well as reduced operational risk, since the skills and knowledge required to run SQL Server are already in place.
- Mature tooling, such as [SQL Server Management Studio (SSMS)](https://learn.microsoft.com/en-us/sql/ssms/download-sql-server-management-studio-ssms) and [Azure Data Studio](https://learn.microsoft.com/en-us/azure-data-studio/download-azure-data-studio)
- Free to start with the [SQL Server Express or Developer editions](https://www.microsoft.com/en-us/sql-server/sql-server-downloads)
- Easy scale-out through competing consumers. Multiple instances of the same endpoint consume messages from a single queue.
- Supports distributed transactions, allowing atomic message processing and data manipulation in database systems which also support distributed transactions (e.g. SQL Server), using the [Microsoft Distributed Transaction Coordinator (MSDTC)](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/ms684146(v=vs.85))
- Can store both queues and business data in a single backup, making it easier to restore a system to a consistent state

### Disadvantages

- Adds pressure to the database server due to polling for new messages
- Depending on throughput, can add a significant load to an existing SQL Server installation
- Can have high costs in Production for high-throughput systems, where extra servers or cores are required to support the load
- Inherently not designed as a messaging broker, which can lead to lower performance and connection limitations when utilized for a larger system with many endpoints

### When to select this transport

- When it's not possible to introduce a native queueing technology
- When the benefits of introducing a native queueing technology are outweighed by the cost of licensing, training, and ongoing maintenance compared with using existing SQL Server infrastructure
- For integration with a legacy application that uses SQL Server, using [database triggers](/samples/sqltransport/native-integration/)
- When the system has a small number of endpoints or a medium number of endpoints with low throughput.

## PostgreSQL

Similar to [SQL Server](#sql-server), the PostgreSQL transport uses relational database tables for queues. Each row of a queue table holds one message with an ID, headers, and body.

### Advantages

- PostgreSQL is already present in many organizations, as a relational database that doesn't have the licensing limitations of a commercial solution such as SQL Server or Oracle. This could result in lower licensing and training costs, as well as reduced operational risk, since the skills and knowledge required to run PostgreSQL are already in place.
- Mature tooling, such as [pgAdmin](https://www.pgadmin.org) and [Azure Data Studio](https://learn.microsoft.com/en-us/azure-data-studio/download-azure-data-studio)
- Easy scale-out through competing consumers. Multiple instances of the same endpoint consume messages from a single queue.
- Can store both queues and business data in a single backup, making it easier to restore a system to a consistent state

### Disadvantages

- Adds pressure to the database server due to polling for new messages
- Depending on throughput, can add a significant load to an existing PostgreSQL installation
- Inherently not designed as a messaging broker, which can lead to lower performance and connection limitations when utilized for a larger system with many endpoints.
  - PostgreSQL opens a new process for each connection and therefore has a [default concurrent connection limit of 100](https://postgresqlco.nf/doc/en/param/max_connections/). This limit is overridable, but it will use more processes/resources. Having this relatively low connection limit can lead to connection starvation in systems with many [endpoints and/or endpoint instances](/nservicebus/endpoints/)

### When to select this transport

- When it's not possible to introduce a native queueing technology
- When the benefits of introducing a native queueing technology are outweighed by the cost of licensing, training, and ongoing maintenance compared with using existing PostgreSQL infrastructure
- For integration with a legacy application that uses PostgreSQL, using database triggers
- When the system has a small number of endpoints.

## RabbitMQ

[RabbitMQ](https://www.rabbitmq.com/) is a popular message broker used with many platforms. It can be used both on-premises and in the cloud.

### Advantages

- Highly adopted, with a large community of users and contributors
- Provides native reliability and high-availability features
- Offers a native publish-subscribe mechanism. Does not require a database for storing event subscriptions (via NServiceBus persistence). Explicit routing for publish/subscribe is not required
- Ease of integration with applications running on other platforms through a wide range of [supported clients](https://www.rabbitmq.com/devtools.html)
- Native support for the [competing consumer pattern](https://www.enterpriseintegrationpatterns.com/patterns/messaging/CompetingConsumers.html). Messages are received by instances in a round-robin fashion without additional configuration

### Disadvantages

- Running RabbitMQ in a cluster, which is strongly recommended, requires deeper operational knowledge of RabbitMQ. Not all companies have the same level of expertise as with other technologies, such as SQL Server. This may require additional training.
- Doesn’t handle [network partitions](https://www.rabbitmq.com/partitions.html) well; partitioning across a WAN requires the use of specific features.
- Requires careful consideration for duplicate messages, e.g. using the [outbox](/nservicebus/outbox) feature or making all endpoints idempotent.
- Might require covering additional costs of [commercial RabbitMQ license and support](https://www.rabbitmq.com/services.html).

### When to select this transport

- For native integration with other platforms.
- When RabbitMQ is already used in the organization and the benefit of introducing another queueing technology is outweighed by the cost of licenses, training, and ongoing maintenance.

## IBM MQ

[IBM MQ](https://www.ibm.com/products/mq) is an enterprise messaging platform used across mainframe, distributed, and cloud environments. It is widely deployed in financial services, government, and other regulated industries.

### Advantages

- Enterprise-grade messaging with decades of proven reliability in mission-critical systems
- Native integration with mainframe (z/OS) and midrange (IBM i) systems already using IBM MQ
- Supports atomic sends with receive via IBM MQ syncpoint
- Native publish-subscribe via topics and durable subscriptions; does not require NServiceBus persistence for storing event subscriptions
- Built-in high availability with multi-instance queue managers
- SSL/TLS encryption and certificate-based authentication

### Disadvantages

- Commercial licensing costs (per-VPC or per-core)
- Queue and topic names are limited to 48 characters, which can require custom name sanitization
- Does not support native delayed delivery
- Queue manager administration requires specialized IBM MQ skills
- Fewer .NET community resources compared to RabbitMQ

### When to select this transport

- When the organization already uses IBM MQ and wants to integrate .NET applications with existing messaging infrastructure
- For systems that must communicate with mainframe or legacy applications over IBM MQ
- When enterprise-grade reliability and support contracts are required
- In regulated industries where IBM MQ is already an approved messaging platform

## Amazon SQS

This is a popular transport for systems hosted in AWS, the Amazon Cloud offering.

### Advantages

- Fully managed, turn-key infrastructure
- Automatic, elastic scaling
- Can be used as a gateway between endpoints that cannot communicate directly with each other

### Disadvantages

- Can be expensive in a high-throughput scenario
- Less adoption on the .NET platform; it can be more difficult to find relevant resources
- SQS does not have native publish/subscribe capability; it requires Amazon Simple Notification Service(SNS), another Amazon Cloud service, to support publish/subscribe. See the [SQS transport documentation](/transports/sqs/) for more details.

### When to select this transport

- When the application targets AWS
- For integration with other systems that are already running on Amazon SQS
- Simple queueing requirements

## Google Pub/Sub

[Google Pub/Sub](https://docs.cloud.google.com/pubsub/docs/overview) is the managed messaging service of Google Cloud.

### Advantages

- Fully managed, turn-key infrastructure
- Automatic, elastic scaling
- Offers a native publish-subscribe mechanism. Does not require a database for storing event subscriptions (via NServiceBus persistence). Explicit routing for publish/subscribe is not required
- Up to 10 MB message size
- Local development supported using the [Pub/Sub emulator](/transports/google-pub-sub/configuration.md#emulator)

### Disadvantages

- Does not support [delayed delivery](/transports/google-pub-sub/transaction-support.md#delayed-delivery), which includes saga timeouts
- Each [delayed retry](/transports/google-pub-sub/transaction-support.md#retries-delayed-retries) is limited to 600 seconds
- Atomic message receive and data manipulation requires the [Outbox](/nservicebus/outbox)
- Pub/Sub discards messages without an error in some situations, for example when a topic has no subscription. See the [topology](/transports/google-pub-sub/topology.md) of the transport
- A subscription keeps messages for at most 31 days, including messages in the error queue
- Subscribing to a base class or an interface requires a [mapping for each concrete event type](/transports/google-pub-sub/topology.md#events-base-types-and-interfaces)

### When to select this transport

- When the application is running on Google Cloud
- When the system does not need delayed delivery or saga timeouts

## MSMQ

> [!WARNING]
> Microsoft is not making MSMQ available for .NET Core; building new systems that use MSMQ is not recommended.

The MSMQ transport uses the native Windows queueing technology, MSMQ, to send and deliver messages. MSMQ is a distributed or "federated" system consisting of multiple processes, one on each machine. The client only interacts with the local MSMQ process, which stores the messages on disk. The messages are forwarded to the remote machine in the background.

### Advantages

- Built-in component of the Windows operating system (though not installed by default)
- Supports distributed transactions, allowing atomic message processing and data manipulation in database systems which also support distributed transactions (e.g. SQL Server), using the [Microsoft Distributed Transaction Coordinator (MSDTC)](https://learn.microsoft.com/en-us/previous-versions/windows/desktop/ms684146(v=vs.85))
- Uses a store-and-forward mechanism that allows sending messages even when the destination machine is unavailable due to network issues or other problems

### Disadvantages

- Does not offer a native publish-subscribe mechanism. A database is required for storing event subscriptions (via [NServiceBus persistence](/persistence)). [Explicit routing for publish/subscribe](/nservicebus/messaging/routing.md#event-routing-message-driven) must also be specified.
- Scaling out requires setting up [sender-side distribution](msmq/sender-side-distribution.md) to distribute messages across the destination queues of the scaled-out instances. With a broker-based transport, all scaled-out instances communicate with the centralized broker.

### When to select this transport

- For a better guarantee that the queueing technology is available for applications to send messages
- When running a Windows environment on-premises, and unable to invest in licenses or training for other technologies
- When distributed transactions are required to guarantee the consistency of data for message handling
