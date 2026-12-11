---
title: Particular Platform in Aspire
summary: Minimal orchestrating the Particular Platform via Aspire
component: AspireHostPlatform
reviewed: 2026-05-07
---

[Aspire](https://aspire.dev/) is a stack for developing distributed applications provided by Microsoft.

This sample shows an Aspire AppHost project that orchestrates multiple NServiceBus endpoints, making use of the learning transport.

If you're missing certain capabilities to use Aspire with NServiceBus, [share them and help shape the future of the platform](/shape-the-future/aspire.md).

## Running the sample

Install the [Aspire CLI and .NET SDK](/platform/aspire/#prerequisites) before building or running the sample.

1. Run the AspireDemo.AppHost project
2. Open the Aspire dashboard
3. Review the metrics, traces, and structured log entries of each of the resources
4. Open ServicePulse from the link in the Aspire dashboard to see the audit and health of the running endpoints

> [!NOTE]
> This sample requires [Docker](https://www.docker.com/) to run. Ensure the predefined container ports are free and available.

## Code walkthrough

### AspireDemo.AppHost

The [Aspire orchestration project](https://aspire.dev/get-started/app-host/?lang=csharp) defines multiple resources and the relationships between them:

- A Particular platform resource named `particular`, which includes:
  - A RavenDB container for the ServiceControl data
  - Default ServiceControl error, audit and monitoring instances
  - ServicePulse
  - Learning transport
- Two projects, each of which is an NServiceBus endpoint. Both of these projects reference the `particular` resource to access the transport connection string.
  - `clientUi`: simulates a client application sending messages to the system periodically
  - `sales`: processes messages and simulates transient failures

#### Platform configuration

`AddParticularPlatform` registers the Particular Platform as a resource named `particular`. `AddStorageRavenDB` adds a [RavenDB](/servicecontrol/storage/ravendb/) container for the ServiceControl data. `AddDefaultComponents` registers the remaining platform components using their default configuration: the ServiceControl error, audit, and monitoring instances, ServicePulse, and the Learning transport.

snippet: platform-config

#### Endpoints

Each NServiceBus endpoint is added as an Aspire project and linked to the platform with `WithParticularPlatform`. This wires the endpoint to the platform's transport connection string. The `ClientUI` endpoint additionally uses `WaitFor(sales)` so that the `Sales` endpoint exists before it starts sending messages to it.

snippet: endpoints

### AspireDemo.ServiceDefaults

The [Aspire service defaults](https://aspire.dev/get-started/csharp-service-defaults/) project provides extension methods to configure application hosts in a standardized way. This project is referenced by all of the NServiceBus endpoint projects.

The OpenTelemetry configuration has been updated to include NServiceBus metrics and traces.

snippet: add-nsb-otel

Each endpoint project configures the learning transport:

snippet: transport-config

Finally, each endpoint enables NServiceBus installers. Every time the application host is run, the transport is recreated and will not contain the queues needed for the endpoints to run. Enabling installers allows NServiceBus to set up the assets that it needs at runtime.

snippet: enable-installers

### Endpoint projects

Each of the endpoint projects contain the same code to create an application host, apply the configuration from the ServiceDefaults project on the NServiceBus endpoint.

snippet: endpoint-config

To demonstrate the platform's error handling, the `Sales` endpoint's handler throws an exception for a random subset of the messages it receives:

snippet: random-error

Failed messages are moved to the error queue, where they can be inspected and retried from ServicePulse.

