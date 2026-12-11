using NServiceBus;
using Shipping;

class Topology
{
    void Publisher(GooglePubSubTransport transport)
    {
        #region googlepubsub-topology-publish-to

        transport.Topology.PublishTo<OrderAccepted>("order-accepted");

        #endregion
    }

    void Subscriber(GooglePubSubTransport transport)
    {
        #region googlepubsub-topology-subscribe-to

        transport.Topology.SubscribeTo<OrderAccepted>("order-accepted");

        #endregion
    }

    void SubscribeToInterface(GooglePubSubTransport transport)
    {
        #region googlepubsub-topology-subscribe-to-concrete

        transport.Topology.SubscribeTo<IOrderStatusChanged, OrderAccepted>();
        transport.Topology.SubscribeTo<IOrderStatusChanged, OrderDeclined>();

        #endregion
    }

    void DeclarePublishedEvents(GooglePubSubTransport transport)
    {
        #region googlepubsub-topology-publishes

        transport.Topology.Publishes<OrderAccepted>();
        transport.Topology.Publishes<OrderDeclined>();

        #endregion
    }

    void PublishInterface(GooglePubSubTransport transport)
    {
        #region googlepubsub-topology-publish-interface

        // Publisher: publish IOrderStatusChanged to its default topic
        transport.Topology.Publishes<IOrderStatusChanged>();

        #endregion
    }

    void SubscribeToPublishedInterface(GooglePubSubTransport transport)
    {
        #region googlepubsub-topology-subscribe-interface

        // Subscriber: receive IOrderStatusChanged from its default topic
        transport.Topology.SubscribeTo<IOrderStatusChanged, IOrderStatusChanged>();

        #endregion
    }
}

namespace Shipping
{
    interface IOrderStatusChanged : IEvent;

    class OrderAccepted : IOrderStatusChanged;

    class OrderDeclined : IOrderStatusChanged;
}
