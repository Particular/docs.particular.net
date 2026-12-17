```text
Activity.TraceId:            964b320925ab08cd2134c02d0abe920d
Activity.SpanId:             066fce94c5438add
Activity.TraceFlags:         Recorded
Activity.ParentSpanId:       e595cc6a4d9b0768
Activity.DisplayName:        MyMessageHandler
Activity.Kind:               Internal
Activity.StartTime:          2022-06-28T09:02:34.5322602Z
Activity.Duration:           00:00:00.0017675
Activity.Tags:
    nservicebus.handler.handler_type: MyMessageHandler
Instrumentation scope (ActivitySource):
    Name: NServiceBus.Core.Handler
    Version: 1.0.0
Resource associated with Activity:
    service.name: Samples.OpenTelemetry.MyEndpoint
    service.instance.id: 93d66e53-7537-4e21-99f9-e62b579b5fa3
    telemetry.sdk.name: opentelemetry
    telemetry.sdk.language: dotnet
    telemetry.sdk.version: 1.15.3
```

The handler span comes from the `NServiceBus.Core.Handler` source. The span of a handler that completes without an error has no status code.
