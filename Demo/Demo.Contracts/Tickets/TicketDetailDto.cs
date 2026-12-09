namespace Demo.Contracts.Tickets;

public record TicketDetailDto(
    TicketListItemDto Ticket,
    string Description,
    ITicketTimelineItemDto[] Timeline,
    TicketAttachmentDto[] Attachments,
    TicketAuditEntryDto[] History);
