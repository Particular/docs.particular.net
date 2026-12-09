---
title: Configuration
summary: The settings of the Google Pub/Sub transport, with their defaults and valid values, including credentials, project discovery, and the emulator
component: GooglePubSub
reviewed: 2026-12-03
related:
 - transports/google-pub-sub/topology
 - transports/google-pub-sub/operations-scripting
---

## Configuring an endpoint

To use Google Pub/Sub as the underlying transport, pass a `GooglePubSubTransportOptions` object to the transport:

snippet: googlepubsub-config-basic

When the options are omitted, every setting uses its default.

The transport copies the options when it is created. Changing the options object afterward has no effect on that transport. To apply a changed setting, restart the endpoint.

## Settings

| Setting | Default | Valid values |
|:---|:---|:---|
| [`ProjectId`](#project) | Discovered from the environment | A Google Cloud project ID |
| [`EmulatorDetection`](#emulator) | `ProductionOnly` | `ProductionOnly`, `EmulatorOnly`, `EmulatorOrProduction`, or `None` |
| [`ServiceEndpoint`](#service-endpoint) | The global Pub/Sub endpoint | A host and port |
| [`ResourceNamePrefix`](#resource-name-prefix) | No prefix | Text that starts with a letter |
| [`PublishBatchMaxMessages`](#publish-batching) | 100 | 1 to 1,000 |
| [`PublishBatchMaxBytes`](#publish-batching) | 1,000,000 | 1 to 10,000,000 |
| [`PublishBatchDelay`](#publish-batching) | 10 milliseconds | Greater than zero |
| [`MaxAutoLeaseRenewalDuration`](#long-running-handlers) | 60 minutes | Zero to 12 hours |
| [`TimeToWaitBeforeTriggeringCircuitBreaker`](#connection-failures) | 2 minutes | Greater than zero |

Setting a number or a duration outside its valid values throws an `ArgumentOutOfRangeException`.

The topics that events are published to are configured in code, on the transport's `Topology` property. See [topology](topology.md#events).

## Binding from configuration

The options can be bound from [.NET configuration](https://learn.microsoft.com/en-us/dotnet/core/extensions/configuration), for example from a section of `appsettings.json`:

snippet: googlepubsub-config-json

Bind the section to the options before creating the transport. The section name is chosen by the application, and binding requires the [Microsoft.Extensions.Configuration.Binder](https://www.nuget.org/packages/Microsoft.Extensions.Configuration.Binder) package:

snippet: googlepubsub-config-binding

## Project

`ProjectId` is the ID of the Google Cloud project that contains the topics and subscriptions. It can be a different project from the one the credentials belong to.

When `ProjectId` is empty, the transport looks for a project ID when the endpoint starts, in this order:

1. The `GOOGLE_CLOUD_PROJECT` environment variable
1. The `GCLOUD_PROJECT` environment variable
1. The Google Cloud environment that hosts the endpoint: Compute Engine, Google Kubernetes Engine, Cloud Run, or App Engine

If none of them provides a project ID, the endpoint fails to start, and the exception states that the project ID could not be determined. The project selected in the gcloud CLI is not used, so a development machine needs `ProjectId` or one of the environment variables.

## Credentials

The transport uses a credential that is registered for [dependency injection](/nservicebus/dependency-injection/) in the endpoint's service collection. It accepts a registration of the type `GoogleCredential`, `ICredential`, or `ChannelCredentials`:

snippet: googlepubsub-credentials

When no credential is registered, the transport uses [Application Default Credentials](https://docs.cloud.google.com/docs/authentication/application-default-credentials). On Google Cloud, they come from the service account attached to the resource that hosts the endpoint, for example through [Workload Identity Federation for GKE](https://docs.cloud.google.com/kubernetes-engine/docs/concepts/workload-identity), or the service account of a Cloud Run service or a Compute Engine VM. No key file is needed.

The credential needs the [permissions](operations-scripting.md#permissions) for the operations the endpoint performs.

## Emulator

`EmulatorDetection` controls whether the transport connects to Google Cloud or to the [Pub/Sub emulator](https://docs.cloud.google.com/pubsub/docs/emulator). The address of the emulator comes from the `PUBSUB_EMULATOR_HOST` environment variable, for example `localhost:8085`.

The transport passes the setting to the Google client library, which decides where to connect. For the behavior of each value, see [`EmulatorDetection`](https://docs.cloud.google.com/dotnet/docs/reference/Google.Api.Gax/latest/Google.Api.Gax.EmulatorDetection) in the Google API reference. The library also applies the setting to `ServiceEndpoint` and to a registered [credential](#credentials), which that page does not describe: `EmulatorOnly` throws when either is set, and `EmulatorOrProduction` ignores both while `PUBSUB_EMULATOR_HOST` is set.

When the setting conflicts with the environment or with those settings, the library throws an `InvalidOperationException` when the transport creates a Pub/Sub client. An endpoint that receives messages then fails to start.

To use the emulator for local development, set the environment variable and select `EmulatorOnly`:

snippet: googlepubsub-emulator

The emulator needs no credentials and accepts any project ID. With `EmulatorOnly`, do not register a credential. The transport still needs a [project ID](#project), so set `ProjectId` or one of the environment variables.

> [!WARNING]
> With `EmulatorOrProduction`, the `PUBSUB_EMULATOR_HOST` variable alone decides where messages go. If the variable is set by mistake in production, the endpoint sends every message to an unauthenticated, unencrypted address. The transport logs a warning at startup when it uses the emulator in this mode. Prefer `EmulatorOnly` where the emulator is intended, and `ProductionOnly` everywhere else.

The emulator keeps topics and subscriptions in memory and loses them when it stops. The gcloud CLI cannot create resources in the emulator, so [enable installers](operations-scripting.md#what-installers-create) on endpoints that use it. The [samples](/samples/google-pub-sub/) show how to start the emulator.

## Service endpoint

`ServiceEndpoint` is the address the transport connects to for sending, receiving, and creating resources. By default, the transport connects to the global Pub/Sub endpoint.

Set `ServiceEndpoint` to use a [locational endpoint](https://docs.cloud.google.com/pubsub/docs/reference/service_apis_overview#pubsub_endpoints) or an address inside a private network:

snippet: googlepubsub-service-endpoint

One endpoint uses one address for all of its connections.

When topics [enforce in-transit regions](operations-scripting.md#data-residency-and-encryption-service-endpoint-with-enforce-in-transit), set `ServiceEndpoint` to the locational endpoint of an allowed region.

## Publish batching

The transport sends outgoing messages to Pub/Sub in batches, with one batch for each destination topic. This is separate from [batched message dispatch](/nservicebus/messaging/batched-dispatch.md). NServiceBus hands the outgoing messages of one incoming message to the transport together, and the transport adds each message to the batch of its destination topic. A batch can contain messages from several incoming messages, and the outgoing messages of one incoming message can go out in several batches.

The transport sends a batch as soon as one of these limits is reached:

- `PublishBatchMaxMessages`: the number of messages in the batch
- `PublishBatchMaxBytes`: the total size of the messages in the batch, in bytes
- `PublishBatchDelay`: the time since the first message was added to the batch

A send or publish operation completes only after Pub/Sub accepts the batch that contains the message. Each operation can therefore wait up to `PublishBatchDelay`. A longer delay or larger limits increase throughput and add latency to each message. A shorter delay reduces latency and throughput.

snippet: googlepubsub-publish-batching

## Long-running handlers

While a handler processes a message, the transport keeps extending the message's acknowledgment deadline, so that Pub/Sub does not deliver the message again. `MaxAutoLeaseRenewalDuration` is the longest time the transport does this for one message, counted from the moment its handler starts.

Set it higher than the longest time a handler of the endpoint runs:

snippet: googlepubsub-lease-renewal

When a handler runs longer, the transport logs a warning and stops extending the deadline. Pub/Sub can then deliver the message again while the first attempt is still running, so the message is processed more than once.

`TimeSpan.Zero` turns the extension off for running handlers. A handler then has less than 60 seconds before Pub/Sub can deliver the message again.

> [!NOTE]
> Extending the deadline is best effort. When a request to extend it fails, for example after a lost connection, Pub/Sub can deliver the message again during processing.

## Prefetching

The [concurrency limit](/nservicebus/operations/tuning.md#configuring-concurrency-limit) of the endpoint sets how many messages it processes at the same time. The transport receives messages before a handler is free to process them. For each subscription, an endpoint instance holds up to ten times the concurrency limit in messages, including the messages it is processing. It holds at most 100 MB for each subscription. These limits cannot be changed.

The limits apply to each subscription the endpoint receives from: the subscription of each of its queues and of each event it subscribes to.

Prefetching has the following effects:

- Other instances of the endpoint cannot receive the messages that an instance holds. A backlog is therefore spread less evenly across instances.
- The transport keeps extending the acknowledgment deadline of a message that waits for a handler, without a time limit.
- When the instance stops, it returns the waiting messages to Pub/Sub, and Pub/Sub delivers them again immediately.
- A message that waits for a [delayed retry](transaction-support.md#retries-delayed-retries) counts toward the limit of its subscription.

## Connection failures

When the connection to a subscription fails, the transport logs a warning and reconnects. `TimeToWaitBeforeTriggeringCircuitBreaker` is how long the connection can keep failing before the transport raises a [critical error](/nservicebus/hosting/critical-errors.md):

snippet: googlepubsub-circuit-breaker

The setting is also the time an endpoint instance waits before it stops receiving from an [event subscription that was deleted](topology.md#events-unsubscribing).

## Resource name prefix

`ResourceNamePrefix` is added to the start of the names the transport generates. It allows several environments, such as test runs or tenants, to share one Google Cloud project:

snippet: googlepubsub-resource-name-prefix

The prefix applies to:

- The queues of the endpoint, such as `staging-Sales`
- The destination of every message the endpoint sends
- The error queue and the audit queue, such as `staging-error` and `staging-audit`
- The default topic of each event type, such as `staging-events.Sales.OrderPlaced`

The prefix does not apply to a topic ID passed to `PublishTo` or `SubscribeTo`. The transport uses those [topic mappings](topology.md#events-mapping-events-to-topics) exactly as given.

Follow these rules when choosing a prefix:

- Use the same prefix on all endpoints that exchange messages. A sending endpoint adds its own prefix to the name of the destination queue.
- Start the prefix with a letter, and keep each prefixed name within the [resource name rules](topology.md#resource-names).
- Choose a prefix that no endpoint name or queue name starts with. A queue name that already starts with the prefix is used as it is, without a second prefix. With the prefix `dev`, for example, the error queue `deverrors` keeps that name and is not isolated from other environments. Ending the prefix with a separator, as in `staging-`, makes such a match unlikely.
