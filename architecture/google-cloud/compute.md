---
title: Google Cloud compute services
summary: Describes multiple options (serverless, containers, IaaS) offered by Google Cloud to host the Particular Service Platform.
reviewed: 2026-12-09
callsToAction: ['solution-architect', 'poc-help']
---

Google Cloud provides a [wide range of hosting options](https://docs.cloud.google.com/docs/application-hosting), from fully managed serverless platforms to virtual machines.

An NServiceBus endpoint that uses the [Google Pub/Sub transport](/transports/google-pub-sub/) receives messages from pull subscriptions. It needs a process that keeps running while it waits for messages, which affects the choice of compute service.

On each of the following services, the transport can get its [credentials](/transports/google-pub-sub/configuration.md#credentials) from the service account attached to the hosting resource.

## Serverless

### Cloud Run

[Cloud Run](https://docs.cloud.google.com/run/docs/overview/what-is-cloud-run) is a fully managed platform that runs containers without the need to manage clusters or virtual machines. Two of its resource types are suited to hosting NServiceBus endpoints:

| Resource type | Use for | Considerations |
|:---|:---|:---|
| [Worker pool](https://docs.cloud.google.com/run/docs/deploy-worker-pools) | Endpoints that receive messages | Designed for continuous background work, such as receiving from pull subscriptions. A worker pool has no HTTP endpoint and does not scale automatically. Set the number of instances, or scale on the Pub/Sub backlog with [Cloud Run External Metrics Autoscaling](https://docs.cloud.google.com/run/docs/configuring/workerpools/crema-autoscaling). |
| [Service](https://docs.cloud.google.com/run/docs/resource-model) | Web applications that send messages | By default, a service gets CPU only while it processes HTTP requests, and it scales to zero instances without requests. An endpoint that receives messages in a service needs [instance-based billing](https://docs.cloud.google.com/run/docs/configuring/billing-settings) and at least one [minimum instance](https://docs.cloud.google.com/run/docs/configuring/min-instances). |

[**Host NServiceBus applications in Docker containers →**](/nservicebus/hosting/docker-host/)

### Cloud Run functions

[Cloud Run functions](https://docs.cloud.google.com/run/docs/functions/overview) deploy individual functions that respond to HTTP requests and events. NServiceBus has no host for Cloud Run functions, and the Google Pub/Sub transport does not receive messages that Pub/Sub pushes to a function. Host endpoints that receive messages in a [Cloud Run worker pool](#serverless-cloud-run) instead.

## Containers

[Google Kubernetes Engine](https://docs.cloud.google.com/kubernetes-engine/docs/concepts/kubernetes-engine-overview) (GKE) is a managed Kubernetes service. In [Autopilot mode](https://docs.cloud.google.com/kubernetes-engine/docs/concepts/autopilot-overview), Google Cloud manages the nodes of the cluster. NServiceBus can be used by containerized applications that are deployed to GKE.

[**Host NServiceBus applications in Docker containers →**](/nservicebus/hosting/docker-host/)

## Infrastructure as a Service

Infrastructure as a Service (IaaS) provides virtualized computing resources like virtual machines, storage, and networking that can be used to build and manage the required infrastructure.

NServiceBus applications can be hosted on [Compute Engine](https://docs.cloud.google.com/compute/docs/overview) virtual machines. Popular techniques include:

- [Integrating NServiceBus with the Microsoft Generic Host](/nservicebus/hosting/extensions-hosting.md)
- [Custom hosted web applications](/nservicebus/hosting/web-application.md)
- [Installing NServiceBus endpoints as Windows Services](/nservicebus/hosting/windows-service.md)
- [Manually controlling NServiceBus lifecycle in an executable (e.g. Console or GUI applications)](/nservicebus/hosting/)
- [Custom-managed Kubernetes clusters hosting container applications](/nservicebus/hosting/docker-host/)

## Choosing a hosting model

The best choice of hosting model depends on the desired characteristics, such as:

- **Scalability**: Different hosting options offer different approaches to scaling. Managed solutions are typically easier to scale on demand and can scale on more granular levels. In addition to the scalability, elasticity (the time required to scale up or down) may also factor into the choice. Google Cloud documentation provides more information about [quotas and system limits](https://docs.cloud.google.com/docs/quotas/overview).
- **Pricing:** Managed services typically offer more dynamic pricing models that adjust with the demands of an application, in comparison with more rigid pricing models for infrastructure services. However, managed services typically charge more for their pricing units, so infrastructure services may be more economical for consistent demand. Google Cloud offers a [pricing calculator](https://cloud.google.com/products/calculator) to help understand a given service's pricing model.
- **Portability:** Serverless models are primarily built on proprietary programming models, heavily tied to the cloud service vendor. Hosting models built on open standards make it easier to run components in other hosting environments. Additionally, it may also be desirable to run components using on-premises servers or workstations.
- **Flexibility:** Lower-level infrastructure provides more control over the configuration and management of applications. Serverless offerings offer less flexibility due to the higher level of abstractions exposed to the code.
- **Manageability:** Serverless and PaaS models remove the concerns about the underlying infrastructure challenges (e.g. automatic scaling, OS updates, load balancing, etc.), typically at the cost of flexibility. Managing and maintaining infrastructure using other models may require significant resources and knowledge.

## Additional resources

- [Google Cloud application hosting documentation](https://docs.cloud.google.com/docs/application-hosting)
- [Selecting a host for NServiceBus endpoints](/nservicebus/hosting/selecting.md)
- [Select a managed container runtime environment](https://docs.cloud.google.com/architecture/select-managed-container-runtime-environment)
- [Google Cloud pricing](https://cloud.google.com/pricing)
