using Demo.Server.Auth;
using Demo.Server.MediatorMiddlewares;
using Demo.Server.Tickets;
using Demo.Contracts;
using Demo.Contracts.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using System.Text;

namespace Demo.Server.Handlers;

public class GetTicketsHandler(TicketStore store, CurrentUser user) : IRequestHandler<TicketListQuery, TicketListItemDto[]>
{
    public Task<TicketListItemDto[]> Handle(TicketListQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.List(user.IsStaff ? null : user.Name));
    }
}

public class GetAgentQueueHandler(TicketStore store) : IRequestHandler<TicketQueueQuery, TicketListItemDto[]>
{
    public Task<TicketListItemDto[]> Handle(TicketQueueQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.List(null).Where(t => t.Status != TicketStatus.Closed).ToArray());
    }
}

public class GetTicketDetailHandler(TicketStore store, CurrentUser user)
    : IRequestHandler<TicketDetailQuery, TicketDetailDto>, IHandlerAuthorization<TicketDetailQuery>
{
    public IPolicy Authorize(TicketDetailQuery action) => TicketPolicies.Access(store, user, action.TicketId);

    public Task<TicketDetailDto> Handle(TicketDetailQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.GetDetail(action.TicketId));
    }
}

public class SearchTicketsHandler(TicketStore store, CurrentUser user) : IRequestHandler<TicketSearchQuery, TicketListItemDto[]>
{
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(2);

    public async Task<TicketListItemDto[]> Handle(TicketSearchQuery action, CancellationToken cancellationToken)
    {
        // Read before the delay, the user is not available anymore after the request was aborted
        var name = user.Name;
        var isStaff = user.IsStaff;
        try
        {
            await Task.Delay(Delay, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            store.RecordCancelledSearch(name, action.Query);
            throw;
        }

        return store.List(isStaff ? null : name)
            .Where(t => t.Title.Contains(action.Query, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }
}

public class GetCancelledSearchesHandler(TicketStore store, CurrentUser user) : IRequestHandler<TicketSearchCancelledListQuery, string[]>
{
    public Task<string[]> Handle(TicketSearchCancelledListQuery action, CancellationToken cancellationToken)
    {
        return Task.FromResult(store.GetCancelledSearches(user.Name));
    }
}

public class DownloadAttachmentHandler(TicketStore store, CurrentUser user)
    : IRequestHandler<TicketAttachmentDownloadQuery, FileDownloadDto>, IHandlerAuthorization<TicketAttachmentDownloadQuery>
{
    public IPolicy Authorize(TicketAttachmentDownloadQuery action) => TicketPolicies.Access(store, user, action.TicketId);

    public Task<FileDownloadDto> Handle(TicketAttachmentDownloadQuery action, CancellationToken cancellationToken)
    {
        var file = store.FindAttachment(action.TicketId, action.AttachmentId)
                   ?? throw new ValidationException(["The attachment does not exist."]);
        return Task.FromResult(file);
    }
}

public class ExportTicketsHandler(TicketStore store, CurrentUser user) : IRequestHandler<TicketExportQuery, FileDownloadDto>
{
    public Task<FileDownloadDto> Handle(TicketExportQuery action, CancellationToken cancellationToken)
    {
        var csv = new StringBuilder("Id,Title,Owner,AssignedTo,Status\r\n");
        foreach (var ticket in store.List(user.IsStaff ? null : user.Name))
        {
            csv.Append($"{ticket.Id},{Escape(ticket.Title)},{ticket.Owner},{ticket.AssignedTo},{ticket.Status}\r\n");
        }

        return Task.FromResult(new FileDownloadDto("tickets.csv", "text/csv; charset=utf-8", Encoding.UTF8.GetBytes(csv.ToString())));
    }

    private static string Escape(string value)
    {
        // Spreadsheets evaluate cells starting with these characters as formulas
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
        {
            value = "'" + value;
        }

        return $"\"{value.Replace("\"", "\"\"")}\"";
    }
}
