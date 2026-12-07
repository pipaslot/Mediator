namespace Demo.Contracts.Tickets;

[AuthenticatedPolicy]
public record TicketCreateCommand(string Title, string Description, TicketAttachmentUploadDto? Attachment = null) : IMessage, IValidable
{
    public const int MaxTitleLength = 100;

    public string[] Validate()
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            return ["Title is required."];
        }

        return Title.Length > MaxTitleLength
            ? [$"Title can not be longer than {MaxTitleLength} characters."]
            : [];
    }
}
