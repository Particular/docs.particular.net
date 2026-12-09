---
title: Hardware for RavenDB storage
summary: Hardware recommendations for the machines that run RavenDB for ServiceControl Error and Audit instances
component: ServiceControl
reviewed: 2026-12-08
---

These recommendations apply to the machine that runs RavenDB for a ServiceControl Error or Audit instance. RavenDB, not the ServiceControl instance, uses most of the memory and disk I/O, so size that machine as a database server:

- With embedded RavenDB, as deployed by the ServiceControl Management Utility and PowerShell, RavenDB runs on the same machine as the instance.
- With the [RavenDB container](/servicecontrol/storage/ravendb/containers.md) or an external RavenDB server, RavenDB runs on its own machine or container host. Keep it close to the ServiceControl instance, in the same region or data center, as every ingested message is written to it.

For recommendations that apply to every ServiceControl machine, see [ServiceControl hardware considerations](/servicecontrol/servicecontrol-instances/hardware.md).

## Machine recommendations

* A minimum of 16 GB of RAM (excluding RAM for OS and other services).
* 3 GHz quad-core CPU or better.
* A dedicated, non-virtual and non-ephemeral, pre-allocated SSD for ServiceControl RavenDB databases (not the disk where the operating system is installed).

## Disk recommendations

* Store ServiceControl data on a dedicated disk. This makes low-level resource monitoring easier and ensures applications are not competing for storage IOPS.
* Store multiple ServiceControl databases on separate physical disks to prevent multiple instances competing for the same disk resources.
* Disable disk write caching (read caching can remain enabled) to prevent data corruption if the (virtual) server or disk controller fails. This is a general best practice for databases.
* [Database paths](/servicecontrol/servicecontrol-instances/configuration.md#ravendb-storage-servicecontroldbpath) should be located on disks suitable for low-latency write operations (e.g., fiber, solid-state drives, RAID 10), with a recommended IOPS of at least 7500.
* Use fixed-size (not dynamically expanding virtual) disks
* Use solid-state drives (SSDs) to significantly reduce seek times and increase throughput
* Database compaction requires an amount of free disk space equal to the database to compact; account for the compaction operation when determining storage disk sizes

> [!NOTE]
> To measure disk performance, use a storage benchmark tool such as Windows System Assessment Tool (`winsat disk -drive g`), [CrystalDiskMark](https://crystalmark.info/en/software/crystaldiskmark/), or [DiskSpd](https://github.com/Microsoft/diskspd).

> [!NOTE]
> Do not use an ephemeral AWS or Azure disk for ServiceControl data because these disks will be erased when the virtual machine reboots.

## Message ingestion performance baseline

When using a virtual machine with the following hardware specs:

- 4 cores with hyperthreading (e.g, L4 or E4 series in Azure)
- 32 GB of RAM
- A dedicated premium SSD with 6400 IOPS and a max throughput of 250 MBps

It's reasonable to expect that the ServiceControl instance can ingest up to 250 msgs/sec for a database of 1TB.

## Hosting RavenDB in the cloud

Due to [RavenDB networked disk limitations](https://docs.ravendb.net/6.2/start/installation/deployment-considerations#storage-considerations) there may be [difficulties running the RavenDB container in the cloud with PaaS services](https://github.com/Particular/ServiceControl/issues/3340#issuecomment-2313694640) like [Azure Container Instances](https://azure.microsoft.com/en-us/products/container-instances) or [AWS Elastic Container Service](https://aws.amazon.com/ecs/). ServiceControl containers are compatible with [RavenDB Cloud](https://ravendb.net/cloud). See [RavenDB licensing for ServiceControl](/servicecontrol/storage/ravendb/containers.md#licensing).

Using multiple 7500 IOPS disks in striped mode in Azure may not improve performance due to increased latency; consider [scaling out ServiceControl to multiple instances](/servicecontrol/servicecontrol-instances/hardware.md#general-recommendations-scaling-servicecontrol) instead.

## Improving performance

For tuning that applies to every storage type, see [improving performance](/servicecontrol/servicecontrol-instances/hardware.md#improving-performance).

### Increase RAM

The embedded RavenDB will use additional RAM to improve indexing performance. During times of high load, ServiceControl can peak to 12GB or more.

### Separate disks for database, index, and journal files

> [!NOTE]
> This suggestion applies to ServiceControl Error instances. Audit instances have three indexes, and only one is performance-critical; in this case, the performance gain from using multiple disks is not worth the cost.

Besides using a dedicated disk for the ServiceControl [database paths](/servicecontrol/servicecontrol-instances/configuration.md#ravendb-storage-servicecontroldbpath), it's possible to store the embedded RavenDB index files on a separate disk.

Use [symbolic links (soft links) to map any RavenDB storage subfolder](https://ravendb.net/docs/article-page/5.4/csharp/server/storage/customizing-raven-data-files-locations) to other physical drives.

### Turn off full-text search

Updating the full-text index requires a considerable amount of CPU and disk space. If the full-text search on message bodies is not required, consider turning it off by doing either one of the following:

- Turn off the 'FULL TEXT SEARCH ON MESSAGE BODIES' in the settings configuration of ServiceControl Management Utility
- Modify the [ServiceControl.Audit/EnableFullTextSearchOnBodies](/servicecontrol/audit-instances/configuration.md#ravendb-storage-servicecontrol-auditenablefulltextsearchonbodies) setting in the configuration file

### Persistently high disk I/O levels on audit instances

> [!NOTE]
> Starting with ServiceControl Version 6.20.0, prefetching is disabled by default.

Audit instances with full-text indexing and message expiration enabled, and affected by constant high throughput on the audit queue, might show persistently high disk I/O levels. Some of the I/O is caused by document prefetching to optimize query performance. Considering that, under those premises, there is a disproportionate amount of I/O time dedicated to writes, it is better to disable prefetching by setting the system-wide environment variable `RAVEN_Storage_EnablePrefetching` to `false`. Once set, restart the ServiceControl instances.

Once instances have been restarted, validate the setting has been applied by going to instance settings -> Database Settings -> Filter by `EnablePrefetching`, the reported value is `false`.
