using System;
using NServiceBus;
using ProtoBuf;
using ProtoBuf.Meta;

class Usage
{
    Usage(EndpointConfiguration endpointConfiguration)
    {
        #region ProtoBufSerialization

        endpointConfiguration.UseSerialization<ProtoBufSerializer>();

        #endregion
    }

    void CustomRuntimeTypeModel(EndpointConfiguration endpointConfiguration)
    {
        #region ProtoBufRuntimeTypeModel

        var model = RuntimeTypeModel.Create();
        model.IncludeDateTimeKind = true;

        var serialization = endpointConfiguration.UseSerialization<ProtoBufSerializer>();
        serialization.RuntimeTypeModel(model);

        #endregion
    }

    void ContentTypeKey(EndpointConfiguration endpointConfiguration)
    {
        #region ProtoBufContentTypeKey

        var serialization = endpointConfiguration.UseSerialization<ProtoBufSerializer>();
        serialization.ContentTypeKey("application/protobuf");

        #endregion
    }

    void CloudEvents(EndpointConfiguration endpointConfiguration)
    {
        #region ProtoBufCloudEvents

        endpointConfiguration.UseSerialization<ProtoBufSerializer>();

        var cloudEvents = endpointConfiguration.EnableCloudEvents();
        cloudEvents.TypeMappings["com.example.order.created"] = [typeof(OrderCreated)];

        #endregion
    }
}

#region ProtoBufMessageContract

[ProtoContract]
public class PlaceOrder :
    ICommand
{
    [ProtoMember(1)]
    public string OrderId { get; set; }

    [ProtoMember(2)]
    public int Quantity { get; set; }
}

#endregion

#region ProtoBufInheritance

[ProtoContract]
[ProtoInclude(10, typeof(OrderShipped))]
public class OrderEvent :
    IEvent
{
    [ProtoMember(1)]
    public string OrderId { get; set; }
}

[ProtoContract]
public class OrderShipped :
    OrderEvent
{
    [ProtoMember(1)]
    public string TrackingNumber { get; set; }
}

#endregion

#region ProtoBufCompatibilityLevel

[ProtoContract]
[CompatibilityLevel(CompatibilityLevel.Level300)]
public class OrderCreated :
    IMessage
{
    [ProtoMember(1)]
    public string OrderId { get; set; }

    [ProtoMember(2)]
    public int Quantity { get; set; }

    // Written as google.protobuf.Timestamp
    [ProtoMember(3)]
    public DateTime CreatedAt { get; set; }
}

#endregion
