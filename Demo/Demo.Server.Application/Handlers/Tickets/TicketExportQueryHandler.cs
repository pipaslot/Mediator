using Demo.Contracts;
using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using System.Text;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketExportQueryHandler(TicketStore store, IClaimPrincipalAccessor user) : IRequestHandler<TicketExportQuery, FileDownloadDto>
{
    public Task<FileDownloadDto> Handle(TicketExportQuery action, CancellationToken cancellationToken)
    {
        var csv = new StringBuilder("Id,Title,Owner,AssignedTo,Status\r\n");
        foreach (var ticket in TicketPolicies.Visible(store, user.UserName(), user.IsStaff()))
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
