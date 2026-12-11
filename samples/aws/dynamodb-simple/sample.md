---
title: Simple DynamoDB Persistence Usage
summary: Store saga data in Amazon DynamoDB using NServiceBus DynamoDB persistence and a local DynamoDB instance
reviewed: 2026-11-30
component: DynamoDB
related:
 - nservicebus/sagas
 - persistence/dynamodb
redirects:
- samples/dynamodb/simple
---

This sample shows a client/server scenario in which the server uses [DynamoDB persistence](/persistence/dynamodb/) to store saga data.

## Prerequisites

This sample uses a [DynamoDB local instance](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/DynamoDBLocal.html) at `http://localhost:8000` by default. See the [AWS guidance on deploying DynamoDB local](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/DynamoDBLocal.DownloadingAndRunning.html#docker).

Alternatively, with Docker installed locally, run the following command in the solution directory:

```bash
docker compose up -d
```

The container keeps the data in memory only, so the data is lost when the container is removed.

## Projects

### Client

- Sends the `StartOrder` message to `Server`.
- Receives and handles the `OrderCompleted` event.

### Server

- Receives the `StartOrder` message and starts an `OrderSaga`.
- `OrderSaga` sends a `ShipOrder` message to the endpoint itself and requests a `CompleteOrder` timeout that contains the order description.
- `OrderSaga` publishes an `OrderCompleted` event and completes when the `CompleteOrder` timeout fires.

### SharedMessages

Contains the shared message contracts used by all endpoints.

## Persistence config

The `Server` endpoint uses DynamoDB persistence and stores saga data in a shared table named `Samples.DynamoDB.Simple`. With [installers](/nservicebus/operations/installers.md) enabled, the endpoint creates the table at startup if it does not exist. The `AmazonDynamoDBClient` connects to DynamoDB local with placeholder credentials.

snippet: DynamoDBConfig

## Order saga data

snippet: sagadata

## Order saga

snippet: thesaga
