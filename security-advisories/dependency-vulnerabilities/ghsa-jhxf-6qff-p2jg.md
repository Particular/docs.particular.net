---
title: "Security Advisory ID: GHSA-jhxf-6qff-p2jg"
summary: "Microsoft Security Advisory CVE-2026-128145 - .NET Denial of Service Vulnerability"
reviewed: "2026-12-21"
---

This advisory discloses a security vulnerability. Patches have been released for impacted components. 

The patches update dependencies to address references to "Microsoft Security Advisory CVE-2026-128145 - .NET Denial of Service Vulnerability" security advisory ([GHSA-jhxf-6qff-p2jg](https://github.com/advisories/ghsa-jhxf-6qff-p2jg)).

### Patch releases

| Component | Version | Where to get it |
| --------- | ------- | --------------- |
|ServiceControl|6.22.7|[The Download Page](https://particular.net/downloads)|
|Particular.ServiceControl.Management|6.22.7|Update-Module -Name Particular.ServiceControl.Management -RequiredVersion 6.22.7|
|servicecontrol|6.22.7|[Docker Hub](https://hub.docker.com/r/particular/servicecontrol) or `docker pull particular/servicecontrol:6.22.7`|
|servicecontrol-audit|6.22.7|[Docker Hub](https://hub.docker.com/r/particular/servicecontrol-audit) or `docker pull particular/servicecontrol-audit:6.22.7`|
|servicecontrol-monitoring|6.22.7|[Docker Hub](https://hub.docker.com/r/particular/servicecontrol-monitoring) or `docker pull particular/servicecontrol-monitoring:6.22.7`|
|servicecontrol-ravendb|6.22.7|[Docker Hub](https://hub.docker.com/r/particular/servicecontrol-ravendb) or `docker pull particular/servicecontrol-ravendb:6.22.7`|
|ServiceControl|7.1.0|[The Download Page](https://particular.net/downloads)|
|Particular.ServiceControl.Management|7.1.0|Update-Module -Name Particular.ServiceControl.Management -RequiredVersion 7.1.0|
|servicecontrol|7.1.0|[Docker Hub](https://hub.docker.com/r/particular/servicecontrol) or `docker pull particular/servicecontrol:6.22.7`|
|servicecontrol-audit|7.1.0|[Docker Hub](https://hub.docker.com/r/particular/servicecontrol-audit) or `docker pull particular/servicecontrol-audit:7.1.0`|
|servicecontrol-monitoring|7.1.0|[Docker Hub](https://hub.docker.com/r/particular/servicecontrol-monitoring) or `docker pull particular/servicecontrol-monitoring:7.1.0`|
|servicecontrol-ravendb|7.1.0|[Docker Hub](https://hub.docker.com/r/particular/servicecontrol-ravendb) or `docker pull particular/servicecontrol-ravendb:7.1.0`|
|ServicePulse|2.15.0|[The Download Page](https://particular.net/downloads)|
|servicepulse|2.15.0|[Docker Hub](https://hub.docker.com/r/particular/servicepulse) or `docker pull particular/servicepulse:2.15.0`|

### How to know if you are affected

You are affected if you are using previous versions of any of these components, but this doesn't necessarily mean you are vulnerable.

### Symptoms

For NuGet packages your projects have the setting `NuGetAuditMode` set to `all` and see transitive dependency warnings at build time that mention Particular packages.

Other components of the platform will not have any symptoms.

### When to upgrade

You should upgrade immediately if you are affected. Otherwise, you should upgrade during your next maintenance window.
