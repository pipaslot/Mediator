namespace Demo.Contracts.Tickets;

public record TicketListItemDto(int Id, string Title, string Owner, string? AssignedTo, TicketStatus Status, DateTime CreatedAt);
