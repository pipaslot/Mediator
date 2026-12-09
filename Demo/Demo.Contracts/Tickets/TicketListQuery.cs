namespace Demo.Contracts.Tickets;

/// <summary>Customers get their own tickets, agents and admins get all of them</summary>
[AuthenticatedPolicy]
public record TicketListQuery : IRequest<TicketListItemDto[]>;
