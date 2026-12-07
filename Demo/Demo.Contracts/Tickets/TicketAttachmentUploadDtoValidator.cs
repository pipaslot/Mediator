namespace Demo.Contracts.Tickets;

/// <summary>
/// Validated as a part of every action carrying it. The size of the content is checked by the handler while reading it,
/// because the length declared by the client can not be trusted.
/// </summary>
public sealed class TicketAttachmentUploadDtoValidator : AbstractValidator<TicketAttachmentUploadDto>
{
    public const int FileNameMaxLength = 255;

    public TicketAttachmentUploadDtoValidator()
    {
        RuleFor(x => x.FileName).NotEmpty().MaximumLength(FileNameMaxLength);
    }
}
