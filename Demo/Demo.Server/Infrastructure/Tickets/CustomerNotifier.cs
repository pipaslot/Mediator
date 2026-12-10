namespace Demo.Server.Infrastructure.Tickets;

/// <summary>
/// Fake sender of messages to customers, a real one would send an e-mail. It may consult the customer's settings, but it
/// does not check permissions: it is not an action, so it can not be called over HTTP, and its callers (handlers after the
/// policy of their action, background services) have decided already.
/// </summary>
/// <remarks>
/// Knows nothing about the user interface, a background service has none. The handler tells the user what happened.
/// </remarks>
public class CustomerNotifier(ILogger<CustomerNotifier> logger)
{
    public Task TicketClosed(int ticketId, string customer, CancellationToken cancellationToken)
    {
        logger.LogInformation("Ticket #{TicketId} was closed, an e-mail would be sent to {Customer}.", ticketId, customer);
        return Task.CompletedTask;
    }
}
