using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Handlers.Tickets;

internal class TicketSearchQueryHandler(TicketStore store, IClaimPrincipalAccessor user) : IRequestHandler<TicketSearchQuery, TicketListItemDto[]>
{
    private static readonly TimeSpan Delay = TimeSpan.FromSeconds(2);

    public async Task<TicketListItemDto[]> Handle(TicketSearchQuery action, CancellationToken cancellationToken)
    {
        // Read before the delay, the user is not available anymore after the request was aborted
        var name = user.UserName();
        var isStaff = user.IsStaff();
        store.RecordStartedSearch(name, action.Query);
        try
        {
            await Task.Delay(Delay, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            store.RecordCancelledSearch(name, action.Query);
            throw;
        }

        return TicketPolicies.Visible(store, name, isStaff)
            .Where(t => t.Title.Contains(action.Query, StringComparison.OrdinalIgnoreCase))
            .ToArray();
    }
}
