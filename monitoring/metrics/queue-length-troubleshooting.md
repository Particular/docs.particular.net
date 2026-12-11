---
title: Queue Length Metric Troubleshooting
summary: Guide to resolving issues with NServiceBus queue length metrics in ServicePulse
reviewed: 2026-12-08
related:
  - monitoring/metrics/definitions
---

If queue length metrics are not reported in `ServicePulse`, the following validation checks might help to find the root cause of the problem:

* Check that other metrics, such as Processing Time, are being reported. Otherwise follow setup steps described in performance monitoring setup [tutorial](/tutorials/monitoring-setup/).
* When running the MSMQ transport, check if endpoints being monitored have the MSMQ queue length [reporter](/monitoring/metrics/msmq-queue-length.md) installed.
* Check that endpoints monitored are using service control monitoring [plugin](/monitoring/metrics/install-plugin.md) compatible with the monitoring instance.
* On [Google Pub/Sub](/servicecontrol/transports.md#google-pubsub), ServicePulse shows no queue length by design. See [Cloud Monitoring](https://docs.cloud.google.com/pubsub/docs/monitoring) for the backlog of each subscription.

> [!NOTE]
> `NServiceBus.Metrics.ServiceControl` versions 1.0.0-1.2.1 and 2.0.0-2.0.1 were using an **experimental queue length metrics feature** that has been removed in the newer versions. `ServiceControl` monitoring instance does not support the estimated queue length metrics starting from version 1.48.0. Both the plugins and the monitoring instance must be running compatible versions for the queue length metric to be reported.
