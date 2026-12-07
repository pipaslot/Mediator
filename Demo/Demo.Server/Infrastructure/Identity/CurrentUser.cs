using Demo.Contracts.Identity;
using Pipaslot.Mediator.Authorization;
using System.Security.Claims;

namespace Demo.Server.Infrastructure.Identity;

/// <summary>
/// The signed in user as seen by the handlers, no matter whether they were called over HTTP or in-process
/// </summary>
public class CurrentUser(IClaimPrincipalAccessor accessor)
{
    private ClaimsPrincipal? Principal => accessor.Principal;

    /// <summary>Empty for anonymous users</summary>
    public string Name => Principal?.Identity?.Name ?? "";

    public bool IsAdmin => Principal?.IsInRole(Roles.Admin) ?? false;

    /// <summary>Agents and admins have access to tickets of all customers</summary>
    public bool IsStaff => IsAdmin || (Principal?.IsInRole(Roles.Agent) ?? false);
}
