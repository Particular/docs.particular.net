---
title: Running ServicePulse in containers
reviewed: 2026-08-07
component: ServicePulse
---

ServicePulse can be deployed on containers using the [`particular/servicepulse` image](https://hub.docker.com/r/particular/servicepulse).

> [!NOTE]
> [Integrated ServicePulse](/servicecontrol/servicecontrol-instances/integrated-servicepulse.md), enabled on the ServiceControl Error container, is recommended instead of a separate ServicePulse container, because it is upgraded with the Error instance. A separate container remains useful to front ServiceControl and a Monitoring instance on one address with its [reverse proxy](#reverse-proxy).

The container can be created as shown in this minimal example using `docker run`:

```shell
docker run -d --name servicepulse -p 9090:9090 \
    -e SERVICECONTROL_URL="http://servicecontrol:33333" \
    -e MONITORING_URL="http://servicecontrol-monitoring:33633" \
    particular/servicepulse:latest
```

include: platform-container-examples

## Reverse proxy

The ServicePulse container image includes a reverse proxy feature that allows ServicePulse to act as a single ingress/egress point for a system containing ServiceControl containers. This allows existing container hosting infrastructure to layer additional features onto the ServicePulse ingress point, such as SSL/TLS or authentication. It is enabled by default, but [it can be disabled](#settings-enable-reverse-proxy).

## Ports

`9090` is the canonical port exposed by ServicePulse within the container, though this port can be mapped to any desired external port.

## Volumes

ServicePulse is stateless and does not require any mounted volumes.

## Settings

The settings on this page are unique to the container deployment of ServicePulse.

### ServiceControl URL

The ServiceControl URL points to the ServiceControl (Error) instance URL. ServicePulse requests to `/api/*` will be proxied to this URL in order to fetch ServiceControl data used by ServicePulse.

| | |
|-|-|
| **Environment variable** | `SERVICECONTROL_URL` |
| **Type** | URL string |
| **Default** | `http://localhost:33333` |

### Monitoring URL

The Monitoring URL points to the ServiceControl Monitoring instance URL. ServicePulse requests to `/monitoring-api/*` will be proxied to this URL in order to fetch monitoring data used by ServicePulse.

| | |
|-|-|
| **Environment variable** | `MONITORING_URL` |
| **Type** | URL string |
| **Default** | `http://localhost:33633` |

### Monitoring URL array

chip[caution]: Deprecated

A JSON array of URLs to monitoring instances. Use the [Monitoring URL setting](#settings-monitoring-url) instead. When both are set, the Monitoring URL setting is used.

| | |
|-|-|
| **Environment variable** | `MONITORING_URLS` |
| **Type** | JSON Array of URLs |
| **Default** | `["http://localhost:33633"]` |

### Default route

The default page that should be displayed when visiting the ServicePulse site.

| | |
|-|-|
| **Environment variable** | `DEFAULT_ROUTE` |
| **Type** | string |
| **Default** | `/dashboard` |

### Show pending retries

Set to `true` to show details of pending retries.

| | |
|-|-|
| **Environment variable** | `SHOW_PENDING_RETRY` |
| **Type** | bool |
| **Default** | `false` |

### Enable reverse proxy

chip: Added in version 1.44.0

Controls whether the proxy that forwards requests to the ServiceControl and Monitoring instances is enabled or not. Set to `false` to disable.

| | |
|-|-|
| **Environment variable** | `ENABLE_REVERSE_PROXY` |
| **Type** | bool |
| **Default** | `true` |

### [Forward headers](/servicepulse/security/configuration/forward-headers.md)

These settings configure forward headers for reverse proxy scenarios. Refer to the [hosting and security guide](/servicepulse/security/hosting-guide.md) or [forward headers configuration examples](/servicepulse/security/configuration/forward-headers.md#configuration-examples) for additional information.

#### Forward headers enabled

chip: Added in version 2.5.0

Enable forward headers processing.

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_FORWARDEDHEADERS_ENABLED` |
| **Type** | bool |
| **Default** | `true` |

#### Trust all proxies

chip: Added in version 2.5.0

Trust all proxies. Auto-disabled if known proxies/networks are set.

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_FORWARDEDHEADERS_TRUSTALLPROXIES` |
| **Type** | bool |
| **Default** | `true` |

> [!WARNING]
> The default configuration (`TrustAllProxies = true`) is suitable for development and trusted container environments only. For production deployments accessible from untrusted networks, it's recommended to configure `KnownProxies` or `KnownNetworks` to restrict which sources can set forwarded headers. Failing to do so can allow attackers to spoof client IP addresses.

#### Known proxies

chip: Added in version 2.5.0

Comma-separated IP addresses of trusted proxies (e.g. `10.0.0.1,172.16.0.1`).

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_FORWARDEDHEADERS_KNOWNPROXIES` |
| **Type** | string |
| **Default** | (none) |

#### Known networks

chip: Added in version 2.5.0

Comma-separated CIDR networks (e.g. `10.0.0.0/8,172.16.0.0/12`).

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_FORWARDEDHEADERS_KNOWNNETWORKS` |
| **Type** | string |
| **Default** | (none) |

### [TLS](/servicepulse/security/configuration/tls.md)

These settings configure HTTPS. Refer to the [hosting and security guide](/servicepulse/security/hosting-guide.md) or [TLS configuration examples](/servicepulse/security/configuration/tls.md#configuration-examples) for additional information.

#### HTTPS enabled

chip: Added in version 2.5.0

Enable HTTPS with Kestrel.

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_HTTPS_ENABLED` |
| **Type** | bool |
| **Default** | `false` |

#### Certificate path

chip: Added in version 2.5.0

Path to the certificate file (.pfx).

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_HTTPS_CERTIFICATEPATH` |
| **Type** | string |
| **Default** | (none) |

#### Certificate password

chip: Added in version 2.5.0

Password for the certificate file.

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_HTTPS_CERTIFICATEPASSWORD` |
| **Type** | string |
| **Default** | (none) |

#### Redirect HTTP to HTTPS

chip: Added in version 2.5.0

Redirect HTTP requests to HTTPS.

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_HTTPS_REDIRECTHTTPTOHTTPS` |
| **Type** | bool |
| **Default** | `false` |

> [!NOTE]
> When running ServicePulse directly without a reverse proxy, the application only listens on a single protocol (HTTP or HTTPS). This setting is intended for use with a reverse proxy that handles both HTTP and HTTPS traffic.

#### HTTPS port

chip: Added in version 2.5.0

HTTPS port for redirect (required for reverse proxy scenarios).

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_HTTPS_PORT` |
| **Type** | int |
| **Default** | (none) |

#### Enable HSTS

chip: Added in version 2.5.0

Enable HTTP Strict Transport Security.

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_HTTPS_ENABLEHSTS` |
| **Type** | bool |
| **Default** | `false` |

> [!NOTE]
> Review the implications of [enabling HSTS](/servicepulse/security/configuration/tls.md#security-considerations-hsts) before doing so.

#### HSTS max age

chip: Added in version 2.5.0

HSTS max-age in seconds.

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_HTTPS_HSTSMAXAGESECONDS` |
| **Type** | int |
| **Default** | `31536000` (1 year) |

#### HSTS include subdomains

chip: Added in version 2.5.0

Include subdomains in HSTS policy.

| | |
|-|-|
| **Environment variable** | `SERVICEPULSE_HTTPS_HSTSINCLUDESUBDOMAINS` |
| **Type** | bool |
| **Default** | `false` |
