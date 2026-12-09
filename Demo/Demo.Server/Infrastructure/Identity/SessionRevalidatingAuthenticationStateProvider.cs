using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Server;

namespace Demo.Server.Infrastructure.Identity;

/// <summary>
/// A circuit keeps the identity it was opened with, even after the user signed out in another tab. This provider checks
/// the session periodically and drops the identity of the circuit once the session was revoked. The change reaches the
/// mediator through <see cref="CircuitUserHandler"/>.
/// </summary>
public class SessionRevalidatingAuthenticationStateProvider(ILoggerFactory loggerFactory, UserSessionStore sessions)
    : RevalidatingServerAuthenticationStateProvider(loggerFactory)
{
    // Short to make the effect visible in the demo. A real application would use minutes.
    protected override TimeSpan RevalidationInterval => TimeSpan.FromSeconds(10);

    protected override Task<bool> ValidateAuthenticationStateAsync(AuthenticationState authenticationState, CancellationToken cancellationToken)
    {
        return Task.FromResult(sessions.IsActive(authenticationState.User));
    }
}
