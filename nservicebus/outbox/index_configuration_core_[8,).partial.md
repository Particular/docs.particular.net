
> [!NOTE]
> When using the outbox, the [transport transaction level must be explicitly set to `ReceiveOnly`](/transports/transactions.md#transaction-modes-transport-transaction-receive-only). This ensures that messages dispatched via the outbox cannot be rolled back by the transport after the changes have been persisted to the outbox storage.
