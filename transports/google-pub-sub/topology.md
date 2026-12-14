---
title: Topology
summary: How the Google Pub/Sub transport maps queues and events to topics and subscriptions, and when Pub/Sub discards messages
component: GooglePubSub
reviewed: 2026-12-03
related:
 - transports/google-pub-sub/configuration
 - transports/google-pub-sub/operations-scripting
 - samples/google-pub-sub/publish-subscribe
---

Pub/Sub has topics and subscriptions, and no queues. A topic forwards each message to the subscriptions it has at that moment, and only a subscription stores messages. The transport builds queues and events from these two resources.

> [!WARNING]
> Pub/Sub accepts a message published to a topic without subscriptions and discards it, without an error. A new subscription receives only the messages published after it was created.

## Queues

A queue is a topic and a subscription with the same ID. Sending a message to a queue publishes it to the topic, and the endpoint that owns the queue receives it from the subscription.

The ID is the queue name, with the [resource name prefix](configuration.md#resource-name-prefix) when one is set:

| Queue | ID |
|:---|:---|
| Input queue of an endpoint | The endpoint name, such as `Sales` |
| Instance-specific queue | The endpoint name and the instance discriminator, such as `Sales-instance1` |
| Error queue and audit queue | The configured queue name, such as `error` and `audit` |

Both resources must exist before a message is sent to the queue:

- When the topic does not exist, the send operation throws an `RpcException` with the status `NotFound`.
- When the topic exists without its subscription, the send operation succeeds and the message is lost.

[Installers](operations-scripting.md#what-installers-create) create both resources for the queues of the endpoint. They do not create the queues of the endpoints it sends messages to.

## Events

Each event type is published to its own topic. The default topic ID is `events.` followed by the full name of the type, such as `events.Sales.OrderPlaced`. The [resource name prefix](configuration.md#resource-name-prefix) is added when one is set.

Each subscribing endpoint has its own [subscription](#events-subscriptions) on the topic, so every subscriber receives a copy of each event.

An event published before any endpoint has subscribed to it is therefore discarded.

### Mapping events to topics

`PublishTo` and `SubscribeTo` replace the default topic of an event type. Use them when the default topic ID is not a valid [resource name](#resource-names), or when the topic ID must not depend on the type name.

On the publisher:

snippet: googlepubsub-topology-publish-to

On every subscriber:

snippet: googlepubsub-topology-subscribe-to

> [!WARNING]
> The publisher and every subscriber must map an event type to the same topic. A subscriber that uses a different topic receives no events and gets no error.

A mapped topic ID does not get the [resource name prefix](configuration.md#resource-name-prefix).

Do not map an event to the topic of a queue. Every subscription on a topic receives every message published to it. The queue would receive the events, and the event subscribers would receive the messages sent to the queue.

### Base types and interfaces

The transport publishes an event to one topic: the topic of the type that is published. It does not publish the event to the topics of its base classes or interfaces.

An endpoint that handles a base class or an interface must name each concrete event type it receives. `SubscribeTo<TEvent, TConcrete>` subscribes the endpoint to the topic of the concrete type:

snippet: googlepubsub-topology-subscribe-to-concrete

Without a mapping, subscribing to an interface or an abstract class fails with an `InvalidOperationException`. An endpoint that subscribes when it starts logs the exception as an error and does not receive the event.

Publishing an interface or an abstract class as the event type also throws an `InvalidOperationException`. To publish such a type, map it with `PublishTo` or declare it with `Publishes`. A declared type is published to its default topic:

snippet: googlepubsub-topology-publish-interface

A subscriber then receives it by naming the same type twice:

snippet: googlepubsub-topology-subscribe-interface

### Declaring published events

`Publishes` declares that the endpoint publishes an event type, without changing its topic:

snippet: googlepubsub-topology-publishes

[Installers](operations-scripting.md#what-installers-create) create the topics of declared event types and of `PublishTo` mappings when the endpoint starts. The topic of any other event is created at the first publish, or when an endpoint subscribes, and only when installers are enabled.

Declare the events of a publisher that [runs installers only during deployment](/nservicebus/operations/installers.md#when-to-run-installers). Without the declaration, publishing with installers disabled throws until the topic exists.

### Subscriptions

An endpoint has one subscription on each event topic it subscribes to. All instances of the endpoint share that subscription. Event types that are mapped to the same topic also share it.

The subscription ID is the name of the endpoint's input queue, a hyphen, and the topic ID, such as `Billing-events.Sales.OrderPlaced`. With the resource name prefix `staging-`, the ID is `staging-Billing-staging-events.Sales.OrderPlaced`. An ID longer than 255 characters is replaced by `sub-` followed by the first 16 lowercase hexadecimal characters of its SHA-256 hash.

The endpoint creates a missing subscription when it subscribes to the event, whether or not installers are enabled.

When the endpoint starts, it also receives from every existing subscription on Pub/Sub that has one of its subscription IDs. This includes a subscription for an event that the endpoint has stopped handling. Removing a message handler does not remove the subscription, so [unsubscribe](#events-unsubscribing) or delete the subscription when an endpoint stops handling an event.

### Unsubscribing

> [!WARNING]
> Unsubscribing from an event deletes the endpoint's subscription on the event topic, including the messages it has not processed yet.

Because the subscription is shared, the deletion has these effects:

- Every instance of the endpoint stops receiving the event, not only the instance that unsubscribed.
- When several event types are mapped to the topic, the endpoint stops receiving all of them.
- The endpoint never receives the events published before it subscribes again.

Another running instance keeps trying to receive from the deleted subscription for the time set in [`TimeToWaitBeforeTriggeringCircuitBreaker`](configuration.md#connection-failures), which is 2 minutes by default. It then logs a warning and stops. The same happens when a deployment deletes a subscription and creates it again. If the subscription is created again after that time has passed, restart the instances that were running.

Unsubscribing requires the `pubsub.subscriptions.delete` [permission](operations-scripting.md#permissions). Without it, `Unsubscribe` throws and the subscription remains. The instance that called `Unsubscribe` stops receiving from the subscription until it restarts.

### Changing a topic mapping

When the topic of an event type changes, the endpoint subscribes to the new topic and keeps receiving from its subscription on the previous topic. Delete the subscription on the previous topic during deployment.

## Subscription settings

The transport applies these settings to every subscription it creates, for queues and for events:

| Setting | Transport | Pub/Sub default |
|:---|:---|:---|
| [Message retention duration](https://docs.cloud.google.com/pubsub/docs/subscription-properties#message-retention-duration) | 7 days | 7 days |
| [Expiration period](https://docs.cloud.google.com/pubsub/docs/subscription-properties#expiration_period) | Never expires | 31 days without activity |
| [Acknowledgment deadline](https://docs.cloud.google.com/pubsub/docs/subscription-properties#ack_deadline) | 30 seconds | 10 seconds |

It leaves the other settings at the Pub/Sub defaults. A subscription created with another tool gets the Pub/Sub defaults unless that tool sets them.

The transport does not change a subscription that already exists. To change a setting, update the subscription with a tool such as the gcloud CLI.

> [!WARNING]
> Set every subscription the transport uses to never expire. Pub/Sub deletes an expired subscription together with the messages it holds. Until the subscription is created again, Pub/Sub discards the messages sent to the queue or event topic.

The acknowledgment deadline of the subscription does not limit how long a message handler can run. See [long-running handlers](configuration.md#long-running-handlers).

## Subscription retention

Pub/Sub keeps a message in a subscription for the subscription's message retention duration, counted from the time the message was published. After that time, it discards the message, even when the message has not been processed.

> [!WARNING]
> Pub/Sub discards a message that is older than the retention duration without an error and without a log entry.

The retention duration limits:

- How long an endpoint can be stopped, or fall behind, before it loses messages.
- How long failed messages stay in the error queue, and audited messages in the audit queue, when nothing reads those queues.
- How long a failed message can keep [retrying](transaction-support.md#retries-delayed-retries).

Pub/Sub accepts a retention duration from 10 minutes to 31 days. When choosing one:

- Cover the longest time the endpoint can be stopped, including weekends and holidays, plus the time it needs to process the messages that accumulated.
- For the error queue, cover the longest time failed messages can wait before ServiceControl, or another consumer, reads them.
- Consider the cost. Pub/Sub [charges for storing](https://cloud.google.com/pubsub/pricing) messages that stay unacknowledged for more than a day.

The transport reads the retention duration of a subscription when the endpoint starts. Restart the endpoint after changing it.

## Dead-letter topics

A subscription can have a [dead-letter topic](https://docs.cloud.google.com/pubsub/docs/dead-letter-topics). Pub/Sub forwards a message to that topic after a maximum number of delivery attempts. The maximum is 5 by default and can be set from 5 to 100. The transport does not create or change dead-letter topics. It works with one that deployment has configured.

Pub/Sub counts every delivery as an attempt, including each immediate and delayed retry. A message that keeps failing uses (1 + immediate retries) × (1 + delayed retries) attempts before [recoverability](/nservicebus/recoverability/) moves it to the error queue. With the default of five immediate and three delayed retries, that is 24 attempts.

Set the maximum delivery attempts to at least that number. When it is lower:

- The transport logs a warning when the endpoint starts. The warning names the subscription and the number of attempts needed.
- On the last delivery attempt, the transport moves a failing message to the error queue instead of retrying it. Failing messages get fewer retries than configured. With the default retries and a maximum of 5, a message gets four immediate retries and no delayed retries.

An endpoint whose recoverability policy retries without a fixed limit needs more than 100 attempts, so its subscriptions should have no dead-letter topic. See [retrying without a fixed limit](transaction-support.md#retries-retrying-without-a-fixed-limit).

Some deliveries use an attempt although no handler failed:

- A message that the endpoint [holds](configuration.md#prefetching) but has not started to process when it stops, or when [automatic rate limiting](/nservicebus/recoverability/#automatic-rate-limiting) starts or ends
- A handler that runs past [`MaxAutoLeaseRenewalDuration`](configuration.md#long-running-handlers)
- An acknowledgment that fails

When such a delivery is the last attempt, Pub/Sub forwards the message to the dead-letter topic. Pub/Sub can also forward a message after fewer attempts than the maximum.

> [!WARNING]
> A message in the dead-letter topic has no failure details, is not in the error queue, and does not appear in ServicePulse. Monitor the subscription of the dead-letter topic separately.

Set up the following for a dead-letter topic to work:

- Create a subscription on the dead-letter topic, and set it to never expire. Without a subscription, Pub/Sub discards the forwarded messages.
- Grant the Pub/Sub service account of the project the Pub/Sub Publisher role (`roles/pubsub.publisher`) on the dead-letter topic.
- Grant the same service account the Pub/Sub Subscriber role (`roles/pubsub.subscriber`) on the subscription that has the dead-letter topic. Without these two roles, Pub/Sub does not forward messages. The transport then logs a warning and moves each failing message to the error queue after the maximum delivery attempts.
- Create event subscriptions that need a dead-letter topic during deployment. A subscription that the endpoint creates has no dead-letter topic.

## Resource names

Queue names, topic IDs, and subscription IDs must follow the Pub/Sub [resource name rules](https://docs.cloud.google.com/pubsub/docs/pubsub-basics#resource_names).

The transport throws an `ArgumentException` that names the invalid ID. For a queue, a declared event, and a mapped topic, this happens when the endpoint is configured or started. For the default topic of another event, it happens when the event is published or subscribed to.

Endpoint names become queue names, so choose endpoint names that follow these rules. The default topic ID of an event contains the full type name. For a generic event type, or a type with a long name, [map the event](#events-mapping-events-to-topics) to a valid topic ID.

## Resource counts

An endpoint uses one topic and one subscription for each queue, including the error queue it sends to, one topic for each event type it publishes or subscribes to, and one subscription for each event it subscribes to. All of them count toward the Pub/Sub [quotas and limits](https://docs.cloud.google.com/pubsub/quotas) of the project.

Reading, creating, and deleting topics and subscriptions count toward the quota for administrator operations. This matters when many endpoints start or subscribe at the same time.
