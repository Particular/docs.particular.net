---
title: Autoscaling endpoints with KEDA and critical time
summary: Scale out an NServiceBus endpoint on Kubernetes with KEDA, based on the critical time metric exported through OpenTelemetry
reviewed: 2026-12-03
component: Core
related:
- nservicebus/operations/opentelemetry
- nservicebus/scaling
- samples/open-telemetry/prometheus-grafana
- samples/hosting/docker
---

[KEDA](https://keda.sh/) is an event-driven autoscaler for Kubernetes. This sample shows how to use KEDA to add and remove instances of an endpoint based on its [critical time](/monitoring/metrics/definitions.md#metrics-captured-critical-time), the time between when a message is sent and when it is fully processed.

Critical time is a useful scaling signal because it measures what the business notices: how long it takes before a message is handled. CPU usage often misses this. The handler in this sample waits for a simulated downstream service, so the endpoint falls behind while its CPU is almost idle.

The sample consists of the following components:

```mermaid
graph LR
    S[Sender] -->|Messages| Q[(RabbitMQ)]
    Q --> R[Receiver instances]
    R -->|Critical time, OTLP| P[(Prometheus)]
    K[KEDA] -->|Query| P
    K -->|Scale| R
```

- **Sender** generates a constant load of 35 messages per second
- **Receiver** processes up to 10 messages per second for each instance, and exports its metrics using the [OpenTelemetry Protocol (OTLP)](https://opentelemetry.io/docs/specs/otlp/)
- **Prometheus** receives and stores the metrics
- **KEDA** queries Prometheus and scales the receiver between one and eight instances

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://www.docker.com/products/docker-desktop/)
- [kubectl](https://kubernetes.io/docs/tasks/tools/)
- A local Kubernetes cluster. The instructions use [kind](https://kind.sigs.k8s.io/docs/user/quick-start/).

> [!NOTE]
> Each KEDA release is tested with specific Kubernetes versions. The instructions use KEDA 2.21, which is tested with Kubernetes 1.34 to 1.36. See the [KEDA compatibility matrix](https://keda.sh/docs/2.21/operate/cluster/) before using other versions.

## Running the sample

Run all commands from the directory that contains the solution file.

### Create the cluster and install KEDA

```shell
kind create cluster --name nservicebus-keda --image kindest/node:v1.36.4
kubectl apply --server-side -f https://github.com/kedacore/keda/releases/download/v2.21.1/keda-2.21.1.yaml
kubectl wait --for=condition=available deployment --all --namespace keda --timeout=180s
```

> [!NOTE]
> By default, Kubernetes 1.35 and later does not start on a host that uses [cgroup v1](https://kubernetes.io/docs/concepts/architecture/cgroups/), which can be the case for Docker Desktop on WSL 2. If `docker info` shows `Cgroup Version: 1`, use the `kindest/node:v1.34.11` image instead.

### Build the container images

Publish the projects one at a time. Publishing the solution builds both images in parallel, which can fail while the base image is downloaded for the first time.

```shell
dotnet publish Receiver -f net10.0 --os linux -t:PublishContainer
dotnet publish Sender -f net10.0 --os linux -t:PublishContainer
kind load docker-image keda-critical-time-receiver:latest keda-critical-time-sender:latest --name nservicebus-keda
```

### Deploy the sample

Deploy RabbitMQ and Prometheus first, and wait until they are available:

```shell
kubectl apply -f k8s/infrastructure.yaml
kubectl wait --for=condition=available deployment --all --namespace nservicebus-keda --timeout=180s
```

Then deploy the endpoints and the KEDA configuration:

```shell
kubectl apply -f k8s/endpoints.yaml
kubectl apply -f k8s/scaled-object.yaml
```

The receiver starts with one instance. The sender has no instances yet, so there is no load.

### Start the load

Watch the autoscaler in one terminal. KEDA creates a [HorizontalPodAutoscaler (HPA)](https://kubernetes.io/docs/concepts/workloads/autoscaling/horizontal-pod-autoscale/) named `keda-hpa-receiver`:

```shell
kubectl get hpa --namespace nservicebus-keda --watch
```

Start the sender in another terminal:

```shell
kubectl scale deployment/sender --replicas=1 --namespace nservicebus-keda
```

The `TARGETS` column shows the current critical time and the target of five seconds. One instance cannot keep up with the load, so critical time rises and the autoscaler adds instances. Critical time falls after the additional instances have processed the backlog.

If the load continues, the autoscaler then slowly removes instances until the remaining ones fall behind, and the cycle repeats. The [considerations for production](#considerations-for-production) explain why.

To see the metric, forward the Prometheus port, open `http://localhost:9090`, and run the query from the [scaling configuration](#code-walk-through-scaling-on-critical-time):

```shell
kubectl port-forward service/prometheus 9090 --namespace nservicebus-keda
```

### Stop the load

```shell
kubectl scale deployment/sender --replicas=0 --namespace nservicebus-keda
```

When there are no more messages to process, the autoscaler removes one instance at a time until one instance remains.

### Clean up

```shell
kind delete cluster --name nservicebus-keda
```

## Code walk-through

### Load

Once per second, the sender sends a batch of messages concurrently, so the rate holds even when individual sends are slow:

snippet: load-generator

The handler simulates waiting for a downstream service:

snippet: handler

The endpoint limits its [concurrency](/nservicebus/operations/tuning.md) so that one instance reaches its maximum throughput quickly. Two concurrent messages that take 200 milliseconds each result in 10 messages per second:

snippet: limit-concurrency

### Exporting critical time

partial: enableotel

The receiver collects the NServiceBus metrics and exports them using OTLP:

snippet: critical-time-metrics

- The service instance ID must be unique for each instance. If instances share an ID, their metrics are written to the same time series, and the query returns incorrect results. The sample uses the pod name, which also makes it possible to compare instances in Prometheus.
- The view sets the histogram buckets for critical time. NServiceBus records critical time in seconds, but the default OpenTelemetry buckets (0, 5, 10, 25, and so on) have no detail below five seconds. Choose boundaries around the target critical time, and make one of them equal to the target.

The endpoint has no Prometheus-specific code. The exporter is configured with the standard OpenTelemetry environment variables in the deployment:

snippet: receiver-deployment

Prometheus accepts OTLP metrics directly when its [OTLP receiver](https://prometheus.io/docs/guides/opentelemetry/) is enabled:

snippet: prometheus-otlp-receiver

To send metrics to more than one system, or to another Prometheus-compatible backend, point the endpoint to an [OpenTelemetry Collector](https://opentelemetry.io/docs/collector/) instead.

### Scaling on critical time

The `ScaledObject` connects the receiver deployment to a [Prometheus trigger](https://keda.sh/docs/2.21/scalers/prometheus/):

snippet: scaled-object

- `query` calculates the 95th percentile of critical time over the last minute, for all instances of the endpoint together. A percentile is less sensitive than an average to a small number of slow messages.
- `threshold` is the target critical time in seconds. Base it on the time in which the business expects a message to be handled.
- `metricType: Value` compares the critical time with the target directly. If critical time is twice the target, the autoscaler doubles the number of instances. The default, `AverageValue`, divides the metric by the number of instances. That works for a total, such as queue length, but not for a duration.
- `minReplicaCount` is one because only a running instance can report critical time. With zero instances there is no metric, and the endpoint never starts again.
- `maxReplicaCount` protects shared resources, such as a database, from too many concurrent instances.

> [!NOTE]
> The metric definitions published by NServiceBus are not yet finalized and could change in a minor release. Check the query when upgrading NServiceBus.

### Scaling gradually

Critical time reacts slowly. Messages that are already in the queue still report a high critical time after new instances have started. The one-minute window in the query adds to the delay: a shorter window reacts faster, but is more sensitive to short peaks. Without limits, the autoscaler keeps adding instances during this delay. The scaling behavior therefore limits how fast instances are added and removed:

snippet: scaling-behavior

## Considerations for production

- **Critical time does not show spare capacity.** When an endpoint keeps up with its load, critical time is close to the processing time, regardless of how many instances are running. The autoscaler removes instances until critical time rises, and then adds them again. Remove instances slowly, and set `minReplicaCount` to handle the normal load.
- **No successful messages means no critical time.** Critical time is recorded only for successfully processed messages. KEDA treats a query without a result as zero, so an endpoint on which every message fails looks idle and is scaled in. [Monitor failed messages](/servicepulse/intro-failed-messages.md) separately.
- **Retried messages can cause scaling.** A message that is [retried from ServicePulse](/servicepulse/intro-failed-message-retries.md) keeps its original sent time. Retrying many old messages at once results in a high critical time, and can scale the endpoint to its maximum.
- **More instances do not fix every bottleneck.** When a centralized resource is the bottleneck, additional instances [can reduce throughput](/nservicebus/scaling.md#scaling-out-to-multiple-nodes).
- **Other triggers can be added.** A `ScaledObject` can have [several triggers](https://keda.sh/docs/2.21/scalers/), such as the queue length of the broker. The trigger that requires the most instances determines the scale. A queue length trigger also makes it possible to scale in to zero instances.
- **Clocks must be synchronized.** Critical time compares timestamps from the sender and the receiver, so [clock drift](/monitoring/metrics/definitions.md#metrics-captured-critical-time) affects scaling decisions.
