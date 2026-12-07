namespace Demo.Server.Infrastructure.Tickets;

/// <summary>
/// The ticket changed after the action was authorized, e.g. another agent closed it in the meantime.
/// The message is written for the user.
/// </summary>
public class TicketConflictException(string message) : Exception(message);
