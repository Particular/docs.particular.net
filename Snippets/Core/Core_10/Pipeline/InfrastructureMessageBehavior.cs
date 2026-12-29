namespace Core.Pipeline;

using System;
using System.Threading.Tasks;
using NServiceBus;
using NServiceBus.Pipeline;

#region InfrastructureMessageBehavior
public class RequireTenantHeaderBehavior :
    Behavior<IIncomingLogicalMessageContext>
{
    public override Task Invoke(IIncomingLogicalMessageContext context, Func<Task> next)
    {
        if (context.IsInfrastructureMessage())
        {
            // Not a business message, so it has no tenant
            return next();
        }

        if (!context.Headers.ContainsKey("MyCompany.TenantId"))
        {
            throw new InvalidOperationException("Business messages must have a tenant header.");
        }

        return next();
    }
}
#endregion
