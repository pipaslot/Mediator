using Demo.Contracts.Identity;

namespace Demo.Contracts.Tickets;

/// <summary>
/// Internal action dispatched only by the server. Called directly, over HTTP or from a component, it is denied by
/// <see cref="InternalPolicyAttribute"/>.
/// </summary>
[InternalPolicy]
public record TicketCustomerNotifyCommand(int TicketId) : IMessage;
