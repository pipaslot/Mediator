namespace Demo.Contracts.Tickets;

public record TicketAttachmentAddedDto(DateTime At, string Author, string FileName) : ITicketTimelineItemDto;
