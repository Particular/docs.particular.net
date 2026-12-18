NServiceBus starts a new trace when an endpoint receives a published event. The new trace has a link to the publish span. As a result, the search shows two traces for each event:

- A trace with only the `publish event` span of the `Publisher` endpoint.
- A trace that starts at the `process message` span of the `Subscriber` endpoint.

![Jaeger search view with two traces for each published event](jaeger-search-view.png)

Select a trace that starts at the `Subscriber` endpoint to see the conversation flow between the `Subscriber` endpoint and the `Publisher` endpoint:

![Jaeger trace view of the trace that starts at the Subscriber endpoint](jaeger-trace-view.png)
