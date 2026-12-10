using Demo.Contracts.Tickets;
using Demo.Server.Application.Infrastructure.Tickets;
using Pipaslot.Mediator;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketQueueQueryHandler(TicketStore store) : IRequestHandler<TicketQueueQuery, TicketListItemDto[]>
{
    public Task<TicketListItemDto[]> Handle(TicketQueueQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.ListAll().Where(t => t.Status != TicketStatus.Closed).ToArray());
    }
}
