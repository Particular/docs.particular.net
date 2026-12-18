By default, NServiceBus version 10 starts a new trace when an endpoint receives a published event. NServiceBus version 11 continues the trace of the publisher by default. See [Published events continue the trace](/nservicebus/upgrades/10to11/#opentelemetry-published-events-continue-the-trace).

The `Publisher` endpoint in this sample uses the version 11 default:

snippet: jaeger-publish-trace-mode

As a result, the search shows one trace for each event:

![Jaeger search view with one trace for each published event](jaeger-search-view-core-10.png)

Select a trace to see the conversation flow between the `Publisher` endpoint and the `Subscriber` endpoint:

![Jaeger trace view of a published event and its reply](jaeger-trace-view-core-10.png)
