using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator;

namespace Demo.Server.Handlers.Tickets;

public class TicketExternalSyncCommandHandler(TicketStore store, VendorHelpdeskClient vendor) : IRequestHandler<TicketExternalSyncCommand, string>
{
    public Task<string> Handle(TicketExternalSyncCommand action, CancellationToken cancellationToken)
    {
        var ticket = store.Find(action.TicketId) ?? throw new TicketConflictException($"Ticket #{action.TicketId} does not exist.");
        return vendor.CreateIncident(ticket.Id, ticket.Title, cancellationToken);
    }
}
