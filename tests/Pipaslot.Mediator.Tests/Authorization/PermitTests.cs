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

        Assert.Equal(PermitStatus.Unavailable, permit.Status);
        Assert.Equal(string.Empty, permit.Reason);
    }

    [Fact]
    public void Equals_EmptyReasonAndDefault_AreEqual()
    {
        var permit = new Permit(PermitStatus.Unavailable, "");

        Assert.Equal(default, permit);
    }

    [Theory]
    [InlineData(PermitStatus.Enabled, true, true, false)]
    [InlineData(PermitStatus.Disabled, true, false, true)]
    [InlineData(PermitStatus.Unavailable, false, false, true)]
    public void Flags_Status_MatchUiMeaning(PermitStatus status, bool isAvailable, bool isEnabled, bool isDisabled)
    {
        var permit = new Permit(status);

        Assert.Equal(isAvailable, permit.IsAvailable);
        Assert.Equal(!isAvailable, permit.IsUnavailable);
        Assert.Equal(isEnabled, permit.IsEnabled);
        Assert.Equal(isDisabled, permit.IsDisabled);
    }

    [Fact]
    public void HideWhenDisabled_Disabled_BecomesUnavailableWithSameReason()
    {
        var permit = new Permit(PermitStatus.Disabled, "Reason.").HideWhenDisabled();

        Assert.Equal(new Permit(PermitStatus.Unavailable, "Reason."), permit);
    }

    [Fact]
    public void ShowWhenUnavailable_Unavailable_BecomesDisabledWithSameReason()
    {
        var permit = new Permit(PermitStatus.Unavailable, "Reason.").ShowWhenUnavailable();

        Assert.Equal(new Permit(PermitStatus.Disabled, "Reason."), permit);
    }

    [Theory]
    [InlineData(AccessType.Allow, PermitStatus.Enabled)]
    [InlineData(AccessType.Deny, PermitStatus.Disabled)]
    [InlineData(AccessType.Unavailable, PermitStatus.Unavailable)]
    public void ToPermit_AuthorizeResponse_MapsAccessAndReason(AccessType access, PermitStatus expected)
    {
        var permit = new AuthorizeRequestResponse { Access = access, Reason = "Reason." }.ToPermit();

        Assert.Equal(new Permit(expected, "Reason."), permit);
    }

    [Fact]
    public void Serialize_DisabledWithReason_WritesStatusAndReasonOnly()
    {
        var json = JsonSerializer.Serialize(new Permit(PermitStatus.Disabled, "Reason."));

        Assert.Equal("{\"Status\":2,\"Reason\":\"Reason.\"}", json);
    }

    [Fact]
    public void RoundTrip_DisabledWithReason_RestoresPermit()
    {
        var permit = new Permit(PermitStatus.Disabled, "Reason.");

        var clone = JsonSerializer.Deserialize<Permit>(JsonSerializer.Serialize(permit));

        Assert.Equal(permit, clone);
    }

    [Fact]
    public void RoundTrip_IgnoreReadOnlyProperties_RestoresPermit()
    {
        var options = new JsonSerializerOptions { IgnoreReadOnlyProperties = true };
        var permit = new Permit(PermitStatus.Disabled, "Reason.");

        var clone = JsonSerializer.Deserialize<Permit>(JsonSerializer.Serialize(permit, options), options);

        Assert.Equal(permit, clone);
    }

    [Fact]
    public void Deserialize_MissingProperty_IsUnavailable()
    {
        var permit = JsonSerializer.Deserialize<Holder>("{}")!.Permit;

        Assert.Equal(PermitStatus.Unavailable, permit.Status);
    }

    private class Holder
    {
        public Permit Permit { get; set; }
    }
}
