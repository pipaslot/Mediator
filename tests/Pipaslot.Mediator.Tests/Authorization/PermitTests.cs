using System.Text.Json;
using Pipaslot.Mediator.Authorization;

namespace Pipaslot.Mediator.Tests.Authorization;

/// <summary>
/// Unit tests of the <see cref="Permit"/> value itself: default state, UI flags, conversions and JSON.
/// Evaluation of rules into a permit is covered by <see cref="PermitExtensionsTests"/>.
/// </summary>
public class PermitTests
{
    [Fact]
    public void Default_NotSet_IsUnavailableWithEmptyReason()
    {
        var permit = default(Permit);

        Assert.Equal(AccessType.Unavailable, permit.Access);
        Assert.Equal(string.Empty, permit.Reason);
    }

    [Fact]
    public void Equals_ExplicitlyUnavailableWithEmptyReasonAndDefault_AreEqual()
    {
        var permit = new Permit(AccessType.Unavailable, "");

        Assert.Equal(default, permit);
    }

    [Theory]
    [InlineData(AccessType.Allow, true, true, false)]
    [InlineData(AccessType.Deny, true, false, true)]
    [InlineData(AccessType.Unavailable, false, false, true)]
    public void Flags_Access_MatchUiMeaning(AccessType access, bool isAvailable, bool isEnabled, bool isDisabled)
    {
        var permit = new Permit(access);

        Assert.Equal(isAvailable, permit.IsAvailable);
        Assert.Equal(!isAvailable, permit.IsUnavailable);
        Assert.Equal(isEnabled, permit.IsEnabled);
        Assert.Equal(isDisabled, permit.IsDisabled);
    }

    [Fact]
    public void HideWhenDisabled_Disabled_BecomesUnavailableWithSameReason()
    {
        var permit = new Permit(AccessType.Deny, "Reason.").HideWhenDisabled();

        Assert.Equal(new Permit(AccessType.Unavailable, "Reason."), permit);
    }

    [Fact]
    public void ShowWhenUnavailable_Unavailable_BecomesDisabledWithSameReason()
    {
        var permit = new Permit(AccessType.Unavailable, "Reason.").ShowWhenUnavailable();

        Assert.Equal(new Permit(AccessType.Deny, "Reason."), permit);
    }

    [Fact]
    public void ToPermit_AuthorizeResponse_KeepsAccessAndReason()
    {
        var permit = new AuthorizeRequestResponse { Access = AccessType.Deny, Reason = "Reason." }.ToPermit();

        Assert.Equal(new Permit(AccessType.Deny, "Reason."), permit);
    }

    [Fact]
    public void Serialize_DeniedWithReason_WritesAccessAndReasonOnly()
    {
        var json = JsonSerializer.Serialize(new Permit(AccessType.Deny, "Reason."));

        Assert.Equal("{\"Access\":0,\"Reason\":\"Reason.\"}", json);
    }

    [Fact]
    public void RoundTrip_DisabledWithReason_RestoresPermit()
    {
        var permit = new Permit(AccessType.Deny, "Reason.");

        var clone = JsonSerializer.Deserialize<Permit>(JsonSerializer.Serialize(permit));

        Assert.Equal(permit, clone);
    }

    [Fact]
    public void RoundTrip_IgnoreReadOnlyProperties_RestoresPermit()
    {
        var options = new JsonSerializerOptions { IgnoreReadOnlyProperties = true };
        var permit = new Permit(AccessType.Deny, "Reason.");

        var clone = JsonSerializer.Deserialize<Permit>(JsonSerializer.Serialize(permit, options), options);

        Assert.Equal(permit, clone);
    }

    [Fact]
    public void Deserialize_MissingProperty_IsUnavailable()
    {
        var permit = JsonSerializer.Deserialize<Holder>("{}")!.Permit;

        Assert.Equal(AccessType.Unavailable, permit.Access);
    }

    private class Holder
    {
        public Permit Permit { get; set; }
    }
}
