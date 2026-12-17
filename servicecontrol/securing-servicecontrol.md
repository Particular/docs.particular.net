---
title: Securing ServiceControl
summary: How security is addressed in ServiceControl and how to limit access to ServiceControl data.
reviewed: 2026-10-27
related:
- servicecontrol/servicecontrol-instances/configuration
- servicecontrol/storage/ravendb/configure-ravendb-location
- servicecontrol/storage/ravendb/backup-sc-database
---

ServiceControl serves as the back-end service for ServicePulse, supplying these client applications with the information required for their functionality. It does so by exposing an HTTP API that can be accessed by these and other third-party tools.

The information gathered, stored, and exposed by ServiceControl contains all the messages audited and forwarded to the audit and error queues (including their metadata, headers, and body). This requires unlimited access to the ServiceControl database (for example, the embedded RavenDB database or the SQL database and message body store) and to all the information contained within the system's audited messages.

It is critical to limit access to the ServiceControl instance, including accessing its data through its clients (ServicePulse), and accessing directly through the HTTP API.


### Post-installation: secure and limited access by default

When installing ServiceControl, the default installation limits access to localhost only. Any attempt to access the service's HTTP API from another machine results in an `access denied` message.

This also applies to ServicePulse and other clients that access ServiceControl. With the default settings, they can access ServiceControl only when they are installed on the same machine as the ServiceControl instance.


### Extending access by changing host name

ServiceControl can be accessed from other machines by [setting a custom host name and port number](/servicecontrol/setting-custom-hostname.md). The scope of the access extension allowed by this change depends on the specified custom host name and port number. It also depends on various network limitations (e.g. proxy, firewall, DNS settings) that may limit access to the specified ServiceControl host and port.

Note that ServicePulse users must access the ServiceControl HTTP API using the specified custom host name and port number, so ensure that the network rules enable access when specifying these details (as well as when applying the various limiting network rules and policies).


### Limiting access and data visibility

After setting the custom host name and port number and applying network rules limiting access to the ServiceControl service, limit access to very fine-grained aspects of the ServiceControl data. Specifically, it may be necessary to hide the message body, or even parts of the message body, from users (for example, if the message body contains credit card information).

The following options can help limit that access.


#### Limiting access to ServiceControl using Windows Authentication

It is possible to setup IIS to act as a reverse proxy and secure ServiceControl using Windows Authentication. Refer to the [instructions](/servicepulse/install-servicepulse-in-iis.md) to see how to do this and the limitations of the approach.


#### Limiting access to ServiceControl through VPN requirements or firewall restrictions

Use VPN requirements or firewall restrictions to require authorization when accessing the ServiceControl service URI, especially when doing so from outside an internal corporate network.

This requires administration and logistical support, but allows full control of the authentication and authorization mechanisms using existing corporate policies and tools.


#### Encrypting sensitive properties in the message body

For a more fine-grained limitation on message body visibility of specific properties, encrypt message properties that are sensitive (e.g. credit card numbers).

An example of how to set encryption for specific message properties can be viewed in the [encryption sample](/samples/encryption/basic-encryption/).


### Accessing the embedded RavenDB database

When using RavenDB storage with a PowerShell or ServiceControl Management Utility deployment, ServiceControl uses an embedded RavenDB database to store its data. This database is managed internally by ServiceControl and it is not intended for direct access or usage. By default, the database is located on the same machine as the ServiceControl instance. A different location (local or network path) for the database files can be selected.

Access to the location of the database files enables full access to the database contents, so take great care to ensure the database location is secure from unauthorized access and tampering.

Similarly, when backing up the ServiceControl embedded database, ensure the database backup is located in a secure location.

### Accessing SQL storage

chip: Added in version 7.0

From ServiceControl version 7, instances can store data in [SQL Server](/servicecontrol/storage/sqlserver/) or [PostgreSQL](/servicecontrol/storage/postgresql/). Anyone with access to the database can read and modify the stored messages, so restrict database access to the ServiceControl instance identity and to administrators, and protect the connection string credentials.

Error and Audit instances also store message bodies in an [external body store](/servicecontrol/storage/external-body/). Restrict access to the file system path, Azure Blob container, or S3 bucket in the same way as the database.

Ensure database and message body backups are stored in a secure location.
