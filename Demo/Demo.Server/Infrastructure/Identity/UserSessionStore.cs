using System.Collections.Concurrent;
using System.Security.Claims;

namespace Demo.Server.Infrastructure.Identity;

/// <summary>
/// Sign-in sessions known to the server. A cookie alone can not be revoked, so it carries the id of its session and is
/// accepted only while the session is active. Signing out revokes the session for every tab, circuit and copy of the cookie.
/// In memory, so a restart of the application signs everybody out.
/// </summary>
public class UserSessionStore
{
    public const string SessionIdClaim = ClaimTypes.Sid;

    private readonly ConcurrentDictionary<string, string> _activeSessions = new();

    /// <returns>Id of the new session</returns>
    public string Start(string userName)
    {
        var sessionId = Guid.NewGuid().ToString("N");
        _activeSessions[sessionId] = userName;
        return sessionId;
    }

    public void Revoke(ClaimsPrincipal user)
    {
        if (user.FindFirst(SessionIdClaim)?.Value is { } sessionId)
        {
            _activeSessions.TryRemove(sessionId, out _);
        }
    }

    /// <summary>True for an authenticated user whose session was neither revoked nor started before a restart</summary>
    public bool IsActive(ClaimsPrincipal user)
    {
        return user.FindFirst(SessionIdClaim)?.Value is { } sessionId
               && _activeSessions.TryGetValue(sessionId, out var userName)
               && userName == user.Identity?.Name;
    }
}
