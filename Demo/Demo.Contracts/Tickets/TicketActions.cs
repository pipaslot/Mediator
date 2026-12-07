using Demo.Contracts.Identity;

namespace Demo.Contracts.Tickets;

// Actions without a policy attribute are authorized by their handler on the server, because the decision depends on
// the state of the ticket.

/// <summary>
/// A command changing an existing ticket. The server records it into the history of the ticket.
/// </summary>
public interface ITicketCommand : IMessage
{
    int TicketId { get; }
}

/// <summary>Customers get their own tickets, agents and admins get all of them</summary>
[AuthenticatedPolicy]
public record GetTickets : IRequest<TicketSummary[]>;

/// <summary>Open tickets waiting for the staff</summary>
[RolePolicy(Operator.Or, Roles.Agent, Roles.Admin)]
public record GetAgentQueue : IRequest<TicketSummary[]>;

public record GetTicketDetail(int TicketId) : IRequest<TicketDetail>;

[AuthenticatedPolicy]
public record CreateTicket(string Title, string Description, AttachmentUpload? Attachment = null) : IMessage, IValidable
{
    public const int MaxTitleLength = 100;

    public string[] Validate()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            return ["Title is required."];
        }

        return Title.Length > MaxTitleLength
            ? [$"Title can not be longer than {MaxTitleLength} characters."]
            : [];
    }
}

/// <summary>
/// The content is streamed beside the JSON payload when the action is sent over HTTP
/// </summary>
public record AttachmentUpload(string FileName, string ContentType, Stream Content)
{
    public const int MaxSize = 5 * 1024 * 1024;
}

/// <summary>Assign the ticket to the current user</summary>
public record AssignTicket(int TicketId) : ITicketCommand;

public record AddComment(int TicketId, string Text) : ITicketCommand, IValidable
{
    public string[] Validate()
    {
        return string.IsNullOrWhiteSpace(Text) ? ["Comment can not be empty."] : [];
    }
}

public record CloseTicket(int TicketId) : ITicketCommand;

/// <summary>
/// Internal action dispatched only by the server. A direct call over HTTP is rejected.
/// </summary>
[AuthenticatedPolicy]
public record NotifyCustomer(int TicketId) : IMessage;

/// <summary>
/// Intentionally slow, so it can be cancelled
/// </summary>
[AuthenticatedPolicy]
public record SearchTickets(string Query) : IRequest<TicketSummary[]>;

/// <summary>Queries of the current user whose search was cancelled before it finished</summary>
[AuthenticatedPolicy]
public record GetCancelledSearches : IRequest<string[]>;

public record DownloadAttachment(int TicketId, Guid AttachmentId) : IRequest<FileDownload>, IHttpGetAllowed;

/// <summary>CSV with the same tickets as returned by <see cref="GetTickets"/></summary>
[AuthenticatedPolicy]
public record ExportTickets : IRequest<FileDownload>, IHttpGetAllowed;
