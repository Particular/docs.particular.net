---
title: Windows Service Installation
summary: How to install an NServiceBus endpoint as a Windows service
reviewed: 2026-12-08
component: Core
isLearningPath: true
related:
 - nservicebus/dotnet-templates
 - nservicebus/lifecycle
 - samples/hosting/generic-host
---

## Installation

To run as a Windows Service, an endpoint's host must be configured for it. Reference the `Microsoft.Extensions.Hosting.WindowsServices` package and call `AddWindowsService()` when building the host:

```csharp
var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddWindowsService();
```

The [`nsbendpoint` template](/nservicebus/dotnet-templates/#nservicebus-endpoint) generates this code when the Windows Service hosting model is selected. For more details, see [Create a Windows Service using BackgroundService](https://learn.microsoft.com/en-us/dotnet/core/extensions/windows-service).

The service is installed and configured with the Windows Service Control tool, `sc.exe`. For example, basic install and uninstall commands are:

```shell
sc.exe create SalesEndpoint binpath= "c:\SalesEndpoint\SalesEndpoint.exe"
sc.exe delete SalesEndpoint
```

> [!NOTE]
> A space is required between an option and its value (for example, `binpath= "c:\SalesEndpoint\SalesEndpoint.exe"`). If the space is omitted, the operation will fail.

For completeness, here are some other common usages of the Service Control tool:

### Setting the Windows Service name

The Windows Service name can be configured at creation time, as follows:

```shell
sc.exe create [ServiceName] binpath= [BinaryPathName]
sc.exe create SalesEndpoint binpath= "c:\SalesEndpoint\SalesEndpoint.exe"
```

### Setting the Display name

The display name can be configured, at creation time, using the `displayname` argument:

```shell
sc.exe create [ServiceName] displayname= [DisplayName] binpath= [BinaryPathName]
sc.exe create SalesEndpoint displayname= "Sales Endpoint" binpath= "c:\SalesEndpoint\SalesEndpoint.exe"
```

### Setting the Description

The description can be changed, after the Windows Service has been created, using the [sc description](https://learn.microsoft.com/en-us/previous-versions/windows/it-pro/windows-server-2012-R2-and-2012/cc742069(v=ws.11)) command.

```shell
sc.exe description [ServiceName] [Description]
sc.exe description SalesEndpoint "Service for hosting the Sales Endpoint"
```

### Specifying Service dependencies

The dependencies of a Windows Service can be configured after it has been created using the [sc config](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/sc-config) command. Dependencies are listed one after the other, separated by a `/` (forward slash).

```shell
sc.exe config [ServiceName] depend= [Dependency1]/[Dependency2]
sc.exe config SalesEndpoint depend= MSSQLSERVER/MSDTC
```

### Setting the Restart Recovery Options

Windows has a Windows Service recovery mechanism that makes sure a crashed process will be restarted.

The endpoint can fail when self-hosting and implementing a critical error handler that exits the process in case a [critical error](critical-errors.md) occurs.

If Windows Service Recovery is not configured, message processing will halt. Therefore it's important to configure recovery options when hosting an NServiceBus endpoint as a Windows Service.

The recovery options can be adjusted via the Services dialog or via `sc.exe`. Note that the command line tool has advanced configuration options.

#### Configuring Windows Service Recovery via sc.exe

The default restart duration is 1 minute when enabling recovery via the Windows Service Management Console, but a different restart duration may be defined for the subsequent restarts using `sc.exe`.

The following example will restart the process after 5 seconds the first time, after 10 seconds the second time and then every 60 seconds. The Restart Service Count is reset after 1 hour (3600 seconds) of uninterrupted work since the last restart.

```shell
sc.exe failure [ServiceName] reset= [seconds] actions= restart/[milliseconds]/restart/[milliseconds]/restart/[milliseconds]
sc.exe failure SalesEndpoint reset= 3600 actions= restart/5000/restart/10000/restart/60000
```

#### Configuring Service Recovery via Windows Service properties

Open the services window, select the endpoint Windows Service and open its properties. Then open the Recovery tab to adjust the settings:

![Windows Service properties Recovery tab](service-properties.png)

> [!NOTE]
> The Recovery tab sets one restart delay, in whole minutes, for all failures. To use a different delay for each failure, or a delay in seconds, use `sc.exe`.

### Username and password

Username and password can be configured at creation time using the `obj` and `password` parameters.

```shell
sc.exe create [ServiceName] obj= [AccountName] password= [Password] binpath= [BinaryPathName]
sc.exe create SalesEndpoint obj= MyDomain\SalesUser password= 9t6X7gkz binpath= "c:\SalesEndpoint\SalesEndpoint.exe"
```

> [!NOTE]
> A password passed on the command line can be exposed in command history and logs. Accounts that do not need a password avoid this, such as a [group managed service account](https://learn.microsoft.com/en-us/windows-server/identity/ad-ds/manage/group-managed-service-accounts/group-managed-service-accounts/group-managed-service-accounts-overview) or the virtual account of the service, for example `obj= "NT SERVICE\SalesEndpoint"`.

### Start mode

The Windows Service start mode can be configured at creation time using the `start` parameter.

```shell
sc.exe create [ServiceName] start= {auto | demand | disabled} binpath= [BinaryPathName]
sc.exe create SalesEndpoint start= demand binpath= "c:\SalesEndpoint\SalesEndpoint.exe"
```

### Uninstall

A Windows Service can be uninstalled using the [sc delete](https://learn.microsoft.com/en-us/windows-server/administration/windows-commands/sc-delete) command.

```shell
sc.exe delete [ServiceName]
sc.exe delete SalesEndpoint
```
