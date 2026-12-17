In NServiceBus version 10 and above, OpenTelemetry is enabled by default.

This sample requires NServiceBus version 10.3 or above. It opts in to the [version 11 behavior](/nservicebus/operations/opentelemetry.md#traces-version-11-behavior-opt-in) of the OpenTelemetry instrumentation, which is the only behavior in NServiceBus version 11.

To opt in, set the `NServiceBus.Core.OpenTelemetry.UseV11Behavior` AppContext switch in one of the following ways:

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

Without the switch, NServiceBus emits spans with different names, and the handler spans come from the `NServiceBus.Core` source. It also emits its metrics from the `NServiceBus.Core.Pipeline.Incoming` meter, with different counters for processed messages.
