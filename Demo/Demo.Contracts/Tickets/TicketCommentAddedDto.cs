namespace Demo.Contracts.Tickets;

public record TicketCommentAddedDto(DateTime At, string Author, string Text) : ITicketTimelineItemDto;
