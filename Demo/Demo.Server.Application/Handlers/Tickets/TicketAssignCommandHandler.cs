using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketAssignCommandHandler(TicketStore store, IClaimPrincipalAccessor user)
    : IMessageHandler<TicketAssignCommand>, IHandlerAuthorization<TicketAssignCommand>
{
    public IPolicy Authorize(TicketAssignCommand action) => TicketPolicies.Access(store, user, action.TicketId, ticket =>
    [
        TicketPolicies.Assign(ticket, user.IsStaff()).ToRule()
    ]);

    public Task Handle(TicketAssignCommand action, CancellationToken cancellationToken)
    {
        store.Assign(action.TicketId, user.UserName());
        return Task.CompletedTask;
    }
}
