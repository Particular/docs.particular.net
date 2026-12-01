using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;
using NServiceBus;

class API
{
    public void Enable()
    {
        #region SagaAuditNew_Enable

        var endpointConfiguration = new EndpointConfiguration("MyEndpoint");

        //For ServiceControl 4.13.0 and later
        endpointConfiguration.AuditSagaStateChanges(
            serviceControlQueue: "audit");

        //For previous versions of ServiceControl
        endpointConfiguration.AuditSagaStateChanges(
            serviceControlQueue: "particular.servicecontrol");

        #endregion
    }

    public void CustomSerialization()
    {
        #region SagaAuditNew_CustomSerialization

        var endpointConfiguration = new EndpointConfiguration("MyEndpoint");
        endpointConfiguration.AuditSagaStateChanges(
            serviceControlQueue: "particular.servicecontrol",
            customSagaEntitySerialization: saga =>
            {
                var data = (MySagaData) saga;
                var dictionary = new Dictionary<string, string>
                {
                    ["prop1"] = data.Name,
                    ["prop2"] = data.Address
                };
                return dictionary;
            });

        #endregion
    }

    public void SourceGeneratedSerialization(EndpointConfiguration endpointConfiguration, string auditQueue)
    {
        #region SagaAuditNew_ConfigureSerializerOptions

        endpointConfiguration.AuditSagaStateChanges(
            serviceControlQueue: auditQueue,
            serializerOptions: new JsonSerializerOptions
            {
                TypeInfoResolver = SagaStateJsonContext.Default
            });

        #endregion
    }
}

class MySagaData : ContainSagaData
{
    public string Name { get; set; }
    public string Address { get; set; }
}

#region SagaAuditNew_SagaStateJsonContext

[JsonSerializable(typeof(MySagaData))]
partial class SagaStateJsonContext : JsonSerializerContext
{
}

#endregion
