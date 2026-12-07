using Demo.Server.Auth;
using Demo.Server.Tickets;
using Demo.Contracts.Tickets;
using Pipaslot.Mediator.Middlewares;

namespace Demo.Server.MediatorMiddlewares;

/// <summary>
/// Records who did what into the history of the ticket
/// </summary>
public class AuditMiddleware(TicketStore store, CurrentUser user) : IMediatorMiddleware
{
    public async Task Invoke(MediatorContext context, MiddlewareDelegate next)
    {
        await next(context);

        if (context.Action is ITicketCommand command && context.Status == ExecutionStatus.Succeeded)
        {
            store.Audit(command.TicketId, user.Name, command.GetType().Name);
        }
    }
}
