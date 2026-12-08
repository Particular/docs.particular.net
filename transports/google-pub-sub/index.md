---
title: Google Pub/Sub Transport
summary: Run NServiceBus on Google Pub/Sub, with the transport's prerequisites, supported features, and delivery guarantees
component: GooglePubSub
related:
 - samples/google-pub-sub/simple
 - samples/google-pub-sub/publish-subscribe
reviewed: 2026-12-03
---

The Google Pub/Sub transport sends and receives NServiceBus messages through [Pub/Sub](https://docs.cloud.google.com/pubsub/docs/overview), a managed messaging service on Google Cloud. It uses the [Google.Cloud.PubSub.V1](https://www.nuget.org/packages/Google.Cloud.PubSub.V1/) client library for .NET.

Choose this transport for systems that run on Google Cloud and do not need [delayed delivery](transaction-support.md#delayed-delivery). The guide to [selecting a transport](/transports/selecting.md#google-pubsub) lists its advantages and disadvantages.

## Transport at a glance

|Feature                    |   |
|:---                       |---
|Transactions               |None, ReceiveOnly
|Pub/Sub                    |Native
|Timeouts                   |Not supported. [Delayed sends and saga timeouts throw](transaction-support.md#delayed-delivery)
|Delayed retries            |Supported, [up to 600 seconds for each retry](transaction-support.md#retries-delayed-retries)
|Time to be received        |Supported, [enforced by the receiving endpoint](transaction-support.md#time-to-be-received)
|Large message bodies       |Up to 10 MB for each message, including its headers. Use the [claim check pattern](/nservicebus/messaging/claimcheck/) for larger bodies
|Scale-out                  |Competing consumer
|Message ordering           |Not guaranteed. The transport does not use Pub/Sub [ordering keys](https://docs.cloud.google.com/pubsub/docs/ordering)
|Scripted Deployment        |Supported using [gcloud or Terraform](operations-scripting.md#provisioning-without-installers)
|Installers                 |Optional
|ServiceControl             |Supported
|Local development          |Supported using the [Pub/Sub emulator](configuration.md#emulator)

## Prerequisites

An endpoint that uses the transport needs:

- A [Google Cloud project](https://docs.cloud.google.com/resource-manager/docs/creating-managing-projects) with the Pub/Sub API enabled.
- [Credentials](configuration.md#credentials) with the [permissions](operations-scripting.md#permissions) for the operations the endpoint performs.
- The topics and subscriptions of its queues and events. [Installers](operations-scripting.md#what-installers-create) create them, or they can be [provisioned during deployment](operations-scripting.md#provisioning-without-installers).

For local development, the endpoint can connect to the [Pub/Sub emulator](configuration.md#emulator) instead. The emulator needs no Google Cloud project and no credentials.

## Configuring the endpoint

To use Pub/Sub as the underlying transport:

snippet: googlepubsub-config-basic

See [configuration](configuration.md) for every setting, including credentials and project discovery.

## Delivery guarantees

The transport delivers each message at least once, so an endpoint can process the same message more than once. Enable the [Outbox](/nservicebus/outbox/) to deduplicate messages, or make every message handler idempotent. See [transaction support](transaction-support.md) for the supported transaction modes and the situations in which a message is delivered again.

Pub/Sub stores messages only in subscriptions, and only for a limited time. The [topology](topology.md) page describes the situations in which a message is discarded.
