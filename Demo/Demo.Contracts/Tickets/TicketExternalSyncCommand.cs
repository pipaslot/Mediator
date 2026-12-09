using Demo.Contracts.Identity;

namespace Demo.Contracts.Tickets;

/// <summary>
/// Internal action dispatched only by the server: creates an incident in the helpdesk of the vendor. Called directly, over
/// HTTP or from a component, it is denied by <see cref="InternalPolicyAttribute"/>.
/// </summary>
/// <returns>Reference of the incident in the vendor's system</returns>
[InternalPolicy]
public record TicketExternalSyncCommand(int TicketId) : IRequest<string>;
