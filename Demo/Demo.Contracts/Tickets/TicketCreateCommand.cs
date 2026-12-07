namespace Demo.Contracts.Tickets;

[AuthenticatedPolicy]
public record TicketCreateCommand(string Title, string Description, TicketAttachmentUploadDto? Attachment = null) : IMessage
{
    public const int MaxTitleLength = 100;
}
