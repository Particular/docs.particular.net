### ServiceControl/RavenDBLogLevel

chip[warning]: Applies only to RavenDB storage

Controls the LogLevel of the RavenDB logs. See [Logging](/servicecontrol/logging.md).

| Context | Name |
| --- | --- |
| **Environment variable** | `SERVICECONTROL_RAVENDBLOGLEVEL` |
| **App config key** | `ServiceControl/RavenDBLogLevel` |
| **SCMU field** | N/A |

| Type | Default value |
| --- | --- |
| string | `Operations` |

Valid settings are: `None`, `Information`, `Operations`.
