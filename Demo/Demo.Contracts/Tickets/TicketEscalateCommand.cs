namespace Demo.Contracts.Tickets;

/// <summary>
/// Hands the ticket over to the helpdesk of the vendor. Authorized by its handler on the server, because the decision
/// depends on the state of the ticket.
/// </summary>
/// <remarks>
/// The vendor's system can fail for reasons the user can do nothing about. The handler tells the user that the escalation
/// was requested before it calls the vendor, so the warning is shown also when the call fails.
/// </remarks>
public record TicketEscalateCommand(int TicketId) : ITicketCommand;
