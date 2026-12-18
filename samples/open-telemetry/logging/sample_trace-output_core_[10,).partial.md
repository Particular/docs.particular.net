```text
Activity.TraceId:            a4835c96bb881ead0cc767fae4925004
Activity.SpanId:             775483ce3763ff84
Activity.TraceFlags:         Recorded, RandomTraceId
Activity.ParentSpanId:       3eade441e9dd7739
Activity.DisplayName:        MyMessageHandler
Activity.Kind:               Internal
Activity.StartTime:          2026-12-18T10:04:01.0339413Z
Activity.Duration:           00:00:00.0001627
Activity.Tags:
    nservicebus.handler.handler_type: MyMessageHandler
Instrumentation scope (ActivitySource):
    Name: NServiceBus.Core.Handler
    Version: 1.0.0
Resource associated with Activity:
    service.name: Samples.OpenTelemetry.MyEndpoint
    service.instance.id: 951ce321-7a68-4fc8-a49e-f1f7971787e7
    telemetry.sdk.name: opentelemetry
    telemetry.sdk.language: dotnet
    telemetry.sdk.version: 1.22.0
    Schema URL: https://opentelemetry.io/schemas/1.45.0
```

The handler span comes from the `NServiceBus.Core.Handler` source. The span of a handler that completes without an error has no status code.
