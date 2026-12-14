namespace Demo.Contracts.Tickets;

/// <summary>
/// The timeline is a collection of an interface type, so the serializer has to transfer the concrete type of every item
/// </summary>
public interface ITicketTimelineItemDto
{
    DateTime At { get; }

    string Author { get; }
}
