---
title: Operations and Scripting
summary: What the Google Pub/Sub transport creates, how to provision topics and subscriptions, the permissions it needs, and data residency and encryption
component: GooglePubSub
reviewed: 2026-12-03
related:
 - transports/google-pub-sub/topology
 - nservicebus/operations/installers
---

An endpoint needs the topics and subscriptions described in [topology](topology.md). The endpoint can create them, or deployment can provision them. The choice decides which [permissions](#permissions) the credentials of the endpoint need.

## What installers create

When [installers](/nservicebus/operations/installers.md) are enabled, the transport creates the following resources each time the endpoint starts, unless they exist:

| Resource | Created for |
|:---|:---|
| A topic and a subscription with the same ID | The input queue of the endpoint, its instance-specific queue when it has one, the error queue, the audit queue, and every other queue that a feature of the endpoint sends to |
| A topic | Each event type that is declared with [`Publishes`](topology.md#events-declaring-published-events) or mapped with [`PublishTo`](topology.md#events-mapping-events-to-topics) |

Installers do not:

- Create the queues of the endpoints that this endpoint sends messages to. Start the receiving endpoint first, or provision its queue. Sending to a [queue that does not exist](topology.md#queues) throws.
- Change a topic or subscription that exists. The transport applies its [subscription settings](topology.md#subscription-settings) only to the subscriptions it creates.
- Delete topics or subscriptions.

With installers enabled, the endpoint needs the permissions to create topics and subscriptions each time it starts, even when every resource exists. Without them, the endpoint fails to start.

For each resource that exists, the log contains an entry at the information level with the status `AlreadyExists`. These entries are expected.

## What the endpoint creates while it runs

Subscribing, unsubscribing, and publishing also create and delete resources. Only the creation of event topics depends on installers:

| Operation | Installers enabled | Installers disabled |
|:---|:---|:---|
| Subscribing to an event | Creates the event topic and the subscription of the endpoint when they are missing | Creates the subscription when it is missing. Throws an `InvalidOperationException` when the event topic does not exist |
| Publishing an event | Creates the event topic when it is missing, and logs this at the information level | Throws an `InvalidOperationException` when the event topic does not exist |
| Unsubscribing from an event | [Deletes the subscription](topology.md#events-unsubscribing) | Deletes the subscription |
| Sending a message to a queue | Creates nothing | Creates nothing |

An endpoint subscribes when it starts, for each event it has a handler for, and when code calls `Subscribe`. When subscribing fails while the endpoint starts, NServiceBus logs the exception as an error, and the endpoint starts without that subscription.

> [!WARNING]
> A publisher that creates an event topic publishes to a topic without subscriptions, so Pub/Sub discards the event. Start the subscribers before the publisher publishes, or provision the subscriptions during deployment.

Pub/Sub sometimes does not answer a request to read, create, or delete a topic or a subscription. After 1 minute without an answer, the operation throws an `RpcException` with the status `DeadlineExceeded`.

## Provisioning without installers

When installers are disabled, deployment creates the resources. Create the following for each endpoint, with the IDs described in [topology](topology.md):

| Resource | ID | Example |
|:---|:---|:---|
| A topic and a subscription for each queue of the endpoint, for the error queue, and for the audit queue | The queue name | `Sales`, `error`, `audit` |
| A topic for each event the endpoint publishes or subscribes to, including events without subscribers | `events.` and the full type name, or the mapped topic ID | `events.Sales.OrderPlaced` |
| Optionally, a subscription for each event the endpoint subscribes to | The input queue name, a hyphen, and the topic ID | `Billing-events.Sales.OrderPlaced` |

Add the [resource name prefix](configuration.md#resource-name-prefix) to queue names and default event topic IDs when the endpoint sets one. The ID of an event subscription is built from the prefixed names.

The endpoint creates a missing event subscription when it subscribes. Provision the event subscriptions during deployment when:

- The credentials of the endpoint do not have the `pubsub.subscriptions.create` permission.
- The subscription needs a [dead-letter topic](topology.md#dead-letter-topics) or other settings that the transport does not apply.
- The subscription must exist before the endpoint starts for the first time, so that no events are lost.

An endpoint receives from a provisioned event subscription when it starts. The subscription must have the ID shown above and be attached to the event topic.

### Subscription settings

Create every subscription as a pull subscription, which is the default type, with these settings:

| Setting | Value |
|:---|:---|
| Expiration period | Never expires |
| Message retention duration | Chosen as described in [subscription retention](topology.md#subscription-retention). The transport uses 7 days |
| Acknowledgment deadline | 30 seconds, the value the transport uses |

### Using the gcloud CLI

Create the topic and the subscription of a queue:

```bash
gcloud pubsub topics create Sales
gcloud pubsub subscriptions create Sales --topic=Sales --expiration-period=never --message-retention-duration=7d --ack-deadline=30
```

Create the topic of an event, and the subscription of an endpoint that subscribes to it:

```bash
gcloud pubsub topics create events.Sales.OrderPlaced
gcloud pubsub subscriptions create Billing-events.Sales.OrderPlaced --topic=events.Sales.OrderPlaced --expiration-period=never --message-retention-duration=7d --ack-deadline=30
```

The commands use the project selected in the gcloud CLI. Add `--project` to use another project.

### Using Terraform

The same queue with the [Terraform Google Cloud provider](https://registry.terraform.io/providers/hashicorp/google/latest/docs/resources/pubsub_subscription):

```hcl
resource "google_pubsub_topic" "sales" {
  name = "Sales"
}

resource "google_pubsub_subscription" "sales" {
  name  = "Sales"
  topic = google_pubsub_topic.sales.id

  ack_deadline_seconds       = 30
  message_retention_duration = "604800s"

  expiration_policy {
    ttl = ""
  }

  lifecycle {
    prevent_destroy = true
  }
}
```

An empty `ttl` means that the subscription never expires.

### Scripting recommendations

- Create the subscription of a queue immediately after its topic, and before any endpoint sends to the queue. A message sent to a topic without a subscription is lost.
- Create event subscriptions before the publisher is deployed. A subscription receives only the events published after it was created.
- Change a subscription with an update, such as `gcloud pubsub subscriptions update`. Deleting a subscription and creating it again discards the messages it holds, and running endpoint instances [stop receiving from it](topology.md#events-unsubscribing).
- Review a Terraform plan for subscriptions that it replaces. A replacement deletes the subscription with its messages. `prevent_destroy` makes such a plan fail.
- Delete the subscription on the previous topic when the [topic mapping of an event changes](topology.md#events-changing-a-topic-mapping), and delete the subscriptions of an endpoint that is removed. The transport never deletes topics, and deletes a subscription only when the endpoint unsubscribes.

## Data residency and encryption

A Pub/Sub topic can have a [message storage policy](https://docs.cloud.google.com/pubsub/docs/resource-location-restriction), which lists the regions where Pub/Sub stores the messages of the topic. A topic can also have a [customer-managed encryption key](https://docs.cloud.google.com/pubsub/docs/encryption) (CMEK) from Cloud KMS, which Pub/Sub uses to encrypt its messages. Both are settings of the topic.

### Topics that the transport creates

The transport creates a topic with its ID only. This applies to the topics that installers create and to the event topics that an endpoint creates while it runs. Pub/Sub gives such a topic the [storage policy that the organization policies of the project determine](https://docs.cloud.google.com/pubsub/docs/resource-location-restriction#message_storage_policies_for_new_topics). The Resource Location Restriction policy (`gcp.resourceLocations`) sets the allowed regions. The Enforce in-transit regions for Pub/Sub messages policy sets enforce-in-transit. Without these organization policies, the topic allows all regions. The topic has no encryption key, so Pub/Sub encrypts its messages with Google's default encryption.

Installers do not change a topic that exists. A topic that was created with a storage policy and a key keeps both when an endpoint with installers enabled starts.

An organization can [require a key for every new Pub/Sub topic](https://docs.cloud.google.com/kms/docs/cmek-org-policy) with the `gcp.restrictNonCmekServices` organization policy. Pub/Sub then rejects a request to create a topic without a key with the status `FailedPrecondition`. A request to create a topic that exists still returns `AlreadyExists`, so an endpoint with installers enabled starts when every topic it creates exists. With installers enabled and a topic missing:

- The endpoint fails to start when the topic of a queue is missing.
- Subscribing to an event fails when its topic is missing. NServiceBus logs the error, and the endpoint starts without the subscription.
- Publishing an event throws an `RpcException` with the status `FailedPrecondition` when its topic is missing.

Under this policy, create every topic with a key, including the event topics.

To choose the storage policy and the key of every topic, disable installers and create the topics during deployment, as described in [provisioning without installers](#provisioning-without-installers). With installers disabled, the endpoint does not create topics.

### Creating topics with a storage policy and a key

Create each topic, for queues and for events, with the allowed regions, enforce-in-transit, and the key:

```bash
gcloud pubsub topics create Sales \
  --message-storage-policy-allowed-regions=us-central1 \
  --message-storage-policy-enforce-in-transit \
  --topic-encryption-key=projects/my-project/locations/us-central1/keyRings/my-key-ring/cryptoKeys/my-key
```

The same topic with Terraform:

```hcl
resource "google_pubsub_topic" "sales" {
  name         = "Sales"
  kms_key_name = "projects/my-project/locations/us-central1/keyRings/my-key-ring/cryptoKeys/my-key"

  message_storage_policy {
    allowed_persistence_regions = ["us-central1"]
    enforce_in_transit          = true
  }
}
```

Create the subscriptions as described in [using the gcloud CLI](#provisioning-without-installers-using-the-gcloud-cli) and [using Terraform](#provisioning-without-installers-using-terraform). A subscription has no storage policy or key of its own.

### Key permissions

Pub/Sub accesses the key through the Pub/Sub service agent of the project, `service-PROJECT_NUMBER@gcp-sa-pubsub.iam.gserviceaccount.com`. Before creating the topics, grant the service agent the Cloud KMS CryptoKey Encrypter/Decrypter role on the key:

```bash
gcloud kms keys add-iam-policy-binding projects/my-project/locations/us-central1/keyRings/my-key-ring/cryptoKeys/my-key \
  --member=serviceAccount:service-PROJECT_NUMBER@gcp-sa-pubsub.iam.gserviceaccount.com \
  --role=roles/cloudkms.cryptoKeyEncrypterDecrypter
```

### Service endpoint with enforce-in-transit

With enforce-in-transit, Pub/Sub rejects publish and receive requests that arrive at a Pub/Sub server in a region that the topic does not allow. The global endpoint sends a request to a region near the client. A client that runs outside Google Cloud, or in a region that the topic does not allow, [must use a locational endpoint](https://docs.cloud.google.com/pubsub/docs/resource-location-restriction) in an allowed region.

Set [`ServiceEndpoint`](configuration.md#service-endpoint) to the locational endpoint of an allowed region, such as `us-central1-pubsub.googleapis.com:443`. The transport uses it for sending, receiving, and creating resources.

An endpoint starts, but cannot send or receive messages, when its requests reach a Pub/Sub server in a region that the topic does not allow, for example through the global endpoint:

- Sending and publishing throw an `RpcException` with the status `FailedPrecondition` and the detail "The topic's message storage policy requires enforcement in transit, but the Publish request was received by a Pub/Sub server in a non-allowed region."
- Receiving fails with the status `FailedPrecondition` and the detail "The subscription's topic's message storage policy requires enforcement in transit, but the subscribe request was received by a Pub/Sub server in a non-allowed region." The endpoint logs an error for each subscription, keeps reconnecting, and raises a [critical error](configuration.md#connection-failures) after the time set in `TimeToWaitBeforeTriggeringCircuitBreaker`.

The same rule applies to the gcloud CLI. Pulling messages, for example to inspect the error queue, fails with `FAILED_PRECONDITION` when the request reaches a region that the topic does not allow, which can happen through the global endpoint. Set the `CLOUDSDK_API_ENDPOINT_OVERRIDES_PUBSUB` environment variable to send Pub/Sub commands to the locational endpoint:

```bash
CLOUDSDK_API_ENDPOINT_OVERRIDES_PUBSUB=https://us-central1-pubsub.googleapis.com/ \
  gcloud pubsub subscriptions pull error --limit=10
```

## Permissions

The credentials of the endpoint need the following [IAM permissions](https://docs.cloud.google.com/pubsub/docs/access-control):

| Permission | Granted on | Needed for |
|:---|:---|:---|
| `pubsub.topics.publish` | The topic of each destination queue and each published event, including the error queue and the audit queue | Sending and publishing messages |
| `pubsub.subscriptions.consume` | Each subscription of the endpoint | Receiving messages |
| `pubsub.subscriptions.list` | The project | Starting an endpoint that receives messages |
| `pubsub.subscriptions.get` | Each subscription of the endpoint | Starting the endpoint, and subscribing to an event |
| `pubsub.subscriptions.create` | The project | Subscribing to an event when the subscription does not exist, and starting the endpoint with installers enabled |
| `pubsub.topics.attachSubscription` | Each event topic, and with installers enabled, the topic of each queue that installers create | Subscribing to an event when the subscription does not exist, and starting the endpoint with installers enabled |
| `pubsub.subscriptions.delete` | The event subscription | Unsubscribing from an event |
| `pubsub.topics.create` | The project | Starting the endpoint with installers enabled |
| `pubsub.topics.get` | Each event topic the endpoint declares, maps, publishes to, or subscribes to | Starting the endpoint, publishing, and subscribing, with installers enabled |

When a permission is missing, Pub/Sub rejects the operation, and the operation throws an `RpcException` with the status `PermissionDenied`. An endpoint that is not allowed to receive from a subscription logs an error and raises a [critical error](configuration.md#connection-failures) after the time set in `TimeToWaitBeforeTriggeringCircuitBreaker`.

### Predefined roles

The predefined [Pub/Sub roles](https://docs.cloud.google.com/iam/docs/roles-permissions/pubsub) grant these permissions:

| Role | Permissions used by the transport |
|:---|:---|
| Pub/Sub Publisher (`roles/pubsub.publisher`) | `pubsub.topics.publish` |
| Pub/Sub Subscriber (`roles/pubsub.subscriber`) | `pubsub.subscriptions.consume` and `pubsub.topics.attachSubscription` |
| Pub/Sub Viewer (`roles/pubsub.viewer`) | `pubsub.topics.get`, `pubsub.subscriptions.get`, and `pubsub.subscriptions.list` |
| Pub/Sub Editor (`roles/pubsub.editor`) | All permissions in the table above |

Choose the roles by what the endpoint does:

| Endpoint | Roles |
|:---|:---|
| Installers enabled | Pub/Sub Editor on the project |
| Installers disabled, and the endpoint creates or deletes its event subscriptions | Pub/Sub Editor on the project, or the three roles in the next row with a [custom role](https://docs.cloud.google.com/iam/docs/creating-custom-roles) that grants `pubsub.subscriptions.create` and `pubsub.subscriptions.delete` |
| Installers disabled, every subscription is provisioned, and the endpoint does not unsubscribe | Pub/Sub Publisher, Pub/Sub Subscriber, and Pub/Sub Viewer |

Pub/Sub Editor also allows the endpoint to delete and change every topic and subscription in the project. To limit what an endpoint can do in production, disable installers, provision every resource, and grant the three narrower roles.

A [dead-letter topic](topology.md#dead-letter-topics) needs additional roles for the Pub/Sub service account of the project.
