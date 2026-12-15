## NServiceBus Endpoint

The `nsbendpoint` template creates a C# project for an NServiceBus endpoint. By selecting options, the endpoint is preconfigured with choices of:

*  Target framework
*  [Message transport](/transports/)
*  [Persistence](/persistence/)
*  [Hosting model](/nservicebus/hosting/), which can be one of:
   * Console Application
   * [Windows service hosting](/nservicebus/hosting/windows-service.md)
   * [Docker container hosting](/nservicebus/hosting/docker-host)

Once the package is installed, the template can be found in the Visual Studio **New Project** dialog:

![NServiceBus endpoint template in the Visual Studio New Project dialog](new-project.png)

After naming the project and selecting a location for it on disk, the **Additional information** screen will allow customizing the template:

![Customizing endpoint properties in the additional information dialog](endpoint-additional-info-net10.png)

### Command-line usage

The default usage will create a Console Application using [Learning Transport](/transports/learning) and [Learning Persistence](/persistence/learning):

snippet: endpointdefault

Parameters allow the selection of message transport, persistence, and hosting model, including [Windows Service](/nservicebus/hosting/windows-service.md) or [Docker container](/nservicebus/hosting/docker-host/) hosting.

### Options

| Option | Description |
|-|-|
| `-n`,<br/>`--name` | The name of the endpoint to create. |
| `-f`,<br/>`--framework` | The target framework for the project. Run the help command below to see the available values and default. |
| `-t`,<br/>`--transport` | The message queue (transport) to use.<br/>One of `LearningTransport` (default), `AzureServiceBus`, `AzureStorageQueues`, `SQS`, `RabbitMQ`, `SQL`, `PostgreSQL` (version 6.1 and later). |
| `-p`,<br/>`--persistence` | Where to store data. This should be the same place business data is stored.<br/>One of `LearningPersistence` (default), `MSSQL`, `MySQL`, `PostgreSQL`, `Oracle`, `CosmosDB`, `AzureTable`, `RavenDB`, `MongoDB`, `DynamoDB` |
| `-hm`,<br/>`--hosting` | The hosting model to use.<br/>One of: `ConsoleApp` (default), `WindowsService`, `Docker`|

For more details on available options and choices, use this command to get help:

snippet: endpointhelp
