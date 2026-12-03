### Receive and peek anchoring

Starting with SQL Server transport version 9.3.0, receive and peek anchoring are enabled by default. In earlier versions, competing receivers repeatedly searched from the head, passing rows that other receivers had deleted or still held locked.

While the queue stays busy, each receiver uses its own position in the queue index as the starting point for receives and peeks. This avoids repeatedly scanning the head of the queue. A *sweep* temporarily searches from an earlier position to recover rows that became available behind the anchor, such as after a late commit or a rollback. Sweeps can follow a local rollback or a peek that finds an earlier row. A periodic head sweep also checks from the beginning of the queue.

`QueuePeekerOptions.HeadSweepInterval` defaults to five seconds. The transport raises values below one second to one second. A periodic sweep starts when the receive loop next gets a processing slot after the interval has elapsed. The interval is not a maximum wait for a row behind the anchor.

To use a different head sweep interval, set it on the transport:

snippet: sqlserver-head-sweep-interval

To temporarily restore head-of-queue behavior for troubleshooting, set the following AppContext switch before starting the endpoint. It disables both receive and peek anchoring and logs a warning at startup.

snippet: sqlserver-disable-anchoring-switch

Alternatively, set the switch in the application's project file:

snippet: sqlserver-disable-anchoring-msbuild

To verify the switch took effect, check that `Receiving.Anchoring` is `false` in the endpoint's startup diagnostics.
