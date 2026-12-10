namespace Demo.Server.Application.Infrastructure.Tickets;

/// <summary>
/// Sends messages to customers. It may consult the customer's settings, but it does not check permissions: it is not an
/// action, so it can not be called over HTTP, and its callers (handlers after the policy of their action, background
/// services) have decided already. An interface, so that a test can replace the side effect.
/// </summary>
/// <remarks>
/// Knows nothing about the user interface, a background service has none. The handler tells the user what happened.
/// </remarks>
internal interface ICustomerNotifier
{
    Task TicketClosed(int ticketId, string customer, CancellationToken cancellationToken);
}
