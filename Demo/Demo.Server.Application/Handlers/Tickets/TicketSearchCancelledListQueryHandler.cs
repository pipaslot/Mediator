using Demo.Contracts.Tickets;
using Demo.Server.Application.Infrastructure.Identity;
using Demo.Server.Application.Infrastructure.Tickets;
using Pipaslot.Mediator;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketSearchCancelledListQueryHandler(TicketStore store, CurrentUser user) : IRequestHandler<TicketSearchCancelledListQuery, string[]>
{
    public Task<string[]> Handle(TicketSearchCancelledListQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.GetCancelledSearches(user.Name));
    }
}
