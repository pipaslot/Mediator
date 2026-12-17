using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Authorization.Formatting;

namespace Pipaslot.Mediator.Tests.Authorization;

/// <summary>
/// Evaluation of a <see cref="RuleSet"/> without a call to the server, e.g. rules received in a result DTO, including the formatted
/// reason. <see cref="RuleSetExtensionsTests"/> covers the access alone; the same evaluation through <c>Mediator.Authorize</c> is
/// covered by the authorize request tests.
/// </summary>
public class RuleSetEvaluatorTests
{
    private readonly RuleSetEvaluator _evaluator = new(new DefaultNodeFormatter());

    [Fact]
    public void Evaluate_Null_IsUnavailable()
    {
        var result = _evaluator.Evaluate(null);

        Assert.Equal(AccessType.Unavailable, result.Access);
    }

    [Theory]
    [InlineData(RuleOutcome.Allow, AccessType.Allow)]
    [InlineData(RuleOutcome.Deny, AccessType.Deny)]
    [InlineData(RuleOutcome.Unavailable, AccessType.Unavailable)]
    [InlineData(RuleOutcome.Ignored, AccessType.Deny)]
    public void Evaluate_SingleRule_MapsOutcome(RuleOutcome outcome, AccessType expected)
    {
        var result = _evaluator.Evaluate(new Rule("Name", "Value", outcome));

        Assert.Equal(expected, result.Access);
    }

    [Fact]
    public void Evaluate_DenyAndUnavailable_UnavailableWinsLikeInPipeline()
    {
        var result = _evaluator.Evaluate(Rule.Deny("Denied.") & Rule.Unavailable("Hidden."));

        Assert.Equal(AccessType.Unavailable, result.Access);
    }

    [Fact]
    public void Evaluate_DeniedRule_ReasonHasNoPrefix()
    {
        var result = _evaluator.Evaluate(Rule.Deny("Denied."));

        Assert.Equal("Denied.", result.Reason);
    }

    [Fact]
    public void Evaluate_FormatterWithoutFormatReason_FallsBackToFormat()
    {
        var evaluator = new RuleSetEvaluator(new FormatOnlyFormatter());

        var result = evaluator.Evaluate(Rule.Deny("Denied."));

        Assert.Equal("Formatted", result.Reason);
    }

    [Theory]
    [InlineData(RuleScope.Identity, true)]
    [InlineData(RuleScope.State, false)]
    public void Evaluate_RuleScope_SetsIsIdentityStatic(RuleScope scope, bool expected)
    {
        var result = _evaluator.Evaluate(new Rule("Name", "Value", RuleOutcome.Allow, scope));

        Assert.Equal(expected, result.IsIdentityStatic);
    }

    private class FormatOnlyFormatter : INodeFormatter
    {
        public string Format(IRecursiveNode rootNode) => "Formatted";
    }
}
