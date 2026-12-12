using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketDetailQueryHandler(TicketStore store, IClaimPrincipalAccessor user)
    : IRequestHandler<TicketDetailQuery, TicketDetailDto>, IHandlerAuthorization<TicketDetailQuery>
{
    public IPolicy Authorize(TicketDetailQuery action) => TicketPolicies.Access(store, user, action.TicketId);

    public Task<TicketDetailDto> Handle(TicketDetailQuery action, CancellationToken cancellationToken)
    {
        var detail = store.GetDetail(action.TicketId);
        // The access to the ticket is already authorized above, the permits add only the rules of each action
        return Task.FromResult(detail with
        {
            CanAssign = TicketPolicies.Assign(detail.Ticket, user).ToPermit(),
            CanClose = TicketPolicies.Close(detail.Ticket, user).ToPermit(),
            CanEscalate = TicketPolicies.Escalate(detail.Ticket, user).ToPermit()
        });
    }
}
