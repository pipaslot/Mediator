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
    /// The user is authenticated, the ticket exists and the <paramref name="rules"/> of the action are met (<see cref="View"/> when not given)
    /// </summary>
    public static IPolicy Access(TicketStore store, IClaimPrincipalAccessor user, int ticketId, Func<TicketListItemDto, RuleSet>? rules = null)
    {
        var ticket = store.Find(ticketId);
        if (ticket is null)
        {
            return IdentityPolicy.Authenticated()
                .And(Rule.Unavailable($"Ticket #{ticketId} does not exist."));
        }

        return IdentityPolicy.Authenticated()
            .And(rules?.Invoke(ticket) ?? View(ticket, user));
    }

    /// <summary>
    /// The user is the owner of the ticket or a member of the staff. The rules of every action start with it.
    /// </summary>
    /// <remarks>
    /// The rules of an action are joined by + so that rules that do not apply are skipped, like UnavailableIf with a false condition.
    /// &amp; would treat them as denied.
    /// </remarks>
    public static RuleSet View(TicketListItemDto ticket, IClaimPrincipalAccessor user) =>
        Rule.DenyOrAllow(!user.IsStaff() && ticket.Owner != user.UserName(), "The ticket belongs to another customer.");

    /// <summary>
    /// Rules for assigning the ticket. Enforced by <see cref="TicketAssignCommandHandler"/> and sent to the UI in the result DTOs,
    /// so the button and the command follow one definition.
    /// </summary>
    public static RuleSet Assign(TicketListItemDto ticket, IClaimPrincipalAccessor user) =>
        View(ticket, user)
        + Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "The ticket is closed.")
        + Rule.UnavailableIf(ticket.Status != TicketStatus.Closed && ticket.AssignedTo is not null, $"The ticket is already assigned to {ticket.AssignedTo}.")
        + Rule.DenyOrAllow(!user.IsStaff(), "Only agents and admins can assign tickets.");

    /// <summary>
    /// Rules for closing the ticket, see <see cref="Assign"/>
    /// </summary>
    public static RuleSet Close(TicketListItemDto ticket, IClaimPrincipalAccessor user) =>
        View(ticket, user)
        + Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "The ticket is already closed.")
        + Rule.DenyOrAllow(!user.IsAdmin() && ticket.AssignedTo != user.UserName(), "Only the assigned agent or an admin can close the ticket.");

    /// <summary>
    /// Rules for escalating the ticket, see <see cref="Assign"/>
    /// </summary>
    public static RuleSet Escalate(TicketListItemDto ticket, IClaimPrincipalAccessor user) =>
        View(ticket, user)
        + Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "Closed tickets can not be escalated.")
        + Rule.DenyOrAllow(!user.IsStaff(), "Only the staff can escalate a ticket.");

    /// <summary>
    /// Rules for commenting the ticket, see <see cref="Assign"/>
    /// </summary>
    public static RuleSet AddComment(TicketListItemDto ticket, IClaimPrincipalAccessor user) =>
        View(ticket, user)
        + Rule.UnavailableIf(ticket.Status == TicketStatus.Closed, "Closed tickets can not be commented.");

    /// <summary>
    /// Tickets the user can see: all of them for the staff, own ones for a customer
    /// </summary>
    /// <remarks>Takes the identity as values, so that a handler can read it before an <c>await</c></remarks>
    public static TicketListItemDto[] Visible(TicketStore store, string userName, bool isStaff)
    {
        return isStaff ? store.ListAll() : store.ListOwnedBy(userName);
    }
}
