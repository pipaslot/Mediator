namespace Demo.Contracts.Tickets;

/// <summary>
/// The attachment is not a part of <see cref="TicketCreateDto"/>, because its content is a stream read only on submit
/// </summary>
[AuthenticatedPolicy]
public record TicketCreateCommand(TicketCreateDto Data, TicketAttachmentUploadDto? Attachment = null) : IMessage;
