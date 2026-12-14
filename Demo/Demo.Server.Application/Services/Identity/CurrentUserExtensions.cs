using Demo.Contracts.Identity;
using Pipaslot.Mediator.Authorization;

namespace Demo.Server.Application.Services.Identity;

/// <summary>
/// The signed in user as seen by the handlers, no matter whether they were called over HTTP or in-process. Handlers
/// inject <see cref="IClaimPrincipalAccessor"/>, the same source the mediator policies read the user from.
/// </summary>
/// <remarks>
/// Every call reads the identity again instead of a snapshot, because in a circuit the user may sign out meanwhile.
/// A handler that awaits something long or cancellable should read the values it needs before the <c>await</c>;
/// afterwards the user may be signed out or the HTTP request aborted.
/// </remarks>
internal static class CurrentUserExtensions
{
    /// <summary>Empty for anonymous users</summary>
    public static string UserName(this IClaimPrincipalAccessor user) => user.GetName() ?? "";

    public static bool IsAdmin(this IClaimPrincipalAccessor user) => user.IsInRole(Roles.Admin);

    /// <summary>Agents and admins have access to tickets of all customers</summary>
    public static bool IsStaff(this IClaimPrincipalAccessor user) => user.IsAdmin() || user.IsInRole(Roles.Agent);
}
