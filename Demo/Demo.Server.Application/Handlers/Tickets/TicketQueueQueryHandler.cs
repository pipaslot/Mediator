using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Authorization.Formatting;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketQueueQueryHandler(TicketStore store, IClaimPrincipalAccessor user, INodeFormatter formatter)
    : IRequestHandler<TicketQueueQuery, TicketListItemDto[]>
{
    public Task<TicketListItemDto[]> Handle(TicketQueueQuery action, CancellationToken cancellationToken)
    {
        // The permits travel with the data: one call for the whole page instead of Mediator.Authorize per row
        var tickets = store.ListAll()
            .Where(t => t.Status != TicketStatus.Closed)
            .Select(t => t with { CanAssign = formatter.ToPermit(new RuleSet(TicketPolicies.Assign(t, user))) })
            .ToArray();
        return Task.FromResult(tickets);
    }
}
