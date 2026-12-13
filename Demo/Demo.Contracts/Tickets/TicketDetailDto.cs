namespace Demo.Contracts.Tickets;

public record TicketDetailDto(
    TicketListItemDto Ticket,
    string Description,
    ITicketTimelineItemDto[] Timeline,
    TicketAttachmentDto[] Attachments,
    TicketAuditEntryDto[] History)
{
    /// <summary>Whether the current user can assign the ticket to himself</summary>
    public RuleSet? CanAssign { get; init; }

    /// <summary>Whether the current user can close the ticket</summary>
    public RuleSet? CanClose { get; init; }

    /// <summary>Whether the current user can escalate the ticket to the vendor</summary>
    public RuleSet? CanEscalate { get; init; }

    /// <summary>Whether the current user can comment the ticket</summary>
    public RuleSet? CanAddComment { get; init; }
}
