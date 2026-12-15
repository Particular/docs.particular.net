### LicensingComponent/ASB/ManagementUrl

chip: Added in version 5.4.0

The Azure ManagementUrl URL.

| Context | Name |
| --- | --- |
| **Environment variable** | `LICENSINGCOMPONENT_ASB_MANAGEMENTURL` |
| **App config key** | `LicensingComponent/ASB/ManagementUrl` |

| Type | Default value |
| --- | --- |
| string | https://management.azure.com/ |

This setting only needs to be configured if not using the public AzureCloud environment.
For other environments:

- AzureGermanCloud - https://management.microsoftazure.de/
- AzureUSGovernment - https://management.usgovcloudapi.net/
- AzureChinaCloud - https://management.chinacloudapi.cn/
