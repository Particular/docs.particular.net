---
title: Queue-based architecture style on Google Cloud
summary: Gives a description of queue-based architecture including the components, challenges, and technology options for Google Cloud
reviewed: 2026-12-09
callsToAction: ['solution-architect', 'ADSD']
---

The queue-based architectural style is a way to offload compute intensive operations from clients. It is ideal as a model to quickly scale and respond to bursts of requests in a short period of time to support processing of periodic tasks, background jobs, asynchronous flows, etc. The architecture is composed of clients sending commands to a queue which are processed by a dedicated worker.

The following diagram is an example of what a queue-based architecture would look like.

```mermaid
flowchart LR
    FrontEnd[Front end system] -->|commands| Queue[Queue]
    Queue --> Workers[Workers]
    Workers --> Data[Data store]
    subgraph "Pub/Sub"
      Queue
    end
```

## Components

- Users initiate requests through their **front end system**. This front end system can be a web application, a terminal, a mobile device, or a third party system.
- Requests are stored and queued as messages in Pub/Sub. The Google Pub/Sub transport builds the queue from [a topic and a subscription](/transports/google-pub-sub/topology.md#queues).
- Workers are hosted in a [Cloud Run worker pool](/architecture/google-cloud/compute.md#serverless-cloud-run) or in [Google Kubernetes Engine](/architecture/google-cloud/compute.md#containers) (GKE). The workers use NServiceBus to receive messages from Pub/Sub, process the messages, and store business data in a data store.
- The number of workers can scale with the number of unacknowledged messages in the subscription, both [on GKE](https://docs.cloud.google.com/kubernetes-engine/docs/tutorials/autoscaling-metrics) and [in a Cloud Run worker pool](https://docs.cloud.google.com/run/docs/tutorials/autoscale-workerpools-pubsub).

## Challenges

The queue-based architectural style is suitable for simple business domains. Without careful design, the front end systems and the worker can become complex, monolithic components that are difficult to maintain. For more complex business domains, consider the [event-driven](/architecture/google-cloud/event-driven-architecture.md) or [microservices](/architecture/google-cloud/microservices.md) architectural styles.

## Technology choices

The queue-based architectural style can make use of Google Cloud managed services such as [Cloud Run](/architecture/google-cloud/compute.md#serverless-cloud-run), [Google Kubernetes Engine](/architecture/google-cloud/compute.md#containers), [Cloud SQL](/architecture/google-cloud/data-stores.md#cloud-sql), and [Cloud Monitoring](/architecture/google-cloud/observability.md). [Pub/Sub](/architecture/google-cloud/messaging.md#pubsub) is a powerful messaging technology choice.

## Additional resources

- [Google Cloud Well-Architected Framework](https://docs.cloud.google.com/architecture/framework)
