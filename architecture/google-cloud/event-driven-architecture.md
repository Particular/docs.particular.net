---
title: Event-driven architecture style on Google Cloud
summary: Describes event-driven architecture including the components, challenges, and technology options for Google Cloud
reviewed: 2026-12-09
callsToAction: ['solution-architect', 'ADSD']
---

Google Cloud describes an [event-driven architecture](https://docs.cloud.google.com/eventarc/docs/event-driven-architectures) as a design in which services react to changes in state, called events. The services know nothing about each other except the format of the events.

The Particular Service Platform implements the [publish/subscribe model](/nservicebus/messaging/publish-subscribe/), with each [NServiceBus endpoint](/nservicebus/endpoints/) acting as a publisher (event producer) and/or subscriber (event consumer).

```mermaid
flowchart LR
    Publisher[NServiceBus publisher] -->|event| Topic[Event topic]
    Topic --> SubA[Subscription of subscriber A]
    Topic --> SubB[Subscription of subscriber B]
    SubA --> SubscriberA[NServiceBus subscriber A]
    SubB --> SubscriberB[NServiceBus subscriber B]
    subgraph "Pub/Sub"
      Topic
      SubA
      SubB
    end
```

## Components

- **NServiceBus publisher (event producer)**

    Publishes events with business meaning in a reliable fire-and-forget style and has no knowledge of subscribers (there may be none).
- **NServiceBus subscriber (event consumer)**

    Subscribes to a specific event type and reacts to it. A subscriber may also be an event publisher, since processing an event may lead to publishing more events.
- **Pub/Sub**

    The messaging service that brings together publisher and subscriber, creating a layer of abstraction between the two. The Google Pub/Sub transport publishes each event type to [its own topic](/transports/google-pub-sub/topology.md#events). Each subscriber receives a copy of the event through its own subscription on that topic.

## Challenges

- **Event ordering**

    Subscribers cannot rely on the order they receive published events, which may be affected by many factors such as concurrency, scaling, retries, partitioning, etc. Events and subscribers should be designed so that they [do not rely on strict ordering to execute business processes](https://particular.net/blog/you-dont-need-ordered-delivery).
- **Event payload size**

    Putting too much data on messages couples publishers and subscribers, defeating one of the main benefits of messaging in the first place. Bloated event contracts indicate sub-optimal service boundaries, perhaps drawn along technical constraints rather than business rules, or [data distribution](/architecture/data-distribution.md) over messaging. Well-designed events are [lightweight contracts](https://particular.net/blog/putting-your-events-on-a-diet), focusing on sharing IDs rather than data.
- **Events published before a subscriber exists**

    Pub/Sub delivers an event only to the subscriptions that exist when the event is published. It discards an event published to a topic without subscriptions. [Create the subscriptions](/transports/google-pub-sub/operations-scripting.md#what-the-endpoint-creates-while-it-runs) of the subscribers before the publisher publishes.
- **Event type hierarchies**

    The Google Pub/Sub transport publishes an event only to the topic of its own type. A subscriber that handles a base class or an interface needs a [mapping for each concrete event type](/transports/google-pub-sub/topology.md#events-base-types-and-interfaces) it receives.

## Technology choices

In event-driven architectures, components are decoupled, allowing choice of the most suitable [compute](/architecture/google-cloud/compute.md) and [data store](/architecture/google-cloud/data-stores.md) options for a specific component or set of components.

An event-driven approach requires support for the publish/subscribe model. NServiceBus supports this model for [Pub/Sub and the SQL transports](/architecture/google-cloud/messaging.md), independent of the underlying service capabilities.

## Additional resources

- [Google Cloud: Event-driven architectures](https://docs.cloud.google.com/eventarc/docs/event-driven-architectures)
