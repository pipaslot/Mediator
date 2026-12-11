using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketSearchStartedListQueryHandler(TicketStore store, IClaimPrincipalAccessor user) : IRequestHandler<TicketSearchStartedListQuery, string[]>
{
    public Task<string[]> Handle(TicketSearchStartedListQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.GetStartedSearches(user.UserName()));
    }
}
