### Identifying the endpoint

An OpenTelemetry [resource](https://opentelemetry.io/docs/concepts/resources/) describes the process that produces telemetry. The resource applies to all metrics, traces, and logs from that process. The sample sets the endpoint name as the `service.name` resource attribute. It also sets a unique `service.instance.id` for each run:

snippet: opentelemetry-resource

NServiceBus does not add the endpoint name as a tag on its metrics. The service name is part of the resource, which the application sets when it configures the OpenTelemetry SDK. An endpoint name tag repeats the same value on every measurement. Metrics have the `nservicebus.queue` tag, which correlates each measurement with the queue that the endpoint receives from.

> [!NOTE]
> All code in the process shares the resource. As a result, the service name identifies the endpoint only when the process hosts one endpoint. When a process hosts more than one endpoint, use the `nservicebus.queue` tag to identify each endpoint.

When the endpoint runs as a project in [Aspire](/samples/hosting/aspire/), `AddProject` sets the `OTEL_SERVICE_NAME` environment variable to the project name. `ResourceBuilder.CreateDefault()` reads that variable, so it is not necessary to set the service name in code.
