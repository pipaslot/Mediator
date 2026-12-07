namespace Demo.Contracts.Tickets;

/// <summary>
/// Internal action dispatched only by the server. A direct call over HTTP is rejected.
/// </summary>
[AuthenticatedPolicy]
public record TicketCustomerNotifyCommand(int TicketId) : IMessage;
