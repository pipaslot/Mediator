namespace Demo.Contracts.Tickets;

/// <summary>
/// Written by a server middleware for every successful command executed against a ticket
/// </summary>
public record TicketAuditEntryDto(DateTime At, string User, string Action);
