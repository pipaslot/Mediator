namespace Demo.Contracts.Tickets;

/// <summary>
/// A command changing an existing ticket. The server records it into the history of the ticket.
/// </summary>
public interface ITicketCommand : ICommand
{
    int TicketId { get; }
}
