---
title: DynamoDB persistence with transactions
summary: Use DynamoDB persistence to commit saga changes and outbox records atomically and include application data in the same transaction.
reviewed: 2026-11-30
component: DynamoDB
related:
 - nservicebus/sagas
redirects:
- samples/dynamodb/transactions
---

This sample uses DynamoDB persistence to commit saga changes and outbox records atomically. It also shows how to write application data in the same transaction as the outbox record for the message being handled.

## Prerequisites

The sample connects to [DynamoDB Local](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/DynamoDBLocal.html) at `http://localhost:8000` using dummy credentials. It does not need an AWS account. With Docker Compose installed, download and extract the sample, then run this command from the directory containing `DynamoDB.sln`:

```bash
docker compose up -d
```

To run DynamoDB Local without Docker, follow the [AWS setup instructions](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/DynamoDBLocal.DownloadingAndRunning.html) and use the default port, `8000`.

## Run the sample

From the solution directory, run the server and client in separate terminals:

```bash
dotnet run --project Server
```

```bash
dotnet run --project Client
```

If either project prompts you to press a key to start, do so. Once the server reports that it has started, press **S** in the client. The server starts the order saga, handles the shipping command, and completes the saga when its five-second timeout fires. The client logs `Received OrderCompleted for OrderId` with the same order ID it sent.

## Inspect the records

Use [NoSQL Workbench for DynamoDB](https://docs.aws.amazon.com/amazondynamodb/latest/developerguide/workbench.html) to connect to DynamoDB Local on port `8000` and open the `Samples.DynamoDB.Transactions` table. To see the saga item, open the table before sending an order, then scan before the five-second timeout. The screenshot shows the records after the shipping command ran and before the saga completed:

- The saga item has `SAGA#` prefixes in its partition key (`PK`) and sort key (`SK`).
- The outbox metadata items have `OUTBOX#` in `PK` and `OUTBOX#METADATA#` in `SK`.
- The `OrderShippingInformation` item uses the same shipping record ID in `PK` and `SK`.

![DynamoDB Local table with one shipping item, one saga item, and three outbox metadata items](nosql-workbench.png)

Scan again after the client receives `OrderCompleted`. The saga item is gone, but the shipping item remains and there is an additional outbox metadata item for the timeout.

When finished, stop both projects and run `docker compose down` if you started DynamoDB Local with Docker. The container stores its data in memory, so stopping it discards the records.

## Projects

### Client

- Sends `StartOrder` to the server.
- Handles the `OrderCompleted` event.

### Server projects

- `OrderSaga` handles `StartOrder`, sends a local `ShipOrder` command, and requests a `CompleteOrder` timeout.
- `ShipOrderHandler` writes `OrderShippingInformation` and publishes `OrderShipped`. `OrderSaga` logs the shipping date.
- When the timeout fires, `OrderSaga` marks itself complete and publishes `OrderCompleted`.

### SharedMessages

Contains the shared message contracts used by all endpoints.

## Persistence config

Configure the endpoint to use DynamoDB Persistence.

snippet: DynamoDBConfig

`ShipOrderHandler` adds the `OrderShippingInformation` write to the [synchronized storage session](/persistence/dynamodb/transactions.md). The write commits in the same DynamoDB transaction as the outbox record for `ShipOrder`.

snippet: DynamoDBStorageSession

## Order saga data

snippet: sagadata

## Order saga

snippet: thesaga
