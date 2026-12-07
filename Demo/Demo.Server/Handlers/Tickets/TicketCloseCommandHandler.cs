using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Identity;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Handlers.Tickets;

public class TicketCloseCommandHandler(TicketStore store, CurrentUser user, IMediator mediator)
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
