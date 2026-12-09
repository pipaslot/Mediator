using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Identity;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator;

namespace Demo.Server.Handlers.Tickets;

public class TicketSearchStartedListQueryHandler(TicketStore store, CurrentUser user) : IRequestHandler<TicketSearchStartedListQuery, string[]>
{
    public Task<string[]> Handle(TicketSearchStartedListQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.GetStartedSearches(user.Name));
    }
}
