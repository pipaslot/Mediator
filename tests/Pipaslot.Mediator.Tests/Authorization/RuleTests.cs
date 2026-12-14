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
    [InlineData(true, RuleOutcome.Allow, "allowed")]
    [InlineData(false, RuleOutcome.Unavailable, "unavailable")]
    public void AllowOrUnavailable_Condition_ReturnsOutcomeWithMatchingReason(bool condition, RuleOutcome expectedOutcome, string expectedReason)
    {
        var rule = Rule.AllowOrUnavailable(condition, "allowed", "unavailable");

        Assert.Equal(expectedOutcome, rule.Outcome);
        Assert.Equal(expectedReason, rule.Value);
    }

    [Theory]
    [InlineData(true, RuleOutcome.Unavailable, "unavailable")]
    [InlineData(false, RuleOutcome.Allow, "allowed")]
    public void UnavailableOrAllow_Condition_ReturnsOutcomeWithMatchingReason(bool condition, RuleOutcome expectedOutcome, string expectedReason)
    {
        var rule = Rule.UnavailableOrAllow(condition, "unavailable", "allowed");

        Assert.Equal(expectedOutcome, rule.Outcome);
        Assert.Equal(expectedReason, rule.Value);
    }

    [Fact]
    public void AllowOrUnavailable_FalseConditionCombinedWithAnd_IsUnavailable()
    {
        var set = Rule.Allow() & Rule.AllowOrUnavailable(false);

        AssertAccessType(set, AccessType.Unavailable);
    }

    [Fact]
    public void UnavailableIf_FalseConditionCombinedWithAnd_IsDenied()
    {
        var set = Rule.Allow() & Rule.UnavailableIf(false);

        AssertAccessType(set, AccessType.Deny);
    }

    private void AssertAccessType(RuleSet set, AccessType expected)
    {
        var node = set.Reduce();
        var accessType = node.Outcome.ToAccessType();
        Assert.Equal(expected, accessType);
    }
}