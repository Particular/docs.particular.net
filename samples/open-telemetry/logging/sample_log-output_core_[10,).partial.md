```text
info: MyMessageHandler[0]
      Received message #2
LogRecord.Timestamp:               2026-12-18T10:04:01.0339801Z
LogRecord.ObservedTimestamp:       2026-12-18T10:04:01.0339801Z
LogRecord.TraceId:                 a4835c96bb881ead0cc767fae4925004
LogRecord.SpanId:                  775483ce3763ff84
LogRecord.TraceFlags:              Recorded, RandomTraceId
LogRecord.CategoryName:            MyMessageHandler
LogRecord.Severity:                Info
LogRecord.SeverityText:            Information
LogRecord.FormattedMessage:        Received message #2
LogRecord.Body:                    Received message #{Number}
LogRecord.Attributes (Key:Value):
    Number: 2
    OriginalFormat (a.k.a Body): Received message #{Number}
LogRecord.ScopeValues (Key:Value):
[Scope.0]:SpanId: 775483ce3763ff84
[Scope.0]:TraceId: a4835c96bb881ead0cc767fae4925004
[Scope.0]:ParentId: 3eade441e9dd7739
[Scope.1]:Endpoint: Samples.OpenTelemetry.MyEndpoint
Instrumentation scope (Logger):
    Name: MyMessageHandler

Resource associated with LogRecord:
service.name: Samples.OpenTelemetry.MyEndpoint
service.instance.id: 951ce321-7a68-4fc8-a49e-f1f7971787e7
telemetry.sdk.name: opentelemetry
telemetry.sdk.language: dotnet
telemetry.sdk.version: 1.22.0
Schema URL: https://opentelemetry.io/schemas/1.45.0
```
