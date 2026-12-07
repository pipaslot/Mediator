namespace Demo.Contracts.Tickets;

/// <summary>
/// Authorized by its handler on the server, because the decision depends on the state of the ticket
/// </summary>
public record TicketCommentAddCommand(int TicketId, string Text) : ITicketCommand, IValidable
{
    public string[] Validate()
    {
        return string.IsNullOrWhiteSpace(Text) ? ["Comment can not be empty."] : [];
    }
}
