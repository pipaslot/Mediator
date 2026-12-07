using Demo.Contracts;
using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Exceptions;
using Demo.Server.Infrastructure.Identity;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Notifications;

namespace Demo.Server.Handlers.Tickets;

public class TicketCreateCommandHandler(TicketStore store, CurrentUser user, INotificationProvider notifications) : IMessageHandler<TicketCreateCommand>
{
    public async Task Handle(TicketCreateCommand action, CancellationToken cancellationToken)
    {
        var attachment = action.Attachment is null
            ? null
            : await Read(action.Attachment, cancellationToken);
        var id = store.Create(user.Name, action.Title.Trim(), action.Description, attachment);
        notifications.AddSuccess($"Ticket #{id} was created.");
    }

    private static async Task<FileDownloadDto> Read(TicketAttachmentUploadDto upload, CancellationToken cancellationToken)
    {
        // The length declared by the client can not be trusted, so the limit is checked while reading
        using var content = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = await upload.Content.ReadAsync(buffer, cancellationToken)) > 0)
        {
            content.Write(buffer, 0, read);
            if (content.Length > TicketAttachmentUploadDto.MaxSize)
            {
                throw new ValidationException([$"Attachment can not be bigger than {TicketAttachmentUploadDto.MaxSize / 1024 / 1024} MB."]);
            }
        }

        var contentType = string.IsNullOrWhiteSpace(upload.ContentType) ? "application/octet-stream" : upload.ContentType;
        return new FileDownloadDto(Path.GetFileName(upload.FileName), contentType, content.ToArray());
    }
}
