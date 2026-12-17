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
}
