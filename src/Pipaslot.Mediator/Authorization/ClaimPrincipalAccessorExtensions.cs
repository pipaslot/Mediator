using System.Security.Claims;

namespace Pipaslot.Mediator.Authorization;

/// <summary>
/// Reads the current user from <see cref="IClaimPrincipalAccessor"/> without null checks at every call site.
/// </summary>
/// <remarks>
/// Inject <see cref="IClaimPrincipalAccessor"/> into a handler and call these methods instead of writing an own
/// <c>CurrentUser</c> service - the handler then sees the same user as <see cref="IdentityPolicy"/> and the policy
/// attributes. Every call reads <see cref="IClaimPrincipalAccessor.Principal"/> again rather than a snapshot: in a Blazor
/// Server circuit the user may sign out meanwhile, so read the values a handler needs before a long <c>await</c>.
/// An unauthenticated caller (or no principal at all) is treated as a user without a name, id, roles or claims.
/// </remarks>
public static class ClaimPrincipalAccessorExtensions
{
    /// <summary>
    /// True when the current principal has an authenticated identity.
    /// </summary>
    public static bool IsAuthenticated(this IClaimPrincipalAccessor accessor)
    {
        return accessor.Principal?.Identity?.IsAuthenticated == true;
    }

    /// <summary>
    /// The name of the current identity, or null for an anonymous caller.
    /// </summary>
    public static string? GetName(this IClaimPrincipalAccessor accessor)
    {
        return accessor.Principal?.Identity?.Name;
    }

    /// <summary>
    /// The value of the <see cref="ClaimTypes.NameIdentifier"/> claim, or null when the current principal has none.
    /// </summary>
    public static string? GetId(this IClaimPrincipalAccessor accessor)
    {
        return accessor.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    /// <summary>
    /// True when the current principal is in <paramref name="role"/>; false for an anonymous caller.
    /// </summary>
    /// <remarks>
    /// For an authorization decision prefer a policy (<see cref="IdentityPolicy"/>, <see cref="RolePolicyAttribute"/>),
    /// which also explains the denial to the caller. Use this method for a role that only changes what the handler does.
    /// </remarks>
    public static bool IsInRole(this IClaimPrincipalAccessor accessor, string role)
    {
        return accessor.Principal?.IsInRole(role) == true;
    }

    /// <summary>
    /// The value of the first claim of <paramref name="claimType"/>, or null when the current principal has none.
    /// </summary>
    public static string? FindFirstValue(this IClaimPrincipalAccessor accessor, string claimType)
    {
        return accessor.Principal?.FindFirst(claimType)?.Value;
    }
}
