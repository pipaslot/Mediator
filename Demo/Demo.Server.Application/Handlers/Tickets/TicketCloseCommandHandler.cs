using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Notifications;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketCloseCommandHandler(TicketStore store, IClaimPrincipalAccessor user, ICustomerNotifier customerNotifier, INotificationProvider notifications)
    : ICommandHandler<TicketCloseCommand>, IHandlerAuthorization<TicketCloseCommand>
{
    public IPolicy Authorize(TicketCloseCommand action) => TicketPolicies.Access(store, user, action.TicketId, ticket => TicketPolicies.Close(ticket, user));

    public async Task Handle(TicketCloseCommand action, CancellationToken cancellationToken)
    {
        store.Close(action.TicketId, user.UserName());

        // A service, not a nested mediator call: it needs no authorization of its own and a background service can call it too
        var owner = store.Find(action.TicketId)!.Owner;
        await customerNotifier.TicketClosed(action.TicketId, owner, cancellationToken);
        notifications.AddSuccess($"Ticket #{action.TicketId} was closed, {owner} has been notified.");
    }
}
