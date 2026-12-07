using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Identity;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator;

namespace Demo.Server.Handlers.Tickets;

public class TicketListQueryHandler(TicketStore store, CurrentUser user) : IRequestHandler<TicketListQuery, TicketListItemDto[]>
{
    public Task<TicketListItemDto[]> Handle(TicketListQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(TicketPolicies.Visible(store, user.Name, user.IsStaff));
    }
}
