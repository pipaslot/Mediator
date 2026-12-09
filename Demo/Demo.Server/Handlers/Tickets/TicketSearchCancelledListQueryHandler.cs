using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Identity;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator;

namespace Demo.Server.Handlers.Tickets;

public class TicketSearchCancelledListQueryHandler(TicketStore store, CurrentUser user) : IRequestHandler<TicketSearchCancelledListQuery, string[]>
{
    public Task<string[]> Handle(TicketSearchCancelledListQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.GetCancelledSearches(user.Name));
    }
}
