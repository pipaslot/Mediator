using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator;

namespace Demo.Server.Handlers.Tickets;

public class TicketQueueQueryHandler(TicketStore store) : IRequestHandler<TicketQueueQuery, TicketListItemDto[]>
{
    public Task<TicketListItemDto[]> Handle(TicketQueueQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.List(null).Where(t => t.Status != TicketStatus.Closed).ToArray());
    }
}
