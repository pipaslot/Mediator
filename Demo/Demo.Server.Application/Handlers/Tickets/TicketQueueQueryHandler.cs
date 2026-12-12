using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketQueueQueryHandler(TicketStore store, IClaimPrincipalAccessor user) : IRequestHandler<TicketQueueQuery, TicketListItemDto[]>
{
    public Task<TicketListItemDto[]> Handle(TicketQueueQuery action, CancellationToken cancellationToken)
    {
        // The permits travel with the data: one call for the whole page instead of Mediator.Authorize per row
        var isStaff = user.IsStaff();
        var tickets = store.ListAll()
            .Where(t => t.Status != TicketStatus.Closed)
            .Select(t => t with { CanAssign = TicketPolicies.Assign(t, isStaff) })
            .ToArray();
        return Task.FromResult(tickets);
    }
}
