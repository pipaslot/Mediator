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
        var ticket = detail.Ticket;
        return Task.FromResult(detail with
        {
            CanAssign = TicketPolicies.Assign(ticket, user),
            CanClose = TicketPolicies.Close(ticket, user),
            CanEscalate = TicketPolicies.Escalate(ticket, user),
            CanAddComment = TicketPolicies.AddComment(ticket, user)
        });
    }
}
