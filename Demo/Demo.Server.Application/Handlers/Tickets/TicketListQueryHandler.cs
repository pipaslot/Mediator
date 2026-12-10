using Demo.Contracts.Tickets;
using Demo.Server.Application.Infrastructure.Identity;
using Demo.Server.Application.Infrastructure.Tickets;
using Pipaslot.Mediator;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketListQueryHandler(TicketStore store, CurrentUser user) : IRequestHandler<TicketListQuery, TicketListItemDto[]>
{
    public Task<TicketListItemDto[]> Handle(TicketListQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(TicketPolicies.Visible(store, user.Name, user.IsStaff));
    }
}
