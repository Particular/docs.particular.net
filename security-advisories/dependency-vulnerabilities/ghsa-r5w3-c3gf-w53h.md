---
title: "Security Advisory ID: GHSA-r5w3-c3gf-w53h"
summary: "YamlDotNet: recursive node hashing can cause stack exhaustion"
reviewed: "2026-12-24"
---

This advisory discloses a security vulnerability. Patches have been released for impacted components. 

The patches update dependencies to address references to "YamlDotNet: recursive node hashing can cause stack exhaustion" security advisory ([GHSA-r5w3-c3gf-w53h](https://github.com/advisories/ghsa-r5w3-c3gf-w53h)).

### Patch releases

| Component | Version | Where to get it |
| --------- | ------- | --------------- |
|Particular.Aspire.Hosting.ServicePlatform|1.1.3|[NuGet](https://www.nuget.org/packages/Particular.Aspire.Hosting.ServicePlatform/1.1.3)|
|Particular.Aspire.Hosting.ServicePlatform|1.2.1|[NuGet](https://www.nuget.org/packages/Particular.Aspire.Hosting.ServicePlatform/1.2.1)|
|Particular.Aspire.Hosting.ServicePlatform|1.3.2|[NuGet](https://www.nuget.org/packages/Particular.Aspire.Hosting.ServicePlatform/1.3.2)|


### How to know if you are affected

You are affected if you are using previous versions of any of these components, but this doesn't necessarily mean you are vulnerable.

### Symptoms

For NuGet packages your projects have the setting `NuGetAuditMode` set to `all` and see transitive dependency warnings at build time that mention Particular packages.

Other components of the platform will not have any symptoms.

### When to upgrade

You should upgrade immediately if you are affected. Otherwise, you should upgrade during your next maintenance window.
