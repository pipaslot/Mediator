namespace Demo.Contracts.Tickets;

/// <summary>
/// Internal action dispatched only by the server: creates an incident in the helpdesk of the vendor. A direct call over
/// HTTP is rejected.
/// </summary>
/// <returns>Reference of the incident in the vendor's system</returns>
[AuthenticatedPolicy]
public record TicketExternalSyncCommand(int TicketId) : IRequest<string>;
