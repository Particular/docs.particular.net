NServiceBus version 10 and above enables OpenTelemetry by default.

This sample requires NServiceBus version 10.3 and above. The sample enables the [version 11 behavior](/nservicebus/operations/opentelemetry.md#traces-version-11-behavior-opt-in) of the OpenTelemetry instrumentation. NServiceBus version 11 has only this behavior.

To enable the version 11 behavior, set the `NServiceBus.Core.OpenTelemetry.UseV11Behavior` AppContext switch in one of these ways:

- **In the project file.** The sample uses this option. Its `Directory.Build.props` file sets the switch for all projects:

  ```xml
  <ItemGroup>
    <RuntimeHostConfigurationOption Include="NServiceBus.Core.OpenTelemetry.UseV11Behavior" Value="true" />
  </ItemGroup>
  ```

- **In code.** Set the switch before the endpoint starts, for example in the first statement of `Program.cs`:

  ```csharp
  AppContext.SetSwitch("NServiceBus.Core.OpenTelemetry.UseV11Behavior", true);
  ```

Without the switch, NServiceBus has the default behavior:

- The span names are different.
- The handler spans come from the `NServiceBus.Core` source.
- The metrics come from the `NServiceBus.Core.Pipeline.Incoming` meter.
- The counters for processed messages are different.
