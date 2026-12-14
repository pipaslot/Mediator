using Pipaslot.Mediator.Authorization;

namespace Pipaslot.Mediator.Tests.Authorization;

public class RuleTests
{
    [Fact]
    public void Default_IsReducedToDeny()
    {
        AssertAccessType(Rule.Default, AccessType.Deny);
    }
    
    [Theory]
    [InlineData(RuleOutcome.Allow, AccessType.Deny)]
    [InlineData(RuleOutcome.Deny, AccessType.Deny)]
    [InlineData(RuleOutcome.Unavailable, AccessType.Unavailable)]
    [InlineData(RuleOutcome.Ignored, AccessType.Deny)]
    public void Default_CombinedWithAnd(RuleOutcome outcome, AccessType expected)
    {
        var set = Rule.Default & new Rule(outcome, string.Empty);
        AssertAccessType(set, expected);
    }
    
    [Theory]
    [InlineData(RuleOutcome.Allow, AccessType.Allow)]
    [InlineData(RuleOutcome.Deny, AccessType.Deny)]
    [InlineData(RuleOutcome.Unavailable, AccessType.Unavailable)]
    [InlineData(RuleOutcome.Ignored, AccessType.Deny)]
    public void Default_CombinedWithAdd(RuleOutcome outcome, AccessType expected)
    {
        var set = Rule.Default + new Rule(outcome, string.Empty);
        AssertAccessType(set, expected);
    }
    
    [Theory]
    [InlineData(RuleOutcome.Allow, AccessType.Allow)]
    [InlineData(RuleOutcome.Deny, AccessType.Deny)]
    [InlineData(RuleOutcome.Unavailable, AccessType.Unavailable)]
    [InlineData(RuleOutcome.Ignored, AccessType.Deny)]
    public void Default_CombinedWithOr(RuleOutcome outcome, AccessType expected)
    {
        var set = Rule.Default | new Rule(outcome, string.Empty);
        AssertAccessType(set, expected);
    }

    [Theory]
    [InlineData(true, RuleOutcome.Allow, "")]
    [InlineData(false, RuleOutcome.Deny, "Must be staff.")]
    public void Require_Condition_ReturnsOutcomeWithReasonOnlyWhenNotMet(bool condition, RuleOutcome expectedOutcome, string expectedReason)
    {
        var rule = Rule.Require(condition, "Must be staff.");

        Assert.Equal(expectedOutcome, rule.Outcome);
        Assert.Equal(expectedReason, rule.Value);
    }

    [Theory]
    [InlineData(true, RuleOutcome.Allow, "")]
    [InlineData(false, RuleOutcome.Unavailable, "Must be open.")]
    public void RequireAvailable_Condition_ReturnsOutcomeWithReasonOnlyWhenNotMet(bool condition, RuleOutcome expectedOutcome, string expectedReason)
    {
        var rule = Rule.RequireAvailable(condition, "Must be open.");

        Assert.Equal(expectedOutcome, rule.Outcome);
        Assert.Equal(expectedReason, rule.Value);
    }

    [Fact]
    public void RequireAvailable_NotMetCombinedWithAnd_IsUnavailable()
    {
        var set = Rule.Allow() & Rule.RequireAvailable(false, "Must be open.");

        AssertAccessType(set, AccessType.Unavailable);
    }

    [Fact]
    public void UnavailableIf_FalseConditionCombinedWithAnd_IsDenied()
    {
        var set = Rule.Allow() & Rule.UnavailableIf(false);

        AssertAccessType(set, AccessType.Deny);
    }

    [Theory]
    [InlineData(true, AccessType.Allow)]
    [InlineData(false, AccessType.Deny)]
    public void AllowIf_OverrideCombinedWithOr_AllowsOnlyWhenConditionHolds(bool hasExtendedPermission, AccessType expected)
    {
        var set = (Rule.Require(false, "Must be the assignee.") & Rule.Require(true, "Only in working hours."))
                  | Rule.AllowIf(hasExtendedPermission);

        AssertAccessType(set, expected);
    }

    [Fact]
    public void RequireAvailable_NotMetOutsideOrOverride_StaysUnavailable()
    {
        var set = Rule.RequireAvailable(false, "The ticket is closed.")
                  & (Rule.Require(false, "Must be the assignee.") | Rule.AllowIf(true));

        AssertAccessType(set, AccessType.Unavailable);
    }

    private void AssertAccessType(RuleSet set, AccessType expected)
    {
        var node = set.Reduce();
        var accessType = node.Outcome.ToAccessType();
        Assert.Equal(expected, accessType);
    }
}