---
title: Hosting
summary: Describes the various approaches to endpoint hosting
component: Core
reviewed: 2026-05-23
redirects:
- nservicebus/hosting/self-hosting
- nservicebus/hosting/self-hosting-v4.x
- nservicebus/hosting/service-fabric-hosting
---

An **endpoint** is the logical message-processing unit in NServiceBus—defined by its name, message handlers, sagas, and transport or persistence configuration. **Hosting** is the .NET process and runtime environment that starts the endpoint, manages its lifecycle, provides shared services like logging and dependency injection, and keeps it running.

Because NServiceBus runs as a .NET library rather than a standalone server, you can host an endpoint inside almost any .NET process.

> New to endpoints and instances? Read [Endpoints and endpoint instances](/nservicebus/endpoints) first to see how logical endpoints map to running processes before choosing a hosting setup.

---

## Integrating with .NET Application Hosting

This is how your application code registers the endpoint and hooks into .NET startup, shutdown, dependency injection, and logging:

partial: generic-host

partial: self-hosting

---

## Choosing a Runtime Environment

Once your .NET application hosts the endpoint, choose the runtime environment that fits how you deploy and operate the process:

| Runtime Environment | Best Fit | What It Provides |
| :--- | :--- | :--- |
| **Background Worker / OS Service** ([Windows Service](/nservicebus/hosting/windows-service.md), Linux `systemd`, or [Azure WebJob](/samples/azure/webjob-host/)) | Continuous, non-HTTP background processing | Long-lived process execution and OS-level service lifecycle management |
| **Container** ([Docker](/nservicebus/hosting/docker-host/), Kubernetes, container apps) | Portable, self-contained deployments | Packaged runtime and dependencies with orchestrator health and restart management |
| **Web Application** (ASP.NET /[web apps](/nservicebus/hosting/web-application.md)) | Web apps sending messages or handling lightweight work | Co-hosting alongside HTTP requests (requires care around scaling and process lifetime) |
| **Serverless** ([Azure Functions](/nservicebus/hosting/azure/functions/), [AWS Lambda](/nservicebus/hosting/aws-lambda-simple-queue-service/) | Event-driven or bursty workloads | Platform-managed execution and scaling to zero without a continuously running host process. |

For more detailed infomration read [selecting a host](/nservicebus/hosting/selecting.md)

---

## Environment Requirements and Gotchas

Before deploying a hosted NServiceBus endpoint, verify that the host process and build pipeline meet these runtime constraints:

* **Log file write access:** The endpoint process needs write access to write log files at their [configured or default location](/nservicebus/logging/).
* **Startup diagnostics write access:** The endpoint process needs write access to write the [startup diagnostics](/nservicebus/hosting/startup-diagnostics.md) file.
* **No ILMerging of `NServiceBus*` assemblies:** Do not ILMerge `NServiceBus*` assemblies. NServiceBus makes assumptions about aspects such as assembly names.
* **Elevated permissions only when needed:** If running installers to create or configure resources such as queues, tables, or directories, restrict elevated permissions to initial setup or deployment rather than routine production runtime.

| Check | What to Verify | Why It Matters |
| :--- | :--- | :--- |
| **Log directory permissions** | Service or container user can write log files | Prevents startup or runtime [logging](/nservicebus/logging/) failures |
| **Startup diagnostics permissions** | Endpoint process can write the [startup diagnostics](/nservicebus/hosting/startup-diagnostics.md) file | Preserves startup diagnostic output for troubleshooting |
| **Assembly packaging** | `NServiceBus*` assemblies are not ILMerged | Avoids breaking assumptions based on assembly names |
| **Privilege scope** | Installers are not left running routinely with elevated rights | Follows least-privilege operations and avoids extra startup work |

---
