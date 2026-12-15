---
title: Error instance migration reference
summary: What the RavenDB to SQL migration of a ServiceControl Error instance copies, and the options, exit codes, and logs of the migration command
reviewed: 2026-12-10
component: ServiceControl
related:
  - servicecontrol/migrations/ravendb-to-sql/error-instances
  - servicecontrol/migrations/ravendb-to-sql/error-instances-troubleshooting
---

This article is the reference for [migrating an Error instance from RavenDB to SQL storage](error-instances.md). To resolve problems during the migration, see [troubleshooting the Error instance migration](error-instances-troubleshooting.md).

## What is copied

The migration copies the data in categories. Required categories are copied by `--start-data-migration` while the instance is stopped. Optional categories are copied in the background after the instance has started on SQL storage.

| Category | Kind | Notes |
| --- | --- | --- |
| Recent and retried failed messages, with bodies | Required | Every failed message that changed in the hour before the newest unresolved failure or later, in any status, every message with a retry in progress, and every message that holds a retry claim, whatever its age |
| Message redirects | Required | |
| Known endpoints | Required | Including whether each endpoint is monitored |
| Endpoint settings | Required | |
| Notification settings | Required | |
| License trial end date | Required | |
| Licensing endpoint records and throughput history | Required | |
| Retry operations | Required | Unacknowledged and historic retry operations |
| Licensing report masks | Required | |
| Uploaded licensed endpoint details file | Required | |
| Subscriptions | Required | |
| Integration events not yet sent | Required | Sent after the instance starts on SQL storage |
| Custom checks | Required | With their last status |
| Failed error imports, with bodies | Required | Messages taken off the error queue that could not be stored |
| Unresolved failed messages, with bodies | Optional | Every unresolved message not copied as required data, whatever its age |
| Group comments | Optional | Copied after the unresolved failed messages are Done or Abandoned |
| Event log | Optional | From one [event retention period](/servicecontrol/servicecontrol-instances/configuration.md#data-retention-servicecontroleventretentionperiod) back, or from the date chosen in ServicePulse |
| Archived and resolved failed messages, with bodies | Optional | From one [error retention period](/servicecontrol/servicecontrol-instances/configuration.md#data-retention-servicecontrolerrorretentionperiod) back, or from the date chosen in ServicePulse. Usually the largest category |

## The migration command

`--start-data-migration` copies the required data during the outage, as described in [step 3](error-instances.md#step-3-copy-the-required-data) of the migration guide.

### Running without a console

`--start-data-migration` asks questions. To run it from a script, as a Kubernetes or Container Apps job, or in a container without `-it`, answer them with arguments:

| Argument | What it answers |
| --- | --- |
| `--non-interactive` | Answers yes to "Continue?", "Is this correct?", and "Start the copy?". Without a console and without this argument, the command fails at the first question |
| `--retry=<category>` | Retries a Failed required category, once per run. Can be given more than once |
| `--abandon=<category>` | Abandons a Failed required category. Can be given more than once |

The run still shows every step, every warning, and the answer it used. `--migration-status` shows the category name to use.

### Exit codes

| Exit code | Meaning |
| --- | --- |
| `0` | The required data is copied and verified. Start the instance |
| `1` | The answer was no or the run was stopped, a check failed, a required category is Failed or incomplete, or the run was cancelled. Correct the cause and run the command again |
| `2` | Nothing is outstanding, but verify found rows in RavenDB that the copy did not read, or RavenDB could not be opened to verify. Read the report. Keep RavenDB, because the rows that were not read exist only there |

Verify compares RavenDB with the rows the copy read. RavenDB can hold fewer rows than the copy read without anything being wrong, because RavenDB deletes expired data. Skipped and abandoned rows are listed but do not change the exit code.

### Logs

On Windows, each run of `--start-data-migration` logs to its own file, `migration-<yyyy-MM-dd-HHmmss>.txt`, in the instance's log folder. The log has a warning for every skipped, changed, and merged row. In containers, the log goes to the console. The background copy logs to the instance's usual log, and records actions, failures, and RavenDB outages in the event log, shown on the ServicePulse Events page.
