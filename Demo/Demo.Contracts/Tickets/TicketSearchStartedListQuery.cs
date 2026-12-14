namespace Demo.Contracts.Tickets;

/// <summary>Queries of the current user whose search reached the handler, whether it finished or not</summary>
[AuthenticatedPolicy]
public record TicketSearchStartedListQuery : IRequest<string[]>;
