using Pipaslot.Mediator.Authorization;
using System.Security.Claims;

namespace Demo.Server.Infrastructure.Identity;

/// <summary>
/// Provides the identity to mediator authorization in both an HTTP request and a SignalR circuit.
/// The circuit user takes precedence, because inside a circuit HttpContext is either missing or left over
/// from the request which opened the connection.
/// </summary>
public class CircuitClaimPrincipalAccessor(CircuitUser circuitUser, IHttpContextAccessor httpContextAccessor)
    : IClaimPrincipalAccessor
{
    public ClaimsPrincipal? Principal => circuitUser.Principal ?? httpContextAccessor.HttpContext?.User;
}
