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
        // Only the rules that decided are sent, the rest would just make the payload bigger
        var ticket = detail.Ticket;
        return Task.FromResult(detail with
        {
            CanAssign = TicketPolicies.Assign(ticket, user).Simplify(),
            CanClose = TicketPolicies.Close(ticket, user).Simplify(),
            CanEscalate = TicketPolicies.Escalate(ticket, user).Simplify(),
            CanAddComment = TicketPolicies.AddComment(ticket, user).Simplify()
        });
    }
}
