---
title: SagaAudit Plugin
summary: For visualizing and debugging sagas with ServicePulse
component: SagaAudit
versions: 'SagaAudit:*'
reviewed: 2026-12-01
redirects:
 - servicecontrol/plugins/saga-audit
---

> [!NOTE]
> This plugin can be enabled and configured with the [ServicePlatform Connector plugin](/platform/connecting.md) or by enabling message auditing at the endpoint level
> `endpointConfiguration.AuditProcessedMessagesTo("audit");
`

> [!WARNING]
> This plugin will result in an increase in the load placed on ServiceControl and the endpoint it is installed in. Make sure the environment is prepared for the increased load. Consider [scaling out audit processing](/servicecontrol/servicecontrol-instances/remotes.md) if necessary.

The SagaAudit plugin enables the Saga View feature in [ServicePulse](/servicepulse/message-details.md#messages-with-audited-conversation-data-saga-diagram).

![Saga Diagram View in ServicePulse](/servicepulse/images/saga-diagram-overview.png 'width=800')

It is built specifically to help developers verify saga logic during development. It does this by capturing saga message behavior and changes in saga data/state as the saga is being processed. It then sends this information to a ServiceControl instance set up in the development environment. The information is available in the *Saga* view in ServicePulse.


> [!NOTE]
> Saga audit messages are only sent to ServiceControl when a message is processed successfully.


## Implementation

The SagaAudit plugin captures the following information:

 * The incoming messages (including timeouts) that initiate change in the saga
 * The outgoing messages that the saga sends
 * A snapshot of the current saga state

```mermaid
graph LR
subgraph Endpoint
Auditing
SagaAudit[Saga Audit]
end

SagaAudit -- Saga Change<br>Audit Data --> AuditQ[audit<br>queue]

Auditing -- Message<br>Audit Data --> AuditQ[audit<br>queue]

AuditQ --> ServiceControl
```

> [!NOTE]
> In versions of ServiceControl before 4.13.0, saga state change data could only be processed via the `ServiceControl Queue` (the input queue of the main ServiceControl instance). Starting with version 4.13.0, the saga state change data should be processed by the ServiceControl audit instance via the `audit` queue.

ServiceControl stores all this information. SagaAudit sends the saga state snapshot to ServiceControl in a separate message.


## Impact on ServiceControl performance

This plugin results in an increase in load in several areas:

 1. Endpoint load to capture the required information
 1. Network load due to the extra information sent to ServiceControl
 1. ServiceControl load in the areas of ingestion, correlation and data cleanup

The increase in load is proportional to the size of the saga data multiplied by the number of messages the saga receives. Since both these variables depend on the specific saga implementation, it is impossible to give accurate predictions on the impact of this load in a production system. In versions of ServiceControl before 4.13.0, do not run the SagaAudit plugin in production environments due to the increased load on the main ServiceControl instance. With version 4.13.0, audit instances can process saga state change information from the SagaAudit plugin. If the additional load from the SagaAudit plugin is too big for a single audit instance to handle, consider [scaling out ServiceControl audit processing](/servicecontrol/servicecontrol-instances/remotes.md).

## Configuration

The SagaAudit plugin is enabled via:

snippet: SagaAuditNew_Enable

## Custom serialization

SagaAudit serializes saga state to JSON. For most endpoints, use the default serialization without passing custom options or a custom serialization method.

To supply a custom dictionary of string values instead, pass a custom serialization method:

snippet: SagaAuditNew_CustomSerialization

partial: source-generated-serialization
