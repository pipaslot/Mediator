using Demo.Contracts.Tickets;
using Demo.Server.Application.Services.Identity;
using Demo.Server.Application.Services.Tickets;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Handlers.Tickets;

/// <summary>
/// Rules shared by the handlers working with one ticket. The reasons are displayed to the user.
/// </summary>
internal static class TicketPolicies
{
    /// <summary>
    /// The ticket exists and the user is its owner or a member of the staff, plus rules specific for the action
    /// </summary>
    public static IPolicy Access(TicketStore store, IClaimPrincipalAccessor user, int ticketId, Func<TicketListItemDto, Rule[]>? extra = null)
    {
        var ticket = store.Find(ticketId);
        if (ticket is null)
        {
            return IdentityPolicy.Authenticated()
                .And(Rule.Unavailable($"Ticket #{ticketId} does not exist."));
        }

        // Rules joined by + are skipped when they do not apply, like UnavailableIf with a false condition.
        // And() would treat them as denied.
        RuleSet rules = Rule.DenyOrAllow(!user.IsStaff() && ticket.Owner != user.UserName(), "The ticket belongs to another customer.");
        foreach (var rule in extra?.Invoke(ticket) ?? [])
        {
            rules += rule;
        }

        return IdentityPolicy.Authenticated()
            .And(rules);
    }

    /// <summary>
    /// Whether the user can assign the ticket to himself. Shared by <see cref="TicketAssignCommandHandler"/>, which enforces it,
    /// and <see cref="TicketQueueQueryHandler"/>, which sends it to the button, so both follow the same rules.
    /// </summary>
    public static Permit Assign(TicketListItemDto ticket, bool isStaff)
    {
        var isOpen = ticket.Status != TicketStatus.Closed;
        return Permit.EnabledOrUnavailable(isOpen, "The ticket is closed.")
               & Permit.EnabledOrUnavailable(!isOpen || ticket.AssignedTo is null, $"The ticket is already assigned to {ticket.AssignedTo}.")
               & Permit.EnabledOrDisabled(isStaff, "Only agents and admins can assign tickets.");
    }

    /// <summary>
    /// Tickets the user can see: all of them for the staff, own ones for a customer
    /// </summary>
    /// <remarks>Takes the identity as values, so that a handler can read it before an <c>await</c></remarks>
    public static TicketListItemDto[] Visible(TicketStore store, string userName, bool isStaff)
    {
        return isStaff ? store.ListAll() : store.ListOwnedBy(userName);
    }
}
