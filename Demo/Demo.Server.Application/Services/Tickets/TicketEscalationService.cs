namespace Demo.Server.Application.Services.Tickets;

/// <summary>
/// Escalates a ticket to the helpdesk of the vendor and records the reference of the incident in the ticket. Shared by
/// the handler of the user's command and by <see cref="TicketSlaWatcherBackgroundService"/>, which runs without a user.
/// </summary>
/// <remarks>
/// Checks no permissions: the handler has authorized the user already, the watcher is the server itself. The caller
/// names who escalates, so the service does not depend on the signed-in user.
/// </remarks>
internal class TicketEscalationService(TicketStore store, IVendorHelpdeskClient vendor)
{
    /// <returns>Reference of the incident in the vendor's system</returns>
    /// <exception cref="TicketConflictException">The ticket does not exist or has been closed</exception>
    public async Task<string> Escalate(int ticketId, string author, CancellationToken cancellationToken)
    {
        var ticket = store.Find(ticketId) ?? throw new TicketConflictException($"Ticket #{ticketId} does not exist.");
        var reference = await vendor.CreateIncident(ticket.Id, ticket.Title, cancellationToken);
        store.Escalate(ticketId, author, reference);
        return reference;
    }
}
