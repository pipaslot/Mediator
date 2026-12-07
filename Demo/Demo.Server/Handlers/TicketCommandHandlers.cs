using Demo.Server.Auth;
using Demo.Server.MediatorMiddlewares;
using Demo.Server.Tickets;
using Demo.Contracts;
using Demo.Contracts.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Notifications;

namespace Demo.Server.Handlers;

public class CreateTicketHandler(TicketStore store, CurrentUser user, INotificationProvider notifications) : IMessageHandler<TicketCreateCommand>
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

public class AssignTicketHandler(TicketStore store, CurrentUser user)
    : IMessageHandler<TicketAssignCommand>, IHandlerAuthorization<TicketAssignCommand>
{
    public IPolicy Authorize(TicketAssignCommand action) => TicketPolicies.Access(store, user, action.TicketId, ticket =>
    [
        Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "The ticket is closed."),
        Rule.DenyOrAllow(!user.IsStaff, "Only agents and admins can assign tickets.")
    ]);

    public Task Handle(TicketAssignCommand action, CancellationToken cancellationToken)
    {
        store.Assign(action.TicketId, user.Name);
        return Task.CompletedTask;
    }
}

public class AddCommentHandler(TicketStore store, CurrentUser user)
    : IMessageHandler<TicketCommentAddCommand>, IHandlerAuthorization<TicketCommentAddCommand>
{
    public IPolicy Authorize(TicketCommentAddCommand action) => TicketPolicies.Access(store, user, action.TicketId, ticket =>
    [
        Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "Closed tickets can not be commented.")
    ]);

    public Task Handle(TicketCommentAddCommand action, CancellationToken cancellationToken)
    {
        store.AddComment(action.TicketId, user.Name, action.Text.Trim());
        return Task.CompletedTask;
    }
}

public class CloseTicketHandler(TicketStore store, CurrentUser user, IMediator mediator)
    : IMessageHandler<TicketCloseCommand>, IHandlerAuthorization<TicketCloseCommand>
{
    public IPolicy Authorize(TicketCloseCommand action) => TicketPolicies.Access(store, user, action.TicketId, ticket =>
    [
        Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "The ticket is already closed."),
        Rule.DenyOrAllow(!user.IsAdmin && ticket.AssignedTo != user.Name, "Only the assigned agent or an admin can close the ticket.")
    ]);

    public async Task Handle(TicketCloseCommand action, CancellationToken cancellationToken)
    {
        store.Close(action.TicketId, user.Name);

        // A nested call. Its notifications are propagated into the response of this action.
        await mediator.DispatchUnhandled(new TicketCustomerNotifyCommand(action.TicketId), cancellationToken);
    }
}

public class NotifyCustomerHandler(TicketStore store, INotificationProvider notifications) : IMessageHandler<TicketCustomerNotifyCommand>
{
    public Task Handle(TicketCustomerNotifyCommand action, CancellationToken cancellationToken)
    {
        // A real application would send an e-mail here
        var owner = store.Find(action.TicketId)?.Owner;
        notifications.AddSuccess($"Ticket #{action.TicketId} was closed, {owner} has been notified.");
        return Task.CompletedTask;
    }
}
