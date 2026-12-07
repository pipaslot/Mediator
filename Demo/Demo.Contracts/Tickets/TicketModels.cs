namespace Demo.Contracts.Tickets;

public enum TicketStatus
{
    New,
    Assigned,
    Closed
}

public record TicketSummary(int Id, string Title, string Owner, string? AssignedTo, TicketStatus Status, DateTime CreatedAt);

public record TicketDetail(
    TicketSummary Ticket,
    string Description,
    ITicketEvent[] Timeline,
    AttachmentInfo[] Attachments,
    AuditEntry[] History);

public record AttachmentInfo(Guid Id, string FileName, long Size);

/// <summary>
/// Written by a server middleware for every successful command executed against a ticket
/// </summary>
public record AuditEntry(DateTime At, string User, string Action);

/// <summary>
/// The timeline is a collection of an interface type, so the serializer has to transfer the concrete type of every item
/// </summary>
public interface ITicketEvent
{
    DateTime At { get; }

    string Author { get; }
}

public record StatusChanged(DateTime At, string Author, TicketStatus Status) : ITicketEvent;

public record CommentAdded(DateTime At, string Author, string Text) : ITicketEvent;

public record AttachmentAdded(DateTime At, string Author, string FileName) : ITicketEvent;
