using Demo.Contracts;
using Demo.Contracts.Tickets;

namespace Demo.Server.Infrastructure.Tickets;

/// <summary>
/// In-memory storage shared by all users. Every method takes the lock and returns immutable snapshots only.
/// </summary>
public class TicketStore
{
    private readonly object _lock = new();
    private readonly Dictionary<int, Ticket> _tickets = [];
    private readonly List<(string User, string Query)> _cancelledSearches = [];
    private int _lastId;

    public TicketStore()
    {
        var printer = Create("alice", "Printer does not print", "The printer on the second floor only blinks.", null);
        Create("alice", "VPN keeps disconnecting", "It drops every few minutes.", null);
        var monitor = Create("carol", "New monitor", "My monitor has dead pixels.", null);

        Assign(printer, "bob");
        AddComment(printer, "bob", "Did you try to restart it?");
        Assign(monitor, "bob");
        Close(monitor, "bob");
    }

    public TicketListItemDto? Find(int id)
    {
        lock (_lock)
        {
            return _tickets.TryGetValue(id, out var ticket) ? ticket.ToSummary() : null;
        }
    }

    /// <param name="owner">Return tickets of this customer only, or all of them when null</param>
    public TicketListItemDto[] List(string? owner)
    {
        lock (_lock)
        {
            return _tickets.Values
                .Where(t => owner is null || t.Owner == owner)
                .OrderByDescending(t => t.Id)
                .Select(t => t.ToSummary())
                .ToArray();
        }
    }

    public TicketDetailDto GetDetail(int id)
    {
        lock (_lock)
        {
            var ticket = _tickets[id];
            return new TicketDetailDto(
                ticket.ToSummary(),
                ticket.Description,
                [.. ticket.Timeline],
                ticket.Attachments.Select(a => new TicketAttachmentDto(a.Id, a.File.FileName, a.File.Content.Length)).ToArray(),
                [.. ticket.History]);
        }
    }

    public FileDownloadDto? FindAttachment(int ticketId, Guid attachmentId)
    {
        lock (_lock)
        {
            return _tickets[ticketId].Attachments.FirstOrDefault(a => a.Id == attachmentId).File;
        }
    }

    public int Create(string owner, string title, string description, FileDownloadDto? attachment)
    {
        lock (_lock)
        {
            var ticket = new Ticket(++_lastId, owner, title, description, DateTime.UtcNow);
            ticket.Timeline.Add(new TicketStatusChangedDto(ticket.CreatedAt, owner, TicketStatus.New));
            if (attachment is not null)
            {
                ticket.Attachments.Add((Guid.NewGuid(), attachment));
                ticket.Timeline.Add(new TicketAttachmentAddedDto(ticket.CreatedAt, owner, attachment.FileName));
            }

            _tickets.Add(ticket.Id, ticket);
            return ticket.Id;
        }
    }

    public void Assign(int id, string agent)
    {
        lock (_lock)
        {
            var ticket = _tickets[id];
            ticket.AssignedTo = agent;
            ticket.Status = TicketStatus.Assigned;
            ticket.Timeline.Add(new TicketStatusChangedDto(DateTime.UtcNow, agent, ticket.Status));
        }
    }

    public void AddComment(int id, string author, string text)
    {
        lock (_lock)
        {
            _tickets[id].Timeline.Add(new TicketCommentAddedDto(DateTime.UtcNow, author, text));
        }
    }

    public void Close(int id, string author)
    {
        lock (_lock)
        {
            var ticket = _tickets[id];
            ticket.Status = TicketStatus.Closed;
            ticket.Timeline.Add(new TicketStatusChangedDto(DateTime.UtcNow, author, ticket.Status));
        }
    }

    public void Audit(int id, string user, string action)
    {
        lock (_lock)
        {
            _tickets[id].History.Add(new TicketAuditEntryDto(DateTime.UtcNow, user, action));
        }
    }

    public void RecordCancelledSearch(string user, string query)
    {
        lock (_lock)
        {
            _cancelledSearches.Add((user, query));
        }
    }

    public string[] GetCancelledSearches(string user)
    {
        lock (_lock)
        {
            return _cancelledSearches.Where(s => s.User == user).Select(s => s.Query).ToArray();
        }
    }

    private class Ticket(int id, string owner, string title, string description, DateTime createdAt)
    {
        public int Id { get; } = id;
        public string Title { get; } = title;
        public string Owner { get; } = owner;
        public string Description { get; } = description;
        public DateTime CreatedAt { get; } = createdAt;
        public string? AssignedTo { get; set; }
        public TicketStatus Status { get; set; }
        public List<ITicketTimelineItemDto> Timeline { get; } = [];
        public List<(Guid Id, FileDownloadDto File)> Attachments { get; } = [];
        public List<TicketAuditEntryDto> History { get; } = [];

        public TicketListItemDto ToSummary() => new(Id, Title, Owner, AssignedTo, Status, CreatedAt);
    }
}
