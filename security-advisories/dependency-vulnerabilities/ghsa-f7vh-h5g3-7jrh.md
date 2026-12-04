---
title: "Security Advisory ID: GHSA-f7vh-h5g3-7jrh"
summary: "Microsoft Security Advisory CVE-2026-120006 - Aspire Elevation of Privilege Vulnerability"
reviewed: "2026-12-04"
---

This advisory discloses a security vulnerability. Patches have been released for impacted components. 

The patches update dependencies to address references to "Microsoft Security Advisory CVE-2026-120006 - Aspire Elevation of Privilege Vulnerability" security advisory ([GHSA-f7vh-h5g3-7jrh](https://github.com/advisories/ghsa-f7vh-h5g3-7jrh)).

### Patch releases

| Component | Version | Where to get it |
| --------- | ------- | --------------- |
|Particular.Aspire.Hosting.ServicePlatform|1.1.2|[NuGet](https://www.nuget.org/packages/Particular.Aspire.Hosting.ServicePlatform/1.1.2)|


### How to know if you are affected

You are affected if you are using previous versions of any of these components, but this doesn't necessarily mean you are vulnerable.

### Symptoms

For NuGet packages your projects have the setting `NuGetAuditMode` set to `all` and see transitive dependency warnings at build time that mention Particular packages.

Other components of the platform will not have any symptoms.

### When to upgrade

You should upgrade immediately if you are affected. Otherwise, you should upgrade during your next maintenance window.
