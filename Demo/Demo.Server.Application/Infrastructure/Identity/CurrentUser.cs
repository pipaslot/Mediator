using Demo.Contracts.Identity;
using Pipaslot.Mediator.Authorization;
using System.Security.Claims;

namespace Demo.Server.Application.Infrastructure.Identity;

/// <summary>
/// The signed in user as seen by the handlers, no matter whether they were called over HTTP or in-process
/// </summary>
/// <remarks>
/// Reads the identity on every access instead of a snapshot, because in a circuit this scoped service lives as long as
/// the circuit, while the user may sign out meanwhile. A handler that awaits something long or cancellable should read
/// the values it needs before the <c>await</c>; afterwards the user may be signed out or the HTTP request aborted.
/// </remarks>
internal class CurrentUser(IClaimPrincipalAccessor accessor)
{
    private ClaimsPrincipal? Principal => accessor.Principal;

    /// <summary>Empty for anonymous users</summary>
    public string Name => Principal?.Identity?.Name ?? "";

    public bool IsAdmin => Principal?.IsInRole(Roles.Admin) ?? false;

    /// <summary>Agents and admins have access to tickets of all customers</summary>
    public bool IsStaff => IsAdmin || (Principal?.IsInRole(Roles.Agent) ?? false);
}
