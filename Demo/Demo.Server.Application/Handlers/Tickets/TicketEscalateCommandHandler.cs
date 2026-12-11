using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Notifications;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketEscalateCommandHandler(TicketStore store, IClaimPrincipalAccessor user, TicketEscalationService escalation, INotificationProvider notifications)
    : IMessageHandler<TicketEscalateCommand>, IHandlerAuthorization<TicketEscalateCommand>
{
    public IPolicy Authorize(TicketEscalateCommand action) => TicketPolicies.Access(store, user, action.TicketId, ticket =>
    [
        Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "Closed tickets can not be escalated."),
        Rule.DenyOrAllow(!user.IsStaff(), "Only the staff can escalate a ticket.")
    ]);

    public async Task Handle(TicketEscalateCommand action, CancellationToken cancellationToken)
    {
        // Added before the call that may fail, so the user sees it next to the error too
        notifications.AddWarning($"Escalation of ticket #{action.TicketId} was requested.");

        // The same service escalates overdue tickets in the background. Its exception fails this command, and the user
        // gets the generic error message.
        var reference = await escalation.Escalate(action.TicketId, user.UserName(), cancellationToken);
        notifications.AddSuccess($"Ticket #{action.TicketId} was escalated as {reference}.");
    }
}
