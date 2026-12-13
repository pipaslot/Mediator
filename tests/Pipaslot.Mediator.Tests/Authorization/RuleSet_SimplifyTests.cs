using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Authorization.Formatting;

namespace Pipaslot.Mediator.Tests.Authorization;

/// <summary>
/// <see cref="RuleSet.Simplify"/> drops the rules that did not decide the outcome but keeps the outcome and the reason.
/// The reduction itself is covered by <see cref="RuleSet_GetRuleOutcomeTests"/>.
/// </summary>
public class RuleSet_SimplifyTests
{
    private static readonly DefaultNodeFormatter Formatter = new();

    public static TheoryData<RuleSet> Shapes => new()
    {
        Rule.UnavailableIf(false, "Hidden.") + Rule.DenyOrAllow(false, "Denied."),
        Rule.UnavailableIf(true, "Hidden.") + Rule.DenyOrAllow(true, "Denied."),
        Rule.Allow("Allowed.") & Rule.Deny("Denied.") & Rule.Deny("Also denied."),
        Rule.Deny("Denied.") | Rule.Unavailable("Hidden.") | Rule.Allow("Allowed."),
        Rule.Deny("Denied.") | Rule.Unavailable("Hidden."),
        Rule.Allow("Allowed.") & Rule.DenyIf(false, "Not applied."),
        (Rule.Deny("Inner denied.") | Rule.Allow("Inner allowed.")) + Rule.UnavailableIf(false, "Hidden."),
        (Rule.Deny("First.") + Rule.Deny("Second.")) & (Rule.Allow("Third.") | Rule.Deny("Fourth.")),
        Rule.UnavailableIf(false, "Hidden.") + Rule.DenyIf(false, "Denied."),
        new RuleSet(Operator.And)
    };

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Simplify_AnyShape_EvaluatesToSameOutcomeAndReason(RuleSet rules)
    {
        var simplified = rules.Simplify();

        var expected = Formatter.Evaluate(rules);
        var actual = Formatter.Evaluate(simplified);
        Assert.Equal((expected.Access, expected.Reason), (actual.Access, actual.Reason));
    }

    [Fact]
    public void Simplify_RulesNotApplied_AreDropped()
    {
        var rules = Rule.UnavailableIf(false, "Hidden.") + Rule.DenyOrAllow(true, "Denied.");

        var simplified = rules.Simplify();

        var rule = Assert.Single(simplified.RulesRecursive);
        Assert.Equal("Denied.", rule.Value);
    }
}
