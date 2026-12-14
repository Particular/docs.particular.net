---
title: Google Cloud Architectures
summary: Gives an overview of the architectural styles (microservices, event-driven, multi-tier, queue-based) and technology options offered by Google Cloud
reviewed: 2026-12-09
suppressRelated: true
callsToAction: ['architecture-review']
---

The [Google Cloud Architecture Center](https://docs.cloud.google.com/architecture) provides reference architectures and best practices for building cloud solutions with Google Cloud, including the [Well-Architected Framework](#google-cloud-well-architected-framework).

## Architecture styles

The Particular Service Platform supports the messaging patterns for the following architectural styles on Google Cloud:

* [Event driven architecture](/architecture/google-cloud/event-driven-architecture.md)
* [Microservices architecture](/architecture/google-cloud/microservices.md)
* [Multi-tier architecture](/architecture/google-cloud/multi-tier-architecture.md)
* [Queue based architecture](/architecture/google-cloud/queue-based-architecture.md)

## Technology choices

The Particular Service Platform supports the Google Cloud services required to build distributed, message-driven systems. These articles help make informed technology choices for Google Cloud-focused solutions:

* [Compute](/architecture/google-cloud/compute.md)
* [Data stores](/architecture/google-cloud/data-stores.md)
* [Messaging](/architecture/google-cloud/messaging.md)
* [Observability](/architecture/google-cloud/observability.md)

> [!NOTE]
> Pub/Sub does not support transactions that include a data store. Read the [consistency guidance](/architecture/consistency.md) for more information about managing consistency in systems without distributed transactions.

## Google Cloud Well-Architected Framework

The Particular Service Platform helps achieve the six pillars of the [Google Cloud Well-Architected Framework](https://docs.cloud.google.com/architecture/framework). For example:

* [Operational excellence](https://docs.cloud.google.com/architecture/framework/operational-excellence)
  * The Particular Service Platform [creates required infrastructure components](/nservicebus/operations/installers.md) using dedicated installation APIs or infrastructure scripting tools.
  * ServicePulse provides [detailed insights](/servicepulse/) into the operational health of the system.
  * NServiceBus supports [OpenTelemetry](/nservicebus/operations/opentelemetry.md) to integrate with third-party monitoring and tracing tools.
  * [Messaging](/nservicebus/messaging/) allows loosely coupled architectures with autonomous and independent services.
* [Security, privacy, and compliance](https://docs.cloud.google.com/architecture/framework/security)
  * NServiceBus provides data encryption in transit with [message encryption](/nservicebus/security/property-encryption.md).
  * NServiceBus supports the [least privilege](/nservicebus/operations/installers.md#when-to-run-installers) approach during application deployment and runtime.
* [Reliability](https://docs.cloud.google.com/architecture/framework/reliability)
  * NServiceBus handles unexpected failures and provides the [recoverability features](/nservicebus/recoverability/) required by self-healing systems.
  * NServiceBus provides health metrics which can be monitored using [ServicePulse](/servicepulse/) and [OpenTelemetry](/nservicebus/operations/opentelemetry.md).
* [Cost optimization](https://docs.cloud.google.com/architecture/framework/cost-optimization)
  * Costs may be optimized by [choosing the most appropriate technology](#technology-choices).
* [Performance optimization](https://docs.cloud.google.com/architecture/framework/performance-optimization)
  * NServiceBus endpoints can be scaled out using methods such as the built-in [competing consumers mechanism](/nservicebus/scaling.md#scaling-out-to-multiple-nodes-competing-consumers) and scaled up while tuning for [concurrency](/nservicebus/operations/tuning.md).
  * [Monitoring](/monitoring/) allows observation of individual endpoint performance and identification of bottlenecks.
* [Sustainability](https://docs.cloud.google.com/architecture/framework/sustainability)
  * By abstracting the system components from the underlying [Google Cloud technology choices](#technology-choices), NServiceBus allows shifting to more efficient hardware and software offerings with minimal changes.

## Additional resources

* [Google Pub/Sub transport samples](/samples/google-pub-sub/)
* [Google Cloud Architecture Center](https://docs.cloud.google.com/architecture)
