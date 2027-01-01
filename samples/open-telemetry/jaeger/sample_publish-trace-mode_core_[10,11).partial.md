### Trace of a published event

By default, NServiceBus version 10 starts a new trace when an endpoint receives a published event. NServiceBus version 11 continues the trace of the publisher by default. See [Published events continue the trace](/nservicebus/upgrades/10to11/#opentelemetry-published-events-continue-the-trace).

The `Publisher` endpoint in this sample uses the version 11 default. As a result, one trace contains the event and its reply:

snippet: jaeger-publish-trace-mode
