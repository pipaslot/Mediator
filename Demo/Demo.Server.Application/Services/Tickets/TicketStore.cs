using Demo.Contracts;
using Demo.Contracts.Tickets;

namespace Demo.Server.Application.Services.Tickets;

/// <summary>
/// In-memory storage shared by all users. Every method takes the lock and returns immutable snapshots only.
/// </summary>
/// <remarks>
/// The handlers authorize against a snapshot read under another lock, so a concurrent request may change the ticket
/// in between. The write methods therefore check the state again and throw <see cref="TicketConflictException"/>.
/// </remarks>
internal class TicketStore
{
    /// <summary>Everything is kept in memory, so the uploaded attachments together must fit this size</summary>
    public const long MaxAttachmentsSize = 100 * 1024 * 1024;

    /// <summary>Only the latest started and cancelled searches of every user are kept</summary>
    public const int MaxRecordedSearchesPerUser = 20;

    private readonly object _lock = new();
    private readonly Dictionary<int, Ticket> _tickets = [];
    private readonly Dictionary<string, Queue<string>> _startedSearches = [];
    private readonly Dictionary<string, Queue<string>> _cancelledSearches = [];
    private long _attachmentsSize;
    private int _lastId;

    public TicketStore()
    {
        var printer = Create("alice", "Printer does not print", "The printer on the second floor only blinks.", null);
        Create("alice", "VPN keeps disconnecting", "It drops every few minutes.", null);
        var monitor = Create("carol", "New monitor", "My monitor has dead pixels.", null);

        Assign(printer, "bob");
        AddComment(printer, "bob", "Did you try to restart it?", []);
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

    /// <summary>Tickets of all customers, for the staff only</summary>
    public TicketListItemDto[] ListAll() => List(_ => true);

    /// <summary>Tickets of one customer</summary>
    /// <exception cref="ArgumentException">The owner is empty, e.g. the name of an anonymous user</exception>
    public TicketListItemDto[] ListOwnedBy(string owner)
    {
        ArgumentException.ThrowIfNullOrEmpty(owner);
        return List(t => t.Owner == owner);
    }

    private TicketListItemDto[] List(Func<Ticket, bool> filter)
    {
        lock (_lock)
        {
            return _tickets.Values
                .Where(filter)
                .OrderByDescending(t => t.Id)
                .Select(t => t.ToSummary())
                .ToArray();
        }
    }

    /// <summary>New tickets created before the given time, which have not been escalated yet</summary>
    public int[] ListUnescalatedNewCreatedBefore(DateTime createdBefore)
    {
        lock (_lock)
        {
            return _tickets.Values
                .Where(t => t.Status == TicketStatus.New
                    && t.CreatedAt < createdBefore
                    && !t.Timeline.OfType<TicketEscalatedDto>().Any())
                .Select(t => t.Id)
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

    public TicketAttachmentFile? FindAttachment(int ticketId, Guid attachmentId)
    {
        lock (_lock)
        {
            return _tickets[ticketId].Attachments.FirstOrDefault(a => a.Id == attachmentId).File;
        }
    }

    public int Create(string owner, string title, string description, TicketAttachmentFile? attachment)
    {
        lock (_lock)
        {
            TicketAttachmentFile[] attachments = attachment is null ? [] : [attachment];
            CheckAttachmentsSpace(attachments);
            var ticket = new Ticket(++_lastId, owner, title, description, DateTime.UtcNow);
            ticket.Timeline.Add(new TicketStatusChangedDto(ticket.CreatedAt, owner, TicketStatus.New));
            AddAttachments(ticket, owner, ticket.CreatedAt, attachments);
            _tickets.Add(ticket.Id, ticket);
            return ticket.Id;
        }
    }

    public void Assign(int id, string agent)
    {
        lock (_lock)
        {
            var ticket = GetOpen(id);
            if (ticket.AssignedTo is not null)
            {
                throw new TicketConflictException($"The ticket is already assigned to {ticket.AssignedTo}.");
            }

            ticket.AssignedTo = agent;
            ticket.Status = TicketStatus.Assigned;
            ticket.Timeline.Add(new TicketStatusChangedDto(DateTime.UtcNow, agent, ticket.Status));
        }
    }

    public void AddComment(int id, string author, string text, TicketAttachmentFile[] attachments)
    {
        lock (_lock)
        {
            var ticket = GetOpen(id);
            CheckAttachmentsSpace(attachments);
            var at = DateTime.UtcNow;
            ticket.Timeline.Add(new TicketCommentAddedDto(at, author, text));
            AddAttachments(ticket, author, at, attachments);
        }
    }

    public void Close(int id, string author)
    {
        lock (_lock)
        {
            var ticket = GetOpen(id);
            ticket.Status = TicketStatus.Closed;
            ticket.Timeline.Add(new TicketStatusChangedDto(DateTime.UtcNow, author, ticket.Status));
        }
    }

    public void Escalate(int id, string author, string externalReference)
    {
        lock (_lock)
        {
            GetOpen(id).Timeline.Add(new TicketEscalatedDto(DateTime.UtcNow, author, externalReference));
        }
    }

    public void Audit(int id, string user, string action)
    {
        lock (_lock)
        {
            _tickets[id].History.Add(new TicketAuditEntryDto(DateTime.UtcNow, user, action));
        }
    }

    public void RecordStartedSearch(string user, string query) => RecordSearch(_startedSearches, user, query);

    public string[] GetStartedSearches(string user) => GetSearches(_startedSearches, user);

    public void RecordCancelledSearch(string user, string query) => RecordSearch(_cancelledSearches, user, query);

    public string[] GetCancelledSearches(string user) => GetSearches(_cancelledSearches, user);

    private void RecordSearch(Dictionary<string, Queue<string>> log, string user, string query)
    {
        lock (_lock)
        {
            if (!log.TryGetValue(user, out var searches))
            {
                log[user] = searches = new Queue<string>();
            }

            searches.Enqueue(query);
            while (searches.Count > MaxRecordedSearchesPerUser)
            {
                searches.Dequeue();
            }
        }
    }

    private string[] GetSearches(Dictionary<string, Queue<string>> log, string user)
    {
        lock (_lock)
        {
            return log.TryGetValue(user, out var searches) ? searches.ToArray() : [];
        }
    }

    /// <summary>Must be called under the lock, before anything is changed</summary>
    private void CheckAttachmentsSpace(TicketAttachmentFile[] attachments)
    {
        if (_attachmentsSize + attachments.Sum(a => (long)a.Content.Length) > MaxAttachmentsSize)
        {
            throw new TicketConflictException("The storage for attachments is full.");
        }
    }

    /// <summary>Must be called under the lock</summary>
    private void AddAttachments(Ticket ticket, string author, DateTime at, TicketAttachmentFile[] attachments)
    {
        foreach (var attachment in attachments)
        {
            _attachmentsSize += attachment.Content.Length;
            ticket.Attachments.Add((Guid.NewGuid(), attachment));
            ticket.Timeline.Add(new TicketAttachmentAddedDto(at, author, attachment.FileName));
        }
    }

    /// <summary>Must be called under the lock</summary>
    private Ticket GetOpen(int id)
    {
        var ticket = _tickets[id];
        return ticket.Status == TicketStatus.Closed
            ? throw new TicketConflictException("The ticket has been closed in the meantime.")
            : ticket;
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
        public List<(Guid Id, TicketAttachmentFile File)> Attachments { get; } = [];
        public List<TicketAuditEntryDto> History { get; } = [];

        public TicketListItemDto ToSummary() => new(Id, Title, Owner, AssignedTo, Status, CreatedAt);
    }
}
