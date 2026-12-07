namespace Demo.Contracts.Tickets;

/// <summary>Queries of the current user whose search was cancelled before it finished</summary>
[AuthenticatedPolicy]
public record TicketSearchCancelledListQuery : IRequest<string[]>;
