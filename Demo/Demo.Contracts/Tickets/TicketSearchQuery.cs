namespace Demo.Contracts.Tickets;

/// <summary>
/// Intentionally slow, so it can be cancelled
/// </summary>
[AuthenticatedPolicy]
public record TicketSearchQuery(string Query) : IRequest<TicketListItemDto[]>;
