using Demo.Contracts.Tickets;
using Demo.Server.Application.Infrastructure.Identity;
using Demo.Server.Application.Infrastructure.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Notifications;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketCreateCommandHandler(TicketStore store, CurrentUser user, INotificationProvider notifications) : IMessageHandler<TicketCreateCommand>
{
    public async Task Handle(TicketCreateCommand action, CancellationToken cancellationToken)
    {
        var attachment = action.Attachment is null
            ? null
            : (await TicketAttachmentReader.Read([action.Attachment], cancellationToken))[0];
        var id = store.Create(user.Name, action.Data.Title.Trim(), action.Data.Description, attachment);
        notifications.AddSuccess($"Ticket #{id} was created.");
    }
}
