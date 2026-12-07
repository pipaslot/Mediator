using Demo.Contracts.Identity;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace Demo.Server.Infrastructure.Identity;

/// <summary>
/// Fictional users which can be signed in without any password. Never do this outside of a demo.
/// </summary>
public static class DemoUsers
{
    public static readonly IReadOnlyDictionary<string, string> RolesByName = new Dictionary<string, string>
    {
        ["alice"] = Roles.Customer,
        ["carol"] = Roles.Customer,
        ["bob"] = Roles.Agent,
        ["admin"] = Roles.Admin
    };

    public static ClaimsPrincipal CreatePrincipal(string name, string sessionId)
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.Name, name),
                new Claim(ClaimTypes.Role, RolesByName[name]),
                new Claim(UserSessionStore.SessionIdClaim, sessionId)
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }
}
