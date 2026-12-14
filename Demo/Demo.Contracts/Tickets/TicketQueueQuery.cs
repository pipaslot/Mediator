using Demo.Contracts.Identity;

namespace Demo.Contracts.Tickets;

/// <summary>Open tickets waiting for the staff</summary>
[RolePolicy(Operator.Or, Roles.Agent, Roles.Admin)]
public record TicketQueueQuery : IRequest<TicketListItemDto[]>;
