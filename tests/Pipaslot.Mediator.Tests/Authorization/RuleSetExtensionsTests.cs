using Pipaslot.Mediator.Authorization;

namespace Pipaslot.Mediator.Tests.Authorization;

/// <summary>
/// The access a <see cref="RuleSet"/> resolves to without any service and without a reason. <see cref="RuleSetEvaluatorTests"/>
/// covers the evaluation with the formatted reason.
/// </summary>
public class RuleSetExtensionsTests
{
    [Fact]
    public void GetAccess_Null_IsUnavailable()
    {
        RuleSet? rules = null;

        var access = rules.GetAccess();

        Assert.Equal(AccessType.Unavailable, access);
    }

    [Theory]
    [InlineData(RuleOutcome.Allow, AccessType.Allow)]
    [InlineData(RuleOutcome.Deny, AccessType.Deny)]
    [InlineData(RuleOutcome.Unavailable, AccessType.Unavailable)]
    [InlineData(RuleOutcome.Ignored, AccessType.Deny)]
    public void GetAccess_SingleRule_MapsOutcome(RuleOutcome outcome, AccessType expected)
    {
        RuleSet rules = new Rule("Name", "Value", outcome);

        var access = rules.GetAccess();

        Assert.Equal(expected, access);
    }

    [Fact]
    public void GetAccess_DenyAndUnavailable_UnavailableWinsLikeInPipeline()
    {
        var rules = Rule.Deny("Denied.") & Rule.Unavailable("Hidden.");

        var access = rules.GetAccess();

        Assert.Equal(AccessType.Unavailable, access);
    }

    [Fact]
    public void GetAccess_EmptyAndSet_IsDeny()
    {
        var rules = new RuleSet(Operator.And);

        var access = rules.GetAccess();

        Assert.Equal(AccessType.Deny, access);
    }

    [Theory]
    [InlineData(RuleOutcome.Allow, true)]
    [InlineData(RuleOutcome.Deny, false)]
    [InlineData(RuleOutcome.Unavailable, false)]
    [InlineData(null, false)]
    public void IsAllowed_Outcome_MatchesAuthorizeRequestResponse(RuleOutcome? outcome, bool expected)
    {
        var rules = Create(outcome);

        var isAllowed = rules.IsAllowed();

        Assert.Equal(expected, isAllowed);
    }

    [Theory]
    [InlineData(RuleOutcome.Allow, true)]
    [InlineData(RuleOutcome.Deny, true)]
    [InlineData(RuleOutcome.Unavailable, false)]
    [InlineData(null, false)]
    public void IsAvailable_Outcome_MatchesAuthorizeRequestResponse(RuleOutcome? outcome, bool expected)
    {
        var rules = Create(outcome);

        var isAvailable = rules.IsAvailable();

        Assert.Equal(expected, isAvailable);
    }

    [Theory]
    [InlineData(RuleOutcome.Allow, false)]
    [InlineData(RuleOutcome.Deny, true)]
    [InlineData(RuleOutcome.Unavailable, true)]
    [InlineData(null, true)]
    public void IsDisabled_Outcome_MatchesAuthorizeRequestResponse(RuleOutcome? outcome, bool expected)
    {
        var rules = Create(outcome);

        var isDisabled = rules.IsDisabled();

        Assert.Equal(expected, isDisabled);
    }

    // Null outcome stands for a DTO property the handler did not set.
    private static RuleSet? Create(RuleOutcome? outcome) =>
        outcome is { } value ? new RuleSet(new Rule("Name", "Value", value)) : null;
}
