using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketAssignCommandHandler(TicketStore store, IClaimPrincipalAccessor user)
    : IMessageHandler<TicketAssignCommand>, IHandlerAuthorization<TicketAssignCommand>
{
    public IPolicy Authorize(TicketAssignCommand action) => TicketPolicies.Access(store, user, action.TicketId, ticket =>
    [
        Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "The ticket is closed."),
        Rule.UnavailableIf(ticket.Status != TicketStatus.Closed && ticket.AssignedTo is not null, $"The ticket is already assigned to {ticket.AssignedTo}."),
        Rule.DenyOrAllow(!user.IsStaff(), "Only agents and admins can assign tickets.")
    ]);

    public Task Handle(TicketAssignCommand action, CancellationToken cancellationToken)
    {
        store.Assign(action.TicketId, user.UserName());
        return Task.CompletedTask;
    }
}
