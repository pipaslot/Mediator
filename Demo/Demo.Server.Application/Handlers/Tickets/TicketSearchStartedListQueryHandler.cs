using Demo.Contracts.Tickets;
using Demo.Server.Application.Infrastructure.Identity;
using Demo.Server.Application.Infrastructure.Tickets;
using Pipaslot.Mediator;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketSearchStartedListQueryHandler(TicketStore store, CurrentUser user) : IRequestHandler<TicketSearchStartedListQuery, string[]>
{
    public Task<string[]> Handle(TicketSearchStartedListQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.GetStartedSearches(user.Name));
    }
}
