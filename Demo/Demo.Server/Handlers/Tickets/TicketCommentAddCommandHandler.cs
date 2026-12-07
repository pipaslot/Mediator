using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Identity;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Handlers.Tickets;

public class TicketCommentAddCommandHandler(TicketStore store, CurrentUser user)
    : IMessageHandler<TicketCommentAddCommand>, IHandlerAuthorization<TicketCommentAddCommand>
{
    public IPolicy Authorize(TicketCommentAddCommand action) => TicketPolicies.Access(store, user, action.TicketId, ticket =>
    [
        Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "Closed tickets can not be commented.")
    ]);

    public Task Handle(TicketCommentAddCommand action, CancellationToken cancellationToken)
    {
        store.AddComment(action.TicketId, user.Name, action.Data.Text.Trim());
        return Task.CompletedTask;
    }
}
