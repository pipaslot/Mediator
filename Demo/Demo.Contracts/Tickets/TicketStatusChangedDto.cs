namespace Demo.Contracts.Tickets;

public record TicketStatusChangedDto(DateTime At, string Author, TicketStatus Status) : ITicketTimelineItemDto;
