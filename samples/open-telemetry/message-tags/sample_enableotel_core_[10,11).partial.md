include: opentelemetry-sample-version-11-behavior

Without the switch, NServiceBus has the default behavior:

- The span names are different.
- The handler spans come from the `NServiceBus.Core` source.
