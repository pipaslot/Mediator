namespace Demo.Contracts.Tickets;

public record TicketListItemDto(int Id, string Title, string Owner, string? AssignedTo, TicketStatus Status, DateTime CreatedAt)
{
    /// <summary>
    /// Whether the current user can assign the ticket to himself. Filled only by <see cref="TicketQueueQuery"/>, whose page offers the action in each row.
    /// Left unset (<see cref="Permit"/> defaults to unavailable) the button stays hidden.
    /// </summary>
    public Permit CanAssign { get; init; }
}
