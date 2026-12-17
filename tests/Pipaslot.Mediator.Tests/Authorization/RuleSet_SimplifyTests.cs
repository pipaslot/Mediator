using Pipaslot.Mediator.Authorization;
using Pipaslot.Mediator.Authorization.Formatting;

namespace Pipaslot.Mediator.Tests.Authorization;

/// <summary>
/// <see cref="RuleSet.Simplify"/> drops the rules that did not decide the outcome but keeps the outcome and the reason.
/// The reduction itself is covered by <see cref="RuleSet_GetRuleOutcomeTests"/>.
/// </summary>
public class RuleSet_SimplifyTests
{
    private static readonly RuleSetEvaluator Evaluator = new(new DefaultNodeFormatter());

    public static TheoryData<RuleSet> Shapes => new()
    {
        Rule.UnavailableIf(false, "Hidden.") + Rule.Require(true, "Denied."),
        Rule.UnavailableIf(true, "Hidden.") + Rule.Require(false, "Denied."),
        Rule.Allow("Allowed.") & Rule.Deny("Denied.") & Rule.Deny("Also denied."),
        Rule.Deny("Denied.") | Rule.Unavailable("Hidden.") | Rule.Allow("Allowed."),
        Rule.Deny("Denied.") | Rule.Unavailable("Hidden."),
        Rule.Allow("Allowed.") & Rule.DenyIf(false, "Not applied."),
        (Rule.Deny("Inner denied.") | Rule.Allow("Inner allowed.")) + Rule.UnavailableIf(false, "Hidden."),
        (Rule.Deny("First.") + Rule.Deny("Second.")) & (Rule.Allow("Third.") | Rule.Deny("Fourth.")),
        Rule.UnavailableIf(false, "Hidden.") + Rule.DenyIf(false, "Denied."),
        new RuleSet(Operator.And),
        StaffAssign(isStaff: true),
        StaffAssign(isStaff: false),
        new RuleSet(Operator.And, [new RuleSet(Operator.Add, [Rule.UnavailableIf(false, "Hidden.")])]),
        Identity(RuleOutcome.Allow, "Role.") + Rule.UnavailableIf(false, "State."),
        Identity(RuleOutcome.Allow, "Role.") & Identity(RuleOutcome.Deny, "Other role."),
        Rule.UnavailableIf(false, "State.") + Rule.DenyIf(false, "Also state.")
    };

    [Theory]
    [MemberData(nameof(Shapes))]
    public void Simplify_AnyShape_EvaluatesToSameOutcomeReasonAndIdentityStatic(RuleSet rules)
    {
        var simplified = rules.Simplify();

        var expected = Evaluator.Evaluate(rules);
        var actual = Evaluator.Evaluate(simplified);
        Assert.Equal((expected.Access, expected.Reason, expected.IsIdentityStatic), (actual.Access, actual.Reason, actual.IsIdentityStatic));
    }

    [Fact]
    public void Simplify_NestedSetsWithSingleAllowedRule_CollapseToOneRule()
    {
        var simplified = StaffAssign(isStaff: true).Simplify();

        var rule = Assert.Single(simplified.Rules);
        Assert.Equal(RuleOutcome.Allow, rule.Outcome);
        Assert.Empty(simplified.RuleSets);
    }

    [Fact]
    public void Simplify_RulesNotApplied_AreDropped()
    {
        var rules = Rule.UnavailableIf(false, "Hidden.") + Rule.Require(false, "Denied.");

        var simplified = rules.Simplify();

        var rule = Assert.Single(simplified.RulesRecursive);
        Assert.Equal("Denied.", rule.Value);
    }

    private static Rule Identity(RuleOutcome outcome, string value) => new(Rule.DefaultName, value, outcome, RuleScope.Identity);

    // Same shape as an action rule set built on a shared ownership rule: nested Add sets with rules that do not apply
    private static RuleSet StaffAssign(bool isStaff)
    {
        RuleSet view = Rule.Require(isStaff, "Belongs to another customer.");
        var policy = new RuleSet(Operator.Add, [new RuleSet(Operator.Add, [view + Rule.UnavailableIf(false, "Closed.")])]);
        return policy + Rule.UnavailableIf(false, "Assigned.") + Rule.Require(isStaff, "Only agents.");
    }
}
