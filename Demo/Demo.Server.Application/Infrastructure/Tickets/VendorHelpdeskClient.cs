namespace Demo.Server.Application.Infrastructure.Tickets;

/// <summary>
/// Fake client of the helpdesk of a vendor, a real one would call its HTTP API. It fails for every ticket whose title
/// contains <see cref="FailingTitle"/>, to show an unexpected failure of an external system. The message of the exception
/// is written for the log, not for the user.
/// </summary>
internal class VendorHelpdeskClient : IVendorHelpdeskClient
{
    public const string FailingTitle = "outage";

    public Task<string> CreateIncident(int ticketId, string title, CancellationToken cancellationToken)
    {
        if (title.Contains(FailingTitle, StringComparison.OrdinalIgnoreCase))
        {
            throw new HttpRequestException("POST https://helpdesk.vendor.internal/api/incidents returned 503 Service Unavailable.");
        }

        return Task.FromResult($"VENDOR-{ticketId:D5}");
    }
}
