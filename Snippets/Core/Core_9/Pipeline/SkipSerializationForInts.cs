namespace Core9.Pipeline
{
    using System;
    using System.Threading.Tasks;
    using NServiceBus;
    using NServiceBus.Pipeline;

    #region SkipSerialization

    class SkipSerializationForInts :
        Behavior<IOutgoingLogicalMessageContext>
    {
        public override Task Invoke(IOutgoingLogicalMessageContext context, Func<Task> next)
        {
            var outgoingLogicalMessage = context.Message;
            if (outgoingLogicalMessage.MessageType == typeof(int))
            {
                var headers = context.Headers;
                headers["MyCustomHeader"] = outgoingLogicalMessage.Instance.ToString();
                // The body is empty and there is no NServiceBus.EnclosedMessageTypes header,
                // so mark the message as a control message to tell receivers not to deserialize it.
                headers[Headers.ControlMessageHeader] = bool.TrueString;
                context.SkipSerialization();
            }
            return next();
        }

        public class Registration :
            RegisterStep
        {
            public Registration()
                : base(
                    stepId: "SkipSerializationForInts",
                    behavior: typeof(SkipSerializationForInts),
                    description: "Skips serialization for integers")
            {
            }
        }
    }

    #endregion
}