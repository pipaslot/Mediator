using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketSearchCancelledListQueryHandler(TicketStore store, IClaimPrincipalAccessor user) : IRequestHandler<TicketSearchCancelledListQuery, string[]>
{
    public Task<string[]> Handle(TicketSearchCancelledListQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.GetCancelledSearches(user.UserName()));
    }
}
