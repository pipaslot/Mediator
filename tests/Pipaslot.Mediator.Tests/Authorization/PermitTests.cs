using System.Text.Json;
using Pipaslot.Mediator.Authorization;

namespace Pipaslot.Mediator.Tests.Authorization;

/// <summary>
/// Unit tests of the flat <see cref="Permit"/> value: default state, operators, conversions and JSON.
/// Rule tree reduction is covered by <see cref="RuleSet_GetRuleOutcomeTests"/>.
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

    [Theory]
    [InlineData(PermitStatus.Enabled, true, true, false)]
    [InlineData(PermitStatus.Disabled, true, false, true)]
    [InlineData(PermitStatus.Unavailable, false, false, true)]
    public void Flags_Status_MatchUiMeaning(PermitStatus status, bool isAvailable, bool isEnabled, bool isDisabled)
    {
        var permit = new Permit(status, "");

        Assert.Equal(isAvailable, permit.IsAvailable);
        Assert.Equal(!isAvailable, permit.IsUnavailable);
        Assert.Equal(isEnabled, permit.IsEnabled);
        Assert.Equal(isDisabled, permit.IsDisabled);
    }

    [Theory]
    [InlineData(PermitStatus.Enabled, PermitStatus.Enabled, PermitStatus.Enabled)]
    [InlineData(PermitStatus.Enabled, PermitStatus.Disabled, PermitStatus.Disabled)]
    [InlineData(PermitStatus.Disabled, PermitStatus.Unavailable, PermitStatus.Unavailable)]
    [InlineData(PermitStatus.Unavailable, PermitStatus.Disabled, PermitStatus.Unavailable)]
    [InlineData(PermitStatus.Enabled, PermitStatus.Unavailable, PermitStatus.Unavailable)]
    public void And_TwoPermits_StrongerRestrictionWinsInAnyOrder(PermitStatus left, PermitStatus right, PermitStatus expected)
    {
        Assert.Equal(expected, (new Permit(left, "") & new Permit(right, "")).Status);
        Assert.Equal(expected, (new Permit(right, "") & new Permit(left, "")).Status);
    }

    [Theory]
    [InlineData(PermitStatus.Enabled, PermitStatus.Unavailable, PermitStatus.Enabled)]
    [InlineData(PermitStatus.Disabled, PermitStatus.Enabled, PermitStatus.Enabled)]
    [InlineData(PermitStatus.Disabled, PermitStatus.Unavailable, PermitStatus.Disabled)]
    [InlineData(PermitStatus.Unavailable, PermitStatus.Unavailable, PermitStatus.Unavailable)]
    public void Or_TwoPermits_WeakerRestrictionWinsInAnyOrder(PermitStatus left, PermitStatus right, PermitStatus expected)
    {
        Assert.Equal(expected, (new Permit(left, "") | new Permit(right, "")).Status);
        Assert.Equal(expected, (new Permit(right, "") | new Permit(left, "")).Status);
    }

    [Fact]
    public void And_TwoDisabled_JoinsBothReasons()
    {
        var permit = Permit.Disabled("First.") & Permit.Disabled("Second.");

        Assert.Equal("First. Second.", permit.Reason);
    }

    [Fact]
    public void And_DisabledAndEnabledWithReason_KeepsOnlyReasonOfResultingStatus()
    {
        var permit = Permit.Enabled("Warning.") & Permit.Disabled("Denied.");

        Assert.Equal("Denied.", permit.Reason);
    }

    [Fact]
    public void And_TwoEnabledWithWarning_KeepsWarning()
    {
        var permit = Permit.Enabled() & Permit.Enabled("Warning.");

        Assert.Equal(Permit.Enabled("Warning."), permit);
    }

    [Fact]
    public void HideWhenDisabled_Disabled_BecomesUnavailableWithSameReason()
    {
        var permit = Permit.Disabled("Reason.").HideWhenDisabled();

        Assert.Equal(Permit.Unavailable("Reason."), permit);
    }

    [Fact]
    public void ShowWhenUnavailable_Unavailable_BecomesDisabledWithSameReason()
    {
        var permit = Permit.Unavailable("Reason.").ShowWhenUnavailable();

        Assert.Equal(Permit.Disabled("Reason."), permit);
    }

    [Theory]
    [InlineData(PermitStatus.Enabled, RuleOutcome.Allow)]
    [InlineData(PermitStatus.Disabled, RuleOutcome.Deny)]
    [InlineData(PermitStatus.Unavailable, RuleOutcome.Unavailable)]
    public void ToRule_Status_MapsToOutcomeWithReason(PermitStatus status, RuleOutcome expected)
    {
        var rule = new Permit(status, "Reason.").ToRule();

        Assert.Equal(expected, rule.Outcome);
        Assert.Equal("Reason.", rule.Value);
    }

    [Fact]
    public void ThrowIfDisabled_Disabled_ThrowsRuleNotMetWithReason()
    {
        var ex = Assert.Throws<AuthorizationRuleNotMetException>(() => Permit.Disabled("Reason.").ThrowIfDisabled());

        Assert.Equal("Reason.", ex.Message);
    }

    [Fact]
    public void ThrowIfDisabled_Enabled_DoesNotThrow()
    {
        Permit.Enabled().ThrowIfDisabled();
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
        var json = JsonSerializer.Serialize(Permit.Disabled("Reason."));

        Assert.Equal("{\"Status\":2,\"Reason\":\"Reason.\"}", json);
    }

    [Fact]
    public void RoundTrip_DisabledWithReason_RestoresPermit()
    {
        var permit = Permit.Disabled("Reason.");

        var clone = JsonSerializer.Deserialize<Permit>(JsonSerializer.Serialize(permit));

        Assert.Equal(permit, clone);
    }

    [Fact]
    public void RoundTrip_IgnoreReadOnlyProperties_RestoresPermit()
    {
        var options = new JsonSerializerOptions { IgnoreReadOnlyProperties = true };
        var permit = Permit.Disabled("Reason.");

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
