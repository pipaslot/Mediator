using Demo.Contracts.Tickets;
using Demo.Server.Application.Infrastructure.Identity;
using Demo.Server.Application.Infrastructure.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Notifications;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketEscalateCommandHandler(TicketStore store, CurrentUser user, IVendorHelpdeskClient vendor, INotificationProvider notifications)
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

        // A service, not a nested mediator call. Its exception fails this command, and the user gets the generic error message.
        var ticket = store.Find(action.TicketId) ?? throw new TicketConflictException($"Ticket #{action.TicketId} does not exist.");
        var reference = await vendor.CreateIncident(ticket.Id, ticket.Title, cancellationToken);

        store.Escalate(action.TicketId, user.Name, reference);
        notifications.AddSuccess($"Ticket #{action.TicketId} was escalated as {reference}.");
    }
}
