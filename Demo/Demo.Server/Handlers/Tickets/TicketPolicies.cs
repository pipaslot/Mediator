using Demo.Contracts.Tickets;
using Demo.Server.Infrastructure.Identity;
using Demo.Server.Infrastructure.Tickets;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Handlers.Tickets;

/// <summary>
/// Rules shared by the handlers working with one ticket. The reasons are displayed to the user.
/// </summary>
public static class TicketPolicies
{
    /// <summary>
    /// The ticket exists and the user is its owner or a member of the staff, plus rules specific for the action
    /// </summary>
    public static IPolicy Access(TicketStore store, CurrentUser user, int ticketId, Func<TicketListItemDto, Rule[]>? extra = null)
    {
        var ticket = store.Find(ticketId);
        if (ticket is null)
        {
            return IdentityPolicy.Authenticated()
                .And(Rule.Unavailable($"Ticket #{ticketId} does not exist."));
        }

        // Rules joined by + are skipped when they do not apply, like UnavailableIf with a false condition.
        // And() would treat them as denied.
        RuleSet rules = Rule.DenyOrAllow(!user.IsStaff && ticket.Owner != user.Name, "The ticket belongs to another customer.");
        foreach (var rule in extra?.Invoke(ticket) ?? [])
        {
            rules += rule;
        }

        return IdentityPolicy.Authenticated()
            .And(rules);
    }
}
