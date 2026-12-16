namespace Demo.Contracts.Tickets;

/// <summary>
/// Authorized by its handler on the server, because the decision depends on the state of the ticket
/// </summary>
/// <remarks>
/// The attachments are not a part of <see cref="TicketCommentAddDto"/>, because their content is a stream read only on submit.
/// Over HTTP every stream is sent as a separate part of one multipart request.
/// </remarks>
public record TicketCommentAddCommand(int TicketId, TicketCommentAddDto Data, TicketAttachmentUploadDto[]? Attachments = null) : ITicketCommand
{
    public const int MaxAttachments = 3;
}
