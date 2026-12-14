namespace Demo.Contracts.Tickets;

public record TicketEscalatedDto(DateTime At, string Author, string ExternalReference) : ITicketTimelineItemDto;
