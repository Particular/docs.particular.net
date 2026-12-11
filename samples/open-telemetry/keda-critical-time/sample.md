---
title: Autoscaling endpoints with KEDA and critical time
summary: Scale an NServiceBus endpoint on Kubernetes with KEDA, based on the critical time metric exported through OpenTelemetry, and scale it to zero when it is idle
reviewed: 2026-12-11
component: Core
related:
- nservicebus/operations/opentelemetry
- nservicebus/scaling
- samples/open-telemetry/prometheus-grafana
- samples/hosting/docker
---

[KEDA](https://keda.sh/) is an event-driven autoscaler for Kubernetes. This sample shows how to use KEDA to add and remove instances of an endpoint based on its [critical time](/monitoring/metrics/definitions.md#metrics-captured-critical-time), the time between when a message is sent and when it is fully processed. It also shows how to use the queue length to remove the last instance when the endpoint is idle, and to start it again when messages arrive.

Critical time is a useful scaling signal because it measures what the business notices: how long it takes before a message is handled. CPU usage often misses this. The handler in this sample waits for a simulated downstream service, so the endpoint falls behind while its CPU is almost idle.

The sample consists of the following components:

```mermaid
graph LR
    S[Sender] -->|Messages| Q[(RabbitMQ)]
    Q --> R[Receiver instances]
    R -->|Critical time, OTLP| P[(Prometheus)]
    K[KEDA] -->|Critical time| P
    K -->|Queue length| Q
    K -->|Scale| R
```

- **Sender** generates a constant load of 35 messages per second
- **Receiver** processes up to 10 messages per second for each instance, and exports its metrics using the [OpenTelemetry Protocol (OTLP)](https://opentelemetry.io/docs/specs/otlp/)
- **Prometheus** receives and stores the metrics
- **KEDA** queries Prometheus and RabbitMQ, and scales the receiver between zero and eight instances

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

Deploy RabbitMQ and Prometheus first, and wait until they are available. They are configured for local use only, without authentication and without persistent storage:

```shell
kubectl apply -f k8s/infrastructure.yaml
kubectl wait --for=condition=available deployment --all --namespace nservicebus-keda --timeout=180s
```

Then deploy the endpoints and the KEDA configuration:

```shell
kubectl apply -f k8s/endpoints.yaml
kubectl apply -f k8s/scaled-object.yaml
```

The receiver starts with one instance, which creates its queue. The sender has no instances yet, so there is no load. If the load is not started within two minutes, KEDA removes the receiver instance. The receiver starts again when the first message arrives.

### Start the load

Watch the autoscaler in one terminal. KEDA creates a [HorizontalPodAutoscaler (HPA)](https://kubernetes.io/docs/concepts/workloads/autoscaling/horizontal-pod-autoscale/) named `keda-hpa-receiver`:

```shell
kubectl get hpa --namespace nservicebus-keda --watch
```

To see the instances, including when there are none, watch the deployment in another terminal:

```shell
kubectl get deployment/receiver --namespace nservicebus-keda --watch
```

Start the sender in another terminal:

```shell
kubectl scale deployment/sender --replicas=1 --namespace nservicebus-keda
```

The `TARGETS` column shows the current critical time and the target of five seconds. One instance cannot keep up with the load, so critical time rises and the autoscaler adds instances. Critical time falls after the additional instances have processed the backlog. By then, the autoscaler usually runs more instances than the load requires, often the maximum. The section on [scaling gradually](#code-walk-through-scaling-gradually) explains why.

If the load continues, the autoscaler then slowly removes instances until the remaining ones fall behind, and the cycle repeats. The [considerations for production](#considerations-for-production) explain why.

To see the metric, forward the Prometheus port, open `http://localhost:9090`, and run the query from the [scaling configuration](#code-walk-through-scaling-on-critical-time):

```shell
kubectl port-forward service/prometheus 9090 --namespace nservicebus-keda
```

### Stop the load

```shell
kubectl scale deployment/sender --replicas=0 --namespace nservicebus-keda
```

When there are no more messages to process, the autoscaler removes one instance at a time until one instance remains. About six minutes after the last message, KEDA removes the last instance:

- critical time drops to zero one minute after the last message, because the query uses a one-minute window, and
- KEDA then waits for the cooldown period of five minutes.

To start the receiver again, start the sender. KEDA notices the first message within five seconds and starts an instance.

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

- The deployment has no `replicas` value, because the autoscaler controls the number of instances.
- `OTEL_METRIC_EXPORT_INTERVAL` is five seconds. The default of 60 seconds is too slow for scaling decisions.

Prometheus accepts OTLP metrics directly when its [OTLP receiver](https://prometheus.io/docs/guides/opentelemetry/) is enabled:

snippet: prometheus-otlp-receiver

To send metrics to more than one system, or to another Prometheus-compatible backend, point the endpoint to an [OpenTelemetry Collector](https://opentelemetry.io/docs/collector/) instead.

### Scaling on critical time

The `ScaledObject` connects the receiver deployment to a [Prometheus trigger](https://keda.sh/docs/2.21/scalers/prometheus/):

snippet: scaled-object

- `query` calculates the 95th percentile of critical time over the last minute, for all instances of the endpoint together. A percentile is less sensitive than an average to a small number of slow messages.
- `threshold` is the target critical time in seconds. Base it on the time in which the business expects a message to be handled.
- `metricType: Value` compares the critical time with the target directly. If critical time is twice the target, the autoscaler doubles the number of instances. The default, `AverageValue`, divides the metric by the number of instances. That works for a total, such as queue length, but not for a duration.
- `minReplicaCount` is zero, so the endpoint does not run when there is nothing to do. With zero instances there is no critical time, so the critical time trigger cannot start the endpoint again. The [queue length trigger](#code-walk-through-scaling-to-zero) does that.
- `maxReplicaCount` protects shared resources, such as a database, from too many concurrent instances.

> [!NOTE]
> The metric definitions published by NServiceBus are not yet finalized and could change in a minor release. Check the query when upgrading NServiceBus.

### Scaling to zero

Only a running instance reports critical time, but the broker knows the queue length when no instance runs. A second trigger reads the queue length from the [RabbitMQ management API](https://keda.sh/docs/2.21/scalers/rabbitmq-queue/):

snippet: queue-length-trigger

KEDA scales in two steps. It starts and stops the first instance itself, when any trigger becomes active or when all triggers have been inactive for some time. A trigger is active when its value is greater than its activation value. Between one and the maximum, the HPA uses the trigger that requires the most instances.

- `activationValue` is zero, so one message in the queue starts the first instance.
- `value` is so high that the queue length never requires more than one instance. Critical time alone controls scale-out. Use a realistic value to also scale out on queue length.
- `protocol: http` uses the management API, which includes the messages that are being processed. Over AMQP, KEDA counts only the messages that wait in the queue, and can remove the last instance while it still processes messages.

The trigger connects to the management API with the credentials in a secret:

snippet: rabbitmq-authentication

The sample uses the default `guest` user of the RabbitMQ container. In production, use a dedicated user that has only the permissions that KEDA requires.

The timing of the first and the last instance is controlled by KEDA, not by the HPA:

snippet: scale-to-zero-timing

- `pollingInterval` is how often KEDA checks the triggers. When there are no instances, a message waits up to this interval before KEDA starts an instance. The default of 30 seconds is lowered to 5 seconds. A shorter interval means more requests to the management API and to Prometheus.
- `cooldownPeriod` is how long all triggers must be inactive before KEDA scales to zero. KEDA does not wait for the HPA to remove the other instances first: it scales to zero from any number of instances. The cooldown period must therefore be longer than the HPA needs to scale in from the maximum to one instance. With the [scaling behavior](#code-walk-through-scaling-gradually) of the sample, that is one minute of stabilization plus 30 seconds for each of the seven instances, or four and a half minutes. The cooldown period does not delay starting the first instance.
- `initialCooldownPeriod` keeps the first instance after the `ScaledObject` is created. Without it, KEDA removes the instance immediately, possibly before the endpoint has created its queue. When the queue does not exist, the trigger fails and messages cannot be sent to the endpoint. In production, [create the queues](/nservicebus/operations/installers.md) when deploying, instead of relying on the endpoint to create them.

The first instance needs time to start after it is added. Messages that arrive while there are no instances therefore report a high critical time, and the autoscaler adds more instances right after the first one starts.

### Scaling gradually

Critical time reacts slowly. Messages that are already in the queue still report a high critical time after new instances have started. The one-minute window in the query adds to the delay: a shorter window reacts faster, but is more sensitive to short peaks. Without limits, the autoscaler keeps adding instances during this delay. The scaling behavior therefore limits how fast instances are added and removed:

snippet: scaling-behavior

The scale-down values are short to keep the sample responsive. Use a longer stabilization window in production.

The autoscaler still adds more instances than the load requires. While there is a backlog, every message reports a high critical time, so the autoscaler adds instances until the backlog has been processed. The additional instances are not wasted: they process the backlog faster. They are removed when critical time falls. Adding instances more slowly does not prevent this: the backlog grows for longer, which increases critical time and the time to process the backlog. Use `maxReplicaCount` to limit the number of instances.

## Considerations for production

- **Critical time does not show the required capacity.** It shows how long messages wait. After a burst of messages, the endpoint runs more instances than the load requires until critical time falls. To scale to the required capacity instead, use a metric such as the rate of incoming messages divided by the rate that one instance can process.
- **Critical time does not show spare capacity.** When an endpoint keeps up with its load, critical time is close to the processing time, regardless of how many instances are running. The autoscaler removes instances until critical time rises, and then adds them again. Remove instances slowly, and set `minReplicaCount` to handle the normal load.
- **No successful messages means no critical time.** Critical time is recorded only for successfully processed messages. KEDA treats a query without a result as zero, so an endpoint on which every message fails looks idle and is scaled in. [Monitor failed messages](/servicepulse/intro-failed-messages.md) separately.
- **Retried messages can cause scaling.** A message that is [retried from ServicePulse](/servicepulse/intro-failed-message-retries.md) keeps its original sent time. Retrying many old messages at once results in a high critical time, and can scale the endpoint to its maximum.
- **More instances do not fix every bottleneck.** When a centralized resource is the bottleneck, additional instances [can reduce throughput](/nservicebus/scaling.md#scaling-out-to-multiple-nodes).
- **Scaling to zero adds latency.** The first message after an idle period waits for KEDA to notice it, and for the instance to start. Set `minReplicaCount` to one for endpoints that must respond quickly.
- **Clocks must be synchronized.** Critical time compares timestamps from the sender and the receiver, so [clock drift](/monitoring/metrics/definitions.md#metrics-captured-critical-time) affects scaling decisions.
