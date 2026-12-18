```text
info: MyMessageHandler[0]
      Received message #2
LogRecord.Timestamp:               2026-12-18T10:04:15.2006324Z
LogRecord.ObservedTimestamp:       2026-12-18T10:04:15.2006324Z
LogRecord.TraceId:                 da9e0f7924b3bdb3a4d766d9a34590ac
LogRecord.SpanId:                  83032079d54c81e7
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
[Scope.0]:SpanId: 83032079d54c81e7
[Scope.0]:TraceId: da9e0f7924b3bdb3a4d766d9a34590ac
[Scope.0]:ParentId: a8c529af816dac0c
Instrumentation scope (Logger):
    Name: MyMessageHandler

Resource associated with LogRecord:
service.name: Samples.OpenTelemetry.MyEndpoint
service.instance.id: 77781f42-0e49-4731-99dd-c3cad18eba14
telemetry.sdk.name: opentelemetry
telemetry.sdk.language: dotnet
telemetry.sdk.version: 1.22.0
Schema URL: https://opentelemetry.io/schemas/1.45.0
```
