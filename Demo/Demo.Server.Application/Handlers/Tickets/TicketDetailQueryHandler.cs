using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketDetailQueryHandler(TicketStore store, IClaimPrincipalAccessor user)
    : IRequestHandler<TicketDetailQuery, TicketDetailDto>, IHandlerAuthorization<TicketDetailQuery>
{
    public IPolicy Authorize(TicketDetailQuery action) => TicketPolicies.Access(store, user, action.TicketId);

    public Task<TicketDetailDto> Handle(TicketDetailQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.GetDetail(action.TicketId));
    }
}
