---
title: Managing ServiceControl RavenDB instances via Containers
reviewed: 2026-11-27
component: ServiceControl
redirects:
  - servicecontrol/ravendb/containers
  - servciecontrol/ravendb/deployment/containers
---

When ServiceControl is hosted in containers, the [`particular/servicecontrol-ravendb` image](https://hub.docker.com/r/particular/servicecontrol-ravendb) provides the database storage to the Error and Audit instances.

The database container extends the [official RavenDB container](https://hub.docker.com/r/ravendb/ravendb) and is provided to ensure compatibility with ServiceControl instances. In other words, for any version `x.y.z` of ServiceControl, the same version `x.y.z` of the database container should be used to ensure data storage compatibility.

## Licensing

The RavenDB license bundled with ServiceControl covers storage of NServiceBus data, including the error and audit data stored by ServiceControl. It does not cover unrelated application data. If the same RavenDB deployment also stores unrelated application data, a separate RavenDB license is required.

- **Embedded RavenDB**: ServiceControl instances installed on Windows using the ServiceControl Management Utility or PowerShell include RavenDB and its license.
- **The `particular/servicecontrol-ravendb` container**: This image includes the RavenDB license. The same terms apply on Kubernetes.
- **Self-managed RavenDB**: The bundled license also covers self-managed RavenDB servers and high-availability clusters used exclusively for NServiceBus data, within the limits shown in RavenDB Studio. Use the RavenDB version that ServiceControl expects, as shown in the [version map](#additional-settings).
- **RavenDB Cloud**: [RavenDB Cloud](https://ravendb.net/cloud) is licensed separately.

## Production deployment

> [!WARNING]
> In production, dedicate each database container to a single ServiceControl Error or Audit instance.

This is a deployment recommendation. Each database container must run the same version as its ServiceControl instance, and a dedicated container allows each instance to be upgraded, backed up, and sized independently.

The database container runs a single RavenDB server and doesn't provide database high availability by default. For database high availability, configure a RavenDB cluster separately. See [Licensing](#licensing) for coverage.

## Basic usage

This minimal example creates a database container using `docker run`:

```shell
docker run -d --name servicecontrol-db \
    -v db-config:/etc/ravendb \
    -v db-data:/var/lib/ravendb/data \
    particular/servicecontrol-ravendb:latest
```

Once the database container is running, the connection string `http://servicecontrol-db:8080` can be used for the `RAVENDB_CONNECTIONSTRING` value for an [Error instance](/servicecontrol/servicecontrol-instances/deployment/containers.md) or [Audit instance](/servicecontrol/audit-instances/deployment/containers.md).

From ServiceControl 7, also set [`STORAGETYPE`](/servicecontrol/servicecontrol-instances/deployment/containers.md#required-settings-storage-selection) to `RavenDB` on the Error or Audit container, as the storage type has no default.

### RavenDB connection string

_Environment variable:_ `RAVENDB_CONNECTIONSTRING`

Set this variable on the Error or Audit container to the URL of its RavenDB server.

include: platform-container-examples

## Required settings

A volume must be mounted to `/var/lib/ravendb/data` to provide persistent storage for database contents between container updates. Failure to specify a path for the volume will result in loss of all data when the container is removed.

> [!NOTE]
> RavenDB has specific requirements about the types of storage it supports. See the [RavenDB deployment storage considerations documentation](https://ravendb.net/docs/article-page/6.2/csharp/start/installation/deployment-considerations#storage-considerations) for more information.
> 
> If these storage requirements can't be met, an external RavenDB server can be used or consider using a different [storage](/servicecontrol/storage/index.md).

## Additional settings

As the ServiceControl RavenDB container extends the official RavenDB container, additional configuration details can be found in the RavenDB Docker container documentation, according to this version map:

| ServiceControl Versions | RavenDB Version | Container Documentation |
|:-:|:-:|:-:|
| 6.x | 6.2 | [RavenDB 6.2 container docs](https://ravendb.net/docs/article-page/6.2/csharp/start/containers/general-guide)
| 5.4 to 5.11 | 5.4 | [RavenDB 5.4 container docs](https://ravendb.net/docs/article-page/5.4/csharp/start/installation/running-in-docker-container) |

### RavenDB client certificate

_Added in ServiceControl version 6.3.0_

Configure the following settings on the Error or Audit container, not the RavenDB database container. When connecting to an external RavenDB instance, the client certificate settings are attempted in this order:

1. An environment variable `RAVENDB_CLIENTCERTIFICATEBASE64` can be used to supply the client certificate as a Base64-encoded string.
2. An environment variable `RAVENDB_CLIENTCERTIFICATEPATH` can be used to identify the local path to a certificate that has been added to the container via a mounted volume.
3. The app will attempt to load the certificate from `/app/raven-client-certificate.pfx`.
4. The app will attempt to access the database without a client certificate.

In any of the above cases, the certificate can be password-protected, in which case the password can be supplied using the `RAVENDB_CLIENTCERTIFICATEPASSWORD` environment variable.

> [!NOTE]
> The [RavenDB container overview on Docker Hub](https://hub.docker.com/r/ravendb/ravendb) is specific to the most recent version of RavenDB which may not match the version used by ServiceControl.

> [!NOTE]
> Do not run the RavenDB database container in Azure Container Apps. Azure Container Apps can store persistent data only on [Azure Files shares (SMB or NFS)](https://learn.microsoft.com/en-us/azure/container-apps/storage-mounts). RavenDB supports only local file systems, such as ext4 or NTFS, and [does not support network file shares in production](https://docs.ravendb.net/6.2/start/installation/deployment-considerations#storage-considerations).
>
> To host ServiceControl and ServicePulse in Azure Container Apps, use ServiceControl v6 with [RavenDB Cloud](https://ravendb.net/cloud) for hosting the database. See [Licensing](#licensing).

## Troubleshooting

### The database container reports an AGPL license

From ServiceControl version 6, a new database container reports `AGPL - Open Source` from its `/license/status` endpoint until the first database is created. RavenDB applies the bundled license at that point, so this status is expected before an Error or Audit instance has connected for the first time.

If the data volume was first used by a RavenDB server that did not have the ServiceControl license, for example a container based on the official `ravendb/ravendb` image, ServiceControl versions 6.9 to 6.22 keep the unlicensed state stored in the volume. The database container doesn't apply the bundled license or log anything about licensing, and the Error and Audit instances stop at startup with the message `Cannot validate the current RavenDB license`. From version 7.0.1, the database container applies the bundled license to such a volume when it starts.

On versions 6.9 to 6.22, apply the bundled license to the existing data by running the following command, replacing `servicecontrol-db` with the name of the database container:

```shell
docker exec servicecontrol-db sh -c 'curl -s -X POST http://localhost:8080/admin/license/activate -H "Content-Type: application/json" --data-binary @/usr/lib/ravendb/servicecontrol-license.json'
```

Then restart the Error and Audit instances. RavenDB stores the license with the data in the volume, so the license remains in place when the database container is restarted or replaced by a new container that uses the same volume.
