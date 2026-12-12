---
title: Transaction Support and Recoverability
summary: The transaction modes, retries, and message expiry of the Google Pub/Sub transport, and the limits Pub/Sub places on them
component: GooglePubSub
reviewed: 2026-12-03
related:
 - transports/transactions
 - nservicebus/recoverability
 - nservicebus/outbox
---

The transport supports the following [`TransportTransactionMode` levels](/transports/transactions.md):

- `ReceiveOnly` (default)
- `None`

Pub/Sub cannot acknowledge a received message and send messages in one atomic operation. The `SendsAtomicWithReceive` and `TransactionScope` modes are therefore not available, and selecting one of them throws an exception.

In both supported modes, the transport delivers each message at least once. An endpoint can process a message, and send its outgoing messages, more than once. In `ReceiveOnly` mode, enable the [Outbox](/nservicebus/outbox/) to deduplicate messages, or make every message handler idempotent. In `None` mode, make every message handler idempotent; the Outbox is not supported.

## Receive only

In `ReceiveOnly` mode, the transport acknowledges a message after the endpoint has processed it and sent its outgoing messages. Until then, the message stays in the subscription.

Pub/Sub delivers the message again when:

- Processing fails and the message is [retried](#retries).
- The endpoint stops or loses its connection before the acknowledgment reaches Pub/Sub.
- A handler runs longer than [`MaxAutoLeaseRenewalDuration`](configuration.md#long-running-handlers).

Pub/Sub can also deliver a message again after the endpoint has acknowledged it.

## Unreliable (transactions disabled)

In `None` mode, the transport receives and acknowledges messages in the same way as in `ReceiveOnly` mode. NServiceBus does not support retries in this mode. The endpoint fails to start unless immediate retries and delayed retries are both set to zero:

snippet: googlepubsub-transactions-none

A message that fails is moved to the error queue after the first attempt.

## Retries

[Immediate and delayed retries](/nservicebus/recoverability/) work with the following differences.

Each retry is a new delivery of the same message by Pub/Sub. A message that waits for a delayed retry stays in the subscription of the endpoint as an unacknowledged message.

Each endpoint instance counts the retries of a message in memory, for up to 1,000 failing messages at a time. The count starts again when another instance receives the message or when the instance restarts. An endpoint with several instances can therefore retry a message more often than configured.

A [dead-letter topic](topology.md#dead-letter-topics) on the subscription can reduce the number of retries a message gets.

### Delayed retries

Pub/Sub limits the delay of one delayed retry to 600 seconds. The longest delay of the default policy is the number of delayed retries multiplied by the time increase, and it must not exceed 600 seconds:

snippet: googlepubsub-delayed-retries

The default of three delayed retries with a time increase of 10 seconds is within the limit.

The transport enforces the limit as follows:

- When the configured number of retries multiplied by the time increase exceeds 600 seconds, the endpoint fails to start with an `InvalidOperationException`.
- When a [custom recoverability policy](/nservicebus/recoverability/custom-recoverability-policy.md) requests a delay longer than 600 seconds, the transport logs a warning and moves the message to the error queue.

A message that waits for a delayed retry counts toward the messages an endpoint instance [holds for its subscription](configuration.md#prefetching). When ten times the concurrency limit of messages wait for a delayed retry on one subscription, the instance receives no other messages from that subscription. It receives messages again when a waiting message is processed or moved to the error queue. During [automatic rate limiting](/nservicebus/recoverability/#automatic-rate-limiting), the concurrency limit is one, so ten waiting messages have this effect.

A delayed retry also needs enough [subscription retention](topology.md#subscription-retention). The time left before Pub/Sub discards the message must be longer than the delay plus 30 seconds. Otherwise, the transport logs a warning and moves the message to the error queue instead of delaying it. This prevents Pub/Sub from discarding the message while it waits.

### Retrying without a fixed limit

A [custom recoverability policy](/nservicebus/recoverability/custom-recoverability-policy.md) can keep retrying some failures without a fixed number of retries, for example until the message reaches a certain age. For such an endpoint:

- Do not configure a [dead-letter topic](topology.md#dead-letter-topics) on its subscriptions. Pub/Sub counts every retry as a delivery attempt and allows at most 100 attempts, so a dead-letter topic limits the retries. Without one, the recoverability policy decides when a message moves to the error queue.
- Keep each delay at or below 600 seconds, and retry more often for longer waits.
- Choose a [subscription retention](topology.md#subscription-retention) longer than the time a message can keep retrying. Retention counts from the time the message was first published.
- Base the limit on a header such as `NServiceBus.TimeSent`, not on the retry count. The count starts again when another instance receives the message or when the instance restarts.
- Expect delivery from the subscription to stop while ten times the concurrency limit of messages wait for a delayed retry, as described above.

## Delayed delivery

The transport does not support [delayed delivery](/nservicebus/messaging/delayed-delivery.md). The following operations throw a `NotSupportedException` when the message is sent:

- Sending a message with a delay or a delivery time, using `DelayDeliveryWith` or `DoNotDeliverBefore`
- Requesting a [saga timeout](/nservicebus/sagas/timeouts.md)

Delayed retries do not use delayed delivery and are [supported](#retries-delayed-retries).

To request delayed delivery support, describe the delays and storage your system needs on the [feature request](https://github.com/Particular/NServiceBus.Transport.GooglePubSub/issues/62).

## Time to be received

The transport supports [time to be received](/nservicebus/messaging/discard-old-messages.md). Pub/Sub does not expire individual messages, so the receiving endpoint enforces it.

When the endpoint receives a message, it compares the current time with the time Pub/Sub published the message. If the difference is greater than the time to be received, the endpoint discards the message without processing it. It writes a log entry at the information level that contains both times.

> [!WARNING]
> A discarded message is not processed and is not moved to the error queue.

This has the following effects:

- The endpoint measures the difference between its own clock and the Pub/Sub clock, and corrects the current time for it. The correction is accurate to about 1 second, and a difference of less than 1 second is not corrected. Do not use a time to be received of only a few seconds.
- The endpoint measures the difference while it receives messages. The first messages after the endpoint starts are checked against the clock of the receiving machine alone. When that clock is ahead of the Pub/Sub clock, those messages are discarded early. When it is behind, they are processed after they should have expired. Synchronize the clock of every machine that hosts an endpoint.
- The check runs on every delivery. A message that fails and is retried is discarded when its time to be received passes before a retry.
- An expired message stays in the subscription, and uses its storage, until an endpoint receives it and discards it.
- A message moved to the error queue, and an audited copy, do not keep the time to be received of the original message.

## Message headers

Pub/Sub carries message headers as message attributes, which have limits.

### Empty header values

The transport does not send a header whose value is empty or null. The receiving endpoint gets the message without that header.

Give a header that only marks a message a value that is not empty. Code that reads a header must handle a missing header in the same way as an empty value.

### Large headers

Pub/Sub accepts at most 100 attributes for each message, with a name of at most 256 bytes and a value of at most 1,024 bytes. When the headers of a message exceed one of these limits, the transport sends the headers that do not fit inside the message body. The receiving endpoint gets them as normal headers.

Headers that travel in the body count toward the Pub/Sub limit of 10 MB for each message. Sending a message whose body and headers together exceed that limit fails with an exception. Large header values, such as long exception stack traces on failed messages, therefore reduce the space available for the message body.

### Reading messages without NServiceBus

A consumer that reads a subscription without NServiceBus must check each message for the `NServiceBus.Transport.GooglePubSub.OverflowHeadersLength` attribute. When the attribute is present:

1. Read its value, a decimal number, as a length in bytes.
2. Parse that many bytes from the start of the message data as a UTF-8 JSON object. Each property is a header name with its string value.
3. Combine those headers with the other attributes, except `NServiceBus.Transport.GooglePubSub.OverflowHeadersLength`. When a header is in both, use the value from the JSON object.
4. Use the remaining bytes as the message body.

Without the attribute, the attributes are the headers and the message data is the body. The same header can be an attribute in one message and in the body of another, so do not rely on finding a header among the attributes.

When the transport cannot read a message, it moves the message to the error queue and renames the attribute to `NServiceBus.Transport.GooglePubSub.UnreadableOverflowHeadersLength`. The data of that copy still starts with the headers the transport could not read, and the attribute gives their length.

A message sent with a [time to be received](#time-to-be-received) also carries the `NServiceBus.Transport.GooglePubSub.TimeToBeReceived` attribute. The transport uses it to discard expired messages. Other consumers can ignore it.
