---
title: Google Pub/Sub Basic Send/Reply Sample
summary: Sending a command and replying to it with the Google Pub/Sub transport, using the Pub/Sub emulator
reviewed: 2026-12-03
component: GooglePubSub
related:
- transports/google-pub-sub
- transports/google-pub-sub/configuration
- transports/google-pub-sub/topology
---

This sample shows two endpoints that exchange messages through the Google Pub/Sub transport:

- `Sender` sends a `PlaceOrder` command to `Receiver`.
- `Receiver` replies to `Sender` with an `OrderAccepted` message.

downloadbutton

## Prerequisites

The sample runs against the [Pub/Sub emulator](https://docs.cloud.google.com/pubsub/docs/emulator). It needs no Google Cloud project and no credentials.

The emulator runs in [Docker](https://www.docker.com/). Start it with the Docker Compose file in the sample folder:

```bash
docker compose up -d
```

The first start downloads the Google Cloud CLI image, which is larger than 1 GB. The emulator then listens on `localhost:8085`.

Both projects set the `PUBSUB_EMULATOR_HOST` environment variable to `localhost:8085` in `Properties/launchSettings.json`. Visual Studio, Rider, and `dotnet run` apply that file. When starting an endpoint in another way, set the variable first. Without it, the endpoint fails to start.

## Running the sample

1. Start the `Receiver` project. It creates its queue when it starts.
1. Start the `Sender` project.
1. Press <kbd>Enter</kbd> in the `Sender` console to send a `PlaceOrder` command.
1. The `Receiver` console shows `Received PlaceOrder`, followed by the order ID.
1. The `Sender` console shows `Received OrderAccepted`, followed by the same order ID.

Start `Receiver` before sending a message. Sending to a queue that does not exist throws an exception.

The emulator keeps topics and subscriptions in memory. After restarting the emulator, restart both endpoints so that they create their queues again.

To stop the emulator and remove its container:

```bash
docker compose down
```

## Code walk-through

### Transport configuration

Both endpoints configure the transport in the same way:

snippet: config

- `EmulatorDetection.EmulatorOnly` connects the endpoint to the address in `PUBSUB_EMULATOR_HOST`. See [emulator](/transports/google-pub-sub/configuration.md#emulator).
- `ProjectId` is required, and the emulator accepts any value.
- `EnableInstallers` creates the topics and subscriptions of the endpoint. The gcloud CLI cannot create them in the emulator.

### Sending the command

`Sender` sends the command to the queue of `Receiver`:

snippet: send

### Replying

The handler in `Receiver` replies to the endpoint that sent the command:

snippet: handler

### Handling the reply

snippet: reply-handler

## Topics and subscriptions

A [queue](/transports/google-pub-sub/topology.md#queues) is a topic and a subscription with the same ID. The endpoints create these queues:

- `Samples.GooglePubSub.Simple.Sender`
- `Samples.GooglePubSub.Simple.Receiver`
- `error`

The emulator has a REST API that lists them:

```bash
curl http://localhost:8085/v1/projects/nservicebus-samples/topics
curl http://localhost:8085/v1/projects/nservicebus-samples/subscriptions
```
