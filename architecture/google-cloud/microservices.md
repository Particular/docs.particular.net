---
title: Microservice architecture style on Google Cloud
summary: Gives an overview of how the Particular Service Platform can help build microservices on Google Cloud
reviewed: 2026-12-09
callsToAction: ['solution-architect', 'ADSD']
---

According to the [Google Cloud guidance](https://cloud.google.com/learn/what-is-microservices-architecture), microservices are an architectural style where a large application is separated into smaller independent parts, each with its own realm of responsibility.

The Particular Service Platform makes it easy to use microservices by defining [NServiceBus endpoints](/nservicebus/endpoints/) that act as one of these independent services. These endpoints use [messaging patterns](/nservicebus/messaging/) to ensure the services remain autonomous.

```mermaid
flowchart TB
    Client[Client applications] --> Gateway[Gateway]
    Gateway --> Sales[Sales service]
    Gateway --> Billing[Billing service]
    Sales --> SalesData[Sales data store]
    Sales <--> Bus[Message bus]
    Billing <--> Bus
    Billing --> BillingData[Billing data store]
    Bus <--> Shipping[Shipping service]
    Shipping --> ShippingData[Shipping data store]
```

## Components

- **[NServiceBus endpoint](/nservicebus/endpoints/) (service)**

    Each service is an autonomously deployable and scalable unit with a private [data store](/architecture/google-cloud/data-stores.md).

- **Message bus**

    The message bus provides an asynchronous, reliable, and fault-tolerant communication channel which decouples the services.

- **Gateway**

    A gateway is a facade which allows decoupling between different service layers and/or UI applications. Gateways may provide further operational features but do not contain business logic. In Google Cloud, APIs can be managed with [API Gateway](https://docs.cloud.google.com/api-gateway/docs/about-api-gateway).

## Challenges

### Service boundaries

Finding good service boundaries is one of the biggest challenges within the microservice architectural style. Suboptimal boundaries often lead to a lack of data isolation and excessive inter-service communication. This often leads to high coupling between services that implement business processes, leading to what is known as a ["distributed monolith"](https://particular.net/videos/microservices-and-distributed-monoliths). To define autonomous services, it is crucial to focus on business boundaries rather than technical boundaries.

[**Video: Finding service boundaries, illustrated in healthcare →**](https://particular.net/videos/finding-service-boundaries-illustrated-in-healthcare)

In this presentation, Udi Dahan demonstrates the process of finding good service boundaries. He explains the challenges of traditional layered architectures and covers an approach that cuts across all application layers, outlining the natural lines of loose and tight coupling. Finally, Udi shows how these vertical slices collaborate using events, enabling flexible and high performance business processes.

### RPC vs. messaging

Communication between services is much slower and error-prone due to network limitations compared to communication between modules inside a single process. This can lead to higher latency and increased impact of network outages. Asynchronous communication between services helps to mitigate these risks.

[**Read more about this topic: RPC vs. Messaging – which is faster? →**](https://particular.net/blog/rpc-vs-messaging-which-is-faster)

### User interfaces

Users often need to see and interact with data aggregated from multiple services. Several technologies and patterns help to do this while keeping the services decoupled, such as [ViewModel Composition](https://www.viewmodelcomposition.com/), [microfrontends](https://en.wikipedia.org/wiki/Microfrontend), and [GraphQL](https://graphql.org/).

## Microservice technologies

Since each service within a microservice architecture style is hosted independently and can use its own data store, one of the major benefits of this architecture is the ability for a team to choose the most appropriate technologies for a given service without impacting other services or the teams working on them. Endpoints built with the Particular Service Platform are generally hosted separately, and each may use a different data store technology. The Particular Service Platform also supports [cross-platform integration with systems or components which do not use NServiceBus](https://particular.net/blog/cross-platform-integration-with-nservicebus-native-message-processing).

Some common technology options for building microservices in Google Cloud include:

- Fully managed services like [Cloud Run](/architecture/google-cloud/compute.md#serverless-cloud-run) are popular choices for systems requiring scalable hosting environments with minimal management.
- [Containerized applications](/architecture/google-cloud/compute.md#containers) can be hosted in a managed container orchestration platform like Google Kubernetes Engine (GKE).
- Data storage technologies for building microservices include [Cloud SQL](/architecture/google-cloud/data-stores.md#cloud-sql).
- Messaging options like [Pub/Sub](/architecture/google-cloud/messaging.md#pubsub) are key for microservices to ensure services remain decoupled.
