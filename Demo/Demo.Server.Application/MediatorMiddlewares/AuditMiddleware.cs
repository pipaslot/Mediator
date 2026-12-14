using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Middlewares;

namespace Demo.Server.Application.MediatorMiddlewares;

/// <summary>
/// Records who did what into the history of the ticket
/// </summary>
internal class AuditMiddleware(TicketStore store, IClaimPrincipalAccessor user) : IMediatorMiddleware
{
    public async Task Invoke(MediatorContext context, MiddlewareDelegate next)
    {
        await next(context);

        if (context.Action is ITicketCommand command && context.Status == ExecutionStatus.Succeeded)
        {
            store.Audit(command.TicketId, user.UserName(), command.GetType().Name);
        }
    }
}
