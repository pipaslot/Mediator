namespace Demo.Contracts.Tickets;

/// <summary>
/// Assign the ticket to the current user. Authorized by its handler on the server, because the decision depends on the
/// state of the ticket.
/// </summary>
public record TicketAssignCommand(int TicketId) : ITicketCommand;
