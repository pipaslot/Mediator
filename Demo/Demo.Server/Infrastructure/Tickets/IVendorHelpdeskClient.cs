namespace Demo.Server.Infrastructure.Tickets;

/// <summary>
/// Helpdesk of the vendor, an external system. An interface, so that a test can replace the external call.
/// </summary>
public interface IVendorHelpdeskClient
{
    /// <returns>Reference of the incident in the vendor's system</returns>
    Task<string> CreateIncident(int ticketId, string title, CancellationToken cancellationToken);
}
