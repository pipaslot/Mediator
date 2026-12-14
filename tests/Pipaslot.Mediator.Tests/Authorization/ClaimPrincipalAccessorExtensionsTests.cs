using Pipaslot.Mediator.Authorization;
using System.Security.Claims;

namespace Pipaslot.Mediator.Tests.Authorization;

/// <summary>
/// Reads the current user through <see cref="ClaimPrincipalAccessorExtensions"/> for an authenticated principal, an
/// unauthenticated one and no principal at all. Unlike <c>IdentityPolicyTests</c>, no policy is evaluated.
/// </summary>
public class ClaimPrincipalAccessorExtensionsTests
{
    private const string Name = "alice";
    private const string Id = "42";
    private const string Role = "Admin";

    [Fact]
    public void IsAuthenticated_AuthenticatedPrincipal_ReturnsTrue()
    {
        var sut = CreateAccessor(Authenticated());

        Assert.True(sut.IsAuthenticated());
    }

    [Fact]
    public void IsAuthenticated_UnauthenticatedPrincipal_ReturnsFalse()
    {
        var sut = CreateAccessor(new ClaimsPrincipal(new ClaimsIdentity()));

        Assert.False(sut.IsAuthenticated());
    }

    [Fact]
    public void GetName_AuthenticatedPrincipal_ReturnsName()
    {
        var sut = CreateAccessor(Authenticated());

        Assert.Equal(Name, sut.GetName());
    }

    [Fact]
    public void GetId_AuthenticatedPrincipal_ReturnsNameIdentifierClaim()
    {
        var sut = CreateAccessor(Authenticated());

        Assert.Equal(Id, sut.GetId());
    }

    [Fact]
    public void IsInRole_PrincipalInRole_ReturnsTrue()
    {
        var sut = CreateAccessor(Authenticated());

        Assert.True(sut.IsInRole(Role));
    }

    [Fact]
    public void IsInRole_PrincipalNotInRole_ReturnsFalse()
    {
        var sut = CreateAccessor(Authenticated());

        Assert.False(sut.IsInRole("Agent"));
    }

    [Fact]
    public void FindFirstValue_MissingClaim_ReturnsNull()
    {
        var sut = CreateAccessor(Authenticated());

        Assert.Null(sut.FindFirstValue(ClaimTypes.Email));
    }

    /// <summary>
    /// Every method must treat a missing principal as an anonymous caller instead of throwing.
    /// </summary>
    [Fact]
    public void AllMethods_NoPrincipal_BehaveAsAnonymous()
    {
        var sut = CreateAccessor(null);

        Assert.False(sut.IsAuthenticated());
        Assert.Null(sut.GetName());
        Assert.Null(sut.GetId());
        Assert.False(sut.IsInRole(Role));
        Assert.Null(sut.FindFirstValue(ClaimTypes.Name));
    }

    private static ClaimsPrincipal Authenticated() => new(new ClaimsIdentity(
    [
        new Claim(ClaimTypes.Name, Name),
        new Claim(ClaimTypes.NameIdentifier, Id),
        new Claim(ClaimTypes.Role, Role)
    ], "Test"));

    private static IClaimPrincipalAccessor CreateAccessor(ClaimsPrincipal? principal) => new StubAccessor(principal);

    private class StubAccessor(ClaimsPrincipal? principal) : IClaimPrincipalAccessor
    {
        public ClaimsPrincipal? Principal => principal;
    }
}
