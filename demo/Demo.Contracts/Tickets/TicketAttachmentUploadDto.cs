namespace Demo.Contracts.Tickets;

/// <summary>
/// The content is streamed beside the JSON payload when the action is sent over HTTP
/// </summary>
public record TicketAttachmentUploadDto(string FileName, string ContentType, Stream Content)
{
    public const int MaxSize = 5 * 1024 * 1024;
}
