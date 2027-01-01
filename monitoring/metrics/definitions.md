---
title: Metric definitions
summary: Detailed definitions of NServiceBus metrics for endpoint monitoring, including processing, failures, retries, and queue length
reviewed: 2026-12-08
redirects:
  - nservicebus/operations/metrics
related:
  - monitoring/metrics/in-servicepulse
---

Gathering metrics is important to know how a system works and if it works properly. When a system is broken down into multiple processes, each with its own queue, gathering and reporting metrics becomes vital. Below is a list of metrics that are captured and reported by NServiceBus.

> [!NOTE]
> Depending on the version of the reporting package and the way metrics are gathered, the set of available metrics may vary.

## Metrics captured

NServiceBus and ServiceControl capture a number of different metrics about a running endpoint including the processing time, the number of messages in each queue (differentiating between those pulled from the queue, those processed successfully, and those that  failed processing), as well as "critical time".

### Handler time

Handler time is the amount of time it takes for each handler to perform the business logic. It is recorded for each handler separately. It includes serialization of outgoing messages. Handler time does not include any database operations managed by NServiceBus.

### Processing time

Processing time is the amount of time it takes for an endpoint to **successfully** process an incoming message. It includes:

- the execution of all handlers and sagas for the incoming message
- the execution of the incoming message processing pipeline, which includes deserialization and, where applicable, user-defined pipeline behaviors and saga loading and saving time
- storing the outbox operations (if outbox is enabled)

As load on a system increases, this can be a good metric to monitor for [scaling](/nservicebus/scaling.md) opportunities or potential bottlenecks.

Processing failures are not included in the processing time metric.

> [!NOTE]
> Processing time does not include fetching the incoming message, transmitting outgoing messages to the transport, and completing the incoming message (i.e. commmitting the transport transaction or acknowledging).

### Number of messages pulled from queue

This metric measures the total number of messages that the endpoint reads from its input queue regardless of whether message processing succeeds or fails.

### Number of messages successfully processed

This metric measures the total number of messages that the endpoint has successfully processed. In order for a message to be counted by this metric, all handlers must have executed without throwing an exception.

### Number of message processing failures

This metric measures the total number of messages that the endpoint has failed to process. In order for a message to be counted by this metric, at least one handler must have thrown an exception.

### Processing attempts

This metric measures the total number of message processing attempts by the endpoint. An attempt is counted once, when the receive pipeline completes or fails. A failed attempt carries the `error.type` tag. A message that the outbox detects as a duplicate counts as an attempt without `error.type`. An attempt that is canceled, typically at shutdown, counts with `error.type` set to the type of the cancellation exception, for example `System.OperationCanceledException` or `System.Threading.Tasks.TaskCanceledException`. In NServiceBus version 11, this metric replaces the number of messages pulled from the queue, successfully processed, and failed.

> [!NOTE]
> Processing attempts are captured through [OpenTelemetry](/nservicebus/operations/opentelemetry.md) only. On NServiceBus version 10, the metric requires version 10.3 or later with the [version 11 behavior](/nservicebus/operations/opentelemetry.md#traces-version-11-behavior-opt-in) enabled. Without the opt-in, an endpoint on version 10 emits the number of messages pulled from the queue, successfully processed, and failed.

### Critical time

Critical time is the amount of time between when a message is sent and when it is fully processed. It is a sum of the amounts of time it takes to perform all of the following :

- Batching the message in-memory unless using [immediate dispatch](/nservicebus/messaging/send-a-message.md#dispatching-a-message-immediately)
- Committing the sender outbox transaction (if outbox is enabled)
- Network send time: the amount of time that a message spends on the network before arriving in the destination queue
- Queue wait time: the amount of time that a message spends in the destination queue before being picked up and processed
- Processing time: the amount of time that it takes for the destination endpoint to process the message
- Outgoing messages dispatch time: The amount of time that it takes to transmit outgoing messages to the transport

As load on a system increases, this can be a good metric to monitor for [scaling](/nservicebus/scaling.md) opportunities or potential bottlenecks.

Critical time does _not_ include:

- The amount of time to complete the incoming message (i.e. commit the transport transaction or acknowledge)
- The amount of time that a delayed message is held by a timeout mechanism (NServiceBus version 7.7 and above)

> [!NOTE]
> This is almost identical to the terms [dwell time (used by Amazon SQS)](https://aws.amazon.com/sqs/faqs/) or [sojourn time (queueing theory)](https://en.wikipedia.org/wiki/Queueing_theory), except these exclude the time where the message is batched in-memory, then dispatched to the transport, and committed.

> [!NOTE]
> Due to the fact that the critical time is calculated based on timestamps taken on two different machines (the sender and the receiver of a message), it is affected by the [clock drift problem](https://en.wikipedia.org/wiki/Clock_drift). In cases where the clocks of the machines differ significantly, the critical time may be reported as a negative value. Use well-known clock synchronization solutions, such as NTP, to mitigate the issue.

### Retries

This metric measures the number of [retries](/nservicebus/recoverability) scheduled by the endpoint (immediate or delayed).

### Immediate retries

This metric measures the number of [immediate retries](/nservicebus/recoverability/#immediate-retries) scheduled by the endpoint.

### Delayed retries

This metric measures the number of [delayed retries](/nservicebus/recoverability/#delayed-retries) scheduled by the endpoint.

### Moved to error queue

This metric measures the number of [messages moved to the error queue](/nservicebus/recoverability/#fault-handling).

### Queue length

This metric tracks the number of messages in the main input queue of the endpoint.

As load on a system increases, this can be a good metric to monitor for [scaling](/nservicebus/scaling.md) opportunities or potential bottlenecks.

> [!NOTE]
> The queue length metric is measured centrally by the [ServiceControl Monitoring instance](/servicecontrol/monitoring-instances) for all transports except MSMQ, which uses a [custom plugin installed at the endpoint](/monitoring/metrics/msmq-queue-length.md). As a result, the NServiceBus.Metrics package does not contain a probe for this metric.
>
> The Monitoring instance does not report queue length for [Google Pub/Sub](/servicecontrol/transports.md#google-pubsub). The backlog of each subscription is available in Cloud Monitoring as `pubsub.googleapis.com/subscription/num_undelivered_messages`.

### Active messages

This metric tracks the number of messages the endpoint is processing at the moment.

### Deserialization time

Deserialization time is the amount of time it takes to deserialize an incoming message.

### Serialization time

Serialization time is the amount of time it takes to serialize an outgoing message.

### Saga fetch time

Saga fetch time is the amount of time it takes to load saga data from the [saga persister](/persistence/).

### Outbox metrics

When the [outbox](/nservicebus/outbox/) is enabled, the following metrics are captured:

- Duplicates - number of incoming messages that the outbox identified as duplicates and did not process again
- Fetch time - how long it took to query the outbox storage for deduplication
- Store time - how long it took to store the outgoing messages in the outbox storage

### Storage session commit time

Storage session commit time is the amount of time it takes to complete the [synchronized storage session](/nservicebus/handlers/accessing-data.md#synchronized-storage-session).

> [!NOTE]
> Active messages, deserialization time, serialization time, saga fetch time, the outbox metrics, and storage session commit time are captured through [OpenTelemetry](/nservicebus/operations/opentelemetry.md) only, starting with NServiceBus version 10.3.

### Transactional Session metrics

There are metrics that measure various aspects of the [transactional session operations](/nservicebus/transactional-session/#how-it-works):

- Commit duration - how long it took to commit the transaction and (optionally) dispatch the control message
- Dispatch druation - how long it took to dispatch the control message
- Attempts - how many times the mechanism attempted to process the control message for a given transaction
- Transit time - how long it took between dispatching the control message and starting to process it again

### Envelope handling metrics

Various metrics track envelope-handling performance when receiving messages that require envelope unwrapping, such as CloudEvents. The generic metrics include:

- Envelope unwrapping attempts - how many times a single envelope handler attempted to unwrap an incoming message. The metric also reports whether the operation was successful or not, the envelope handler type, and the exception in case of failure

#### CloudEvents specific metrics

Metrics related to [CloudEvents](/nservicebus/cloudevents.md) track the following:

- Unwrapping attempt - number of attempts to unwrap a message
- Invalid messages received - number of messages that don't meet the specification requirements (e.g. they lack mandatory fields)
- Unexpected version received - number of messages that use unexpected specification version