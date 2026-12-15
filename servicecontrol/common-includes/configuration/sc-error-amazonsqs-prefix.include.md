### LicensingComponent/AmazonSQS/Prefix

chip: Added in version 5.4.0

Report only on queues that begin with the specified prefix. This is commonly used when one AWS account must contain queues for multiple projects or multiple environments.

| Context | Name |
| --- | --- |
| **Environment variable** | `LICENSINGCOMPONENT_AMAZONSQS_PREFIX` |
| **App config key** | `LicensingComponent/AmazonSQS/Prefix` |

| Type | Default value |
| --- | --- |
| string | obtained from ServiceControl |
