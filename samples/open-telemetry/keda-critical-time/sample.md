---
title: Autoscaling endpoints with KEDA and critical time
summary: Scale out an NServiceBus endpoint on Kubernetes with KEDA, based on the critical time metric exported through OpenTelemetry
reviewed: 2026-12-18
component: Core
related:
- nservicebus/operations/opentelemetry
- nservicebus/scaling
- samples/open-telemetry/prometheus-grafana
- samples/hosting/docker
---

[KEDA](https://keda.sh/) is an event-driven autoscaler for Kubernetes. [Critical time](/monitoring/metrics/definitions.md#metrics-captured-critical-time) is the time between the moment a message is sent and the moment it is fully processed.

This sample shows how to:

- Export the critical time of an endpoint to Prometheus with OpenTelemetry
- Use KEDA to add and remove instances of the endpoint based on its critical time
- Limit the speed at which the autoscaler adds and removes instances

```mermaid
graph LR
    S[Sender] -->|Messages| Q[(RabbitMQ)]
    Q --> R[Receiver instances]
    R -->|Critical time, OTLP| P[(Prometheus)]
    K[KEDA] -->|Query| P
    K -->|Scale| R
```

- **Sender** generates a constant load of 35 messages per second.
- **Receiver** processes a maximum of 10 messages per second for each instance. It exports its metrics with the [OpenTelemetry Protocol (OTLP)](https://opentelemetry.io/docs/specs/otlp/).
- **Prometheus** receives and stores the metrics.
- **KEDA** queries Prometheus and scales the receiver between one and eight instances.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://www.docker.com/products/docker-desktop/)
- [kubectl](https://kubernetes.io/docs/tasks/tools/)
- A local Kubernetes cluster. The instructions use [kind](https://kind.sigs.k8s.io/docs/user/quick-start/).

> [!NOTE]
> The KEDA project tests each KEDA release with specific Kubernetes versions. The instructions use KEDA 2.21. The KEDA project tests this release with Kubernetes 1.34 to 1.36. For other versions, see the [KEDA compatibility matrix](https://keda.sh/docs/2.21/operate/cluster/).

## Running the sample

Run all commands from the directory that contains the solution file.

### Create the cluster and install KEDA

```shell
kind create cluster --name nservicebus-keda --image kindest/node:v1.36.4
kubectl apply --server-side -f https://github.com/kedacore/keda/releases/download/v2.21.1/keda-2.21.1.yaml
kubectl wait --for=condition=available deployment --all --namespace keda --timeout=180s
```

> [!NOTE]
> By default, Kubernetes 1.35 and above does not start on a host that uses [cgroup v1](https://kubernetes.io/docs/concepts/architecture/cgroups/). Docker Desktop on WSL 2 can be such a host. If `docker info` shows `Cgroup Version: 1`, use the `kindest/node:v1.34.11` image.

### Build the container images

Publish the projects one at a time. A publish of the solution builds both images in parallel. This can fail during the first download of the base image.

```shell
dotnet publish Receiver -f net10.0 --os linux -t:PublishContainer
dotnet publish Sender -f net10.0 --os linux -t:PublishContainer
kind load docker-image keda-critical-time-receiver:latest keda-critical-time-sender:latest --name nservicebus-keda
```

### Deploy the sample

First, deploy RabbitMQ and Prometheus. Wait until they are available:

```shell
kubectl apply -f k8s/infrastructure.yaml
kubectl wait --for=condition=available deployment --all --namespace nservicebus-keda --timeout=180s
```

Then deploy the endpoints and the KEDA configuration:

```shell
kubectl apply -f k8s/endpoints.yaml
kubectl apply -f k8s/scaled-object.yaml
```

The receiver starts with one instance. The sender has no instances at this time, so there is no load.

### Start the load

In one terminal, monitor the autoscaler. KEDA creates a [HorizontalPodAutoscaler (HPA)](https://kubernetes.io/docs/concepts/workloads/autoscaling/horizontal-pod-autoscale/) with the name `keda-hpa-receiver`:

```shell
kubectl get hpa --namespace nservicebus-keda --watch
```

In a second terminal, start the sender:

```shell
kubectl scale deployment/sender --replicas=1 --namespace nservicebus-keda
```

The `TARGETS` column shows the current critical time and the target of five seconds. One instance cannot process the load, so critical time increases and the autoscaler adds instances. Critical time decreases after the additional instances process the backlog.

If the load continues, the autoscaler slowly removes instances until the instances that remain cannot process the load. Then the cycle starts again. The [considerations for production](#considerations-for-production) explain the cause.

To see the metric:

1. Forward the Prometheus port:

   ```shell
   kubectl port-forward service/prometheus 9090 --namespace nservicebus-keda
   ```

2. Open `http://localhost:9090`.
3. Run the query from the [scaling configuration](#code-walk-through-scaling-on-critical-time).

### Stop the load

```shell
kubectl scale deployment/sender --replicas=0 --namespace nservicebus-keda
```

When no messages remain, the autoscaler removes one instance at a time until one instance remains.

### Clean up

```shell
kind delete cluster --name nservicebus-keda
```

## Code walk-through

### Load

One time per second, the sender sends a batch of messages concurrently. As a result, the rate stays constant when individual send operations are slow:

snippet: load-generator

The handler simulates a wait for a downstream service:

snippet: handler

The endpoint limits its [concurrency](/nservicebus/operations/tuning.md) so that one instance reaches its maximum throughput quickly. Two concurrent messages that each take 200 milliseconds give 10 messages per second:

snippet: limit-concurrency

### Exporting critical time

partial: enableotel

The receiver collects the NServiceBus metrics and exports them with OTLP:

snippet: critical-time-metrics

partial: metrics-notes

The endpoint has no Prometheus-specific code. The deployment configures the exporter with the standard OpenTelemetry environment variables:

snippet: receiver-deployment

Prometheus accepts OTLP metrics directly when its [OTLP receiver](https://prometheus.io/docs/guides/opentelemetry/) is enabled:

snippet: prometheus-otlp-receiver

To send metrics to more than one system, or to a different Prometheus-compatible backend, configure the endpoint to send them to an [OpenTelemetry Collector](https://opentelemetry.io/docs/collector/).

### Scaling on critical time

Critical time is a useful scaling signal because it measures what the business sees: the time before a message is handled. CPU usage frequently does not show this. The handler in this sample waits for a simulated downstream service. As a result, messages arrive faster than the endpoint processes them, while its CPU is almost idle.

The `ScaledObject` connects the receiver deployment to a [Prometheus trigger](https://keda.sh/docs/2.21/scalers/prometheus/):

snippet: scaled-object

- `query` calculates the 95th percentile of critical time during the last minute, for all instances of the endpoint together. A small number of slow messages changes a percentile less than an average.
- `threshold` is the target critical time in seconds. Base it on the time in which the business expects the endpoint to handle a message.
- `metricType: Value` compares the critical time directly with the target. If critical time is two times the target, the autoscaler doubles the number of instances. The default, `AverageValue`, divides the metric by the number of instances. This is correct for a total, such as queue length, but not for a duration.
- `minReplicaCount` is one because only an instance that runs can report critical time. With zero instances there is no metric, and the endpoint never starts again.
- `maxReplicaCount` protects shared resources, such as a database, from too many concurrent instances.

> [!NOTE]
> The metric definitions that NServiceBus publishes are not final and can change in a minor release. Examine the query after each upgrade of NServiceBus.

### Scaling gradually

Critical time reacts slowly. Messages that are already in the queue continue to report a high critical time after new instances start. The one-minute window in the query adds to the delay. A shorter window reacts faster, but short peaks have more effect on it. Without limits, the autoscaler continues to add instances during this delay. Thus, the scaling behavior limits the speed at which the autoscaler adds and removes instances:

snippet: scaling-behavior

## Considerations for production

- **Critical time does not show spare capacity.** When an endpoint processes messages as fast as they arrive, critical time is almost equal to the processing time. The number of instances does not change this. The autoscaler removes instances until critical time increases, and then adds them again. Remove instances slowly, and set `minReplicaCount` to a value that can process the normal load.
- **No successful messages means no critical time.** NServiceBus records critical time only for successfully processed messages. KEDA treats a query without a result as zero. As a result, an endpoint on which every message fails looks idle, and KEDA removes instances. [Monitor failed messages](/servicepulse/intro-failed-messages.md) separately.
- **Retried messages can cause scaling.** A message that is [retried from ServicePulse](/servicepulse/intro-failed-message-retries.md) keeps its original sent time. A retry of many old messages at the same time gives a high critical time, and can scale the endpoint to its maximum.
- **More instances do not remove every bottleneck.** When a centralized resource is the bottleneck, additional instances [can decrease throughput](/nservicebus/scaling.md#scaling-out-to-multiple-nodes).
- **More triggers are possible.** A `ScaledObject` can have [several triggers](https://keda.sh/docs/2.21/scalers/), such as the queue length of the broker. The trigger that requires the most instances sets the number of instances. A queue length trigger also makes it possible to scale in to zero instances.
- **Clocks must be synchronized.** Critical time compares timestamps from the sender and the receiver. As a result, [clock drift](/monitoring/metrics/definitions.md#metrics-captured-critical-time) has an effect on scaling decisions.
