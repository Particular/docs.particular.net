include: opentelemetry-sample-version-11-behavior

Without the switch, NServiceBus has the default behavior:

- The metrics come from the `NServiceBus.Core.Pipeline.Incoming` meter.
- The counters for processed messages are different.
