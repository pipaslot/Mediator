using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Notifications;

namespace Demo.Server.Handlers.Tickets;

public class TicketCustomerNotifyCommandHandler(TicketStore store, INotificationProvider notifications) : IMessageHandler<TicketCustomerNotifyCommand>
{
    public Task Handle(TicketCustomerNotifyCommand action, CancellationToken cancellationToken)
    {
        // A real application would send an e-mail here
        var owner = store.Find(action.TicketId)?.Owner;
        notifications.AddSuccess($"Ticket #{action.TicketId} was closed, {owner} has been notified.");
        return Task.CompletedTask;
    }
}
