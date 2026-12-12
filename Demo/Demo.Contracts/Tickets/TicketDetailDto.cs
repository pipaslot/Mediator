namespace Demo.Contracts.Tickets;

public record TicketDetailDto(
    TicketListItemDto Ticket,
    string Description,
    ITicketTimelineItemDto[] Timeline,
    TicketAttachmentDto[] Attachments,
    TicketAuditEntryDto[] History)
{
    /// <summary>Whether the current user can assign the ticket to himself</summary>
    public Permit CanAssign { get; init; }

    /// <summary>Whether the current user can close the ticket</summary>
    public Permit CanClose { get; init; }

    /// <summary>Whether the current user can escalate the ticket to the vendor</summary>
    public Permit CanEscalate { get; init; }
}
