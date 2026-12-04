---
title: Google Pub/Sub Publish/Subscribe Sample
summary: Publishing events to two subscribers with the Google Pub/Sub transport, including an event mapped to a custom topic
reviewed: 2026-12-03
component: GooglePubSub
related:
- transports/google-pub-sub
- transports/google-pub-sub/topology
- nservicebus/messaging/publish-subscribe
---

This sample shows three endpoints that use [publish/subscribe](/nservicebus/messaging/publish-subscribe/) with the Google Pub/Sub transport:

- `Publisher` publishes `OrderPlaced` and `OrderCancelled` events.
- `Billing` subscribes to `OrderPlaced`.
- `Shipping` subscribes to `OrderPlaced` and `OrderCancelled`.

`OrderPlaced` uses the default topic of the transport. `OrderCancelled` is mapped to a custom topic.

downloadbutton

## Prerequisites

The sample runs against the [Pub/Sub emulator](https://docs.cloud.google.com/pubsub/docs/emulator). It needs no Google Cloud project and no credentials.

The emulator runs in [Docker](https://www.docker.com/). Start it with the Docker Compose file in the sample folder:

```bash
docker compose up -d
```

The first start downloads the Google Cloud CLI image, which is larger than 1 GB. The emulator then listens on `localhost:8085`.

All projects set the `PUBSUB_EMULATOR_HOST` environment variable to `localhost:8085` in `Properties/launchSettings.json`. Visual Studio, Rider, and `dotnet run` apply that file. When starting an endpoint in another way, set the variable first. Without it, the endpoint fails to start.

## Running the sample

1. Start the `Billing` and `Shipping` projects, and wait until both have started.
1. Start the `Publisher` project.
1. Type `p` in the `Publisher` console and press <kbd>Enter</kbd> to publish an `OrderPlaced` event. The `Billing` and `Shipping` consoles both show the event.
1. Type `c` and press <kbd>Enter</kbd> to publish an `OrderCancelled` event. Only the `Shipping` console shows the event.

> [!WARNING]
> Start the subscribers before publishing. Pub/Sub discards an event that is published before a subscriber has created its subscription, and a subscriber that starts later does not receive it.

The emulator keeps topics and subscriptions in memory. After restarting the emulator, restart all endpoints in the same order.

To stop the emulator and remove its container:

```bash
docker compose down
```

## Code walk-through

### Transport configuration

All endpoints connect to the emulator in the same way:

snippet: config

Each endpoint also calls `EnableInstallers`, so that it creates its topics and subscriptions. See the [simple sample](/samples/google-pub-sub/simple/) for a description of these settings.

### Publishing an event

snippet: publish

The transport publishes `OrderPlaced` to its [default topic](/transports/google-pub-sub/topology.md#events), `events.OrderPlaced`. The topic ID contains the full name of the event type, and the event types of this sample have no namespace.

### Subscribing to an event

An endpoint subscribes to every event it has a handler for when it starts:

snippet: handler

`Billing` and `Shipping` each create their own subscription on the `events.OrderPlaced` topic, so both receive a copy of each event.

### Mapping an event to a custom topic

`Publisher` maps `OrderCancelled` to the `order-cancellations` topic:

snippet: publish-to

`Shipping` maps the event to the same topic:

snippet: subscribe-to

The publisher and every subscriber must [map an event to the same topic](/transports/google-pub-sub/topology.md#events-mapping-events-to-topics).

## Topics and subscriptions

In addition to the queues of the three endpoints and the `error` queue, the endpoints create these resources:

| Topic | Subscriptions |
|:---|:---|
| `events.OrderPlaced` | `Samples.GooglePubSub.PubSub.Billing-events.OrderPlaced` and `Samples.GooglePubSub.PubSub.Shipping-events.OrderPlaced` |
| `order-cancellations` | `Samples.GooglePubSub.PubSub.Shipping-order-cancellations` |

The emulator has a REST API that lists them:

```bash
curl http://localhost:8085/v1/projects/nservicebus-samples/topics
curl http://localhost:8085/v1/projects/nservicebus-samples/subscriptions
```
