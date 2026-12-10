using Microsoft.Extensions.Logging;

namespace Demo.Server.Application.Infrastructure.Tickets;

/// <summary>
/// Fake sender of messages to customers, a real one would send an e-mail
/// </summary>
internal class CustomerNotifier(ILogger<CustomerNotifier> logger) : ICustomerNotifier
{
    public Task TicketClosed(int ticketId, string customer, CancellationToken cancellationToken)
    {
        logger.LogInformation("Ticket #{TicketId} was closed, an e-mail would be sent to {Customer}.", ticketId, customer);
        return Task.CompletedTask;
    }
}
