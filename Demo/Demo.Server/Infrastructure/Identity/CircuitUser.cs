using System.Security.Claims;

namespace Demo.Server.Infrastructure.Identity;

/// <summary>
/// User of the current SignalR circuit. Stays empty in the scope of an ordinary HTTP request.
/// </summary>
public class CircuitUser
{
    public ClaimsPrincipal? Principal { get; set; }
}
