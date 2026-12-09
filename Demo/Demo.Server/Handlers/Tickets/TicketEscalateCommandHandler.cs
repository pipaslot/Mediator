using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Identity;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Notifications;

namespace Demo.Server.Handlers.Tickets;

public class TicketEscalateCommandHandler(TicketStore store, CurrentUser user, IMediator mediator, INotificationProvider notifications)
    : IMessageHandler<TicketEscalateCommand>, IHandlerAuthorization<TicketEscalateCommand>
{
    public IPolicy Authorize(TicketEscalateCommand action) => TicketPolicies.Access(store, user, action.TicketId, ticket =>
    [
        Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "Closed tickets can not be escalated."),
        Rule.DenyOrAllow(!user.IsStaff, "Only the staff can escalate a ticket.")
    ]);

    public async Task Handle(TicketEscalateCommand action, CancellationToken cancellationToken)
    {
        // Added before the call that may fail, so the user sees it next to the error too
        notifications.AddWarning($"Escalation of ticket #{action.TicketId} was requested.");

        // A nested call. Its exception fails this command too, and the user gets the generic error message.
        var reference = await mediator.ExecuteUnhandled(new TicketExternalSyncCommand(action.TicketId), cancellationToken);

        store.Escalate(action.TicketId, user.Name, reference);
        notifications.AddSuccess($"Ticket #{action.TicketId} was escalated as {reference}.");
    }
}
